using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker.Actions;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using BorrowedLight.Blessings;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The Sage's medium course (0.11.0; its four rooms approved by the user, Dec 30), which awards Resonance and is
    /// played by its rules (<see cref="MindChain"/>). A totem goes out when struck, until the chain is lost or the room solved.
    ///
    /// It's the Soul Sanctum's hidden wing: Ruins1_31, whose door asks for the Elegant Key in the base game, and Ruins1_31b
    /// behind it, where Shade Soul is kept. No descent uses either.
    ///
    ///   1. Vary it: the hall. Two soul totems, one at each end, no clock. The first strike shows the marks. Both struck, the
    ///      wall at its end gives way.
    ///   2. Use everything (0.11.1, user): past the wall and up the shaft. Five totems, each answering to one spell, which it
    ///      wears above it; the same spell twice running pays nothing. The door at the top stands open only while a chain that
    ///      has struck them all is alive.
    ///   3. Don't get hurt: the wing's own Soul Warrior, alone, with a totem. The nail only rings on him, a cast takes a third
    ///      of his health at most, and his wounds close whenever there's no chain. The way back stays shut behind the Knight.
    ///   4. All of it: up the far side and along the hall above. Five totems in one chain, and last the shaman in the
    ///      crystal, who has an orb for each totem struck. That wakes him; inspected, he gives the perk as he gives Shade Soul.
    ///
    /// All three spells are lent for the course (0.11.1): room 2 needs them, and most Sages come here before Dive. There's no
    /// music in it.
    ///
    /// The Knight goes in with the soul for one cast, and nothing gives them more but what a cast pays back; with no chain and
    /// no soul, the room's first totem sends the soul for another, slowly. Their own soul is given back at the end.
    /// </summary>
    internal static class MindCourse
    {
        public const string Id = "MindCourse";
        public const string Hall = "Ruins1_31", Wing = "Ruins1_31b";
        public const string Token = "BorrowedLight_MindCourse_Token";
        public const float TokenX = 34.6f, TokenY = 56.2f;   // where the shaman gives Shade Soul

        private const string TotemScene = "Cliffs_01", TotemPath = "Soul Totem mini_two_horned";
        private const string GateScene = "Ruins1_23", GatePath = "Battle Gate";   // both rooms are loaded ahead already

        public static bool Running => MindRoom.Here != null;

        /// <summary>The rooms solved in this attempt, 0 to 4.</summary>
        internal static int Solved;

        /// <summary>The marks have been shown, at this attempt's first strike.</summary>
        internal static bool Shown;

        /// <summary>From the way in to the way out: no music (0.11.1; the City's came up for a moment in the hall).</summary>
        internal static bool Quiet;
        private static MusicCue silence;

        internal static GameObject TotemTemplate, GateTemplate;
        /// <summary>The same totem as the game has it, its own mind and all (0.11.20).</summary>
        internal static GameObject RealTotem;
        internal static AudioClip TotemHit, TotemWakes;
        /// <summary>The hum of a pantheon's door in Godhome, "tuning_fork_option_2": the shaman's notes (0.11.6, user).</summary>
        internal static AudioClip Fork;
        private const string ForkScene = "GG_Atrium", ForkPath = "GG_Challenge_Door/Door/gg_door_inner_glowy/Fork Audio 1 (1)";

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (TotemScene, TotemPath), (GateScene, GatePath), (ForkScene, ForkPath) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            TotemTemplate = Kept(preloaded, TotemScene, TotemPath);
            GateTemplate = Kept(preloaded, GateScene, GatePath);
            Fork = Kept(preloaded, ForkScene, ForkPath)?.GetComponent<AudioSource>()?.clip;
            if (TotemTemplate == null) return;
            foreach (PlayMakerFSM f in TotemTemplate.GetComponents<PlayMakerFSM>())
                foreach (HutongGames.PlayMaker.FsmState s in f.FsmStates.Where(s => s.Name == "Hit"))
                    TotemHit = TotemHit ?? s.Actions.OfType<AudioPlayerOneShotSingle>().Select(a => a.audioClip?.Value as AudioClip).FirstOrDefault(c => c != null);
            foreach (PlayMakerFSM f in TotemTemplate.GetComponents<PlayMakerFSM>())   // "soul_totem_awake" (0.11.23)
                TotemWakes = TotemWakes ?? f.FsmStates.Where(s => s.Name == "Close").SelectMany(s => s.Actions).OfType<AudioPlayerOneShotSingle>().Select(a => a.audioClip?.Value as AudioClip).FirstOrDefault(c => c != null);
            RealTotem = Object.Instantiate(TotemTemplate);
            RealTotem.name = TotemTemplate.name;
            Object.DontDestroyOnLoad(RealTotem);
            // Its own mind answers only to the nail, and gives soul of its own. Ours are told what to do.
            foreach (MonoBehaviour b in TotemTemplate.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(b);
        }

        private static GameObject Kept(Dictionary<string, Dictionary<string, GameObject>> preloaded, string scene, string path)
        {
            if (preloaded == null || !preloaded.TryGetValue(scene, out var objects) || !objects.TryGetValue(path, out GameObject go) || go == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Sage's course: {scene}'s {path} didn't load");
                return null;
            }
            Object.DontDestroyOnLoad(go);
            go.SetActive(false);
            return go;
        }

        public static void Hook()
        {
            // Nothing gives soul here but the course: not the nail, not a charm.
            On.HeroController.SoulGain += (orig, self) => { if (!Running) orig(self); };
            On.HeroController.AddMPCharge += (orig, self, amount) => { if (!Running || QuickenedMind.Giving) orig(self, amount); };
            On.HeroController.TryAddMPChargeSpa += (orig, self, amount) => !Running && orig(self, amount);
            // The spells the Knight hasn't got yet are lent, fully grown as the Sage's come. Nothing is written in the save.
            Modding.ModHooks.GetPlayerIntHook += (name, value) =>
                value < 2 && Running && BorrowedLightMod.GS.MindCourseSpells &&
                (name == nameof(PlayerData.fireballLevel) || name == nameof(PlayerData.quakeLevel) || name == nameof(PlayerData.screamLevel)) ? 2 : value;
            On.HealthManager.Hit += (orig, self, hit) => { if (!Running || !MindRoom.Here.Guard(orig, self, hit)) orig(self, hit); };
            On.AudioManager.ApplyMusicCue += (orig, self, cue, delay, transition, applySnapshot) =>
                orig(self, Quiet ? Silence() ?? cue : cue, delay, transition, applySnapshot);
        }

        /// <summary>A cue with nothing in it: the game stops every channel a cue leaves empty.</summary>
        internal static MusicCue Silence()
        {
            if (silence != null) return silence;
            silence = ScriptableObject.CreateInstance<MusicCue>();
            silence.name = "BorrowedLight Quiet";
            FieldInfo channels = typeof(MusicCue).GetField("channelInfos", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (channels != null) channels.SetValue(silence, Array.CreateInstance(channels.FieldType.GetElementType(), 0));
            silence.hideFlags = HideFlags.HideAndDontSave;   // kept through the rooms' unloading
            return silence;
        }

        /// <summary>Dev mode: the room to begin in, 1 to 4.</summary>
        private static int StartAt => BorrowedLightMod.GS.DevMode ? Mathf.Clamp(BorrowedLightMod.GS.MindCourseStart, 1, 4) : 1;

        /// <summary>The course's room an attempt begins in: the first, but for dev mode.</summary>
        public static int FirstRoom => StartAt >= 3 ? 1 : 0;

        /// <summary>An attempt begins, before its first room loads.</summary>
        public static void OnStart()
        {
            Solved = StartAt - 1;
            Shown = Solved > 0;
            PlayerData pd = PlayerData.instance;
            BorrowedLightMod.LS.CourseSoul = pd.MPCharge + pd.MPReserve;
            // The wall, the fight and the rest as they were before any earlier attempt.
            SceneData data = SceneData.instance;
            int forgotten = data == null ? 0 : data.persistentBoolItems.RemoveAll(p => p.sceneName == Hall || p.sceneName == Wing)
                + data.persistentIntItems.RemoveAll(p => p.sceneName == Hall || p.sceneName == Wing);
            BorrowedLightMod.Instance.Log($"Sage's course: begins in room {StartAt} ({BorrowedLightMod.LS.CourseSoul} soul put by; {forgotten} things in it made whole)");
        }

        public static void OnRoomEntered(string scene)
        {
            Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            if (!s.IsValid()) return;
            var go = new GameObject("BorrowedLight Mind Room");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<MindRoom>().Begin(s, scene == Hall);
        }

        /// <summary>The attempt is over, whichever way: the soul put by comes back once the Knight is up.</summary>
        public static void OnEnd()
        {
            MindRoom.Here = null;
            Quiet = false;
            if (BorrowedLightMod.LS.CourseSoul < 0) return;
            GameManager.instance.StartCoroutine(SoulBack(BorrowedLightMod.LS.CourseSoul));
            BorrowedLightMod.LS.CourseSoul = -1;
        }

        private static IEnumerator SoulBack(int kept)
        {
            for (float t = 0f; t < 20f; t += Time.unscaledDeltaTime)
            {
                HeroController h = HeroController.instance;
                if (h != null && !h.cState.transitioning && GameManager.instance.gameState == GlobalEnums.GameState.PLAYING) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            if (HeroController.instance == null || Running) yield break;
            int now = PlayerData.instance.MPCharge + PlayerData.instance.MPReserve;
            if (kept > now) HeroController.instance.AddMPCharge(kept - now);
            BorrowedLightMod.Instance.Log($"Sage's course: the Knight's own soul is back ({now} -> {PlayerData.instance.MPCharge + PlayerData.instance.MPReserve})");
        }

        // ---- What the marks by the soul vessel ask (QuickenedMindHud) ----

        public static float Left => Running ? MindRoom.Here.Left : 0f;
        public static float BrokenAt => Running ? MindRoom.Here.BrokenAt : -100f;
        public static QuickenedMind.Cast LastCast(QuickenedMind.Spell kind) => Running ? MindRoom.Here.LastCast(kind) : null;
    }

    /// <summary>One of the course's two rooms while the Knight is in it: its totems, its foes, and the chain.</summary>
    internal sealed class MindRoom : MonoBehaviour
    {
        public static MindRoom Here;
        private const int OrbsACast = 3;

        private sealed class Pending { public MindChain.Shot Shot; public QuickenedMind.Cast Cast; }

        private Scene scene;
        private bool hall;
        private int part;                       // which of the four rooms this is now
        private MindChain chain = new MindChain(0f);
        private readonly Dictionary<QuickenedMind.Spell, Pending> casts = new Dictionary<QuickenedMind.Spell, Pending>();
        private readonly List<MindTotem> all = new List<MindTotem>();
        private List<MindTotem> asked = new List<MindTotem>();   // the ones this part wants struck in one chain
        private MindTotem first;
        private int flying;                     // soul on its way home
        private float refillAt;
        private MindGate door;
        private MindTotem crystal;
        private GameObject token;
        private HealthManager warrior;
        private int warriorFull;
        private float mendAt;
        private MindShaman shaman;
        private PlayMakerFSM waking;            // the shaman's own machine, once he's awake
        private readonly HashSet<int> spent = new HashSet<int>();   // the totems this chain has put out
        private bool whole;                     // every totem asked for was struck: they're all lit again
        private int serial = 1000;
        private MindLights lights;
        private MindChord chord;
        private bool stopped;                   // struck, and come to rest
        private static float Widest => 10.5f + 2f * MindChord.Swell;   // how far he swings once he's ready
        private MindTally tally;
        private AudioClip healed;
        private MindChain.Shot capped;          // the cast that's wounding the warrior, and what it has done
        private int cappedDealt;
        private bool open, breaking;

        public float BrokenAt { get; private set; } = -100f;
        public float Left => chain.Left(Time.time);
        public int StruckCount => asked.Count(t => chain.Struck.Contains(t.Key));
        public QuickenedMind.Cast LastCast(QuickenedMind.Spell kind) => casts.TryGetValue(kind, out Pending p) ? p.Cast : null;
        /// <summary>
        /// Every room but the first goes by the spell, as the perk does: the last one cast pays nothing. (Room 3 went by the
        /// target until 0.11.3, which nothing on screen said.) In the last room the same one twice running loses the chain too
        /// (0.11.4, user). In the first whatever is lit pays.
        /// </summary>
        private bool BySpell => part >= 2 && GS.MindCourseSpells;

        /// <summary>The chime for this step of the chain: a half step higher each time, but in the shaman's room on his chord.</summary>
        public static float? ChimePitch(int step) => Here != null && Here.part == 4 ? MindTones.ChimePitch(step) : (float?)null;
        private static int KeyOf(QuickenedMind.Spell kind) => (int)kind + 1;
        /// <summary>Whether this spell would pay now.</summary>
        public bool PaysSpell(QuickenedMind.Spell kind) => !BySpell || chain.Pays(KeyOf(kind));
        /// <summary>Struck in this chain, and out until it's lost or the room is solved (0.11.3, user).</summary>
        public bool Out(MindTotem t) => spent.Contains(t.Key);

        /// <summary>The shaman's scene has the Knight.</summary>
        public static bool Showing { get; private set; }

        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Sage's course: " + s);

        private static float Hold => GS.QuickenedMindHold > 0f ? GS.QuickenedMindHold : 5f;

        // ---------------------------------------------------------------- setting up

        public void Begin(Scene s, bool isHall)
        {
            Here = this;
            scene = s;
            hall = isHall;
            // Now, before anything in the room starts: what isn't for the course goes away.
            if (hall)
            {
                // The Elegant Key's door, the bench and its toll, Cornifer, and the lift (its spikes, its levers).
                Away("Mage Door", "Toll Machine Bench", "Cornifer", "Cornifer Card", "Ruins Lift", "Lift Call Lever", "Lift Call Lever (1)");
                if (MindCourse.Solved >= 1) Away("Breakable Wall Ruin Lift");
                ShaftFloor();
                PitFloor();
                // B stands under the way through the wall (0.11.1, user): it's the second room's as much as the first's.
                Totem("A", 13.5f, 14f); Totem("B", 41.6f, 14f);
                Totem("C", 51.1f, 18f); Totem("D", 59f, 25f); Totem("E", 57f, 34f); Totem("F", 62f, 38f);
                door = MindGate.Make(scene, 44.6f, 38f, 1.5f);
                SetPart(MindCourse.Solved >= 1 ? 2 : 1);
            }
            else
            {
                Away("Ruins Lever");
                MindCourse.Solved = Mathf.Max(MindCourse.Solved, 2);   // through the door: it stays open behind them
                Totem("G", 18.6f, 38f);
                Totem("H", 6.4f, 38f); Totem("I", 12.5f, 47f); Totem("J", 5.2f, 51f); Totem("K", 22f, 55f); Totem("L", 47.5f, 55f);
                Shaman();
                GameObject knight = Root("Mage Knight");
                if (MindCourse.Solved >= 3) Away("Battle Scene v2", "Mage Knight", "CameraLockArea B");
                else warrior = knight != null ? knight.GetComponent<HealthManager>() : null;
                if (MindCourse.Solved < 3 && warrior == null) BorrowedLightMod.Instance.LogWarn("Sage's course: no Soul Warrior in the wing; its fight counts as won");
                if (warrior == null) MindCourse.Solved = Mathf.Max(MindCourse.Solved, 3);
                else Alone();
                SetPart(MindCourse.Solved >= 3 ? 4 : 3);
                StartCoroutine(HoldToken());
            }
            StartCoroutine(Settled());
        }

        private GameObject Root(string name) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);

        private void Away(params string[] names)
        {
            foreach (string n in names)
            {
                GameObject g = Root(n);
                if (g != null) g.SetActive(false);
                else Log($"{n} isn't in {scene.name}");
            }
        }

        private MindTotem Totem(string key, float x, float floor)
        {
            MindTotem t = MindTotem.Make(scene, key, x, floor);
            all.Add(t);
            return t;
        }

        /// <summary>With the lift gone, a floor across its shaft, level with the wall's sill: two of the room's own floating platforms side by side.</summary>
        private void ShaftFloor()
        {
            const float left = 47f, right = 52f, top = 18f;
            GameObject plat = Root("ruind_int_plat_float_01");
            if (plat != null)
            {
                BoxCollider2D box = plat.GetComponent<BoxCollider2D>();
                float lift = box != null ? (box.offset.y + box.size.y / 2f) * plat.transform.localScale.y : 0.7f;
                foreach (float x in new[] { left + 1.25f, right - 1.25f })
                {
                    GameObject g = Instantiate(plat);
                    g.name = "BorrowedLight Mind Platform";
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
                    g.transform.position = new Vector3(x, top - lift, plat.transform.position.z);
                }
            }
            else BorrowedLightMod.Instance.LogWarn("Sage's course: no platform to copy; the shaft's floor can't be seen");
            Solid("BorrowedLight Mind Floor", (left + right) / 2f, top - 1.25f, right - left + 0.2f, 2.5f);   // thick: Dive comes down on it
        }

        /// <summary>
        /// 0.11.1 (user): the way down at the hall's near end is floored over, with the hall's own floor. Nothing below is part
        /// of the course.
        /// </summary>
        private void PitFloor()
        {
            GameObject floor = Root("ruin_floor_detailed"), corner = Root("ruin_floor_corner (3)");
            if (floor != null)
                foreach (float back in new[] { 5.98f, 11.9f })
                {
                    GameObject g = Instantiate(floor);
                    g.name = "BorrowedLight Mind Pit Floor";
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
                    g.transform.position = floor.transform.position + Vector3.left * back;
                }
            else BorrowedLightMod.Instance.LogWarn("Sage's course: no floor to copy; the one over the pit can't be seen");
            if (corner != null) corner.SetActive(false);   // the edge it had
            Solid("BorrowedLight Mind Pit", 6.5f, 12.75f, 9.4f, 2.5f);   // thick: Dive comes down on it
        }

        /// <summary>0.11.1 (user): no Follies in room 3, and its right gate, once shut, stays shut: the way back to the hall.</summary>
        private void Alone()
        {
            PlayMakerFSM fight = Root("Battle Scene v2")?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Battle Control");
            bool follies = Drop(fight, "SPAWN", "Battling");
            PlayMakerFSM gate = Root("Battle Gate")?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "BG Control");
            bool stays = Drop(gate, "BG OPEN", "Close 2", "Quick Close", "Double Close");
            Log($"the Soul Warrior is {(follies ? "alone" : "NOT alone: his fight has changed")}; the gate behind the Knight {(stays ? "stays shut" : "will open again")}");
        }

        /// <summary>Takes a way out of some of a machine's states.</summary>
        private static bool Drop(PlayMakerFSM f, string on, params string[] states)
        {
            int n = 0;
            if (f != null)
                foreach (HutongGames.PlayMaker.FsmState s in f.FsmStates.Where(s => states.Contains(s.Name)))
                {
                    HutongGames.PlayMaker.FsmTransition[] kept = s.Transitions.Where(t => t.EventName != on).ToArray();
                    if (kept.Length < s.Transitions.Length) n++;
                    s.Transitions = kept;
                }
            return n == states.Length;
        }

        /// <summary>
        /// The Soul Warrior in the course (0.11.1). Only a spell hurts him: the nail, and anything else, rings off him as it does
        /// off armour (user). A cast takes a third of his health at most, so he falls to three whichever spells they are.
        /// True if the hit has been seen to here.
        /// </summary>
        public bool Guard(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            if (warrior == null || self != warrior || self.isDead) return false;
            QuickenedMind.Spell? kind = hit.Source != null ? QuickenedMind.KindOf(hit.Source.transform) : null;
            if (kind == null)
            {
                bool was = self.IsInvincible;
                int from = self.InvincibleFromDirection;
                self.IsInvincible = true;
                self.InvincibleFromDirection = 0;
                Ring(self);
                try { orig(self, hit); }
                finally { self.IsInvincible = was; self.InvincibleFromDirection = from; }
                return true;
            }
            if (!casts.TryGetValue(kind.Value, out Pending p) || warriorFull <= 0) return false;
            if (capped != p.Shot) { capped = p.Shot; cappedDealt = 0; }
            int left = Mathf.CeilToInt(warriorFull / 3f) - cappedDealt;
            if (left <= 0) return true;
            hit.DamageDealt = Mathf.Min(Mathf.RoundToInt(hit.DamageDealt * hit.Multiplier), left);
            hit.Multiplier = 1f;
            int before = self.hp;
            orig(self, hit);
            cappedDealt += Mathf.Max(0, before - self.hp);
            return true;
        }

        private static readonly FieldInfo ringing = typeof(HealthManager).GetField("regularInvincibleAudio", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private bool rung;

        /// <summary>His armour's sound is there, at no volume: nothing rings off him in the base game.</summary>
        private void Ring(HealthManager h)
        {
            if (rung) return;
            rung = true;
            if (!(ringing?.GetValue(h) is AudioEvent e)) return;
            e.Volume = 1f;
            ringing.SetValue(h, e);
        }

        private GameObject Solid(string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name) { layer = 8 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(x, y, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(w, h);
            return go;
        }

        /// <summary>The shaman in the crystal stands as he is, but has nothing to say; he's the last thing to strike.</summary>
        private void Shaman()
        {
            GameObject he = Root("Ruins Shaman");
            if (he == null) { BorrowedLightMod.Instance.LogWarn("Sage's course: no shaman in the wing; the last totem ends it"); return; }
            foreach (PlayMakerFSM f in he.GetComponents<PlayMakerFSM>()) f.enabled = false;
            foreach (Collider2D c in he.GetComponents<Collider2D>()) c.enabled = false;
            Transform prompt = he.transform.Find("Prompt Marker");
            if (prompt != null) prompt.gameObject.SetActive(false);
            Transform picture = he.transform.Find("Shaman Sprite");
            Vector3 at = picture != null ? picture.position : he.transform.position;
            shaman = MindShaman.On(picture);
            crystal = MindTotem.MakeCrystal(scene, "S", at, new Vector2(3f, 5f));
            Sprite black = he.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(r => r.sprite != null && r.sprite.name == "black_soul_orb")?.sprite;
            lights = MindLights.Make(scene, at, 5, black);
            chord = MindChord.Make(scene);
        }

        private IEnumerator Settled()
        {
            yield return new WaitForSeconds(0.5f);
            if (warrior != null)
            {
                warriorFull = Mathf.Max(1, GS.MindCourseWarriorHealth);
                warrior.hp = warriorFull;
                warrior.SetGeoSmall(0); warrior.SetGeoMedium(0); warrior.SetGeoLarge(0);
                tally = MindTally.Make(scene, warrior, warriorFull);
                healed = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c.name == "focus_health_heal");
                if (healed == null) BorrowedLightMod.Instance.LogWarn("Sage's course: the sound of healing isn't loaded; the Soul Warrior mends in silence");
            }
            Vector3 h = HeroController.instance != null ? HeroController.instance.transform.position : Vector3.zero;
            Log($"{scene.name} is ready: room {part}, {asked.Count} totem(s) to strike{(chain.Clocked ? $" within {chain.Hold:0.#} s of each other" : ", no clock")}" +
                (warrior != null ? $"; the Soul Warrior has {warrior.hp} health" : "") + $"; the Knight at {h.x:0.0}, {h.y:0.0}");
        }

        /// <summary>The course's token lies by the shaman from the start (it's ItemChanger's): kept out of sight until he's been struck.</summary>
        private IEnumerator HoldToken()
        {
            for (float t = 0f; t < 4f && token == null; t += Time.deltaTime)
            {
                token = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(x => x.gameObject)
                    .FirstOrDefault(g => g.name.Contains(MindCourse.Token));
                if (token == null) yield return null;
            }
            if (token == null) { BorrowedLightMod.Instance.LogWarn("Sage's course: its token wasn't found"); yield break; }
            if (MindCourse.Solved < 4) token.SetActive(false);
        }

        private MindTotem T(string key) => all.First(t => t.Name == key);

        private void SetPart(int n)
        {
            part = n;
            chain = new MindChain(n == 1 ? 0f : Hold);
            string keys = n == 1 ? "AB" : n == 2 ? "BCDEF" : n == 3 ? "" : "HIJKL";
            asked = keys.Select(k => T(k.ToString())).ToList();
            first = T(n == 1 ? "A" : n == 2 ? "B" : n == 3 ? "G" : "H");
            foreach (MindTotem t in all) t.On = asked.Contains(t) || t == first;
            // Room 2, and only there: each asks for a spell, no two alike in a row on the way up. (0.11.4 had it in room 4 too, by
            // mistake: that one is the player's own to solve.)
            string spells = n == 2 && BySpell ? "SDHSD" : "";
            for (int i = 0; i < asked.Count; i++)
                asked[i].Ask(i >= spells.Length ? (QuickenedMind.Spell?)null
                    : spells[i] == 'S' ? QuickenedMind.Spell.Fireball : spells[i] == 'D' ? QuickenedMind.Spell.Dive : QuickenedMind.Spell.Scream);
            if (n == 1) T("B").On = false;
            whole = false;
            spent.Clear();
            open = false;
        }

        // ---------------------------------------------------------------- casts and hits

        public void Cast(QuickenedMind.Spell kind, int cost)
        {
            // The last room: the same spell twice running ends the chain as it's cast, whatever it goes on to strike (0.11.5, user).
            bool again = part == 4 && MindCourse.Solved < 4 && BySpell && chain.Alive && lastCast == kind;
            lastCast = kind;
            casts[kind] = new Pending
            {
                Shot = chain.Cast(cost, Time.time, Flukes(kind) ? MindChain.FlukesInFlight : MindChain.InFlight),
                Cast = new QuickenedMind.Cast { Cost = cost, Orbs = OrbsACast, Soul = cost, At = Time.time },
            };
            if (!again) return;
            broke = casts[kind].Shot;   // whatever it reaches, it begins nothing
            Lost(chain.Break($"{kind} twice running"));
        }

        private static bool Flukes(QuickenedMind.Spell kind) =>
            kind == QuickenedMind.Spell.Fireball && PlayerData.instance.GetBool(nameof(PlayerData.equippedCharm_11));

        /// <summary>With Flukenest on, the Fireball cast whose flukes may still be about, or null. They pass through a totem unfelt (their layer and its never touch), so it looks for them.</summary>
        public MindChain.Shot FlukesOut()
        {
            if (!casts.TryGetValue(QuickenedMind.Spell.Fireball, out Pending p) || Time.time - p.Shot.At > 4f || !Flukes(QuickenedMind.Spell.Fireball)) return null;
            return p.Shot;
        }

        /// <summary>A spell struck something: a totem, the shaman or a foe.</summary>
        public void Strike(QuickenedMind.Spell kind, int id, string what, Vector3 at)
        {
            casts.TryGetValue(kind, out Pending p);
            if (p != null && p.Shot.First == 0) p.Shot.First = id;
            if (p != null && p.Shot == broke) return;
            int key = BySpell ? KeyOf(kind) : part == 3 ? id : ++serial;   // without that, in 1 and 4 nothing lit is ever the same twice
            bool repeat = !chain.Pays(key) && chain.Alive;
            int paid = chain.Strike(p?.Shot, id, key, Time.time);
            if (paid <= 0)
            {
                if (repeat && p != null && !p.Shot.Paid) Log(BySpell ? $"{what} struck with the same spell again: nothing back" : $"{what} struck twice running: nothing back");
                return;
            }
            p.Cast.Paid = true;
            p.Cast.HitAt = Time.time;
            flying += paid;
            Log($"{what} struck: {paid} soul back" + (asked.Count > 0 ? $" ({StruckCount} of {asked.Count})" : ""));
            QuickenedMind.Pay(at, paid, OrbsACast, chain.Steps - 1);
            if (MindCourse.Shown) return;
            MindCourse.Shown = true;
            QuickenedMindHud.Present();
        }

        /// <summary>A totem has been struck: it goes out. With the last one asked for, all are lit again.</summary>
        public void Quench(MindTotem t)
        {
            if (whole || !chain.Alive || !all.Contains(t)) return;
            spent.Add(t.Key);
            if (asked.Count == 0 || !asked.All(a => chain.Struck.Contains(a.Key))) return;
            whole = true;
            Relight();
        }

        private void Relight()
        {
            if (spent.Count == 0) return;
            spent.Clear();
            foreach (MindTotem t in all.Where(t => t.On)) t.Flare();
        }

        /// <summary>
        /// Room 1 takes one totem a cast: Shade Soul can fly on from the first to the second, and solved it alone (0.11.1's log).
        /// And the shaman takes a cast of his own: the one that struck the last totem could reach him too, and he'd be struck
        /// before he was heard (0.11.6's log).
        /// </summary>
        public bool Spent(QuickenedMind.Spell kind, int id) =>
            (part == 1 || crystal != null && id == crystal.Key) && casts.TryGetValue(kind, out Pending p) && p.Shot.First != 0 && p.Shot.First != id;

        /// <summary>A totem was struck by a spell it doesn't ask for: said once a cast.</summary>
        public void Refused(QuickenedMind.Spell kind, MindTotem t)
        {
            if (casts.TryGetValue(kind, out Pending p) && p.Shot != refused) { refused = p.Shot; Log($"totem {t.Name} doesn't answer to {kind}"); }
        }
        private MindChain.Shot refused, broke;
        /// <summary>The latest cast of this spell, or null.</summary>
        public MindChain.Shot Latest(QuickenedMind.Spell kind) => casts.TryGetValue(kind, out Pending p) ? p.Shot : null;
        private QuickenedMind.Spell? lastCast;

        public void Hurt()
        {
            if (GS.QuickenedMindHurtBreaks) Lost(chain.Hurt());
        }

        /// <summary>Soul has come home.</summary>
        public void Arrived(int soul) => flying = Mathf.Max(0, flying - soul);

        private void Lost(string why)
        {
            if (why == null) return;
            BrokenAt = Time.time;
            refillAt = Time.time + 0.6f;
            whole = false;
            Relight();
            Log($"the chain is lost: {why}");
        }

        // ---------------------------------------------------------------- every frame

        private void Update()
        {
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (Here != this || hero == null || pd == null || Time.timeScale <= 0f) return;
            float now = Time.time;
            int cost = QuickenedMind.NextCost;
            if (!hero.cState.transitioning) OneCast(hero, pd, cost);

            bool dry = pd.MPCharge + flying < cost;
            Lost(chain.Check(now, dry && !open));
            if (chain.WantsRefill(now, dry) && now >= refillAt && !hero.cState.transitioning && !hero.cState.focusing)
            {
                int share = Mathf.Min(Mathf.CeilToInt(cost / (float)OrbsACast), cost - pd.MPCharge - flying);
                refillAt = now + Mathf.Max(0.1f, GS.MindCourseRefill / OrbsACast);
                flying += share;
                first.Give();
                QuickenedMind.Pay(first.Middle, share, 1, -1);
            }

            switch (part)
            {
                case 1:
                    T("B").On = chain.Struck.Contains(T("A").Key);   // dark until A has been struck (0.11.2, user)
                    if (asked.All(t => chain.Struck.Contains(t.Key)) && !breaking) StartCoroutine(BreakWall());
                    break;
                case 2:
                    open = MindCourse.Solved >= 2 || chain.Alive && asked.All(t => chain.Struck.Contains(t.Key));
                    if (door != null) door.Set(open, hero.transform.position);
                    break;
                case 3: Fight(now); break;
                case 4: Climb(hero, now); break;
            }
        }

        /// <summary>The soul for one cast and no more.</summary>
        private static void OneCast(HeroController hero, PlayerData pd, int cost)
        {
            if (pd.MPReserve > 0) hero.TakeReserveMP(pd.MPReserve);
            if (pd.MPCharge > cost) hero.TakeMP(pd.MPCharge - cost);
        }

        /// <summary>Room 1 solved: the wall at the hall's end breaks as the game breaks it, though from this side nothing in the game could.</summary>
        private IEnumerator BreakWall()
        {
            breaking = true;
            MindCourse.Solved = Mathf.Max(MindCourse.Solved, 1);
            yield return new WaitForSeconds(0.6f);
            GameObject wall = Root("Breakable Wall Ruin Lift");
            PlayMakerFSM f = wall != null ? wall.GetComponents<PlayMakerFSM>().FirstOrDefault(x => x.FsmName == "breakable_wall_v2") : null;
            if (f != null)
            {
                f.SetState("Initiate");   // finds its dust and rubble; with the Knight on this side it had gone to sleep before that
                yield return null;
                yield return null;
                f.SetState("Break");
                yield return new WaitForSeconds(0.1f);
            }
            foreach (Collider2D c in wall != null ? wall.GetComponents<Collider2D>() : new Collider2D[0]) c.enabled = false;
            Log($"room 1 solved; the wall gives way ({(f != null ? "its machine is in " + f.ActiveStateName : "no machine")})");
            SetPart(2);
        }

        /// <summary>Room 3: the wing's own fight. Without a chain, the warrior is whole again.</summary>
        private void Fight(float now)
        {
            if (warrior == null || warrior.isDead)
            {
                MindCourse.Solved = Mathf.Max(MindCourse.Solved, 3);
                Log("room 3 solved: the Soul Warrior has fallen");
                SetPart(4);
                return;
            }
            if (!chain.Alive && warriorFull > 0 && warrior.hp < warriorFull)
            {
                if (now >= mendAt)
                {
                    mendAt = now + 0.8f;
                    warrior.GetComponent<SpriteFlash>()?.flashFocusHeal();
                    tally?.Mended();
                    Sfx.PlayPitched(healed, 1f, 0.75f);   // the Knight's own, lower: someone else's healing
                    Log($"no chain: the Soul Warrior mends ({warrior.hp} -> {warriorFull})");
                }
                warrior.hp = warriorFull;
            }
        }

        /// <summary>Room 4: the shaman once every totem is struck. (It had Follies until 0.11.3: they came and went in a blink.)</summary>
        private void Climb(HeroController hero, float now)
        {
            if (MindCourse.Solved >= 4)
            {
                if (shaman != null && !stopped) shaman.Wanted = Widest;   // he holds with the chord; Clear stops him
                return;
            }
            bool every = chain.Alive && asked.All(t => chain.Struck.Contains(t.Key));
            if (lights != null) lights.Lit = chain.Alive ? StruckCount : 0;
            int lit = chain.Alive ? StruckCount : 0;
            if (chord != null) { chord.Lit = lit; chord.Ready = every; }
            if (shaman != null) { shaman.Wanted = every ? Widest : 1.5f * lit; shaman.Awake = every; }
            if (crystal == null) { if (every) StartCoroutine(Clear()); return; }
            crystal.Near = StruckCount / (float)Mathf.Max(1, asked.Count);
            crystal.On = every;
            if (every && chain.Struck.Contains(crystal.Key)) StartCoroutine(Clear());
        }

        /// <summary>The course is done: he's awake, and it's his to give.</summary>
        private IEnumerator Clear()
        {
            MindCourse.Solved = 4;
            Log("room 4 solved: every totem and the shaman in one chain");
            chain = new MindChain(0f);
            asked = new List<MindTotem>();
            foreach (MindTotem t in all) t.On = t == first;
            spent.Clear();
            if (crystal != null) { crystal.On = false; crystal.Near = 1f; }   // he only shines now
            chord?.Hold();
            Vector3 at = crystal != null ? crystal.Middle : new Vector3(MindCourse.TokenX, MindCourse.TokenY, 0f);
            QuickenedMind.Glow(at, 14f, 1.2f);
            try { GameCameras.instance.cameraShakeFSM.SendEvent("AverageShake"); } catch (Exception) { }
            Sfx.Play(Learned());
            // 0.11.8 (user): the whole chord for a second more, then it fades as he slows and stops. Only then can he be inspected.
            yield return new WaitForSeconds(MindChord.Holds);
            stopped = true;
            if (shaman != null) shaman.Stop(MindChord.Fades);
            if (lights != null) lights.Lit = 0;
            yield return new WaitForSeconds(MindChord.Fades);
            bool awake = false;
            try { awake = Wake(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Sage's course: the shaman's scene couldn't be used: {e}"); }
            if (awake)
            {
                yield return new WaitForSeconds(0.6f);
                if (waking.ActiveStateName != "Out Of Range" && waking.ActiveStateName != "In Range") waking.SetState("Init");
                yield return null;
                Log($"the shaman is awake (his machine is in {waking.ActiveStateName}); inspect him");
            }
            else if (token != null) token.SetActive(true);
            else BorrowedLightMod.Instance.LogWarn("Sage's course: there's no token to give");
        }

        // ---------------------------------------------------------------- the shaman's own scene (0.11.3, user: as in the base game)

        /// <summary>
        /// The base game's scene: the prompt, the scream, the orbs. What it gives is changed, as ItemChanger changes it at this
        /// very spot (its ShadeSoulLocation), and it no longer asks "Examine closely?" (0.11.4, user: the prompt is enough).
        /// </summary>
        private bool Wake()
        {
            GameObject he = Root("Ruins Shaman");
            PlayMakerFSM f = he != null ? he.GetComponents<PlayMakerFSM>().FirstOrDefault(x => x.FsmName == "Ruins Shaman") : null;
            if (f == null || he.transform.Find("Knight Get Fireball Lv2") == null) return false;
            // A Knight who has Shade Soul (every Sage) would find him spent.
            if (!Drop(f, "ACTIVATED", "Got Spell?")) return false;
            f.GetState("Take Control").AddFirstAction(new Lambda(() => HoldKnight(true)));
            HutongGames.PlayMaker.FsmState box = f.GetState("Box Up");   // the Knight looks up, and the box is asked for
            box.RemoveActionsOfType<SendEventByName>();
            box.ClearTransitions();
            box.AddTransition("FINISHED", "Yes Pause");   // what follows a yes
            f.GetState("Shatter").AddLastAction(new Lambda(Giving));
            waking = f;
            foreach (Collider2D c in he.GetComponents<Collider2D>()) c.enabled = true;
            f.enabled = true;
            return true;
        }

        private static void HoldKnight(bool on)
        {
            Showing = on;
            Safety.ControlRestore.Holding = on;
        }

        /// <summary>His second scene has just begun; what it's about to give is seconds away.</summary>
        private void Giving()
        {
            try
            {
                PlayMakerFSM get = Root("Ruins Shaman").transform.Find("Knight Get Fireball Lv2").GetComponents<PlayMakerFSM>().First(x => x.FsmName == "Get Fireball");
                get.GetState("Get PlayerData").RemoveActionsOfType<SetPlayerDataInt>();
                get.GetState("Call UI Msg").SetActions(new AsyncLambda(Card, "GET ITEM MSG END"));
                get.GetState("Regain Control").AddLastAction(new Lambda(Given));
                if (lights != null) lights.gameObject.SetActive(false);   // his own come now
                Log("the shaman gives");
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogError($"Sage's course: the shaman's gift couldn't be changed: {e}");
                StartCoroutine(GivenLater());
            }
        }

        private IEnumerator GivenLater()
        {
            yield return new WaitForSeconds(16f);
            Given();
        }

        /// <summary>The game's big item card, for Resonance, with the user's words.</summary>
        private static void Card(Action done)
        {
            Deity d = DeityTable.Get(BorrowedLightMod.LS.Deity);
            Card(d.LeftName, d.LeftWon ?? d.LeftFavor, BlessingPane.LeftIcon(d.Id), done);
        }

        /// <summary>The same card for any perk (0.11.22: the climb's two).</summary>
        internal static void Card(string title, string words, string iconItem, Action done)
        {
            Sprite small = (ItemChanger.Finder.GetItem(iconItem ?? "")?.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value ?? ShieldAura.Soft();   // with none, the card would never end
            Card(title, words, small, Framed(small), done);
        }

        internal static void Card(string title, string words, Sprite small, Sprite big, Action done)
        {
            Action pause = Safety.ControlRestore.NoPause();
            try
            {
                var ui = new ItemChanger.UIDefs.BigUIDef
                {
                    name = new ItemChanger.BoxedString(title),
                    shopDesc = new ItemChanger.BoxedString(""),
                    sprite = new HeldSprite { Held = small },
                    bigSprite = new HeldSprite { Held = big },
                    take = new ItemChanger.BoxedString("Absorbed"),
                    descOne = new ItemChanger.BoxedString(words),
                    descTwo = new ItemChanger.BoxedString(""),
                };
                // Any other words it has left blank, not missing.
                foreach (FieldInfo f in ui.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                    if (f.FieldType == typeof(ItemChanger.IString) && f.GetValue(ui) == null) f.SetValue(ui, new ItemChanger.BoxedString(""));
                ui.SendMessage(ItemChanger.MessageType.Big, () => { pause(); done(); });
            }
            catch (Exception e)
            {
                pause();
                BorrowedLightMod.Instance.LogWarn($"Sage's course: couldn't show the perk's card: {e.Message}");
                done();
            }
        }

        /// <summary>A small picture in the middle of an empty square twice its size: the card stretches whatever it's given to 400 high.</summary>
        internal static Sprite Framed(Sprite s)
        {
            if (s == null) return null;
            RenderTexture rt = null, before = RenderTexture.active;
            try
            {
                float u0 = s.uv.Min(v => v.x), u1 = s.uv.Max(v => v.x), v0 = s.uv.Min(v => v.y), v1 = s.uv.Max(v => v.y);
                float w = (u1 - u0) * s.texture.width, h = (v1 - v0) * s.texture.height;
                int n = Mathf.CeilToInt(Mathf.Max(w, h) * 2f);
                rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32);
                RenderTexture.active = rt;
                GL.Clear(true, true, Color.clear);
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, n, n, 0);
                Graphics.DrawTexture(new Rect((n - w) / 2f, (n - h) / 2f, w, h), s.texture, new Rect(u0, v0, u1 - u0, v1 - v0), 0, 0, 0, 0);
                GL.PopMatrix();
                var copy = new Texture2D(n, n, TextureFormat.ARGB32, false);
                copy.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                copy.Apply();
                return Sprite.Create(copy, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Sage's course: the perk's picture is shown as it is: {e.Message}");
                return s;
            }
            finally
            {
                RenderTexture.active = before;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static void Given()
        {
            HoldKnight(false);
            ChallengeRun.Finish("Left", said: true);
        }

        /// <summary>What's heard as the shaman gives Shade Soul, in his own machine.</summary>
        private AudioClip Learned()
        {
            Transform get = Root("Ruins Shaman")?.transform.Find("Knight Get Fireball Lv2");
            PlayMakerFSM f = get != null ? get.GetComponent<PlayMakerFSM>() : null;
            return f == null ? null : f.FsmStates.Where(s => s.Name == "Get").SelectMany(s => s.Actions).OfType<AudioPlayerOneShotSingle>()
                .Select(a => a.audioClip?.Value as AudioClip).FirstOrDefault(c => c != null);
        }

        private void OnDestroy()
        {
            if (Showing) HoldKnight(false);
            if (Here == this) Here = null;
        }
    }

    /// <summary>
    /// A soul totem that answers to spells. Lit, its soul rising, until it's struck; then dark until the chain is lost or the
    /// room solved (0.11.3, user), as it is while it isn't part of the room. Lit or dark, Shade Soul breaks on it.
    /// </summary>
    internal sealed class MindTotem : MonoBehaviour
    {
        public string Name;
        public bool On;
        public QuickenedMind.Spell? Asks;  // the one spell it answers to, or null for any
        public float Near;                 // the shaman: how close he is to being ready, 0 to 1
        private SpriteRenderer lit, flash, glow;
        private ParticleSystem soul;
        private Collider2D body;
        private bool isCrystal;
        private float light, blaze, refuse;
        private SpriteRenderer sign, signLight;
        private Vector3 signAt;

        public int Key => gameObject.GetInstanceID();
        public Vector3 Middle => body != null ? new Vector3(transform.position.x, transform.position.y - (isCrystal ? 0f : 0.3f), 0f) : transform.position;

        public static MindTotem Make(Scene scene, string name, float x, float floor)
        {
            GameObject from = MindCourse.TotemTemplate;
            GameObject go = from != null ? Instantiate(from) : new GameObject { layer = 19 };
            go.name = $"BorrowedLight Mind Totem {name}";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(x, floor + 1.46f, from != null ? from.transform.position.z : 0.01f);
            var t = go.AddComponent<MindTotem>();
            t.Name = name;
            t.lit = go.GetComponent<SpriteRenderer>();
            t.flash = go.transform.Find("Glower")?.GetComponent<SpriteRenderer>();
            t.soul = go.transform.Find("Soul Particles")?.GetComponent<ParticleSystem>();
            t.body = go.GetComponent<Collider2D>();
            if (t.body == null)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.2f, 2.6f);
                t.body = box;
            }
            t.body.isTrigger = true;
            // Dive and Shriek hang from the Knight: whatever moves them, a body here makes sure that the touch is told.
            if (go.GetComponent<Rigidbody2D>() == null)
            {
                var still = go.AddComponent<Rigidbody2D>();
                still.bodyType = RigidbodyType2D.Kinematic;
                still.sleepMode = RigidbodySleepMode2D.NeverSleep;
            }
            go.SetActive(true);
            t.Show();
            return t;
        }

        public static MindTotem MakeCrystal(Scene scene, string name, Vector3 at, Vector2 size)
        {
            var go = new GameObject($"BorrowedLight Mind Shaman") { layer = 19 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = at;
            var t = go.AddComponent<MindTotem>();
            t.Name = name;
            t.isCrystal = true;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.isTrigger = true;
            t.body = box;
            t.glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            t.glow.transform.SetParent(go.transform, false);
            t.glow.transform.localPosition = new Vector3(0f, 0f, 0.05f);   // behind him
            t.glow.transform.localScale = Vector3.one * 9f;
            t.glow.sprite = ShieldAura.Soft();
            // 0.11.9 (user: lit as a soul totem is, so that he's seen to want a spell): a totem's own soul rises from him.
            Transform from = MindCourse.TotemTemplate != null ? MindCourse.TotemTemplate.transform.Find("Soul Particles") : null;
            if (from != null)
            {
                GameObject soul = Instantiate(from.gameObject, go.transform, false);
                soul.transform.localPosition = new Vector3(from.localPosition.x, -size.y / 2f + 1f, -0.05f);
                soul.transform.localScale = from.localScale * 1.8f;
                soul.SetActive(true);
                t.soul = soul.GetComponent<ParticleSystem>();
            }
            t.Show();
            return t;
        }

        // The marks' own pictures, pale.
        private static readonly string[] signs = { "Vengeful_Spirit", "Desolate_Dive", "Howling_Wraiths" };

        /// <summary>From now it answers to this spell alone, and wears its sign above it; or to any, with none.</summary>
        public void Ask(QuickenedMind.Spell? kind)
        {
            Asks = kind;
            if (sign != null) { Destroy(sign.gameObject); sign = null; signLight = null; }
            if (kind == null) return;
            Sprite s = null;
            try { s = (ItemChanger.Finder.GetItem(signs[(int)kind.Value])?.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value; }
            catch (Exception) { }
            if (s == null) BorrowedLightMod.Instance.LogWarn($"Sage's course: no picture of {kind}; totem {Name} doesn't show what it asks for");
            sign = new GameObject("Sign").AddComponent<SpriteRenderer>();
            sign.sprite = s;
            signAt = new Vector3(transform.position.x, transform.position.y - 1.46f + 4f, transform.position.z - 0.02f);
            sign.transform.SetParent(transform, true);
            sign.transform.position = signAt;
            float tall = s != null ? Mathf.Max(s.bounds.size.x, s.bounds.size.y) : 1f;
            sign.transform.localScale = Vector3.one * (1.5f / Mathf.Max(0.01f, tall));
            signLight = new GameObject("Sign Light").AddComponent<SpriteRenderer>();
            signLight.sprite = ShieldAura.Soft();
            signLight.transform.SetParent(transform, true);
            signLight.transform.position = signAt + Vector3.forward * 0.01f;
            signLight.transform.localScale = Vector3.one * 3f;
        }

        /// <summary>It sends the Knight soul: a flicker.</summary>
        public void Give() => blaze = Mathf.Max(blaze, 0.5f);

        /// <summary>Lit again, with the rest.</summary>
        public void Flare() => blaze = 1f;

        private bool Ready => On && MindRoom.Here != null && !MindRoom.Here.Out(this);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (MindRoom.Here == null) return;
            QuickenedMind.Spell? kind = QuickenedMind.KindOf(other.transform);
            if (kind == null) return;
            if (kind == QuickenedMind.Spell.Fireball) StartCoroutine(Break(other.transform));
            if (Ready) Struck(kind.Value);
        }

        /// <summary>
        /// Shade Soul flies through everything in the base game; on a totem it bursts (0.11.3, user), by its own machine's way
        /// of ending. Its reach is some way ahead of its picture, so it's let come on a little first.
        /// </summary>
        private static IEnumerator Break(Transform spell)
        {
            PlayMakerFSM f = null;
            for (Transform t = spell; t != null && f == null; t = t.parent) f = t.GetComponents<PlayMakerFSM>().FirstOrDefault(x => x.FsmName == "Fireball Control");
            if (f == null) yield break;
            yield return new WaitForSeconds(0.04f);
            if (f == null || !f.gameObject.activeInHierarchy || f.ActiveStateName != "Idle") yield break;   // it's ending already
            Rigidbody2D body = f.GetComponent<Rigidbody2D>();
            float way = body != null ? Mathf.Sign(body.velocity.x) : 0f;
            if (body != null) body.velocity = Vector2.zero;
            QuickenedMind.Glow(f.transform.position + Vector3.right * way * 1.5f, 5f, 0.3f);
            f.SetState("Shrink");
        }

        private MindChain.Shot felt, took;
        private const int FlukeLayers = 1 << 15 | 1 << 17 | 1 << 18;   // their cloud, their bite, themselves

        /// <summary>Flukenest: one strike a cast, by the first fluke (or the great one's cloud) to reach it.</summary>
        private void FeelFlukes()
        {
            MindChain.Shot shot = Ready ? MindRoom.Here.FlukesOut() : null;
            if (shot == null || shot == felt || body == null || !body.enabled) return;
            UnityEngine.Bounds b = body.bounds;
            foreach (Collider2D c in Physics2D.OverlapBoxAll(b.center, b.size, 0f, FlukeLayers))
            {
                if (QuickenedMind.KindOf(c.transform) != QuickenedMind.Spell.Fireball) continue;
                felt = shot;
                Struck(QuickenedMind.Spell.Fireball);
                return;
            }
        }

        private void Struck(QuickenedMind.Spell kind)
        {
            if (MindRoom.Here.Spent(kind, Key)) return;
            // Once a cast: Dive and Shriek touch it with several bodies. The last totem lights again as it's struck, so the next
            // of them struck it a second time, and it was heard twice (0.11.9, user).
            MindChain.Shot shot = MindRoom.Here.Latest(kind);
            if (shot != null && shot == took) return;
            took = shot;
            if (Asks != null && kind != Asks)
            {
                refuse = 1f;   // its sign shakes: not that one
                MindRoom.Here.Refused(kind, this);
                return;
            }
            blaze = 1f;
            Sfx.Play(MindCourse.TotemHit, 0.8f);
            MindRoom.Here.Strike(kind, Key, isCrystal ? "the shaman" : $"totem {Name}", Middle);
            MindRoom.Here.Quench(this);
        }

        private void Update()
        {
            FeelFlukes();
            light = Mathf.MoveTowards(light, Ready ? 1f : 0f, Time.deltaTime * 4f);
            refuse = Mathf.MoveTowards(refuse, 0f, Time.deltaTime * 2.5f);
            blaze = Mathf.MoveTowards(blaze, 0f, Time.deltaTime * 2.5f);
            Show();
        }

        private void Show()
        {
            bool there = On || !isCrystal;   // a dark totem still stands in the way
            if (body != null && body.enabled != there) body.enabled = there;
            if (lit != null) lit.color = new Color(1f, 1f, 1f, light);
            if (flash != null) flash.color = new Color(1f, 1f, 1f, blaze);
            if (soul != null)
            {
                ParticleSystem.EmissionModule e = soul.emission;
                e.enabled = light > 0.5f;
            }
            if (sign != null)
            {
                Color c = QuickenedMind.Light;
                bool pays = Asks != null && MindRoom.Here != null && MindRoom.Here.PaysSpell(Asks.Value);   // fainter while its spell was the last one cast
                float a = On ? Mathf.Lerp(0.15f, pays ? 1f : 0.5f, light) : 0f;
                sign.color = new Color(1f, 1f, 1f, a);
                signLight.color = new Color(c.r, c.g, c.b, a * (0.3f + 0.6f * blaze));
                sign.transform.position = signAt + new Vector3(Mathf.Sin(refuse * 40f) * 0.18f * refuse, Mathf.Sin(Time.time * 1.6f + signAt.x) * 0.08f, 0f);
            }
            if (glow != null)
            {
                Color c = QuickenedMind.Light;
                float a = On ? 0.75f + 0.2f * Mathf.Sin(Time.time * 4f) : 0.45f * Near;
                glow.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a + blaze));
            }
        }
    }

    /// <summary>
    /// An arc of orbs over the shaman, one for each of the last room's totems (0.11.1, user). One fills with every totem
    /// struck, and all go out when the chain is lost, so that he's seen to be what they lead to. They're the black orbs that he
    /// gives Shade Soul with in the base game (0.11.2). 0.11.3 (user: hard to tell apart under the room's filter): a filled one
    /// is thrice as dense, shivers, and sends out rings; with all five, they beat together (<see cref="MindChord"/> is their sound).
    /// </summary>
    internal sealed class MindLights : MonoBehaviour
    {
        public int Lit;
        private const float Small = 0.75f, Full = 1.7f;   // units across
        private const int Layers = 3;                     // the picture is soft: one over another makes it black
        private const float Ring = 0.9f;
        private sealed class Orb { public Vector3 Home; public SpriteRenderer[] Core; public SpriteRenderer Wave; public float On, Flare, Beat = 1f; }
        private readonly List<Orb> orbs = new List<Orb>();
        private Color dark = Color.white;
        private float unit;
        private bool together;

        public static MindLights Make(Scene scene, Vector3 round, int count, Sprite black)
        {
            var go = new GameObject("BorrowedLight Mind Lights");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = round;
            var l = go.AddComponent<MindLights>();
            if (black == null)
            {
                BorrowedLightMod.Instance.LogWarn("Sage's course: the shaman's black orbs weren't found; plain dark ones instead");
                l.dark = new Color(0.02f, 0.03f, 0.07f);
            }
            Sprite s = black ?? ShieldAura.Soft();
            l.unit = 1f / Mathf.Max(0.01f, Mathf.Max(s.bounds.size.x, s.bounds.size.y));
            for (int i = 0; i < count; i++)
            {
                float turn = Mathf.Lerp(165f, 15f, count > 1 ? i / (count - 1f) : 0.5f) * Mathf.Deg2Rad;   // left to right, over his head
                var o = new Orb { Home = new Vector3(Mathf.Cos(turn) * 3.9f, Mathf.Sin(turn) * 3.9f, -0.05f), Core = new SpriteRenderer[Layers] };
                for (int k = 0; k < Layers; k++) o.Core[k] = l.Picture(s, o.Home + Vector3.back * 0.01f * k);
                o.Wave = l.Picture(s, o.Home + Vector3.forward * 0.01f);
                l.orbs.Add(o);
            }
            l.Update();
            return l;
        }

        private SpriteRenderer Picture(Sprite s, Vector3 at)
        {
            var r = new GameObject("Orb").AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.transform.SetParent(transform, false);
            r.transform.localPosition = at;
            r.color = Color.clear;
            return r;
        }

        private void Update()
        {
            bool all = Lit >= orbs.Count;
            if (all && !together) foreach (Orb o in orbs) o.Beat = 0f;   // all five: as one
            together = all;
            for (int i = 0; i < orbs.Count; i++)
            {
                Orb o = orbs[i];
                bool lit = i < Lit;
                if (lit && o.On <= 0f) { o.Flare = 1f; o.Beat = 0f; }
                o.On = Mathf.MoveTowards(o.On, lit ? 1f : 0f, Time.deltaTime * (lit ? 8f : 2.5f));
                o.Flare = Mathf.MoveTowards(o.Flare, 0f, Time.deltaTime * 2.2f);
                o.Beat = Mathf.Min(1f, o.Beat + Time.deltaTime / Ring);
                if (lit && o.Beat >= 1f) o.Beat = 0f;   // a ring after a ring
                float kick = 1f - o.Beat;
                float shiver = o.On * (0.035f + 0.07f * kick * kick);
                Vector3 off = new Vector3(Mathf.Sin(Time.time * 71f + i * 2f), Mathf.Sin(Time.time * 83f + i * 5f), 0f) * shiver
                    + Vector3.up * 0.1f * (1f - o.On) * Mathf.Sin(Time.time * 1.7f + i);
                float size = unit * (Mathf.Lerp(Small, Full, o.On) * (1f + o.On * 0.35f * kick * kick) + 0.9f * o.Flare);
                for (int k = 0; k < Layers; k++)
                {
                    o.Core[k].transform.localPosition = o.Home + off + Vector3.back * 0.01f * k;
                    o.Core[k].transform.localScale = Vector3.one * size;
                    o.Core[k].color = new Color(dark.r, dark.g, dark.b, k == 0 ? Mathf.Lerp(0.6f, 1f, o.On) : o.On);
                }
                o.Wave.transform.localScale = Vector3.one * unit * Full * (1f + 1.6f * o.Beat);
                o.Wave.color = new Color(dark.r, dark.g, dark.b, o.On * 0.75f * kick);
            }
        }
    }

    /// <summary>
    /// The shaman's hum (0.11.4, user): a note for every orb that's filled, all held at once; the whole chord swells once he's
    /// ready to be struck, holds a second longer when he is, and fades. It's the room's only music, and it stops with the chain. Since 0.11.6 it's
    /// one of the game's own sounds at five pitches, the hum of Godhome's pantheon doors (its name there is "tuning fork"), with
    /// the dreamshield's shimmer over it once he's ready (user).
    /// </summary>
    internal sealed class MindChord : MonoBehaviour
    {
        public int Lit;
        public bool Ready;
        /// <summary>Struck: seconds the whole chord holds, and then seconds it takes to fade (0.11.8, 0.11.9, user).</summary>
        public const float Holds = 1f, Fades = 1f;
        private const float Breath = 3.2f;
        private const float ForkShare = 0.27f, GlassShare = 0.23f;   // their clips are levelled; this is how they sit together
        private static readonly int Notes = MindTones.Chord.Length, All = MindTones.Chord.Length + MindTones.Shimmer.Length;
        private readonly AudioSource[] voices = new AudioSource[All];   // the notes, then the shimmer
        private readonly float[] level = new float[All];
        private readonly List<AudioClip> ours = new List<AudioClip>();
        private float struckAt = float.PositiveInfinity;   // since this is below zero until then

        /// <summary>The swell that the sound, the orbs and the shaman share, 0 to 1.</summary>
        public static float Swell => 0.5f + 0.5f * Mathf.Sin(Time.time * 2f * Mathf.PI / Breath);

        public static MindChord Make(Scene scene)
        {
            var go = new GameObject("BorrowedLight Mind Chord");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            return go.AddComponent<MindChord>();
        }

        private IEnumerator Start()
        {
            AudioClip glass = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c.name == "dreamshield_loop");
            yield return Take(MindCourse.Fork, MindTones.Fork, "the pantheon doors' hum", 0, Notes);
            yield return Take(glass, MindTones.Glass, "the dreamshield's loop", Notes, All);
            Log($"the shaman's chord is ready: {voices.Take(Notes).Count(v => v != null)} notes, {voices.Skip(Notes).Count(v => v != null)} of shimmer");
        }

        private static void Log(string s) => BorrowedLightMod.Instance.Log("Sage's course: " + s);

        /// <summary>A copy of one of the game's loops, cleaned (<see cref="MindTones"/>), on a source for each pitch it's wanted at.</summary>
        private IEnumerator Take(AudioClip clip, Func<float[], int, int, float[]> clean, string what, int from, int to)
        {
            if (clip == null) { BorrowedLightMod.Instance.LogWarn($"Sage's course: {what} isn't loaded; the shaman's chord is without it"); yield break; }
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            for (float t = 0f; t < 5f && clip.loadState != AudioDataLoadState.Loaded; t += Time.unscaledDeltaTime) yield return null;
            int channels = clip.channels, rate = clip.frequency;
            var raw = new float[clip.samples * channels];
            if (!clip.GetData(raw, 0) || raw.All(v => v == 0f)) { BorrowedLightMod.Instance.LogWarn($"Sage's course: {what} can't be read; the shaman's chord is without it"); yield break; }
            float[] made = null;
            System.Threading.ThreadPool.QueueUserWorkItem(_ => { try { made = clean(raw, channels, rate); } catch (Exception) { made = new float[0]; } });
            while (made == null) yield return null;
            if (made.Length == 0) { BorrowedLightMod.Instance.LogWarn($"Sage's course: {what} couldn't be cleaned; the shaman's chord is without it"); yield break; }
            AudioClip c = AudioClip.Create("BorrowedLight " + clip.name, made.Length, 1, rate, false);
            c.SetData(made, 0);
            ours.Add(c);
            for (int i = from; i < to; i++)
            {
                AudioSource v = gameObject.AddComponent<AudioSource>();
                v.playOnAwake = false;
                v.spatialBlend = 0f;
                v.loop = true;
                v.volume = 0f;
                v.clip = c;
                v.pitch = from == 0 ? MindTones.ForkPitch(i) : MindTones.ShimmerPitch(i - from);
                v.timeSamples = (int)(made.Length * (i * 0.37f % 1f));   // no two at the same place in it
                v.outputAudioMixerGroup = Sfx.Mixer;
                voices[i] = v;
            }
        }

        /// <summary>He's struck: all of it, for a second more.</summary>
        public void Hold()
        {
            struckAt = Time.time;
            Lit = Notes;
            Ready = true;
        }

        private void Update()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            bool paused = Time.timeScale <= 0f;
            float since = Time.time - struckAt;
            for (int i = 0; i < voices.Length; i++)
            {
                AudioSource v = voices[i];
                if (v == null) continue;
                if (since >= Holds) { if (!paused) level[i] = Mathf.MoveTowards(level[i], 0f, dt / Fades); }   // for good: nothing starts it again
                else
                {
                    float want = i >= Notes ? (Ready ? 1f : 0f) : i >= Lit ? 0f : Ready ? 0.8f + 0.2f * Swell : 0.55f;
                    level[i] = Mathf.MoveTowards(level[i], want, dt * (want > level[i] ? 1.6f : 1.2f));
                }
                float loud = paused ? 0f : Mathf.Clamp01(level[i] * BorrowedLightMod.GS.MindCourseHumVolume * (i < Notes ? ForkShare * MindTones.Share[i] : GlassShare * BorrowedLightMod.GS.MindCourseShimmer));
                v.volume = paused ? Mathf.MoveTowards(v.volume, 0f, dt * 3f) : loud;
                if (v.volume > 0.0005f) { if (!v.isPlaying) v.Play(); }
                else if (v.isPlaying) v.Stop();
            }
        }

        private void OnDestroy()
        {
            foreach (AudioClip c in ours) if (c != null) Destroy(c);
        }
    }

    /// <summary>
    /// The shaman in his crystal, humming (0.11.4, user: as a tuning fork does, too fast to see him move). He isn't shaken: he's
    /// drawn as the blur a shaking thing leaves, wider with each note, from pictures of him made as the room begins.
    ///
    /// Ready to be struck, he's lit as a totem is (0.11.9, user): his eyes open, as they do in the game for his scream, with a
    /// light behind him in his own shape, a shine on his eyes, and a totem's own soul rising from him (<see cref="MindTotem"/>).
    /// </summary>
    internal sealed class MindShaman : MonoBehaviour
    {
        /// <summary>How far he swings to each side, in his picture's own pixels (he's 186 across).</summary>
        public float Wanted;
        /// <summary>Ready: his eyes open and he shines.</summary>
        public bool Awake;
        private const float Widest = 13f, Each = 0.5f;
        private const int HaloPad = 72, HaloSoft = 16;
        private const string OpenEyes = "shaman_experiment_02";
        private static readonly Vector2[] Eyes = { new Vector2(-0.033f, 0.256f), new Vector2(0.327f, 0.256f) };   // from his picture's middle, in its own units

        /// <summary>One picture of him, and the same with every width of swing.</summary>
        private sealed class Look { public Sprite Still; public Sprite[] Swings = new Sprite[0]; public SpriteRenderer On; }
        private readonly Look shut = new Look(), open = new Look();
        private readonly List<Sprite> ours = new List<Sprite>();
        private SpriteRenderer own, halo;
        private readonly SpriteRenderer[] shine = new SpriteRenderer[4];   // a light and a bright middle to each eye, drawn apart: the blur would run the two together
        private float reach, slowing = 10f, light, dimming = 3f;

        /// <summary>He slows, closes his eyes and comes to rest, over so many seconds.</summary>
        public void Stop(float seconds)
        {
            Wanted = 0f;
            slowing = reach / seconds;
            Awake = false;
            dimming = light / seconds;
        }

        public static MindShaman On(Transform picture)
        {
            SpriteRenderer own = picture != null ? picture.GetComponent<SpriteRenderer>() : null;
            if (own == null || own.sprite == null) return null;
            var m = picture.gameObject.AddComponent<MindShaman>();
            m.own = own;
            m.shut.Still = own.sprite;
            m.open.Still = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(x => x.name == OpenEyes);
            if (m.open.Still == null) BorrowedLightMod.Instance.LogWarn("Sage's course: the shaman's open eyes weren't found; he only shines");
            m.halo = m.Layer("Halo", 0.006f);
            m.shut.On = m.Layer("Blur", 0f);
            m.open.On = m.Layer("Open Eyes", -0.002f);
            for (int i = 0; i < m.shine.Length; i++)
            {
                m.shine[i] = m.Layer("Shine", 0f);
                m.shine[i].sprite = ShieldAura.Soft();
                m.shine[i].transform.localPosition = new Vector3(Eyes[i % 2].x, Eyes[i % 2].y, i < 2 ? -0.004f : -0.006f);
                m.shine[i].transform.localScale = (i < 2 ? new Vector3(0.85f, 1f, 1f) : new Vector3(0.36f, 0.5f, 1f)) / Mathf.Max(0.01f, m.shine[i].sprite.bounds.size.x);
            }
            return m;
        }

        private SpriteRenderer Layer(string name, float z)
        {
            var r = new GameObject("BorrowedLight Mind " + name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            r.transform.localPosition = new Vector3(0f, 0f, z);
            r.sharedMaterial = own.sharedMaterial;
            r.sortingLayerID = own.sortingLayerID;
            r.sortingOrder = own.sortingOrder;
            r.enabled = false;
            return r;
        }

        private IEnumerator Start()
        {
            yield return Prepare(shut, true);
            yield return Prepare(open, false);
        }

        private IEnumerator Prepare(Look look, bool withHalo)
        {
            if (look.Still == null) yield break;
            byte[] from = null;
            int w = 0, h = 0;
            try { from = Pixels(look.Still, out w, out h); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Sage's course: {look.Still.name} can't be read, so it doesn't blur: {e.Message}"); }
            if (from == null) yield break;
            int pad = Mathf.CeilToInt(Widest) + 2, n = Mathf.RoundToInt(Widest / Each);
            byte[][] made = null;
            byte[] glow = null;
            float units = look.Still.pixelsPerUnit;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (!withHalo) foreach (Vector2 e in Eyes) MindTones.Blacken(from, w, h, w / 2f + e.x * units, h / 2f + e.y * units, 13f);
                    if (withHalo) glow = MindTones.Halo(from, w, h, HaloPad, HaloSoft);
                    made = Enumerable.Range(1, n).Select(i => MindTones.Blur(from, w, h, pad, i * Each)).ToArray();
                }
                catch (Exception) { made = new byte[0][]; }
            });
            while (made == null) yield return null;
            if (made.Length == 0) { BorrowedLightMod.Instance.LogWarn($"Sage's course: {look.Still.name}'s blur couldn't be made"); yield break; }
            if (glow != null) halo.sprite = Picture(look.Still, glow, w, h, HaloPad, HaloPad);
            var all = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                all[i] = Picture(look.Still, made[i], w, h, pad, 0);
                made[i] = null;
                yield return null;
            }
            look.Swings = all;
        }

        /// <summary>A sprite of ours that lies exactly over <paramref name="like"/>, with more round it.</summary>
        private Sprite Picture(Sprite like, byte[] rgba, int w, int h, int padX, int padY)
        {
            var t = new Texture2D(w + padX * 2, h + padY * 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.LoadRawTextureData(rgba);
            t.Apply(false, true);
            Sprite s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2((like.pivot.x + padX) / t.width, (like.pivot.y + padY) / t.height), like.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            ours.Add(s);
            return s;
        }

        private static byte[] Pixels(Sprite s, out int w, out int h)
        {
            Rect r = s.textureRect;
            w = Mathf.RoundToInt(r.width);
            h = Mathf.RoundToInt(r.height);
            RenderTexture before = RenderTexture.active, rt = RenderTexture.GetTemporary(s.texture.width, s.texture.height, 0, RenderTextureFormat.ARGB32);
            Texture2D copy = null;
            try
            {
                Graphics.Blit(s.texture, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);
                copy.Apply();
                return copy.GetRawTextureData();
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(rt);
                if (copy != null) Destroy(copy);
            }
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f) return;
            reach = Mathf.MoveTowards(reach, Wanted, Time.deltaTime * slowing);
            light = Mathf.MoveTowards(light, Awake ? 1f : 0f, Time.deltaTime * (Awake ? 4f : dimming));
            // His own scene gives him other pictures: nothing of ours is over those.
            bool ours = own.sprite == shut.Still;
            int i = Mathf.RoundToInt(reach / Each) - 1;
            bool blurs = Draw(shut, ours ? i : -1, 1f, false);
            own.enabled = !blurs;
            Draw(open, i, ours ? light : 0f, true);
            Glow(halo, ours ? light * (0.7f + 0.3f * MindChord.Swell) : 0f);
            for (int k = 0; k < shine.Length; k++) Glow(shine[k], ours ? light * (k < 2 ? 0.45f + 0.25f * MindChord.Swell : 1f) : 0f);
        }

        /// <summary>One look of him at this width of swing (below 0: still). False if there's nothing of ours to draw.</summary>
        private bool Draw(Look look, int i, float alpha, bool stillToo)
        {
            i = Mathf.Min(i, look.Swings.Length - 1);
            Sprite s = i >= 0 ? look.Swings[i] : stillToo ? look.Still : null;
            bool on = s != null && alpha > 0.001f;
            look.On.enabled = on;
            if (!on) return false;
            look.On.sprite = s;
            look.On.flipX = own.flipX;
            look.On.color = new Color(own.color.r, own.color.g, own.color.b, own.color.a * alpha);
            return true;
        }

        private static void Glow(SpriteRenderer r, float alpha)
        {
            Color c = QuickenedMind.Light;
            r.enabled = r.sprite != null && alpha > 0.001f;
            r.color = new Color(c.r, c.g, c.b, alpha);
        }

        private void OnDestroy()
        {
            foreach (Sprite s in ours) if (s != null) { Destroy(s.texture); Destroy(s); }
        }
    }

    /// <summary>
    /// 0.11.2 (user): three marks over the Soul Warrior's head, one filled with each third of his health that's gone. When the
    /// chain is lost and he mends, they swell and go out.
    /// </summary>
    internal sealed class MindTally : MonoBehaviour
    {
        private const int Thirds = 3;
        private const float Gap = 0.85f;
        private HealthManager foe;
        private Renderer own;
        private Collider2D body;
        private int full;
        private readonly SpriteRenderer[] cores = new SpriteRenderer[Thirds], rims = new SpriteRenderer[Thirds];
        private readonly float[] on = new float[Thirds];
        private float shown, lost;
        private Vector3 at;

        public static MindTally Make(Scene scene, HealthManager foe, int full)
        {
            var go = new GameObject("BorrowedLight Mind Tally");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var t = go.AddComponent<MindTally>();
            t.foe = foe;
            t.full = Mathf.Max(1, full);
            t.own = foe.GetComponent<Renderer>();
            t.body = foe.GetComponent<Collider2D>();
            t.at = foe.transform.position;
            for (int i = 0; i < Thirds; i++)
            {
                t.rims[i] = Soft(go.transform, (i - (Thirds - 1) / 2f) * Gap, 0f);   // dark behind the light: seen on any wall
                t.cores[i] = Soft(go.transform, (i - (Thirds - 1) / 2f) * Gap, -0.01f);
            }
            return t;
        }

        private static SpriteRenderer Soft(Transform parent, float x, float z)
        {
            var r = new GameObject("Mark").AddComponent<SpriteRenderer>();
            r.sprite = ShieldAura.Soft();
            r.transform.SetParent(parent, false);
            r.transform.localPosition = new Vector3(x, 0f, z);
            r.color = Color.clear;
            return r;
        }

        /// <summary>He's whole again.</summary>
        public void Mended() => lost = 1f;

        private void LateUpdate()
        {
            bool there = foe != null && !foe.isDead && own != null && own.enabled;   // he's away while he teleports
            int gone = there ? Mathf.Clamp(Mathf.CeilToInt((full - foe.hp) * Thirds / (float)full - 0.01f), 0, Thirds) : 0;
            shown = Mathf.MoveTowards(shown, there && (gone > 0 || lost > 0f) ? 1f : 0f, Time.deltaTime * 6f);
            lost = Mathf.MoveTowards(lost, 0f, Time.deltaTime * 1.6f);
            if (there && body != null && body.enabled) at = new Vector3(body.bounds.center.x, body.bounds.max.y + 1.1f, foe.transform.position.z - 0.05f);
            transform.position = at;
            Color c = QuickenedMind.Light;
            for (int i = 0; i < Thirds; i++)
            {
                on[i] = Mathf.MoveTowards(on[i], i < gone ? 1f : 0f, Time.deltaTime * (i < gone ? 7f : 1.8f));
                float swell = 1f + 0.9f * Mathf.Sin(lost * Mathf.PI);
                cores[i].transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.95f, on[i]) * swell;
                cores[i].color = new Color(Mathf.Lerp(c.r, 1f, on[i]), Mathf.Lerp(c.g, 1f, on[i]), 1f, shown * Mathf.Lerp(0.35f, 1f, on[i]));
                rims[i].transform.localScale = Vector3.one * 1.5f * swell;
                rims[i].color = new Color(0f, 0f, 0.03f, shown * 0.7f);
            }
        }
    }

    /// <summary>One of the Sanctum's battle gates, opened and shut by the chain.</summary>
    internal sealed class MindGate : MonoBehaviour
    {
        private PlayMakerFSM control;
        private Collider2D block;
        private bool want;
        private float checkAt;

        public static MindGate Make(Scene scene, float x, float floor, float tall)
        {
            GameObject from = MindCourse.GateTemplate;
            GameObject go = from != null ? Instantiate(from) : new GameObject();
            go.name = "BorrowedLight Mind Gate";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            Vector3 s = go.transform.localScale;
            go.transform.localScale = new Vector3(s.x, s.y * tall, s.z);
            go.transform.position = new Vector3(x, floor + 1.91f * tall, from != null ? from.transform.position.z : 0f);
            go.SetActive(true);
            var g = go.AddComponent<MindGate>();
            g.control = go.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "BG Control");
            // The doorway is a little taller than the gate.
            var solid = new GameObject("BorrowedLight Mind Gate Block") { layer = 8 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(solid, scene);
            solid.transform.position = new Vector3(x, floor + 3f, 0f);
            var box = solid.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.6f, 6.4f);
            g.block = box;
            if (g.control == null) BorrowedLightMod.Instance.LogWarn("Sage's course: no battle gate to copy; the doorway is shut by something unseen");
            return g;
        }

        /// <summary>One of a room's own battle gates, kept shut until told (0.11.12).</summary>
        public static MindGate Take(GameObject go)
        {
            var g = go.AddComponent<MindGate>();
            g.control = go.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "BG Control");
            return g;
        }

        public void Set(bool open, Vector3 knight)
        {
            // Never shut on the Knight.
            if (!open && want && Mathf.Abs(knight.x - transform.position.x) < 1.6f && knight.y < transform.position.y + 4f && knight.y > transform.position.y - 4f) return;
            if (want != open) BorrowedLightMod.Instance.Log($"Sage's course: the door {(open ? "opens" : "shuts")}");
            want = open;
        }

        /// <summary>By the state it's in, not by the change: it doesn't listen while it's moving.</summary>
        private void Update()
        {
            if (block != null) block.enabled = !want;
            if (control == null || Time.time < checkAt) return;
            checkAt = Time.time + 0.1f;
            string s = control.ActiveStateName ?? "";
            bool shut = s == "Close 2" || s == "Quick Close" || s == "Double Close", up = s == "Opened" || s == "Open" || s == "Quick Open";
            if (want && shut) control.SendEvent("BG OPEN");
            else if (!want && up) control.SendEvent(s == "Opened" ? "BG QUICK CLOSE" : "BG CLOSE");
        }
    }
}
