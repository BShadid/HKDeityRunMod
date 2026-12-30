using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using ItemChanger.Extensions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// Shell in a Cell, the Shell's hard course (0.9.261, piece 1 of the user's
    /// design). Dirtmouth's right exit leads into the Black Egg Temple
    /// (Room_temple). Its sealed door ("Final Boss Door") stands open for the visit: its own "Control"
    /// machine is put in its "Opened" state, the look it has once the Dreamers are gone, and no
    /// Dreamer flag is touched. The door's way through ("door1", whose "Door Control" sends the Knight
    /// to Room_Final_Boss_Atrium) is caught by ChallengeRun and sent into the Colosseum's Bronze arena.
    ///
    /// With the Pale Plancha's mask, Hornet waits outside the door with her "waiting for the right
    /// moment" lines (HORNET_PRE_FINAL_BATTLE; her machine's Dreamer checks are skipped). Without it,
    /// she isn't there: the tell for veterans that there's more to find. Quirrel, who can sit in the
    /// temple in the base game, is away for the visit.
    ///
    /// The arena is empty for now: the Colosseum Manager's machines (the trial's waves, gates, geo) are
    /// switched off, and a placeholder token lies in the middle of the floor. The Hollow Knight comes in
    /// a later piece.
    /// </summary>
    internal static class ShellInACell
    {
        public const string Temple = "Room_temple";
        public const string Arena = "Room_Colosseum_Bronze";
        // The token's spot: the middle of the Bronze arena's floor (its walls stand about x 81 and 124;
        // the Hollow Shade marker the game put on the floor is at 104.6, 7.7).
        public const float TokenX = 103.3f, TokenY = 7.7f;

        private static bool Masked => Blessings.PalePlancha.Owned;

        public static void OnRoomEntered(string scene)
        {
            Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            if (!s.IsValid()) return;
            if (scene == Temple)
            {
                SetHornet(s);   // at once, before her own machine checks the Dreamers
                GameManager.instance.StartCoroutine(OpenDoor(s));
            }
            else if (scene == Arena) QuietArena(s);
        }

        private static GameObject Find(Scene s, string name) =>
            s.GetRootGameObjects().FirstOrDefault(g => g.name == name);

        /// <summary>The door's "Opened" state, once its machine has found its pieces (past "Pause" and "Init").</summary>
        private static IEnumerator OpenDoor(Scene s)
        {
            GameObject door = Find(s, "Final Boss Door");
            PlayMakerFSM control = door != null ? door.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control") : null;
            if (control == null) { BorrowedLightMod.Instance.LogWarn("Shell in a Cell: the temple's door or its Control machine wasn't found; the door stays shut"); yield break; }
            float waited = 0f;
            while (waited < 3f && (control.ActiveStateName == "Pause" || control.ActiveStateName == "Init" || string.IsNullOrEmpty(control.ActiveStateName)))
            {
                waited += Time.deltaTime;
                yield return null;
            }
            string was = control.ActiveStateName;
            if (was != "Opened") control.SetState("Opened");
            yield return null;
            // 0.9.262: the three Dreamers' masks on the door stayed where the door was: hidden.
            var masks = door.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("boss_door_pieces_000") && t.name.Contains("_mask_")).ToList();
            foreach (Transform m in masks) m.gameObject.SetActive(false);
            TempleCrowd(s, door);
            Transform way = door.transform.Find("door1");
            // Where the game would put its Enter prompt (door1's "Prompt Marker", which its machine
            // removes once it starts), read before the door's way through is switched on.
            Transform marker = way != null ? way.Find("Prompt Marker") : null;
            Vector3? promptAt = marker != null ? marker.position : (Vector3?)null;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the temple's door stands open (its machine was in {was}, now {control.ActiveStateName}; " +
                $"its way through is {(way == null ? "missing" : way.gameObject.activeInHierarchy ? "there" : "switched off")})");
            if (way != null && !way.gameObject.activeInHierarchy)
            {
                way.gameObject.SetActive(true);
                BorrowedLightMod.Instance.Log("Shell in a Cell: the door's way through switched on by hand");
            }
            if (way != null)
            {
                // 0.9.262: its own Enter prompt never showed (the way through started switched off), so the
                // game's floating arrow says Enter instead; going in is still the door's own machine.
                DoorPrompt dp = way.gameObject.AddComponent<DoorPrompt>();
                dp.At = promptAt;
                BorrowedLightMod.Instance.Log($"Shell in a Cell: the Dreamers' masks hidden ({masks.Count}); the door's Enter arrow ready " +
                    $"({(promptAt.HasValue ? $"at its Prompt Marker, {promptAt.Value.x:0.0}, {promptAt.Value.y:0.0}" : "over the doorway")})");
            }
        }

        /// <summary>
        /// 0.9.279 (user): the Colosseum's crowd heard outside the Black Egg, as outside the Colosseum's own
        /// doors in the game: its "Audio Field" (col_distant_atmos, a loop) copied and set at the temple's door.
        /// </summary>
        private static void TempleCrowd(Scene s, GameObject door)
        {
            if (!BorrowedLightMod.GS.ShellCellTempleCrowd || Hub.ShellScouts.CrowdField == null) return;
            GameObject c = Object.Instantiate(Hub.ShellScouts.CrowdField);
            c.name = "BorrowedLight Temple Crowd";
            foreach (AutoRecycleSelf ar in c.GetComponentsInChildren<AutoRecycleSelf>(true)) Object.Destroy(ar);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(c, s);
            Vector3 p = door.transform.position;
            c.transform.position = new Vector3(p.x, p.y, 0f);
            c.SetActive(true);
            AudioSource a = c.GetComponentInChildren<AudioSource>(true);
            if (a == null) { BorrowedLightMod.Instance.Log("Shell in a Cell: the crowd outside the temple has no sound"); return; }
            a.loop = true;
            a.volume *= Mathf.Max(0f, BorrowedLightMod.GS.ShellCellTempleCrowdVolume);
            if (!a.isPlaying) a.Play();
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the Colosseum's crowd outside the temple ({a.clip?.name ?? "no clip"} at the door, {p.x:0.0}, {p.y:0.0}; volume {a.volume:0.00}, spatial {a.spatialBlend:0.00}, distance {a.minDistance:0.0}-{a.maxDistance:0.0}, group {a.outputAudioMixerGroup?.name ?? "none"})");
        }

        /// <summary>The game's floating Enter arrow at the temple's door while the Knight stands in its doorway.</summary>
        private sealed class DoorPrompt : MonoBehaviour
        {
            public Vector3? At;
            private PromptMarker shown;
            private Collider2D zone;
            private bool logged;

            private void Start() => zone = GetComponent<Collider2D>();

            private Vector3 Where()
            {
                if (At.HasValue) return new Vector3(At.Value.x, At.Value.y, -2.5f);
                UnityEngine.Bounds b = zone != null ? zone.bounds : new UnityEngine.Bounds(transform.position, Vector3.one * 2f);
                return new Vector3(b.center.x, b.min.y + 4.2f, -2.5f);
            }

            private void Update()
            {
                HeroController hero = HeroController.instance;
                bool near = false;
                if (hero != null && !hero.cState.transitioning)
                {
                    Vector3 p = hero.transform.position;
                    if (zone != null)
                    {
                        UnityEngine.Bounds b = zone.bounds;
                        b.Expand(new Vector3(1f, 2f, 0f));
                        near = b.Contains(new Vector3(p.x, p.y, b.center.z));
                    }
                    else near = Mathf.Abs(p.x - transform.position.x) < 2f && Mathf.Abs(p.y - transform.position.y) < 3f;
                    near &= hero.CanInput();
                }
                if (near && shown == null)
                {
                    shown = Hub.PromptArrow.Show(gameObject, Where(), "Enter");
                    if (!logged) { logged = true; BorrowedLightMod.Instance.Log($"Shell in a Cell: the door's Enter arrow {(shown != null ? "raised" : "missing (no prompt prefab)")}"); }
                }
                else if (!near && shown != null) Hub.PromptArrow.Hide(ref shown);
            }

            private void OnDisable() => Hub.PromptArrow.Hide(ref shown);
        }

        private static void SetHornet(Scene s)
        {
            GameObject quirrel = Find(s, "Quirrel");
            if (quirrel != null && quirrel.activeSelf) { quirrel.SetActive(false); BorrowedLightMod.Instance.Log("Shell in a Cell: Quirrel is away for the visit"); }

            GameObject hornet = Find(s, "Hornet Black Egg NPC");
            if (hornet == null) { BorrowedLightMod.Instance.LogWarn("Shell in a Cell: Hornet's temple figure wasn't found"); return; }
            if (!Masked)
            {
                hornet.SetActive(false);
                BorrowedLightMod.Instance.Log("Shell in a Cell: no mask, so no Hornet at the door");
                return;
            }

            PlayMakerFSM convo = hornet.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Conversation Control");
            if (convo == null) { BorrowedLightMod.Instance.LogWarn("Shell in a Cell: Hornet's Conversation Control wasn't found"); return; }
            // "Active?" decides between Absent, Inactive and Idle by the Dreamers and the door: always Idle.
            FsmState active = convo.GetState("Active?");
            if (active != null)
            {
                active.Actions = new FsmStateAction[0];
                active.Transitions = new FsmTransition[0];
                active.AddTransition("FINISHED", "Idle");
            }
            // "Choice" gives HORNET_DOOR_UNOPENED while openedBlackEggDoor is false: skip that test, so
            // she greets (HORNET_PRE_FINAL_BATTLE), then repeats (…_REPEAT).
            FsmState choice = convo.GetState("Choice");
            if (choice != null) choice.Actions = choice.Actions.Where(a => !(a is PlayerDataBoolTest)).ToArray();
            hornet.SetActive(true);
            hornetVoice = PickVoice(hornet) ?? hornetVoice;   // 0.9.269: kept for her lines in the arena
            GameManager.instance.StartCoroutine(HornetSettles(convo));
            int carried = PlayerData.instance != null ? PlayerData.instance.healthBlue : 0;
            int need = Mathf.Max(1, BorrowedLightMod.GS.PlanchaMasks);
            if (carried < need) GameManager.instance.StartCoroutine(HornetWarns(hornet, carried, need));
        }

        /// <summary>
        /// 0.9.264 (user): with the mask but too little lifeblood for the Pale Plancha, Hornet tells the
        /// Knight to gather their strength first, once, as they come near her.
        /// </summary>
        private static IEnumerator HornetWarns(GameObject hornet, int carried, int need)
        {
            string scene = GameManager.instance.sceneName;
            while (hornet != null && GameManager.instance.sceneName == scene)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.CanInput() && Mathf.Abs(h.transform.position.x - hornet.transform.position.x) < 7f) break;
                yield return null;
            }
            if (hornet == null || GameManager.instance.sceneName != scene) yield break;
            // 0.9.266 (user): she turns to the Knight and says it in her own voice, with no "Hornet:" in the text.
            HeroController hero = HeroController.instance;
            Vector3 sc = hornet.transform.localScale;
            bool right = hero != null && hero.transform.position.x > hornet.transform.position.x;
            hornet.transform.localScale = new Vector3(right ? -Mathf.Abs(sc.x) : Mathf.Abs(sc.x), sc.y, sc.z);   // her pictures face left
            AudioClip voice = PickVoice(hornet);
            if (voice != null) hornetVoice = voice;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: Hornet warns the Knight ({carried} lifeblood, {need} wanted for the Plancha), facing {(right ? "right" : "left")}, voice {voice?.name ?? "none found"}");
            Hub.Talk.Say(BorrowedLightMod.GS.ShellCellHornetLine, ItemChanger.TextType.LeftLore, hornet.transform.position);
            if (voice != null) { yield return new WaitForSeconds(0.3f); Sfx.Play(voice); }
        }

        /// <summary>One of Hornet's voice clips from her machines: a greeting's, else any named for her.</summary>
        private static AudioClip PickVoice(GameObject hornet)
        {
            var clips = Blessings.ShadeAllyBody.FsmValues(hornet).Where(v => v.value is AudioClip).ToList();
            return clips.Where(v => v.state == "Greet" || v.state == "Repeat").Select(v => (AudioClip)v.value).FirstOrDefault(c => c != null)
                ?? clips.Select(v => (AudioClip)v.value).FirstOrDefault(c => c != null && c.name.ToLower().Contains("hornet"));
        }

        /// <summary>If her machine had already gone Absent or Inactive before the edit, she's put in Idle.</summary>
        private static IEnumerator HornetSettles(PlayMakerFSM convo)
        {
            yield return null;
            yield return null;
            if (convo == null) yield break;
            string was = convo.ActiveStateName;
            if (!convo.gameObject.activeSelf) convo.gameObject.SetActive(true);
            if (was == "Absent" || was == "Inactive" || was == "Active?") convo.SetState("Idle");
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the mask is worn, so Hornet waits at the door (her conversation machine was in {was}, now {convo.ActiveStateName})");
        }

        /// <summary>The Bronze arena without its trial: the Colosseum Manager's machines are switched off.</summary>
        private static void QuietArena(Scene s)
        {
            GameObject manager = Find(s, "Colosseum Manager");
            if (manager == null) { BorrowedLightMod.Instance.LogWarn("Shell in a Cell: the arena's Colosseum Manager wasn't found"); return; }
            // 0.9.265: the cage and platform sound machines stay on (the jobbers' cages send them their sounds).
            var off = manager.GetComponents<PlayMakerFSM>().Where(f => f.FsmName != "Crowd Audio" && !f.FsmName.StartsWith("Audio")).ToList();
            foreach (PlayMakerFSM f in off) f.enabled = false;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the Bronze arena's trial is switched off ({string.Join(", ", off.Select(f => f.FsmName).ToArray())})");
            GameManager.instance.StartCoroutine(Fight(s));
        }

        // ------------------------------------------------------------ piece 2: the Hollow Knight

        private static GameObject boss;
        private static bool fell;
        private static Scene arena;
        private static GameObject arenaToken;
        private static float arenaMid, arenaFloor;

        /// <summary>
        /// 0.9.269 (piece 4; the user's decision): the Pale Plancha landed on him held in Hornet's threads.
        /// He's knocked out, not killed: he stays slumped in her hold, still (his machines stopped, nothing
        /// hurts him), while the bell rings and the crowd roars. The run remembers it
        /// (<c>ShellCellKnockout</c>, for the Pure Vessel ending to come), and Hornet has her word.
        /// Then the poster's card (0.9.283, Hub.ShellPoster); the real reward is the next step.
        /// </summary>
        internal static void KnockedOut(GameObject hk)
        {
            if (fell || hk == null || hk != boss) return;
            fell = true;
            HollowKnightBoss.Watch watch = hk.GetComponent<HollowKnightBoss.Watch>();
            if (watch != null) watch.Done = true;
            PlayMakerFSM control = hk.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control");
            string downClip = DownClip(hk, control);
            foreach (PlayMakerFSM f in hk.GetComponents<PlayMakerFSM>())
                if (f.FsmName == "Control" || f.FsmName == "Phase Control" || f.FsmName == "Stun Control") f.enabled = false;
            HealthManager hm = hk.GetComponent<HealthManager>();
            if (hm != null) hm.IsInvincible = true;
            // 0.9.271 (user): Hornet lets go and stands beside him; he lies down. In his Hornet scenes she's drawn
            // in his own pictures, so his pictures go to a lying-down clip and she's put there herself.
            Transform holdT = hk.transform.Find("Hornet Hold");
            float side = holdT != null && holdT.position.x > hk.transform.position.x ? 1f : -1f;
            Vector3 heldAt = holdT != null ? holdT.position : hk.transform.position + new Vector3(side * 1.7f, 0f, 0f);
            // 0.9.273 (user): a great burst of orange infection at the knockout, as the infected die, covering
            // the change of pictures (Hornet leaving his, the Pure Vessel's pose).
            PlanchaPrompt.Hide();
            string burst = InfectedBurst(hk);
            GameManager.instance.StartCoroutine(StopRumble());
            int hidden = 0;
            foreach (Transform t in hk.GetComponentsInChildren<Transform>(true))
                if (t != hk.transform && (t.name.StartsWith("Hornet") || t.name.StartsWith("Pt Dream") || t.name.StartsWith("Dream") || t.name == "Collider Hornet Collapse") && t.gameObject.activeSelf)
                { t.gameObject.SetActive(false); hidden++; }
            Transform colliders = hk.transform.Find("Colliders");
            if (colliders != null)
            {
                foreach (Transform c in colliders) c.gameObject.SetActive(false);
                Transform stun = colliders.Find("Collider Stun") ?? colliders.Find("Collider StunFall");
                if (stun != null) stun.gameObject.SetActive(true);
            }
            tk2dSpriteAnimator anim = hk.GetComponent<tk2dSpriteAnimator>();
            // 0.9.272: lying flat in the Pure Vessel's stun (same rig), recoloured; else his own stun clip.
            UnityEngine.Bounds lying = default;
            bool laid = KnockoutPose.Lie(hk, out string borrowed, out lying);
            if (laid) downClip = borrowed;
            else if (anim != null && downClip != null) anim.Play(downClip);
            Rigidbody2D rb = hk.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
            // Both are drawn standing with the pivot 3.67 above the floor, lying frames included: put there.
            hk.transform.position = new Vector3(hk.transform.position.x, arenaFloor + HollowKnightBoss.PivotAboveFloor, hk.transform.position.z);
            standing = StandHornet(hk, side, heldAt, laid ? lying : (UnityEngine.Bounds?)null);
            string front = InFront(standing, hk);
            GameManager.instance.StartCoroutine(BehindKnight(standing));
            BorrowedLightMod.Instance.Log($"Shell in a Cell: KNOCKOUT pose: {burst}; he lies in \"{downClip ?? "(no clip)"}\"; {hidden} Hornet piece(s) of his put away; Hornet {(standing != null ? $"leaps clear of him, {front}" : "couldn't be put beside him (not kept)")}. " +
                $"His clips: {(anim?.Library != null ? string.Join(", ", anim.Library.clips.Where(c => c != null).Select(c => c.name).ToArray()) : "?")}");
            BorrowedLightMod.LS.ShellCellKnockout = true;
            BorrowedLightMod.LS.ShellCellKnockouts++;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: KNOCKOUT: the Hollow Knight slumps in Hornet's threads ({hm?.hp ?? 0} hp left; knockouts this save: {BorrowedLightMod.LS.ShellCellKnockouts}). His states: {(watch != null ? watch.Summary() : "not counted")}");
            GameManager.instance.StartCoroutine(Victory(hk));
        }

        private static IEnumerator Victory(GameObject hk)
        {
            yield return new WaitForSeconds(1.2f);
            StopMusic("the knockout");
            WallsDown();
            Crowd(arena, "CROWD CHEER");
            yield return new WaitForSeconds(2.5f);
            Vector3 at = standing != null ? standing.transform.position : hk != null ? hk.transform.position : HeroController.instance.transform.position;
            // 0.9.283: the poster's card once Hornet has said her piece (the first knockout in a save only).
            bool said = false, carded = false;
            yield return HornetSays(BorrowedLightMod.GS.ShellCellHornetKnockoutLine, at, () => said = true);
            for (float t = 0f; !said && t < 30f; t += 0.1f) yield return new WaitForSeconds(0.1f);
            yield return new WaitForSeconds(0.4f);
            Hub.ShellPoster.Give(() => carded = true);
            for (float t = 0f; !carded && t < 30f; t += 0.1f) yield return new WaitForSeconds(0.1f);
            Gates(arena, "GATE OPEN");
            if (arenaToken != null)
            {
                float x = arenaMid;
                if (hk != null && Mathf.Abs(hk.transform.position.x - x) < 4f) x += hk.transform.position.x < x ? 4f : -4f;   // not under him
                arenaToken.transform.position = new Vector3(x, arenaFloor + 1.2f, arenaToken.transform.position.z);
                arenaToken.SetActive(true);
                BorrowedLightMod.Instance.Log($"Shell in a Cell: the token lies at {x:0.0}, {arenaFloor + 1.2f:0.0}");
            }
        }

        /// <summary>
        /// Hornet speaks (0.9.269): her line in a speech box from where she is, with one of her voice clips.
        /// The clips come from the temple's Hornet (kept when she's met there) or her own pieces here.
        /// </summary>
        private static IEnumerator HornetSays(string line, Vector3 from, System.Action afterwards = null)
        {
            if (string.IsNullOrEmpty(line)) { afterwards?.Invoke(); yield break; }
            HeroController hero = HeroController.instance;
            float waited = 0f;
            while (waited < 6f && (hero == null || !hero.CanInput() || hero.cState.transitioning)) { waited += 0.1f; yield return new WaitForSeconds(0.1f); }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: Hornet says \"{line.Replace("<br>", " / ")}\" (voice {hornetVoice?.name ?? "none kept"})");
            Hub.Talk.Say(line, ItemChanger.TextType.LeftLore, from, afterwards: afterwards);
            if (hornetVoice != null) { yield return new WaitForSeconds(0.3f); Sfx.Play(hornetVoice); }
        }

        private static AudioClip hornetVoice;
        private static GameObject standing;

        /// <summary>
        /// The clip he lies in after the knockout: ShellCellKnockoutClip if set and his, else the clip his own
        /// "Stun" state plays (he slumps to the ground), else "Stun".
        /// </summary>
        private static string DownClip(GameObject hk, PlayMakerFSM control)
        {
            tk2dSpriteAnimator anim = hk.GetComponent<tk2dSpriteAnimator>();
            System.Func<string, bool> has = n => !string.IsNullOrEmpty(n) && anim?.Library?.GetClipByName(n) != null;
            string want = BorrowedLightMod.GS.ShellCellKnockoutClip;
            if (has(want)) return want;
            FsmState stun = control?.FsmStates.FirstOrDefault(st => st.Name == "Stun");
            if (stun != null)
                foreach (FsmStateAction a in stun.Actions)
                {
                    object n = a.GetType().GetField("clipName")?.GetValue(a);
                    string name = n is FsmString fs ? fs.Value : n as string;
                    if (has(name)) return name;
                }
            return has("Stun") ? "Stun" : null;
        }

        /// <summary>
        /// 0.9.271 (user): Hornet standing on the floor beside him after the knockout, on the side she held him
        /// from, facing him: a copy of the temple's Hornet with her conversation machines off.
        /// </summary>
        private static GameObject StandHornet(GameObject hk, float side, Vector3 heldAt, UnityEngine.Bounds? lying)
        {
            if (HollowKnightBoss.HornetNpc == null || hk == null) return null;
            GameObject h = Object.Instantiate(HollowKnightBoss.HornetNpc);
            h.name = "BorrowedLight Hornet (Shell in a Cell)";
            foreach (PlayMakerFSM f in h.GetComponentsInChildren<PlayMakerFSM>(true)) f.enabled = false;
            foreach (Collider2D c in h.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
            foreach (Transform t in h.GetComponentsInChildren<Transform>(true))
                if (t != h.transform && t.name.Contains("Prompt")) t.gameObject.SetActive(false);
            float x = hk.transform.position.x + side * Mathf.Max(0.5f, BorrowedLightMod.GS.ShellCellHornetBeside);
            h.transform.position = new Vector3(x, arenaFloor + 2f, hk.transform.position.z + 0.01f);
            Vector3 sc = h.transform.localScale;
            bool faceRight = hk.transform.position.x > x;
            h.transform.localScale = new Vector3(faceRight ? -Mathf.Abs(sc.x) : Mathf.Abs(sc.x), sc.y, sc.z);   // her pictures face left
            // 0.9.278 (user: she started the leap standing): her animator played its own Idle as it woke, over
            // the leap's first clip, until the Fall at the top. It no longer starts by itself.
            foreach (tk2dSpriteAnimator an in h.GetComponentsInChildren<tk2dSpriteAnimator>(true)) an.playAutomatically = false;
            h.SetActive(true);
            tk2dSpriteAnimator a = h.GetComponentInChildren<tk2dSpriteAnimator>();
            if (a?.Library != null && a.Library.GetClipByName("Idle") != null) a.Play("Idle");
            Renderer r = h.GetComponentsInChildren<Renderer>().FirstOrDefault(x => !(x is ParticleSystemRenderer));
            if (r != null) h.transform.position += new Vector3(0f, arenaFloor - r.bounds.min.y, 0f);   // her feet on the floor
            // 0.9.274 (user): clear of him lying there (she overlapped his frames): just past his lying frame's
            // edge on her side, ShellCellHornetGap more.
            if (lying.HasValue && r != null)
            {
                float half = r.bounds.extents.x, gap = Mathf.Max(0f, BorrowedLightMod.GS.ShellCellHornetGap);
                float edge = side < 0f ? lying.Value.min.x - gap - half : lying.Value.max.x + gap + half;
                float now = r.bounds.center.x;
                if (side < 0f ? edge < now : edge > now) h.transform.position += new Vector3(edge - now, 0f, 0f);
            }
            // 0.9.273 (user): not snapped there: she springs off him, from where she held him, in an arc
            // (ShellCellHornetLeap seconds, ShellCellHornetLeapHeight up), landing on the floor beside him.
            Vector3 to = h.transform.position;
            Vector3 from = new Vector3(heldAt.x, to.y + Mathf.Max(0f, heldAt.y - (arenaFloor + 1.2f)), to.z);
            h.transform.position = from;
            GameManager.instance.StartCoroutine(Leap(h, from, to));
            return h;
        }

        /// <summary>
        /// 0.9.275 (user): Hornet drawn in front of the knockout's burst (its waves, puffs and spatter) and of
        /// him: her pictures go to the topmost sorting layer among those, 20 above the highest order there.
        /// </summary>
        private static string InFront(GameObject h, GameObject hk)
        {
            if (h == null) return "";
            int layer = 0, order = int.MinValue, value = int.MinValue;
            var seen = new List<Renderer>();
            if (hk != null) seen.AddRange(hk.GetComponentsInChildren<Renderer>());
            foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
            {
                if (r == null || !r.enabled || r.gameObject.scene != arena && r.gameObject.scene.name != "DontDestroyOnLoad") continue;
                string n = r.gameObject.name;
                if (n.Contains("Wave") || n.Contains("Puff") || n.Contains("Spatter") || n.Contains("Burst") || n.Contains("Orange") || n.Contains("Infect") || n.Contains("Blob")) seen.Add(r);
            }
            foreach (Renderer r in seen)
            {
                if (r == null) continue;
                int v = SortingLayer.GetLayerValueFromID(r.sortingLayerID);
                if (v > value || v == value && r.sortingOrder > order) { value = v; layer = r.sortingLayerID; order = r.sortingOrder; }
            }
            if (order == int.MinValue) return "(nothing to be in front of)";
            int mine = 0;
            foreach (Renderer r in h.GetComponentsInChildren<Renderer>(true)) { r.sortingLayerID = layer; r.sortingOrder = order + 20; mine++; }
            Vector3 p = h.transform.position;
            h.transform.position = new Vector3(p.x, p.y, Mathf.Min(p.z, hk != null ? hk.transform.position.z - 0.1f : p.z));
            return $"in front of {seen.Count} picture(s) of the burst and him (layer {SortingLayer.IDToName(layer)}, order {order + 20}, {mine} of hers)";
        }

        /// <summary>
        /// 0.9.276 (user): once the burst is over, Hornet goes back behind the Knight: his sorting layer, one
        /// order under him, a little behind him in depth (she'd stayed over the burst's top layer).
        /// </summary>
        private static IEnumerator BehindKnight(GameObject h)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, BorrowedLightMod.GS.ShellCellHornetFrontTime));
            HeroController hero = HeroController.instance;
            Renderer knight = hero != null ? hero.GetComponent<Renderer>() : null;
            if (h == null || knight == null) yield break;
            // 0.9.277 (user: she vanished as she landed): one order under him put her under the room's own
            // pictures drawn at his order (the backdrop). Now drawn as he is drawn, the same layer and order,
            // kept so as his order changes, just behind him in depth: behind him, in front of the backdrop.
            h.AddComponent<DrawnLikeKnight>().knight = knight;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: Hornet back behind the Knight (layer {SortingLayer.IDToName(knight.sortingLayerID)}, order {knight.sortingOrder}, just behind him)");
        }

        private sealed class DrawnLikeKnight : MonoBehaviour
        {
            public Renderer knight;
            private Renderer[] mine;

            private void LateUpdate()
            {
                if (knight == null) { Destroy(this); return; }
                if (mine == null) mine = GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in mine) if (r != null) { r.sortingLayerID = knight.sortingLayerID; r.sortingOrder = knight.sortingOrder; }
                Vector3 p = transform.position;
                float z = knight.transform.position.z + 0.02f;
                if (!Mathf.Approximately(p.z, z)) transform.position = new Vector3(p.x, p.y, z);
            }
        }

        private static IEnumerator Leap(GameObject h, Vector3 from, Vector3 to)
        {
            float time = Mathf.Max(0.05f, BorrowedLightMod.GS.ShellCellHornetLeap), up = Mathf.Max(0f, BorrowedLightMod.GS.ShellCellHornetLeapHeight);
            // 0.9.275 (user): with her own frames, from the temple Hornet's "Hornet Anim": up, Fall down,
            // Soft Land, then Idle (read from sharedassets19: Jump 4f, Evade 3f, Fall 6f, Soft Land 3f, 12 fps).
            // 0.9.278 (user): up with ShellCellHornetLeapClip, "Evade": her hop backward, low and crouched,
            // cloak swept (she springs off him away from where she faces); "Jump" leans forward.
            tk2dSpriteAnimator a = h != null ? h.GetComponentInChildren<tk2dSpriteAnimator>() : null;
            System.Func<string, bool> play = n => { if (string.IsNullOrEmpty(n) || a?.Library?.GetClipByName(n) == null) return false; a.Play(n); return true; };
            string up0 = BorrowedLightMod.GS.ShellCellHornetLeapClip;
            string done = play(up0) ? up0 : play("Jump") ? "Jump" : "no take-off clip";
            bool falling = false;
            for (float t = 0f; t < time && h != null; t += Time.deltaTime)
            {
                float k = t / time;
                Vector3 p = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k));
                p.y += up * 4f * k * (1f - k);
                h.transform.position = p;
                if (!falling && k >= 0.5f) { falling = true; if (play("Fall")) done += ", Fall"; }
                yield return null;
            }
            if (h == null) yield break;
            h.transform.position = to;
            AudioClip land = null;
            try { land = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c.name == "hornet_ground_land"); } catch { }
            if (land != null) Sfx.Play(land);
            if (play("Soft Land"))
            {
                done += ", Soft Land";
                tk2dSpriteAnimationClip sl = a.Library.GetClipByName("Soft Land");
                yield return new WaitForSeconds(sl.frames.Length / Mathf.Max(1f, sl.fps));
            }
            if (h != null && play("Idle")) done += ", Idle";
            BorrowedLightMod.Instance.Log($"Shell in a Cell: Hornet's leap off him: {done}");
        }

        private static readonly System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

        /// <summary>
        /// 0.9.274 (user): the orange waves last half as long (ShellCellWaveSpeed: their WaveEffectControl's
        /// timer runs that much faster); the big one is made big through its scaleMultiplier (0.9.273 scaled
        /// its transform, which the wave sets afresh each frame). Pooled waves get their speed back afterwards,
        /// so later deaths in the game aren't hurried.
        /// </summary>
        private static IEnumerator QuickWaves(GameObject big)
        {
            System.Type t = typeof(WaveEffectControl);
            System.Reflection.FieldInfo accel = t.GetField("accel", Any), scale = t.GetField("scaleMultiplier", Any);
            var changed = new List<(WaveEffectControl w, float accel)>();
            float speed = Mathf.Max(0.1f, BorrowedLightMod.GS.ShellCellWaveSpeed);
            IEnumerable<WaveEffectControl> which = big != null ? big.GetComponentsInChildren<WaveEffectControl>(true) : Object.FindObjectsOfType<WaveEffectControl>();
            foreach (WaveEffectControl w in which.ToList())
            {
                if (w == null || accel == null) continue;
                float a = (float)accel.GetValue(w);
                changed.Add((w, a));
                accel.SetValue(w, a * speed);
                if (big != null && scale != null) scale.SetValue(w, (float)scale.GetValue(w) * Mathf.Max(1f, BorrowedLightMod.GS.ShellCellBurstScale));
            }
            yield return new WaitForSeconds(2f);
            if (big == null) foreach (var (w, a) in changed) if (w != null) accel.SetValue(w, a);
        }

        /// <summary>
        /// 0.9.273: the camera's rumble ends. Hornet's hold sets the camera machine's RumblingMed, and only her
        /// letting go (H StunOut, never reached after a knockout) clears it: it rumbled until the room was left.
        /// </summary>
        private static IEnumerator StopRumble()
        {
            yield return new WaitForSeconds(Mathf.Max(0f, BorrowedLightMod.GS.ShellCellRumbleStop));
            try
            {
                PlayMakerFSM shake = typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM;
                FsmBool med = shake?.FsmVariables.FindFsmBool("RumblingMed");
                if (med != null) med.Value = false;
                BorrowedLightMod.Instance.Log($"Shell in a Cell: the camera's rumble stopped ({(med != null ? "RumblingMed off" : "no RumblingMed found")})");
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Shell in a Cell: couldn't stop the rumble: {e.Message}"); }
        }

        /// <summary>
        /// 0.9.273 (user): a large, dramatic burst of orange infection where he lies: the game's own large
        /// infected death (EnemyDeathEffects.EmitLargeInfectedEffects: its puff, its orange wave and the flung
        /// orange spatter, from a jobber's death effects, moved here for the call), ShellCellBurstCount times
        /// round him, its wave once more at ShellCellBurstScale, and his own orange burst (his "Burst ChestShot"
        /// picture) blown up big for a moment.
        /// </summary>
        private static string InfectedBurst(GameObject hk)
        {
            var said = new List<string>();
            Vector3 at = hk.transform.position;
            Renderer body = hk.GetComponent<Renderer>();
            if (body != null) at = body.bounds.center;
            EnemyDeathEffects ede = CellJobbers.DeathEffects();
            if (ede != null)
            {
                System.Reflection.MethodInfo large = typeof(EnemyDeathEffects).GetMethod("EmitLargeInfectedEffects", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                Vector3 was = ede.transform.position;
                int n = Mathf.Max(1, BorrowedLightMod.GS.ShellCellBurstCount);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    ede.transform.position = at + new Vector3(Mathf.Cos(a) * 1.2f, Mathf.Sin(a) * 0.8f, 0f) * (i == 0 ? 0f : 1f);
                    try { large?.Invoke(ede, null); } catch (System.Exception e) { said.Add($"burst {i}: {e.InnerException?.Message ?? e.Message}"); }
                }
                ede.transform.position = was;
                GameManager.instance.StartCoroutine(QuickWaves(null));
                GameObject wave = typeof(EnemyDeathEffects).GetField("deathWaveInfectedPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(ede) as GameObject;
                if (wave != null)
                {
                    GameObject w = Object.Instantiate(wave, at, Quaternion.identity);
                    w.SetActive(true);
                    Object.Destroy(w, 3f);
                    GameManager.instance.StartCoroutine(QuickWaves(w));
                }
                said.Add($"the large infected death {n}x from {ede.name}{(wave != null ? $", its wave x{BorrowedLightMod.GS.ShellCellBurstScale:0.#}" : "")}");
            }
            else said.Add("no infected death effects found (no jobber loaded)");
            Transform orange = hk.transform.Find("Burst ChestShot");
            if (orange != null)
            {
                GameObject o = Object.Instantiate(orange.gameObject, at, Quaternion.identity);
                o.transform.localScale = orange.lossyScale * Mathf.Max(1f, BorrowedLightMod.GS.ShellCellBurstScale);
                o.SetActive(true);
                // 0.9.276 (user): half as long: its animation twice as fast, gone in half the time.
                float quick = Mathf.Max(0.1f, BorrowedLightMod.GS.ShellCellWaveSpeed);
                foreach (tk2dSpriteAnimator an in o.GetComponentsInChildren<tk2dSpriteAnimator>(true)) { if (an.CurrentClip != null) an.ClipFps = an.CurrentClip.fps * quick; }
                foreach (Animator an in o.GetComponentsInChildren<Animator>(true)) an.speed *= quick;
                foreach (ParticleSystem ps in o.GetComponentsInChildren<ParticleSystem>(true)) { var m = ps.main; m.simulationSpeed *= quick; }
                Object.Destroy(o, 1.1f / quick);
                said.Add("his orange burst blown up");
            }
            return string.Join("; ", said.ToArray());
        }

        private static readonly Dictionary<AudioSource, float> ducked = new Dictionary<AudioSource, float>();

        private static AudioSource[] Sources(string field) =>
            typeof(AudioManager).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                ?.GetValue(GameManager.instance.AudioManager) as AudioSource[] ?? new AudioSource[0];

        /// <summary>
        /// 0.9.271 (user): while Hornet holds him, only the choir of the Path of Pain music (its clip named by
        /// ShellCellChoirClip, "S59-55 Final Stage 3") plays, at full volume: the other music channels and the
        /// room's ambience are ducked to nothing. The Knight's own sounds are untouched (they aren't music).
        /// The choir channel's mixer group gets its "… Only" snapshot if the mixer has one.
        /// </summary>
        private static void ChoirOnly()
        {
            ducked.Clear();
            AudioSource[] music = Sources("musicSources"), atmos = Sources("atmosSources");
            string want = BorrowedLightMod.GS.ShellCellChoirClip ?? "";
            AudioSource choir = music.FirstOrDefault(a => a != null && a.clip != null && want.Length > 0 && a.clip.name.Contains(want));
            string all = string.Join(", ", music.Select((a, i) => a == null ? $"{i}: none" : $"{i}: {a.clip?.name ?? "no clip"} vol {a.volume:0.00}{(a.isPlaying ? "" : " (stopped)")} -> {a.outputAudioMixerGroup?.name ?? "no group"}").ToArray());
            if (choir == null) { BorrowedLightMod.Instance.LogWarn($"Shell in a Cell: the choir (\"{want}\") isn't on any music channel; nothing ducked. Channels: {all}"); return; }
            // 0.9.273 (user): faded out, not cut; and the crowd brought down to ShellCellChoirCrowd of its volume.
            // 0.9.278 (user): in two steps, as the dark: ShellCellChoirHoldShare of the ducking as she holds
            // him (over ShellCellChoirHoldFade), the rest as the Knight charges (ChoirCharge).
            fullDuck.Clear();
            var targets = fullDuck;
            foreach (AudioSource a in music.Concat(atmos))
                if (a != null && a != choir) { ducked[a] = a.volume; targets[a] = 0f; }
            int crowd = 0;
            foreach (AudioSource a in Object.FindObjectsOfType<AudioSource>())
            {
                if (a == null || ducked.ContainsKey(a) || a == choir || a.gameObject.scene != arena) continue;
                bool isCrowd = false;
                for (Transform t = a.transform; t != null && !isCrowd; t = t.parent) isCrowd = t.name.Contains("Crowd");
                if (!isCrowd) continue;
                ducked[a] = a.volume; targets[a] = a.volume * Mathf.Clamp01(BorrowedLightMod.GS.ShellCellChoirCrowd); crowd++;
            }
            choir.volume = 1f;
            if (!choir.isPlaying) choir.Play();
            UnityEngine.Audio.AudioMixerGroup group = choir.outputAudioMixerGroup;
            onlySnap = group?.audioMixer?.FindSnapshot(group.name + " Only");
            ChoirStage(Mathf.Clamp01(BorrowedLightMod.GS.ShellCellChoirHoldShare), BorrowedLightMod.GS.ShellCellChoirHoldFade);
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the choir comes up ({choir.clip.name} on {group?.name ?? "no group"}; snapshot {onlySnap?.name ?? "none"}); {ducked.Count - crowd} other channel(s) and {crowd} crowd sound(s) ducked {BorrowedLightMod.GS.ShellCellChoirHoldShare:0.00} of the way now, the rest with the Plancha's charge. Channels were: {all}");
        }

        private static readonly Dictionary<AudioSource, float> fullDuck = new Dictionary<AudioSource, float>();
        private static UnityEngine.Audio.AudioMixerSnapshot onlySnap;

        /// <summary>The ducking at a share of the whole (0 none, 1 the choir alone), over a time.</summary>
        private static void ChoirStage(float share, float time)
        {
            if (ducked.Count == 0) return;
            time = Mathf.Max(0.05f, time);
            share = Mathf.Clamp01(share);
            if (choirFade != null) { GameManager.instance.StopCoroutine(choirFade); choirFade = null; }
            var targets = new Dictionary<AudioSource, float>();
            foreach (var kv in ducked) if (kv.Key != null) targets[kv.Key] = Mathf.Lerp(kv.Value, fullDuck.TryGetValue(kv.Key, out float full) ? full : kv.Value, share);
            choirFade = GameManager.instance.StartCoroutine(FadeTo(targets, time));
            var music = HollowKnightBoss.MusicSnapshot;
            if (onlySnap != null)
            {
                if (music != null && music.audioMixer == onlySnap.audioMixer)
                    onlySnap.audioMixer.TransitionToSnapshots(new[] { music, onlySnap }, new[] { 1f - share, share }, time);
                else if (share >= 0.999f) onlySnap.TransitionTo(time);
            }
        }

        /// <summary>0.9.278: the Plancha's charge begun (the rest of the ducking) or given up while he's still held (back to the hold's share).</summary>
        internal static void ChoirCharge(bool on)
        {
            if (ducked.Count == 0) return;
            float hold = Mathf.Clamp01(BorrowedLightMod.GS.ShellCellChoirHoldShare);
            ChoirStage(on ? Mathf.Clamp01(hold + BorrowedLightMod.GS.ShellCellChoirChargeShare) : hold, BorrowedLightMod.GS.ShellCellChoirChargeFade);
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the choir {(on ? "alone now (the charge)" : "back to the hold's share (the charge given up)")}");
        }

        /// <summary>The other channels back (he broke free, or the arena was left).</summary>
        private static Coroutine choirFade;

        private static IEnumerator FadeTo(Dictionary<AudioSource, float> targets, float time)
        {
            var from = targets.Keys.Where(a => a != null).ToDictionary(a => a, a => a.volume);
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                float k = t / time;
                foreach (var kv in from) if (kv.Key != null) kv.Key.volume = Mathf.Lerp(kv.Value, targets[kv.Key], k);
                yield return null;
            }
            foreach (var kv in from) if (kv.Key != null) kv.Key.volume = targets[kv.Key];
            choirFade = null;
        }

        private static void ChoirOff()
        {
            if (choirFade != null) { GameManager.instance.StopCoroutine(choirFade); choirFade = null; }
            if (ducked.Count == 0) return;
            foreach (var kv in ducked) if (kv.Key != null) kv.Key.volume = kv.Value;
            int n = ducked.Count;
            ducked.Clear();
            if (HollowKnightBoss.MusicSnapshot != null) HollowKnightBoss.MusicSnapshot.TransitionTo(0.5f);
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the music's other channels back ({n})");
        }

        /// <summary>
        /// 0.9.263: the cage match. The arena is measured (its two gates, its floor); the placeholder
        /// token is hidden; once the Knight is in, the gates close, the crowd cheers, Battle Start's music
        /// plays and the Hollow Knight stands in the arena. When he falls, the gates open and the token
        /// lies in the middle of the floor (the endings are piece 4).
        /// </summary>
        private static IEnumerator Fight(Scene s)
        {
            boss = null;
            fell = false;
            WallsDown();
            // 0.9.274: the knockout's frames cut out as the arena's fight starts (a few small reads, one a frame).
            if (Masked && BorrowedLightMod.GS.ShellCellHornet) GameManager.instance.StartCoroutine(KnockoutPose.Prepare());
            yield return null;
            GameObject token = null;
            for (float t = 0f; t < 3f && token == null; t += Time.deltaTime)
            {
                token = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                    .Select(x => x.gameObject).FirstOrDefault(g => g.name.Contains("ShellInACell"));
                if (token == null) yield return null;
            }

            GameObject gateL = Find(s, "Colosseum Gate"), gateR = Find(s, "Colosseum Gate (1)");
            float left = gateL != null ? Mathf.Min(gateL.transform.position.x, gateR != null ? gateR.transform.position.x : 999f) + 0.75f : 0f;
            float right = gateR != null ? Mathf.Max(gateR.transform.position.x, gateL != null ? gateL.transform.position.x : -999f) - 0.75f : 0f;
            RaycastHit2D down = Physics2D.Raycast(new Vector2(TokenX, 14f), Vector2.down, 25f, Terrain);
            float floor = down.collider != null ? down.point.y : 6.2f;
            if (gateL == null || gateR == null)
            {
                RaycastHit2D l = Physics2D.Raycast(new Vector2(TokenX, floor + 1.2f), Vector2.left, 30f, Terrain);
                RaycastHit2D r = Physics2D.Raycast(new Vector2(TokenX, floor + 1.2f), Vector2.right, 30f, Terrain);
                left = l.collider != null && l.point.x > 78f ? l.point.x : 84.8f;
                right = r.collider != null && r.point.x < 126f ? r.point.x : 120.2f;
            }
            float mid = (left + right) / 2f;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the arena measured: gates {(gateL != null ? $"{gateL.transform.position.x:0.0}" : "?")} and {(gateR != null ? $"{gateR.transform.position.x:0.0}" : "?")}, " +
                $"inside {left:0.0} to {right:0.0}, floor {floor:0.00}{(down.collider != null ? $" ({down.collider.name})" : " (not found; a guess)")}; the token {(token != null ? $"found ({token.name})" : "not found")}");

            if (!BorrowedLightMod.GS.ShellCellBoss || HollowKnightBoss.Template == null)
            {
                BorrowedLightMod.Instance.Log($"Shell in a Cell: no Hollow Knight ({(HollowKnightBoss.Template == null ? "he didn't load" : "ShellCellBoss is off")}); the token waits");
                yield break;
            }
            if (token != null) token.SetActive(false);

            // The Knight in: past the left gate, on the ground.
            while (true)
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() != s) yield break;
                HeroController h = HeroController.instance;
                if (h != null && h.transform.position.x > left + 2.5f && h.cState.onGround && !h.cState.transitioning) break;
                yield return null;
            }
            Gates(s, "GATE CLOSE");
            Walls(gateL, gateR, floor);
            Crowd(s, "CROWD CHEER");
            // 0.9.265, piece 3: the jobbers first, wave by wave, out of the Colosseum's cages.
            // 0.9.278 (user, for testing): ShellCellSkipWaves goes straight to him.
            if (BorrowedLightMod.GS.ShellCellSkipWaves) BorrowedLightMod.Instance.Log("Shell in a Cell: the jobbers' waves skipped (ShellCellSkipWaves)");
            else yield return CellJobbers.Run(s, left, right, floor, ev => Crowd(s, ev));
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() != s) yield break;
            try
            {
                // 0.9.268 (user): the music faded in a couple of seconds after he appeared: the cue's own snapshot
                // and ours each faded over a second. Both now come in at once (ShellCellMusicFade, 0.1 s).
                float fade = Mathf.Max(0f, BorrowedLightMod.GS.ShellCellMusicFade);
                if (HollowKnightBoss.Music != null) GameManager.instance.AudioManager.ApplyMusicCue(HollowKnightBoss.Music, 0f, fade, true);
                if (HollowKnightBoss.MusicSnapshot != null) HollowKnightBoss.MusicSnapshot.TransitionTo(fade);
                musicOn = true;
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= LeftWithMusic;
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged += LeftWithMusic;
                BorrowedLightMod.Instance.Log($"Shell in a Cell: his music {HollowKnightBoss.Music?.name ?? "(none)"}, snapshot {HollowKnightBoss.MusicSnapshot?.name ?? "(none)"}");
                GameManager.instance.StartCoroutine(MusicFromTheTop());
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Shell in a Cell: the music didn't start: {e.Message}"); }
            yield return new WaitForSeconds(BorrowedLightMod.GS.ShellCellMusicLead);
            arena = s; arenaToken = token; arenaMid = mid; arenaFloor = floor;
            HollowKnightBoss.OnHeld = () => { ChoirOnly(); Blessings.PalePlancha.BlackoutStart(boss); PlanchaPrompt.Show(); };
            HollowKnightBoss.OnBrokeFree = () => { ChoirOff(); Blessings.PalePlancha.BlackoutEnd(); PlanchaPrompt.Hide(); };
            boss = HollowKnightBoss.Spawn(left, right, floor, mid + (right - mid) * 0.45f, () =>
            {
                if (fell) return;
                fell = true;
                GameManager.instance.StartCoroutine(Fallen(s, token, mid, floor));
            }, hornet: Masked && BorrowedLightMod.GS.ShellCellHornet);
            if (boss != null && BorrowedLightMod.GS.ShellCellBossRoar) GameManager.instance.StartCoroutine(RoarIn(boss));
            yield return new WaitForSeconds(2.5f);
            if (!fell) Crowd(s, "CROWD IDLE");
        }

        private const int Terrain = 1 << 8;

        private static readonly List<GameObject> walls = new List<GameObject>();

        /// <summary>
        /// 0.9.264: a wall of terrain in each gate for the fight. The gates block but aren't terrain, so the
        /// Hollow Knight's dash, which ends on hitting a wall, never ended against one (0.9.263: frozen
        /// mid-dash at the left gate), and his wall sense ("Wall Range") didn't see them.
        /// </summary>
        private static void Walls(GameObject gateL, GameObject gateR, float floor)
        {
            foreach (GameObject g in new[] { gateL, gateR })
            {
                if (g == null) continue;
                var w = new GameObject("BorrowedLight Cage Wall") { layer = 8 };
                w.transform.position = new Vector3(g.transform.position.x, floor + 12f, 0f);
                BoxCollider2D box = w.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.2f, 24f);
                walls.Add(w);
            }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: {walls.Count} terrain wall(s) in the gates for the fight");
        }

        private static void WallsDown()
        {
            foreach (GameObject w in walls) if (w != null) Object.Destroy(w);
            walls.Clear();
        }

        private static bool musicOn;

        /// <summary>
        /// 0.9.267 (user): his music came in partway through. Once its clips are loaded and playing, every
        /// music channel playing one of his clips is put back to its start, together (the channels stay in
        /// step). Where they were is logged.
        /// </summary>
        private static IEnumerator MusicFromTheTop()
        {
            var mine = new HashSet<AudioClip>(HollowKnightBoss.Clips(HollowKnightBoss.Music));
            if (mine.Count == 0) yield break;
            float waited = 0f;
            while (waited < 5f && mine.Any(c => c.loadState == AudioDataLoadState.Loading)) { waited += Time.unscaledDeltaTime; yield return null; }
            yield return null;
            yield return null;
            AudioSource[] sources = typeof(AudioManager).GetField("musicSources", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                ?.GetValue(GameManager.instance.AudioManager) as AudioSource[];
            if (sources == null) { BorrowedLightMod.Instance.Log("Shell in a Cell: the music channels weren't found to start his music from the top"); yield break; }
            var his = sources.Where(a => a != null && a.clip != null && mine.Contains(a.clip)).ToList();
            string was = string.Join(", ", his.Select(a => $"{a.clip.name} at {a.time:0.0}s{(a.isPlaying ? "" : " (stopped)")}").ToArray());
            foreach (AudioSource a in his) { a.timeSamples = 0; if (!a.isPlaying) a.Play(); }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: his music from the top after {waited:0.00}s of loading ({(his.Count > 0 ? was : "none of his clips on a channel")}; " +
                $"load states {string.Join(", ", mine.Select(c => $"{c.name} {c.loadState}").ToArray())})");
        }

        /// <summary>Left the arena with his music still on (a death, walking out): it stops.</summary>
        /// <summary>
        /// 0.9.279 (user): he roars as he comes in, as in his own fight: his Control's own Roar (Roar Antic ->
        /// Roar -> Roar End -> After Roar), which locks the Knight in their roar pose too, as the game's does.
        /// </summary>
        private static IEnumerator RoarIn(GameObject hk)
        {
            PlayMakerFSM control = hk != null ? hk.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control") : null;
            if (control == null || control.FsmStates.All(x => x.Name != "Roar Antic")) { BorrowedLightMod.Instance.Log("Shell in a Cell: no roar for him (no Roar Antic)"); yield break; }
            string st = control.ActiveStateName;
            for (float t = 0f; t < 2f && hk != null && st != "Idle" && st != "Idle Stance" && st != "Set Idle Time"; t += Time.deltaTime) { yield return null; st = control.ActiveStateName; }
            if (hk == null) yield break;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: he roars as he comes in (from {st})");
            control.SetState("Roar Antic");
        }

        /// <summary>0.9.279: his music faded out as the Knight is sent home (a death, or giving up), before the room changes.</summary>
        internal static void Leaving()
        {
            if (musicOn) StopMusic("the Knight sent home");
        }

        private static void LeftWithMusic(Scene from, Scene to)
        {
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= LeftWithMusic;
            if (musicOn) StopMusic("leaving the arena");
        }

        /// <summary>
        /// 0.9.266: his music stopped. The Bronze arena has no music of its own (0.9.265's "the room's own
        /// music back" found no cue), so a cue with no channels is applied: the game's AudioManager stops
        /// every channel a cue leaves empty.
        /// </summary>
        private static void StopMusic(string why)
        {
            musicOn = false;
            ChoirOff();
            try
            {
                MusicCue none = ScriptableObject.CreateInstance<MusicCue>();
                none.name = "BorrowedLight Silence";
                System.Reflection.FieldInfo ch = typeof(MusicCue).GetField("channelInfos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (ch != null) ch.SetValue(none, System.Array.CreateInstance(ch.FieldType.GetElementType(), 0));
                GameManager.instance.AudioManager.ApplyMusicCue(none, 0f, why == "the knockout" ? 3f : 2f, false);
                BorrowedLightMod.Instance.Log($"Shell in a Cell: his music stopped ({why})");
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Shell in a Cell: couldn't stop his music: {e.Message}"); }
        }

        /// <summary>0.9.264: the room's own music and snapshot again (his music didn't stop, and went on into Dirtmouth).</summary>
        private static void RoomMusic()
        {
            StopMusic("he fell");
            try
            {
                object sm = GameManager.instance.sm;
                if (sm == null) return;
                MusicCue cue = sm.GetType().GetField("musicCue")?.GetValue(sm) as MusicCue;
                var snap = sm.GetType().GetField("musicSnapshot")?.GetValue(sm) as UnityEngine.Audio.AudioMixerSnapshot;
                if (cue != null) GameManager.instance.AudioManager.ApplyMusicCue(cue, 0f, 2f, false);
                if (snap != null) snap.TransitionTo(2f);
                BorrowedLightMod.Instance.Log($"Shell in a Cell: the room's own music back ({cue?.name ?? "no cue"}, snapshot {snap?.name ?? "none"})");
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Shell in a Cell: couldn't put the room's music back: {e.Message}"); }
        }

        /// <summary>He's beaten: gone (his death and the endings are piece 4), the gates open, the token lies mid-floor.</summary>
        private static IEnumerator Fallen(Scene s, GameObject token, float mid, float floor)
        {
            HollowKnightBoss.Watch watch = boss != null ? boss.GetComponent<HollowKnightBoss.Watch>() : null;
            bool careless = watch != null && watch.WasHeld;   // 0.9.269: Hornet held him, and he was killed anyway
            // 0.9.279 (user): a different word from her if the Knight couldn't have used the Plancha anyway.
            bool spent = !Blessings.PalePlancha.Owned || PlayerData.instance == null || PlayerData.instance.healthBlue < Mathf.Max(1, BorrowedLightMod.GS.PlanchaMasks);
            BorrowedLightMod.Instance.Log("Shell in a Cell: the Hollow Knight falls (no save flag set). " +
                $"His states: {(watch != null ? watch.Summary() : "not counted")}");
            if (watch != null) watch.Done = true;
            // 0.9.280 (user): beaten without Hornet, he's stunned a moment (with the orange burst), then blinks
            // out as in his teleport (the move where his mask turns black, "Tele Out").
            if (!careless && boss != null && BorrowedLightMod.GS.ShellCellBlinkDeath) yield return StunThenBlink(boss);
            else yield return new WaitForSeconds(careless ? 0.15f : 0.4f);
            // 0.9.279 (user): killed though Hornet held him, he bursts: the infected orange and its gore, as the
            // knockout's burst, instead of just going. Where Hornet is (lying wounded, or still on him) is read first.
            Vector3? hornetAt = null;
            GameObject wound = null;
            if (careless && boss != null)
            {
                wound = ActiveNamed(s, boss, "Hornet Wound");
                Renderer wr = wound != null ? wound.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.enabled && !(r is ParticleSystemRenderer)) : null;
                if (wr != null) hornetAt = wr.bounds.center;
                else if (boss.transform.Find("Hornet Hold") is Transform hold) hornetAt = hold.position;
                string burst = InfectedBurst(boss);
                BorrowedLightMod.Instance.Log($"Shell in a Cell: he bursts ({burst}); Hornet {(wr != null ? $"lies wounded at {wr.bounds.center.x:0.0}" : hornetAt.HasValue ? "was on him" : "not found")}");
            }
            if (boss != null) { boss.SetActive(false); Object.Destroy(boss, 1f); }
            WallsDown();
            RoomMusic();
            Crowd(s, "CROWD CHEER");
            Gates(s, "GATE OPEN");
            if (token != null)
            {
                token.transform.position = new Vector3(mid, floor + 1.2f, token.transform.position.z);
                token.SetActive(true);
            }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: the token lies at {mid:0.0}, {floor + 1.2f:0.0}{(token == null ? " (it wasn't found, so it stayed where it was)" : "")}");
            if (careless)
            {
                // 0.9.269 (the design): killed though Hornet held him: she chides the Knight, a hint of a better way.
                BorrowedLightMod.Instance.Log($"Shell in a Cell: killed after Hornet held him{(watch.BrokeFree ? " (he'd broken free)" : "")}: Hornet chides the Knight{(spent ? " (no lifeblood left for the Plancha)" : "")}");
                // 0.9.279 (user): she gets back up, wounded and hunched (her boss self's "Wounded", as at the end
                // of her fights), says her piece, then leaves as she does after them: needle thrown, pulled away.
                GameObject h = WoundedHornet(hornetAt ?? HeroController.instance.transform.position, wound);
                yield return new WaitForSeconds(h != null ? 1.6f : 1.5f);
                bool done = false;
                string line = spent ? BorrowedLightMod.GS.ShellCellHornetSpentLine : BorrowedLightMod.GS.ShellCellHornetCarelessLine;
                yield return HornetSays(line, h != null ? h.transform.position : HeroController.instance.transform.position, () => done = true);
                for (float t = 0f; !done && t < 60f; t += Time.deltaTime) yield return null;
                if (h != null) yield return HornetLeaves(h);
            }
        }

        /// <summary>
        /// 0.9.280: his death without Hornet: his machines stopped, he drops into his own stun pose on the floor
        /// as the orange bursts from him, holds it ShellCellBlinkDelay, then plays his "Tele Out" (the blink, his
        /// mask going black) with its sound, and is gone.
        /// </summary>
        private static IEnumerator StunThenBlink(GameObject hk)
        {
            PlayMakerFSM control = hk.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control");
            string stun = DownClip(hk, control);
            AudioClip blinkSound = null;
            FsmState tele = control?.FsmStates.FirstOrDefault(st => st.Name == "Tele Out");
            if (tele != null)
                foreach (FsmStateAction a in tele.Actions)
                {
                    object v = a.GetType().GetField("audioClip")?.GetValue(a);
                    AudioClip c = v is FsmObject fo ? fo.Value as AudioClip : v as AudioClip;
                    if (c != null) { blinkSound = c; break; }
                }
            foreach (PlayMakerFSM f in hk.GetComponentsInChildren<PlayMakerFSM>(true)) f.enabled = false;
            Rigidbody2D rb = hk.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
            hk.transform.position = new Vector3(hk.transform.position.x, arenaFloor + HollowKnightBoss.PivotAboveFloor, hk.transform.position.z);
            tk2dSpriteAnimator anim = hk.GetComponent<tk2dSpriteAnimator>();
            if (anim != null && stun != null) anim.Play(stun);
            string burst = InfectedBurst(hk);
            yield return new WaitForSeconds(Mathf.Max(0f, BorrowedLightMod.GS.ShellCellBlinkDelay));
            tk2dSpriteAnimationClip blink = anim?.Library?.GetClipByName("Tele Out");
            float len = 0f;
            if (hk != null && anim != null && blink != null) { anim.Play(blink); len = blink.frames.Length / Mathf.Max(1f, blink.fps); }
            if (blinkSound != null) Sfx.Play(blinkSound);
            BorrowedLightMod.Instance.Log($"Shell in a Cell: he's stunned (\"{stun ?? "no stun clip"}\"; {burst}), then blinks out (\"{(blink != null ? blink.name : "no Tele Out clip")}\", {len:0.00}s; sound {blinkSound?.name ?? "none"})");
            yield return new WaitForSeconds(len);
        }

        /// <summary>An active object of this name in the scene, or under the given object.</summary>
        private static GameObject ActiveNamed(Scene s, GameObject under, string name)
        {
            Transform t = under != null ? under.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == name && x.gameObject.activeInHierarchy) : null;
            if (t != null) return t.gameObject;
            if (!s.IsValid()) return null;
            return s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).FirstOrDefault(x => x.name == name && x.gameObject.activeInHierarchy)?.gameObject;
        }

        private static tk2dSpriteAnimation templeHornetLib;

        /// <summary>
        /// 0.9.279: Hornet getting up wounded where she lay (or where she held him): the temple's Hornet with her
        /// boss self's pictures, "Wounded" (up off the floor, then hunched and panting), facing the Knight, her
        /// feet on the floor. The lying Hornet of his own pieces is put away.
        /// </summary>
        private static GameObject WoundedHornet(Vector3 at, GameObject wound)
        {
            if (HollowKnightBoss.HornetNpc == null) return null;
            GameObject h = Object.Instantiate(HollowKnightBoss.HornetNpc);
            h.name = "BorrowedLight Hornet (wounded)";
            foreach (PlayMakerFSM f in h.GetComponentsInChildren<PlayMakerFSM>(true)) f.enabled = false;
            foreach (Collider2D c in h.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
            foreach (Transform t in h.GetComponentsInChildren<Transform>(true))
                if (t != h.transform && t.name.Contains("Prompt")) t.gameObject.SetActive(false);
            foreach (tk2dSpriteAnimator an in h.GetComponentsInChildren<tk2dSpriteAnimator>(true)) an.playAutomatically = false;
            float knightX = HeroController.instance != null ? HeroController.instance.transform.position.x : at.x;
            h.transform.position = new Vector3(at.x, arenaFloor + 2f, at.z);
            Vector3 sc = h.transform.localScale;
            h.transform.localScale = new Vector3(knightX > at.x ? -Mathf.Abs(sc.x) : Mathf.Abs(sc.x), sc.y, sc.z);   // her pictures face left
            h.SetActive(true);
            tk2dSpriteAnimator a = h.GetComponentInChildren<tk2dSpriteAnimator>();
            if (a != null) templeHornetLib = a.Library;
            tk2dSpriteAnimationClip w = HollowKnightBoss.HornetBossLib?.GetClipByName("Wounded");
            Renderer r = h.GetComponentsInChildren<Renderer>().FirstOrDefault(x => !(x is ParticleSystemRenderer));
            string how;
            if (a != null && w != null)
            {
                a.Library = HollowKnightBoss.HornetBossLib;
                a.Play(w);
                a.SetFrame(Mathf.Min(4, w.frames.Length - 1));   // her feet measured on a standing frame
                if (r != null) h.transform.position += new Vector3(0f, arenaFloor - r.bounds.min.y, 0f);
                a.Play(w);
                how = $"Wounded ({w.frames.Length} frames)";
            }
            else
            {
                if (a?.Library?.GetClipByName("Idle") != null) a.Play("Idle");
                if (r != null) h.transform.position += new Vector3(0f, arenaFloor - r.bounds.min.y, 0f);
                how = "Idle (her boss pictures weren't kept)";
            }
            if (wound != null) wound.SetActive(false);
            Renderer knight = HeroController.instance != null ? HeroController.instance.GetComponent<Renderer>() : null;
            if (knight != null) h.AddComponent<DrawnLikeKnight>().knight = knight;
            BorrowedLightMod.Instance.Log($"Shell in a Cell: Hornet gets up, {how}, at {h.transform.position.x:0.0}{(wound != null ? "; his lying Hornet put away" : "")}{(r != null ? $"; {r.bounds.size.y:0.00} tall" : "")}");
            return h;
        }

        /// <summary>
        /// 0.9.279 (user): Hornet leaves as she does after her fights and in the temple: her needle thrown to the
        /// side away from the Knight on its thread (the temple Hornet's "Throw Side Start", "Throw Side"), then
        /// pulled after it ("Harpoon Side"), out of sight.
        /// </summary>
        private static IEnumerator HornetLeaves(GameObject h)
        {
            tk2dSpriteAnimator a = h != null ? h.GetComponentInChildren<tk2dSpriteAnimator>() : null;
            if (a == null) { if (h != null) Object.Destroy(h); yield break; }
            if (templeHornetLib != null) a.Library = templeHornetLib;
            float knightX = HeroController.instance != null ? HeroController.instance.transform.position.x : h.transform.position.x;
            float dir = h.transform.position.x >= knightX ? 1f : -1f;   // away from the Knight
            Vector3 sc = h.transform.localScale;
            h.transform.localScale = new Vector3(dir > 0f ? -Mathf.Abs(sc.x) : Mathf.Abs(sc.x), sc.y, sc.z);
            System.Func<string, float> play = n =>
            {
                tk2dSpriteAnimationClip c = a.Library?.GetClipByName(n);
                if (c == null) return 0f;
                a.Play(c);
                return c.frames.Length / Mathf.Max(1f, c.fps);
            };
            var clips = Resources.FindObjectsOfTypeAll<AudioClip>().Where(c => c != null && c.name.ToLower().Contains("hornet")).ToList();
            AudioClip throwSound = clips.FirstOrDefault(c => c.name.Contains("needle_thow") || c.name.Contains("needle_throw"));
            AudioClip zipSound = clips.FirstOrDefault(c => c.name.ToLower().Contains("harpoon") || c.name.ToLower().Contains("thread") || c.name.ToLower().Contains("leave"));
            float t0 = play("Throw Side Start");
            yield return new WaitForSeconds(t0 > 0f ? t0 : 0.15f);
            play("Throw Side");
            if (throwSound != null) Sfx.Play(throwSound);
            // The thread, from her to where the needle flew.
            var thread = new GameObject("Thread").AddComponent<LineRenderer>();
            thread.transform.SetParent(h.transform, true);
            thread.material = new Material(Shader.Find("Sprites/Default"));
            thread.startColor = thread.endColor = new Color(1f, 1f, 1f, 0.9f);
            thread.startWidth = thread.endWidth = 0.05f;
            thread.positionCount = 2;
            Renderer knight = HeroController.instance != null ? HeroController.instance.GetComponent<Renderer>() : null;
            if (knight != null) { thread.sortingLayerID = knight.sortingLayerID; thread.sortingOrder = knight.sortingOrder - 1; }
            Vector3 hand = h.transform.position + new Vector3(0f, 0.3f, 0f);
            Vector3 needleTo = hand + new Vector3(dir * 30f, 6f, 0f);
            float fly = 0.25f;
            for (float t = 0f; t < fly && h != null; t += Time.deltaTime)
            {
                hand = h.transform.position + new Vector3(0f, 0.3f, 0f);
                thread.SetPosition(0, hand);
                thread.SetPosition(1, Vector3.Lerp(hand, needleTo, t / fly));
                yield return null;
            }
            if (h == null) yield break;
            play("Harpoon Side");
            if (zipSound != null) Sfx.Play(zipSound);
            Vector3 from = h.transform.position;
            for (float t = 0f; t < 1.2f && h != null; t += Time.deltaTime)
            {
                h.transform.position = Vector3.MoveTowards(h.transform.position, needleTo, 38f * Time.deltaTime);
                thread.SetPosition(0, h.transform.position + new Vector3(0f, 0.3f, 0f));
                thread.SetPosition(1, needleTo);
                yield return null;
            }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: Hornet leaves, pulled away {(dir > 0f ? "right" : "left")} (sounds: throw {throwSound?.name ?? "none"}, pull {zipSound?.name ?? "none"}; her clips with her name: {string.Join(", ", clips.Select(c => c.name).Distinct().Take(30).ToArray())})");
            if (h != null) Object.Destroy(h);
        }

        /// <summary>An event to the arena's two gates' machines (GATE CLOSE / GATE OPEN, as the Colosseum Manager sends).</summary>
        private static void Gates(Scene s, string ev)
        {
            var said = new List<string>();
            foreach (string name in new[] { "Colosseum Gate", "Colosseum Gate (1)" })
            {
                GameObject g = Find(s, name);
                if (g == null) continue;
                foreach (PlayMakerFSM f in g.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    string was = f.ActiveStateName;
                    f.SendEvent(ev);
                    said.Add($"{name}/{f.FsmName} {was} -> {f.ActiveStateName}");
                }
            }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: {ev} to the gates: {(said.Count == 0 ? "no gate machines found" : string.Join(", ", said))}");
        }

        /// <summary>An event to the crowd (CROWD CHEER / CROWD IDLE / CROWD STILL), as the Colosseum Manager sends.</summary>
        private static float lastCheer = -10f;

        private static void Crowd(Scene s, string ev)
        {
            // 0.9.279: not after the arena is gone (a death mid-wave threw here), and one cheer at a time
            // (the user heard a double cheer as the gates closed and the first wave came straight after).
            if (!s.IsValid() || !s.isLoaded) return;
            if (ev == "CROWD CHEER")
            {
                if (Time.unscaledTime - lastCheer < 1.5f) { BorrowedLightMod.Instance.Log("Shell in a Cell: a second cheer at once left out"); return; }
                lastCheer = Time.unscaledTime;
            }
            int n = 0;
            foreach (GameObject root in s.GetRootGameObjects())
                foreach (PlayMakerFSM f in root.GetComponentsInChildren<PlayMakerFSM>(true))
                    if (f.gameObject.name.StartsWith("Colosseum Crowd NPC") || f.gameObject.name == "Crowd Audio") { f.SendEvent(ev); n++; }
            BorrowedLightMod.Instance.Log($"Shell in a Cell: {ev} to {n} crowd machine(s)");
        }
    }
}
