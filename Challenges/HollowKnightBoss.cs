using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using UnityEngine;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The Hollow Knight for Shell in a Cell (0.9.263, piece 2). Loaded with the mod from
    /// Room_Final_Boss_Core's "Boss Control" (its child "Hollow Knight Boss" is the fighter; the
    /// chained "Imprisoned Knight" intro is left behind), copied into the Bronze arena and moved onto
    /// its floor:
    /// - Control's position variables are set for the new arena: Left X / Right X to the arena's
    ///   walls (less the margin they had in his own room), the other X and Y ones shifted by the
    ///   difference between the two arenas' middles and floors.
    /// - Typed-in coordinates in his machines (read at run time: the room file doesn't show them) are
    ///   shifted the same way: a SetPosition's world x/y, and any number compared with or stored in
    ///   one of those position variables (FloatCompare, FloatInRange, FloatClamp, SetFloatValue,
    ///   RandomFloat). Every change is logged.
    /// - Phase Control's "Die" is emptied (it set killedHollowKnight, the kill count and the story
    ///   record, and handed over to the corpse whose machine plays the ending) and calls Fell instead;
    ///   its phase-4 Void Heart test, which calls Hornet in, is taken out until piece 4.
    /// </summary>
    internal static class HollowKnightBoss
    {
        private const string Scene = "Room_Final_Boss_Core", Path = "Boss Control";
        // In his own room: he stands with his pivot 3.67 above the floor (his "Pt Land Dust" child),
        // at 46.58, 8.88, so that floor is at 5.21.
        public const float PivotAboveFloor = 3.67f;
        private const float HomeFloor = 8.88f - PivotAboveFloor;

        internal static GameObject BossControl, Template;
        internal static MusicCue Music;
        internal static UnityEngine.Audio.AudioMixerSnapshot MusicSnapshot;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (Scene, Path), (HornetScene, HornetPath), (HornetBossScene, HornetBossPath) };

        // 0.9.279 (user): her boss self's pictures, for standing up wounded after a careless kill ("Wounded":
        // from the floor to her hunched, panting stance, as at the end of her fights).
        private const string HornetBossScene = "GG_Hornet_1", HornetBossPath = "Boss Holder/Hornet Boss 1";
        internal static tk2dSpriteAnimation HornetBossLib;
        private static GameObject hornetBoss;

        // 0.9.271: Hornet herself, standing, for after the knockout (in his Hornet scenes she's drawn in his own
        // pictures): the temple's Hornet, the one met at the door.
        private const string HornetScene = "Room_temple", HornetPath = "Hornet Black Egg NPC";
        internal static GameObject HornetNpc;

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded == null || !preloaded.TryGetValue(Scene, out var objects) || !objects.TryGetValue(Path, out GameObject go) || go == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Hollow Knight: {Scene}/{Path} didn't load; Shell in a Cell has no boss");
                return;
            }
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.SetActive(false);
            BossControl = go;
            if (preloaded.TryGetValue(HornetScene, out var hs) && hs.TryGetValue(HornetPath, out GameObject hn) && hn != null)
            {
                UnityEngine.Object.DontDestroyOnLoad(hn);
                hn.SetActive(false);
                HornetNpc = hn;
                tk2dSpriteAnimator ha = hn.GetComponent<tk2dSpriteAnimator>();
                BorrowedLightMod.Instance.Log($"Hollow Knight: Hornet kept from {HornetScene}/{HornetPath} (clips: {(ha?.Library != null ? string.Join(", ", ha.Library.clips.Where(c => c != null).Select(c => c.name).ToArray()) : "no animator")})");
            }
            else BorrowedLightMod.Instance.LogWarn($"Hollow Knight: {HornetScene}/{HornetPath} didn't load; after a knockout she stays in his pictures");
            if (preloaded.TryGetValue(HornetBossScene, out var hb) && hb.TryGetValue(HornetBossPath, out GameObject hbo) && hbo != null)
            {
                UnityEngine.Object.DontDestroyOnLoad(hbo);
                hbo.SetActive(false);
                hornetBoss = hbo;
                HornetBossLib = hbo.GetComponentInChildren<tk2dSpriteAnimator>(true)?.Library;
                BorrowedLightMod.Instance.Log($"Hollow Knight: Hornet's boss pictures kept from {HornetBossScene}/{HornetBossPath} ({HornetBossLib?.name ?? "no library"}; Wounded {(HornetBossLib?.GetClipByName("Wounded") != null ? "found" : "missing")})");
            }
            else BorrowedLightMod.Instance.LogWarn($"Hollow Knight: {HornetBossScene}/{HornetBossPath} didn't load; Hornet won't stand up wounded");
            Template = go.transform.Find("Hollow Knight Boss")?.gameObject;
            try
            {
                var values = Blessings.ShadeAllyBody.FsmValues(go).ToList();
                var cue = values.FirstOrDefault(v => v.value is MusicCue c && c != null);
                Music = cue.value as MusicCue;
                // 0.9.267: his music's clips loaded now, so it starts from its beginning when he appears.
                foreach (AudioClip c in Clips(Music)) if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
                // 0.9.264: the snapshot Battle Start moves to with it (the music came in only late in 0.9.263,
                // when his Phase Control changed snapshot): from the same state, else any of his.
                MusicSnapshot = values.Where(v => v.state == cue.state).Select(v => v.value).OfType<UnityEngine.Audio.AudioMixerSnapshot>().FirstOrDefault(x => x != null)
                    ?? values.Select(v => v.value).OfType<UnityEngine.Audio.AudioMixerSnapshot>().FirstOrDefault(x => x != null);
                BorrowedLightMod.Instance.Scout($"Hollow Knight: Battle Start's snapshots: {string.Join(", ", values.Where(v => v.value is UnityEngine.Audio.AudioMixerSnapshot).Select(v => $"{v.state}: {((UnityEngine.Object)v.value).name}").Distinct().ToArray())}; with the music: {MusicSnapshot?.name ?? "none"}");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Hollow Knight: couldn't read Battle Start's music: {e.Message}"); }
            string fsms = Template == null ? "none" : string.Join("; ", Template.GetComponentsInChildren<PlayMakerFSM>(true)
                .Select(f => $"{(f.gameObject == Template ? "" : f.gameObject.name + "/")}{f.FsmName} ({f.FsmStates.Length} states)"));
            HealthManager hm = Template?.GetComponent<HealthManager>();
            BorrowedLightMod.Instance.Log($"Hollow Knight: kept from {Scene}/{Path}: the fighter {(Template != null ? "found" : "NOT found")}" +
                $" (hp {(hm != null ? hm.hp.ToString() : "?")}; machines {fsms}); Battle Start's music {Music?.name ?? "not found"}");
        }

        // 0.9.264: not "Jump X": the 0.9.263 log showed it's a jump's distance (clamped -40..40, aimed within
        // ±2.5), not a place; shifting it broke his jumps.
        private static readonly string[] XVars = { "Hero X", "Left X", "Right X", "PlumeL X", "PlumeR X", "Self X", "Tele X" };
        private static readonly string[] YVars = { "Hero Y", "Self Y", "Plume Y", "PuppetSlam Y", "Stun Land Y" };
        // Variables whose starting value is a place in his room (the rest are worked out as he fights).
        private static readonly string[] FixedPlaces = { "Plume Y", "PuppetSlam Y", "Stun Land Y" };

        /// <summary>0 not a position, 1 x, 2 y: by the variable's name.</summary>
        private static int Axis(FsmFloat f)
        {
            if (f == null || !f.UseVariable || string.IsNullOrEmpty(f.Name)) return 0;
            if (XVars.Contains(f.Name)) return 1;
            if (YVars.Contains(f.Name)) return 2;
            return 0;
        }

        /// <summary>The copy, in the arena and switched on: his fight starts by itself.</summary>
        /// <param name="left">The arena's inner left wall.</param><param name="right">Its inner right wall.</param>
        /// <param name="floor">Its floor.</param><param name="x">Where he stands.</param>
        /// <param name="hornet">0.9.269 (piece 4): with the mask, Hornet steps in at his last phase and holds him.</param>
        public static GameObject Spawn(float left, float right, float floor, float x, Action fell, bool hornet = false)
        {
            if (Template == null) return null;
            // Copied switched off, so nothing of his starts before he's moved and his machines are changed.
            bool wasOn = Template.activeSelf;
            Template.SetActive(false);
            GameObject hk = UnityEngine.Object.Instantiate(Template);
            Template.SetActive(wasOn);
            hk.name = "Hollow Knight Boss";
            hk.transform.SetParent(null);
            hk.transform.position = new Vector3(x, floor + PivotAboveFloor, Template.transform.position.z);
            var log = new List<string>();

            PlayMakerFSM control = hk.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control");
            float dx = 0f, dy = floor - HomeFloor;
            if (control != null)
            {
                FsmFloat lx = control.FsmVariables.FindFsmFloat("Left X"), rx = control.FsmVariables.FindFsmFloat("Right X");
                float l0 = lx?.Value ?? 25f, r0 = rx?.Value ?? 68f;
                dx = (left + right) / 2f - (l0 + r0) / 2f;
                // The margin from his own room's walls (about 22 and 69 there) is kept, as far as the arena allows.
                float half = Mathf.Min((r0 - l0) / 2f, (right - left) / 2f - 1.5f);
                float mid = (left + right) / 2f;
                if (lx != null) lx.Value = mid - half;
                if (rx != null) rx.Value = mid + half;
                log.Add($"Left X {l0:0.##} -> {lx?.Value:0.##}, Right X {r0:0.##} -> {rx?.Value:0.##}");
                foreach (FsmFloat f in control.FsmVariables.FloatVariables)
                {
                    if (!FixedPlaces.Contains(f.Name)) continue;
                    float was = f.Value;
                    f.Value += dy;
                    // 0.9.267: his stun ends (Stun Air -> Stun Fall) only once he's below Stun Land Y; lying on
                    // the Bronze arena's floor he rested at 8.9 against 8.79 and never got up. It's set from
                    // the floor here, with room to spare: 3.79 above it at home, half a unit more here.
                    if (f.Name == "Stun Land Y") f.Value = Mathf.Max(f.Value, floor + (was - HomeFloor) + 0.5f);
                    log.Add($"{f.Name} {was:0.##} -> {f.Value:0.##}");
                }
            }
            int moved = 0;
            foreach (PlayMakerFSM fsm in hk.GetComponentsInChildren<PlayMakerFSM>(true))
                moved += Remap(fsm, dx, dy, log);

            PlayMakerFSM phase = hk.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Phase Control");
            if (phase != null)
            {
                FsmState die = phase.GetState("Die");
                if (die != null)
                {
                    die.Actions = new FsmStateAction[0];
                    die.AddLastAction(new Lambda(() => fell?.Invoke()));
                }
                // Set Phase 4 tests gotShadeCharm (Void Heart): true -> HORNET READY -> Waiting for Hornet Scene.
                // 0.9.269: with the mask the test is replaced by that event, so Hornet always comes; without, it's
                // taken out and he fights on to the end alone.
                FsmState p4 = phase.GetState("Set Phase 4");
                if (p4 != null)
                {
                    var acts = p4.Actions.ToList();
                    int i = acts.FindIndex(a => a is HutongGames.PlayMaker.Actions.PlayerDataBoolTest);
                    if (i >= 0)
                    {
                        PlayMakerFSM pc = phase;
                        if (hornet) acts[i] = new Lambda(() => pc.Fsm.Event(FsmEvent.GetFsmEvent("HORNET READY")));
                        else acts.RemoveAt(i);
                    }
                    p4.Actions = acts.ToArray();
                }
                log.Add($"Phase Control: Die {(die != null ? "emptied (no killedHollowKnight, no ending)" : "NOT found")}, Set Phase 4 {(p4 == null ? "NOT found" : hornet ? "always calls Hornet (the mask is worn)" : "without its Void Heart test (no mask, no Hornet)")}");
            }
            // 0.9.270: the second Void Heart test, the one that actually brings Hornet: after his last phase's roar,
            // Control's "Long Roar End" tests gotShadeCharm (true -> HORNET START -> H Stab Antic; else FINISHED ->
            // Stun Fall). 0.9.269 only changed Phase Control's, so she never came. With the mask it raises HORNET
            // START; without, the test goes and he carries on alone (Void Heart or not).
            FsmState roarEnd = control?.GetState("Long Roar End");
            if (roarEnd != null)
            {
                var acts = roarEnd.Actions.ToList();
                int i = acts.FindIndex(a => a is HutongGames.PlayMaker.Actions.PlayerDataBoolTest);
                if (i >= 0)
                {
                    PlayMakerFSM c = control;
                    if (hornet) acts[i] = new Lambda(() => c.Fsm.Event(FsmEvent.GetFsmEvent("HORNET START")));
                    else acts.RemoveAt(i);
                    roarEnd.Actions = acts.ToArray();
                }
                log.Add($"Control: Long Roar End {(i < 0 ? "had no Void Heart test" : hornet ? "always brings Hornet" : "without its Void Heart test")}");
            }
            {
            }

            Watch watch = hk.AddComponent<Watch>();
            watch.Control = control;
            current = watch;
            watch.Phase = phase;
            if (hornet && control != null) HornetsWay(hk, control, phase, log);
            // 0.9.267: every state he enters is counted the moment he enters it, re-entries included. The
            // watch used to look once a frame, so a state that loops back to itself the same frame (his
            // chest shot: Chest Shot -> Chest Shot Loop -> Chest Shot) looked like one state held 5 s: he
            // was "freed" mid-attack and the attack's orange burst stayed on him.
            if (control != null)
                foreach (FsmState st in control.FsmStates)
                {
                    string name = st.Name;
                    st.Actions = new FsmStateAction[] { new Lambda(() => watch.Entered(name)) }.Concat(st.Actions ?? new FsmStateAction[0]).ToArray();
                }
            hk.SetActive(true);
            HealthManager hm = hk.GetComponent<HealthManager>();
            BorrowedLightMod.Instance.Scout($"Hollow Knight: in the arena at {x:0.0}, {floor + PivotAboveFloor:0.0} (walls {left:0.0} to {right:0.0}, floor {floor:0.0}; " +
                $"moved by {dx:0.##}, {dy:0.##}; hp {(hm != null ? hm.hp.ToString() : "?")}); {moved} typed-in coordinate(s) moved:\n    " + string.Join("\n    ", log));
            return hk;
        }

        /// <summary>
        /// 0.9.264: keeps count of the states his Control machine goes through (logged when he falls, to
        /// see how much of his moveset he used), and frees him if he stays in one state too long: in
        /// 0.9.263 he froze mid-dash against the arena's gate (not terrain, so his dash never "hit a
        /// wall"). Waiting, stunned, idling and Hornet's states aren't counted as stuck.
        /// </summary>
        internal sealed class Watch : MonoBehaviour
        {
            public PlayMakerFSM Control;
            public PlayMakerFSM Phase;
            private float waitingForHornet;
            private int hornetNudges;
            public readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
            private string state;
            private float since;
            private int freed;

            // 0.9.266: waiting, idling and stunned states get longer (12 s), but none is left forever: in 0.9.265
            // he stuck in a state the watch let be. Hornet's and the dream's are his endings' (not used yet).
            // 0.9.269: Hornet's scene ("H …" states) gets the longer limit; held in her threads (H Collapsed,
            // H Timer Decrement) he's never "stuck": that's the moment for the Plancha.
            private static bool MayLinger(string s) =>
                s.Contains("Idle") || s.Contains("Stun") || s.Contains("Wait") || s.Contains("Init") || s.StartsWith("H ");
            private static bool Never(string s) => s.Contains("Hornet") || s.Contains("Dream") || s == "H Collapsed" || s == "H Timer Decrement";

            /// <summary>Held in Hornet's threads right now.</summary>
            public bool HeldNow => state == "H Collapsed" || state == "H Timer Decrement";
            /// <summary>Hornet held him at some point this fight.</summary>
            public bool WasHeld;
            /// <summary>He broke out of her hold (H StunOut).</summary>
            public bool BrokeFree;
            /// <summary>Knocked out: the watch stands down.</summary>
            public bool Done;

            private float still;

            /// <summary>Called by the first action of every state of his Control, as he enters it.</summary>
            public void Entered(string name)
            {
                state = name;
                since = 0f;
                still = 0f;
                Seen[name] = Seen.TryGetValue(name, out int n) ? n + 1 : 1;
                if (name.StartsWith("H ") || name.StartsWith("HORNET"))
                    BorrowedLightMod.Instance.Log($"Hollow Knight: Hornet's scene: {name} at {transform.position.x:0.0}, {transform.position.y:0.0}" + HornetWhere());
                if (name == "H Collapsed" && !WasHeld)
                {
                    WasHeld = true;
                    BorrowedLightMod.Instance.Log("Hollow Knight: held in Hornet's threads: the moment for the Pale Plancha");
                    try { OnHeld?.Invoke(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Hollow Knight: the hold's start: {e.Message}"); }
                }
                if (name == "H StunOut")
                {
                    BrokeFree = true;
                    BorrowedLightMod.Instance.Log("Hollow Knight: broke out of Hornet's hold");
                    try { OnBrokeFree?.Invoke(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Hollow Knight: the hold's end: {e.Message}"); }
                }
            }

            // Where a held state is let go to: its own way out where it has one (the attack's effects are put
            // away and his gravity given back there), else Idle.
            private static readonly Dictionary<string, string> WayOut = new Dictionary<string, string>
            {
                { "Chest Shot", "ChestShot Pause" }, { "Chest Shot Loop", "ChestShot Pause" }, { "ChestShot Rise", "ChestShot Pause" },
                { "Stun Air", "Stun Fall" }, { "Stun Start", "Stun Fall" },
            };

            private string HornetWhere()
            {
                var parts = new List<string>();
                foreach (string n in new[] { "Hornet Dash", "Hornet Hold", "Hornet Thread" })
                {
                    Transform t = transform.Find(n);
                    if (t != null && t.gameObject.activeSelf) parts.Add($"{n} at {t.position.x:0.0}, {t.position.y:0.0}");
                }
                return parts.Count > 0 ? " (" + string.Join("; ", parts.ToArray()) + ")" : "";
            }

            private void Update()
            {
                if (Control == null || Done) return;
                string now = Control.ActiveStateName ?? "";
                // 0.9.269: his Phase Control waits for Hornet's scene at the last phase; if her scene never starts
                // (whatever started it in his own room isn't here), he could never die. Nudged: HORNET START to
                // his Control after 20 s (only between moves, in an Idle state), and if still nothing, HORNET
                // CANCELLED after 40 (he fights on alone).
                if (Phase != null && Phase.ActiveStateName == "Waiting for Hornet Scene" && !WasHeld && !now.StartsWith("H "))
                {
                    waitingForHornet += Time.deltaTime;
                    // 0.9.270: HORNET START isn't a global event (0.9.269's nudge did nothing); she comes from Long
                    // Roar End now, so only the way out is kept: cancelled after 30 s.
                    if (waitingForHornet > 30f && hornetNudges < 2)
                    {
                        hornetNudges = 2;
                        Phase.SendEvent("HORNET CANCELLED");
                        BorrowedLightMod.Instance.LogWarn($"Hollow Knight: Hornet's scene never started; HORNET CANCELLED (Phase Control now {Phase.ActiveStateName}): he fights on alone");
                    }
                }
                else waitingForHornet = 0f;
                if (now != state) { state = now; since = 0f; still = 0f; }   // a way in the entry count missed
                since += Time.deltaTime;
                Rigidbody2D rb = GetComponent<Rigidbody2D>();
                // Lying still in Stun Air is landed, whatever Stun Land Y says: on to Stun Fall (his own way up).
                if (now == "Stun Air" && rb != null)
                {
                    still = rb.velocity.sqrMagnitude < 0.01f ? still + Time.deltaTime : 0f;
                    if (still > 0.4f && Control.FsmStates.Any(x => x.Name == "Stun Fall"))
                    {
                        BorrowedLightMod.Instance.Log($"Hollow Knight: lying still in Stun Air at y {transform.position.y:0.00}; on to Stun Fall");
                        still = 0f;
                        Control.SetState("Stun Fall");
                        return;
                    }
                }
                float limit = Mathf.Max(2f, BorrowedLightMod.GS.ShellCellStuckSeconds) * (MayLinger(now) ? 2.4f : 1f);
                if (since < limit || Never(now)) return;
                freed++;
                string to = WayOut.TryGetValue(now, out string w) && Control.FsmStates.Any(x => x.Name == w) ? w
                    : Control.FsmStates.Any(x => x.Name == "Idle Stance") ? "Idle Stance" : "Idle";
                BorrowedLightMod.Instance.LogWarn($"Hollow Knight: stuck {since:0.0} s in \"{now}\" at {transform.position.x:0.0}, {transform.position.y:0.0} " +
                    $"(velocity {(rb != null ? rb.velocity.ToString() : "?")}); sent on to {to} ({freed} time(s) so far)");
                since = 0f;
                if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = false; }
                if (!WayOut.ContainsKey(now)) Tidy(rb);
                Control.SetState(to);
            }

            /// <summary>Freed into Idle: his attacks' bursts put away, and his gravity back if a move took it.</summary>
            private void Tidy(Rigidbody2D rb)
            {
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                    if (t != transform && t.name.StartsWith("Burst ") && t.gameObject.activeSelf) t.gameObject.SetActive(false);
                FsmFloat g = Control.FsmVariables.FindFsmFloat("Gravity Scale");
                if (rb != null && rb.gravityScale < 0.01f) rb.gravityScale = g != null && g.Value > 0.01f ? g.Value : 1f;
            }

            public string Summary() =>
                string.Join(", ", Seen.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}").ToArray()) + (freed > 0 ? $"; freed {freed} time(s)" : "");
        }

        private static Watch current;

        /// <summary>Shell in a Cell's Hollow Knight while he's held in Hornet's threads, else null.</summary>
        internal static GameObject HeldBoss => current != null && current.HeldNow && !current.Done ? current.gameObject : null;

        /// <summary>Called as Hornet's hold begins, and if he breaks out of it.</summary>
        internal static Action OnHeld, OnBrokeFree;

        /// <summary>
        /// 0.9.271: where the Pale Plancha strikes the held Hollow Knight: his back, ShellCellBackHeight above
        /// the floor, across the middle of his pictures (0.9.270's dive went by his small collapse collider and
        /// was only caught beside him, nearly at the floor).
        /// </summary>
        internal static bool HeldBack(out float x0, out float x1, out float y, out HealthManager hm)
        {
            x0 = x1 = y = 0f; hm = null;
            GameObject boss = HeldBoss;
            if (boss == null) return false;
            hm = boss.GetComponent<HealthManager>();
            Renderer r = boss.GetComponent<Renderer>();
            if (hm == null || r == null) return false;
            UnityEngine.Bounds b = r.bounds;
            float inset = b.size.x * 0.15f;
            x0 = b.min.x + inset; x1 = b.max.x - inset;
            y = boss.transform.position.y - PivotAboveFloor + Mathf.Max(0.3f, BorrowedLightMod.GS.ShellCellBackStrike);
            return true;
        }

        /// <summary>Held in Hornet's threads right now (a Shell in a Cell copy only).</summary>
        internal static bool IsHeld(GameObject go) => go != null && go.GetComponent<Watch>() is Watch w && w.HeldNow && !w.Done;

        /// <summary>
        /// 0.9.269: Hornet's scene kept as the game has it (H Stab Antic -> H Scene 1 -> H Thread -> H Dash To
        /// -> H Scene 2-4 -> H Collapse -> H Collapsed, held; hits there run H Timer Decrement, and enough of
        /// them H StunOut: he breaks free and fights on), but held he isn't a way into a dream: "Dream Enter"
        /// stays off and his Dream Nail reject stays on (the design: it isn't a cue to Dream Nail him). Every
        /// state of her scene is logged once, with its actions, for placing her in the arena.
        /// </summary>
        private static void HornetsWay(GameObject hk, PlayMakerFSM control, PlayMakerFSM phase, List<string> log)
        {
            FsmState collapsed = control.GetState("H Collapsed");
            if (collapsed != null)
                collapsed.AddLastAction(new Lambda(() =>
                {
                    Transform dream = hk.transform.Find("Dream Enter");
                    if (dream != null) dream.gameObject.SetActive(false);
                    // 0.9.271 (user): no dream essence leaking from his face either.
                    foreach (Transform t in hk.GetComponentsInChildren<Transform>(true))
                        if (t.name.StartsWith("Pt Dream") || t.name == "Dream Leak Audio")
                        {
                            foreach (ParticleSystem ps in t.GetComponentsInChildren<ParticleSystem>(true)) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                            AudioSource au = t.GetComponent<AudioSource>();
                            if (au != null) au.Stop();
                            t.gameObject.SetActive(false);
                        }
                    foreach (PlayMakerFSM f in hk.GetComponentsInChildren<PlayMakerFSM>(true)) f.SendEvent("DREAMNAIL REJECT ON");
                }));
            log.Add($"Hornet: her scene kept{(collapsed != null ? "; held, no way into a dream" : "; H Collapsed NOT found")}");
            if (hornetLogged) return;
            hornetLogged = true;
            var lines = new List<string>();
            foreach (FsmState st in control.FsmStates.Where(x => x.Name.StartsWith("H ")))
                lines.Add($"Control/{st.Name} -> {string.Join(", ", st.Transitions.Select(t => $"{t.EventName}: {t.ToState}").ToArray())}: " +
                    string.Join(" | ", st.Actions.Where(a => !(a is Lambda)).Select(a => Blessings.CharmScreenScout.Describe(a)).ToArray()));
            if (phase != null)
                foreach (FsmState st in phase.FsmStates.Where(x => x.Name.Contains("Hornet") || x.Name == "Set Phase 4"))
                    lines.Add($"Phase Control/{st.Name} -> {string.Join(", ", st.Transitions.Select(t => $"{t.EventName}: {t.ToState}").ToArray())}: " +
                        string.Join(" | ", st.Actions.Where(a => !(a is Lambda)).Select(a => Blessings.CharmScreenScout.Describe(a)).ToArray()));
            BorrowedLightMod.Instance.Scout("Hollow Knight: Hornet's scene, as his machines have it:\n    " + string.Join("\n    ", lines.ToArray()));
        }

        private static bool hornetLogged;

        /// <summary>The clips of a music cue's channels.</summary>
        internal static IEnumerable<AudioClip> Clips(MusicCue cue)
        {
            if (cue == null) yield break;
            FieldInfo ch = typeof(MusicCue).GetField("channelInfos", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (!(ch?.GetValue(cue) is Array infos)) yield break;
            foreach (object info in infos)
            {
                AudioClip c = info?.GetType().GetProperty("Clip")?.GetValue(info, null) as AudioClip;
                if (c != null) yield return c;
            }
        }

        private static FsmFloat F(object action, string field) =>
            action.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(action) as FsmFloat;

        /// <summary>A typed-in number (not a variable, not None) moved by d; logged.</summary>
        private static bool Shift(FsmFloat f, float d, string where, List<string> log)
        {
            if (f == null || f.UseVariable || f.IsNone || Mathf.Abs(d) < 0.001f) return false;
            float was = f.Value;
            f.Value = was + d;
            log.Add($"{where}: {was:0.##} -> {f.Value:0.##}");
            return true;
        }

        private static int Remap(PlayMakerFSM fsm, float dx, float dy, List<string> log)
        {
            int n = 0;
            string owner = fsm.FsmName;
            foreach (FsmState s in fsm.FsmStates)
                foreach (FsmStateAction a in s.Actions)
                {
                    string type = a.GetType().Name, at = $"{owner}/{s.Name}/{type}";
                    switch (type)
                    {
                        case "SetPosition":
                        {
                            object space = a.GetType().GetField("space")?.GetValue(a);
                            // 0.9.270: "Self" space on his own body is the world too (he stands at the root): H Stab
                            // Antic puts him at y 8.91 that way, his own room's height, before Hornet's scene.
                            bool own = (a.GetType().GetField("gameObject")?.GetValue(a) as FsmOwnerDefault)?.OwnerOption == OwnerDefaultOption.UseOwner
                                && fsm.gameObject.transform.parent == null;
                            if (space != null && space.ToString() != "World" && !(space.ToString() == "Self" && own)) break;
                            if (Shift(F(a, "x"), dx, at + ".x", log)) n++;
                            if (Shift(F(a, "y"), dy, at + ".y", log)) n++;
                            break;
                        }
                        case "FloatCompare":
                        {
                            FsmFloat f1 = F(a, "float1"), f2 = F(a, "float2");
                            int ax = Axis(f1);
                            if (ax != 0 && Shift(f2, ax == 1 ? dx : dy, $"{at} ({f1.Name}).float2", log)) n++;
                            ax = Axis(f2);
                            if (ax != 0 && Shift(f1, ax == 1 ? dx : dy, $"{at} ({f2.Name}).float1", log)) n++;
                            break;
                        }
                        case "FloatInRange":
                        {
                            FsmFloat v = F(a, "floatVariable");
                            int ax = Axis(v);
                            if (ax == 0) break;
                            float d = ax == 1 ? dx : dy;
                            if (Shift(F(a, "lowerValue"), d, $"{at} ({v.Name}).lowerValue", log)) n++;
                            if (Shift(F(a, "upperValue"), d, $"{at} ({v.Name}).upperValue", log)) n++;
                            break;
                        }
                        case "FloatClamp":
                        {
                            FsmFloat v = F(a, "floatVariable");
                            int ax = Axis(v);
                            if (ax == 0) break;
                            float d = ax == 1 ? dx : dy;
                            if (Shift(F(a, "minValue"), d, $"{at} ({v.Name}).minValue", log)) n++;
                            if (Shift(F(a, "maxValue"), d, $"{at} ({v.Name}).maxValue", log)) n++;
                            break;
                        }
                        case "SetFloatValue":
                        {
                            FsmFloat v = F(a, "floatVariable");
                            int ax = Axis(v);
                            if (ax != 0 && Shift(F(a, "floatValue"), ax == 1 ? dx : dy, $"{at} ({v.Name}).floatValue", log)) n++;
                            break;
                        }
                        case "RandomFloat":
                        {
                            FsmFloat v = F(a, "storeResult");
                            int ax = Axis(v);
                            if (ax == 0) break;
                            float d = ax == 1 ? dx : dy;
                            if (Shift(F(a, "min"), d, $"{at} ({v.Name}).min", log)) n++;
                            if (Shift(F(a, "max"), d, $"{at} ({v.Name}).max", log)) n++;
                            break;
                        }
                        case "iTweenMoveTo":
                        {
                            FsmGameObject toward = a.GetType().GetField("transformPosition")?.GetValue(a) as FsmGameObject;
                            FsmVector3 v = a.GetType().GetField("vectorPosition")?.GetValue(a) as FsmVector3;
                            object space = a.GetType().GetField("space")?.GetValue(a);
                            if ((toward == null || toward.Value == null) && v != null && !v.UseVariable && !v.IsNone && (space == null || space.ToString() == "World"))
                            {
                                Vector3 was = v.Value;
                                v.Value = was + new Vector3(dx, dy, 0f);
                                log.Add($"{at}.vectorPosition: {was} -> {v.Value}");
                                n++;
                            }
                            break;
                        }
                    }
                }
            return n;
        }
    }
}
