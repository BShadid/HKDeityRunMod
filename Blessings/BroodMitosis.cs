using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Brood's right favor (0.9.21): Mitosis. Every companion a charm brings comes in twos:
    /// each Glowing Womb hatchling, each Weaversong weaverling, and Grimmchild. When one of them
    /// appears (or comes back out of the game's object pool), a twin is made from it on the spot.
    ///
    /// Twins are copies of the original, state machines and all, so they behave as it does. A
    /// hatchling's twin lives and bursts on its own, and costs no soul. A weaverling's or
    /// Grimmchild's twin follows its original about: it goes when the original goes (charm taken
    /// off), and if the original lasts between rooms, so does the twin.
    ///
    /// Companions are recognised by name (BroodMitosisNames: "Knight Hatchling", "Weaverling",
    /// "Grimmchild"); anything hatchling-, weaver- or Grimm-like that doesn't match is logged once,
    /// in case the game names one differently.
    /// </summary>
    internal sealed class BroodMitosis : MonoBehaviour
    {

        private HashSet<int> showing = new HashSet<int>();   // originals active at the last look
        private readonly HashSet<string> named = new HashSet<string>();
        private float nextLook;
        private static float settledAt = -1f;   // a while after the last room change: the hatchlings to be looked at afresh (0.10.6)
        private string lastCounts = "";

        public static bool Active =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Brood"
            && (BorrowedLightMod.LS.RightFavor || BorrowedLightMod.GS.TestRightFavor);

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Mitosis");
            DontDestroyOnLoad(go);
            go.AddComponent<BroodMitosis>();
            // A hatchling's twin stays in the room it was made in (0.9.79): the next room's hatchlings
            // get twins of their own.
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                int gone = 0;
                // Quitting to the menu: every twin goes (0.9.119). Grimmchild's twin outlived the
                // Knight there, and its flying threw errors with no one to follow.
                if (to.name == "Quit_To_Menu" || to.name == "Menu_Title")
                {
                    foreach (Twin t in FindObjectsOfType<Twin>()) if (t != null) Destroy(t.gameObject);
                    return;
                }
                foreach (Twin t in FindObjectsOfType<Twin>())
                    if (t != null && t.original == null && t.kind != null && t.kind.ToLower().Contains("hatchling")) { Destroy(t.gameObject); gone++; }
                settledAt = Time.unscaledTime + 0.5f;
                if (gone > 0) BorrowedLightMod.Instance.Log($"Brood: Mitosis left {gone} hatchling twin{(gone == 1 ? "" : "s")} behind in the last room");
            };
        }

        private void Update()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.15f;
            if (!Active || HeroController.instance == null) { showing.Clear(); return; }

            // 0.10.6: a new room's hatchlings are the last one's, sent back out by the game's pool, so they carry the same
            // ids. They were only taken for new, and given twins, if a look fell in the moment they were out of sight:
            // half the rooms had no hatchling twins. Now, once the room has settled, each is taken for new; one that
            // has its twin already gets no other, by the count below.
            bool afresh = settledAt >= 0f && Time.unscaledTime >= settledAt;
            if (afresh) { settledAt = -1f; showing.Clear(); }

            // Light on the frame (0.9.131: this ran ~7 times a second over every animated thing in the
            // room, reading each one's name three or four times, a new string each time; the garbage
            // added up to stutter). The names are split once; each object is sorted once a room, by
            // its id (companion kind, a twin's piece, or nothing); twins are kept in a list of their own.
            string[] names = Names();
            string room = GameManager.instance != null ? GameManager.instance.sceneName : "";
            if (room != kindsRoom || kinds.Count > 4000) { kindsRoom = room; kinds.Clear(); }
            var now = new HashSet<int>();
            var originals = new Dictionary<string, int>();
            var twins = new Dictionary<string, int>();
            var fresh = new List<(GameObject go, string kind)>();
            var all = new List<(GameObject go, string kind)>();
            var twinned = new HashSet<GameObject>();   // originals with a live twin of their own
            Twin.All.RemoveAll(t => t == null);
            foreach (Twin twin in Twin.All)
            {
                if (!twin.gameObject.activeInHierarchy || twin.kind == null) continue;
                twins[twin.kind] = twins.TryGetValue(twin.kind, out int t) ? t + 1 : 1;
                if (twin.original != null && twin.original.activeInHierarchy) twinned.Add(twin.original);
            }
            foreach (tk2dSpriteAnimator a in FindObjectsOfType<tk2dSpriteAnimator>())
            {
                if (a == null) continue;
                int aid = a.GetInstanceID();
                if (!kinds.TryGetValue(aid, out string kind)) kinds[aid] = kind = Sort(a.gameObject, names);
                if (kind == null) continue;
                GameObject go = a.gameObject;

                originals[kind] = originals.TryGetValue(kind, out int o) ? o + 1 : 1;
                int id = go.GetInstanceID();
                now.Add(id);
                if (!showing.Contains(id)) fresh.Add((go, kind));
                all.Add((go, kind));
            }

            // One twin to each original, never more of a kind than there are originals of it (0.9.77):
            // hatchlings drop out of sight for a moment on a room change and come back, which 0.9.21-
            // 0.9.76 took for new ones, so each room added another twin to every hatchling.
            foreach (var (go, kind) in fresh)
            {
                if (Follower(kind)) continue;   // followers below
                int have = twins.TryGetValue(kind, out int t) ? t : 0;
                int may = originals.TryGetValue(kind, out int o) ? o : 0;
                if (have >= may) continue;
                MakeTwin(go, kind);
                twins[kind] = have + 1;
            }
            // A follower (Grimmchild, a weaverling) is twinned one to one (0.9.112): when Grimmchild was
            // made again (its level changing), the new one came while the old one's twin was still
            // about, so it was counted as twinned; then the old twin went with its original, and the
            // new Grimmchild flew alone until the next room ("Grimmchild 1+0").
            foreach (var (go, kind) in all)
            {
                if (!Follower(kind) || twinned.Contains(go)) continue;
                MakeTwin(go, kind);
                twinned.Add(go);
                twins[kind] = (twins.TryGetValue(kind, out int t) ? t : 0) + 1;
            }
            showing = now;

            // How many of each there are, when that changes (0.9.78), so a growing swarm shows in the log.
            string counts = string.Join(", ", originals.Keys.Union(twins.Keys).OrderBy(k => k)
                .Select(k => $"{k} {(originals.TryGetValue(k, out int o2) ? o2 : 0)}+{(twins.TryGetValue(k, out int t2) ? t2 : 0)}"));
            if (counts != lastCounts)
            {
                lastCounts = counts;
                if (counts.Length > 0) BorrowedLightMod.Instance.Log($"Brood: Mitosis companions (originals+twins): {counts}");
            }
        }

        /// <summary>A companion whose twin follows it about (not a hatchling, whose twin keeps its room).</summary>
        private static bool Follower(string kind) => !kind.ToLower().Contains("hatchling");

        private void MakeTwin(GameObject original, string kind)
        {
            bool hatchling = kind.ToLower().Contains("hatchling");
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            Vector3 at = original.transform.position + new Vector3(0.6f * side, 0.3f, 0f);
            GameObject twin = Instantiate(original, at, original.transform.rotation);
            // Not to be taken for one of the game's own (0.9.79): the Glowing Womb remakes, in each new
            // room, every hatchling it finds, and it found the twins too (same tag, the name inside
            // theirs), so each room turned the twins into hatchlings and the swarm doubled.
            twin.name = "BorrowedLight Mitosis Twin";
            foreach (Transform t in twin.GetComponentsInChildren<Transform>(true))
                if (t.gameObject.tag == original.tag && !t.gameObject.CompareTag("Untagged")) t.gameObject.tag = "Untagged";
            // Before its state machines start: it keeps to itself (0.9.78).
            string silenced = Silence(twin);
            DevouringSwarm.PrepareGrimmTwin(twin);   // its own level, under Devouring Swarm (0.9.113)
            if (named.Add("silenced " + kind))
                BorrowedLightMod.Instance.Log($"Brood: Mitosis twins of {kind} keep to themselves: {(silenced.Length > 0 ? silenced : "nothing reached outside them")}");
            if (original.scene.name == "DontDestroyOnLoad") DontDestroyOnLoad(twin);
            var mark = twin.AddComponent<Twin>();
            mark.kind = kind;
            mark.original = hatchling ? null : original;   // followers go when their original goes
            twin.SetActive(true);

            if (named.Add("made " + kind))
                BorrowedLightMod.Instance.Log($"Brood: Mitosis twins {original.name} ({kind}; {(hatchling ? "lives on its own" : "follows its original")}; in {original.scene.name})");
        }

        /// <summary>
        /// A twin is a copy of its original, state machines and all, so it would tell whatever keeps
        /// count of them (the Glowing Womb's spawner) when it bursts or goes, as its original does.
        /// The count then fell short, the Womb kept making more, and each new one got a twin: the
        /// swarm of 0.9.76-0.9.77. So every action of the twin's that reaches outside it (an event sent
        /// elsewhere, another machine's value set) is switched off. Returns what was, for the log.
        /// </summary>
        private static string Silence(GameObject twin)
        {
            var off = new List<string>();
            foreach (PlayMakerFSM fsm in twin.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (FsmState state in fsm.FsmStates)
                    foreach (FsmStateAction action in state.Actions)
                    {
                        if (action == null || !ReachesOut(action, fsm.gameObject)) continue;
                        action.Enabled = false;
                        off.Add($"{fsm.FsmName}/{state.Name}/{action.GetType().Name}");
                    }
            return string.Join(", ", off.Distinct());
        }

        private static readonly string[] AlwaysOutward = { "BroadcastEvent", "SendEventToRegister", "BroadcastEventV2" };

        private static bool ReachesOut(FsmStateAction action, GameObject self)
        {
            string type = action.GetType().Name;
            if (AlwaysOutward.Contains(type)) return true;
            // The save's own numbers changed (a count kept in PlayerData), not just read.
            if (type.Contains("PlayerData") && !type.StartsWith("Get") && !type.Contains("Test") && !type.Contains("Compare")) return true;
            Transform root = self.transform.root;
            bool Outside(GameObject g) => g != null && !g.transform.IsChildOf(root);
            bool OutsideOwner(FsmOwnerDefault o) => o != null && o.OwnerOption == OwnerDefaultOption.SpecifyGameObject && Outside(o.GameObject?.Value);
            foreach (FieldInfo f in action.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v = f.GetValue(action);
                if (v is FsmEventTarget t)
                {
                    switch (t.target)
                    {
                        case FsmEventTarget.EventTarget.BroadcastAll: return true;
                        case FsmEventTarget.EventTarget.GameObject:
                        case FsmEventTarget.EventTarget.GameObjectFSM:
                            if (OutsideOwner(t.gameObject)) return true;
                            break;
                        case FsmEventTarget.EventTarget.FSMComponent:
                            if (t.fsmComponent != null && Outside(t.fsmComponent.gameObject)) return true;
                            break;
                    }
                }
                // Another object's state machine set from this one (SetFsmInt and the like).
                if (v is FsmOwnerDefault owner && type.StartsWith("SetFsm") && OutsideOwner(owner)) return true;
            }
            return false;
        }

        // Each animated thing's kind, by its id, for the room (null: not a companion, or one of ours).
        private readonly Dictionary<int, string> kinds = new Dictionary<int, string>();
        private string kindsRoom;
        private string namesFrom;
        private string[] namesSplit = new string[0];

        private string[] Names()
        {
            string from = BorrowedLightMod.GS.BroodMitosisNames ?? "";
            if (from != namesFrom)
            {
                namesFrom = from;
                namesSplit = from.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
                kinds.Clear();
            }
            return namesSplit;
        }

        /// <summary>What an animated thing is to Mitosis: a companion's kind, or null (anything else, a twin or a piece of one).</summary>
        private string Sort(GameObject go, string[] names)
        {
            if (go.GetComponentInParent<Twin>() != null) return null;   // one of ours
            string name = go.name;
            string kind = null;
            foreach (string n in names) if (name.Contains(n)) { kind = n; break; }
            if (kind == null) { NoteLookalike(go); return null; }
            Transform parent = go.transform.parent;
            if (parent != null && parent.GetComponentInParent<tk2dSpriteAnimator>() != null)
            {
                string pn = parent.name;
                foreach (string n in names) if (pn.Contains(n)) return null;   // a piece of a companion, not one itself
            }
            return kind;
        }

        private void NoteLookalike(GameObject go)
        {
            string n = go.name.ToLower();
            if (!(n.Contains("hatchling") || n.Contains("weaver") || n.Contains("grimm"))) return;
            if (named.Add("other " + go.name))
                BorrowedLightMod.Instance.Log($"Brood: Mitosis leaves {go.name} alone (in {go.scene.name}); add it to BroodMitosisNames if it's a companion");
        }

        /// <summary>Marks a twin; a follower's twin goes with its original.</summary>
        internal sealed class Twin : MonoBehaviour
        {
            public GameObject original;
            public string kind;
            private bool follows;
            internal static readonly List<Twin> All = new List<Twin>();

            private void Awake() => All.Add(this);
            private void OnDestroy() => All.Remove(this);
            private void Start() => follows = original != null;

            private void Update()
            {
                if (follows && (original == null || !original.activeInHierarchy)) Destroy(gameObject);
            }
        }
    }
}
