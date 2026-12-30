using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Heavy Carapace (0.9.132), the Shell's own tithe: each lifeblood mask on the HUD weighs the
    /// Knight down. Banked lifeblood counts only once a bench has put it back on the bar, and a
    /// lifeseed in hand is off the bar, so spending lifeblood (grenades, bursts) lightens the load.
    ///
    /// - **Running** (and air control, which runs off the same speed; Sprintmaster's and Dashmaster's
    ///   speeds too): past the first <see cref="GlobalSettings.CarapaceFreeMasks"/> masks,
    ///   <see cref="GlobalSettings.CarapaceSlowPerMask"/> slower a mask, up to <see cref="GlobalSettings.CarapaceSlowMax"/>.
    /// - **Jumping**: off since 0.9.247 (<see cref="GlobalSettings.CarapaceJumpLowers"/>; the user:
    ///   keep the jump until room logic allows for the load). On, the take-off speed, a little (<see cref="GlobalSettings.CarapaceJumpPerMask"/>,
    ///   up to <see cref="GlobalSettings.CarapaceJumpMax"/>): kept small, since a loop's rooms
    ///   were never built for a lower jump.
    /// - **Legs** (0.9.133): the Knight's run, walk and sprint animations play slower by the
    ///   run's share, so the steps seen match the pace.
    /// - **Crystal Heart** (0.9.133): its flight slower by the run's share.
    /// - **Sounds**: the game's own run and walk footsteps pitched down to the run's pace (so the
    ///   loop keeps time with the slowed legs) and doubled in step by a second source, louder with
    ///   each mask; from 0.9.133 the dash, back dash, Crystal Heart's and Monarch Wings' sounds
    ///   pitched down with them.
    ///
    /// The dash's speed is untouched. The fields are scaled from what they were when first seen; if
    /// anything else changes one meanwhile, that becomes its base. Off again, they're put back.
    /// </summary>
    internal sealed class HeavyCarapace : MonoBehaviour
    {
        private HeroController hero;
        private HeroAudioController audioCtrl;
        private tk2dSpriteAnimator heroAnim;
        private float baseRun, baseRunCh, baseRunCombo, baseJump;
        private float setRun = -1f, setRunCh = -1f, setRunCombo = -1f, setJump = -1f;
        private AudioSource layer;
        private int logged = -1;

        // Sounds pitched down with the load (0.9.133): footsteps, dash, back dash, Crystal Heart's.
        private readonly Dictionary<AudioSource, float> pitch0 = new Dictionary<AudioSource, float>();
        private readonly List<AudioSource> heavySources = new List<AudioSource>();
        // The Crystal Heart's machine: its speeds and the pitch of the sounds it plays itself.
        private PlayMakerFSM superdash;
        private FsmFloat sdSpeed, sdSpeedNeg;
        private float sdBase, sdNegBase, sdSet = float.NaN, sdNegSet = float.NaN;
        private readonly Dictionary<FsmFloat, float> fsmPitch0 = new Dictionary<FsmFloat, float>();
        private int fsmPitchFor = -1;
        // Monarch Wings: its sound, played by the Knight's controller from a clip of its own.
        private FieldInfo wingsField;
        private AudioClip wingsClip;
        private bool wingsHeld, wasDoubleJumping;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Heavy Carapace");
            DontDestroyOnLoad(go);
            go.AddComponent<HeavyCarapace>();
            go.AddComponent<CarapaceHud>();
            go.AddComponent<LifebloodTint>();   // 0.9.291
            go.AddComponent<LifebloodBar>();   // 0.9.297
        }

        /// <summary>Lifeblood masks weighing on the Knight now (0 with the tithe off).</summary>
        public static int Masks
        {
            get
            {
                PlayerData pd = PlayerData.instance;
                return pd != null && Tithes.IsOn(Tithes.HeavyCarapace) ? Mathf.Max(0, pd.healthBlue) : 0;
            }
        }

        /// <summary>
        /// 0.9.291 (the user's recalibration; lifeblood is a core combat tool): the first
        /// <see cref="GlobalSettings.CarapaceFreeMasks"/> weigh nothing, each one past them slows by
        /// <see cref="GlobalSettings.CarapaceSlowPerMask"/>, at most <see cref="GlobalSettings.CarapaceSlowMax"/>:
        /// min(0.32, max(masks - 4, 0) * 0.04).
        /// </summary>
        public static float Penalty(int masks) => Mathf.Min(BorrowedLightMod.GS.CarapaceSlowMax, Mathf.Max(masks - BorrowedLightMod.GS.CarapaceFreeMasks, 0) * BorrowedLightMod.GS.CarapaceSlowPerMask);
        public static int Weighing(int masks) => Mathf.Max(masks - BorrowedLightMod.GS.CarapaceFreeMasks, 0);
        public static float RunFactor(int masks) => 1f - Penalty(masks);
        public static float JumpFactor(int masks) => !BorrowedLightMod.GS.CarapaceJumpLowers ? 1f : 1f - Mathf.Min(BorrowedLightMod.GS.CarapaceJumpMax, BorrowedLightMod.GS.CarapaceJumpPerMask * masks);

        /// <summary>
        /// The heavy sounds' pitch: exactly the run's own pace, so the footsteps' loop keeps time with
        /// the slowed legs (0.9.134: 0.9.133 kept a floor, and saves from 0.9.132 held it at 0.8, so
        /// at the most load the steps ran a little ahead of the legs).
        /// </summary>
        public static float Pitch(int masks) => masks <= 0 ? 1f : RunFactor(masks);

        private static float StepLouder(int n) =>
            Weighing(n) <= 0 ? 0f : Mathf.Min(BorrowedLightMod.GS.CarapaceStepLouderMax, BorrowedLightMod.GS.CarapaceStepLouderPerMask * Weighing(n));

        /// <summary>For the Blessing page: the load now.</summary>
        public static string Summary()
        {
            if (!Tithes.IsOn(Tithes.HeavyCarapace)) return null;
            int n = Masks;
            if (n == 0) return "Heavy Carapace: no lifeblood carried, full speed";
            return $"Heavy Carapace: {n} lifeblood mask{(n == 1 ? "" : "s")} carried, running {Mathf.RoundToInt((1f - RunFactor(n)) * 100f)}% slower";
        }

        private void Update()
        {
            HeroController h = HeroController.instance;
            if (h != hero) Meet(h);
            if (hero == null) return;

            int n = Masks;
            float run = RunFactor(n), jump = JumpFactor(n), pitch = Pitch(n);
            if (n > 0)
            {
                Scale(ref hero.RUN_SPEED, ref baseRun, ref setRun, run);
                Scale(ref hero.RUN_SPEED_CH, ref baseRunCh, ref setRunCh, run);
                Scale(ref hero.RUN_SPEED_CH_COMBO, ref baseRunCombo, ref setRunCombo, run);
                Scale(ref hero.JUMP_SPEED, ref baseJump, ref setJump, jump);
            }
            else
            {
                Restore(ref hero.RUN_SPEED, baseRun, ref setRun);
                Restore(ref hero.RUN_SPEED_CH, baseRunCh, ref setRunCh);
                Restore(ref hero.RUN_SPEED_CH_COMBO, baseRunCombo, ref setRunCombo);
                Restore(ref hero.JUMP_SPEED, baseJump, ref setJump);
            }
            Superdash(n, run, pitch);
            foreach (AudioSource a in heavySources) Pitched(a, n > 0, pitch);
            Wings(n, pitch);
            Steps(n);

            if (n != logged && Tithes.IsOn(Tithes.HeavyCarapace))
            {
                logged = n;
                BorrowedLightMod.Instance.Log($"Heavy Carapace: {n} lifeblood mask{(n == 1 ? "" : "s")} carried: running {run:0.00}x " +
                    $"({baseRun * run:0.0} from {baseRun:0.0}), jumping {jump:0.00}x, Crystal Heart {(sdSpeed != null ? $"{sdBase * run:0.0} from {sdBase:0.0}" : "not found")}, " +
                    $"sounds pitch {pitch:0.00}, footsteps louder by {StepLouder(n):0.00}");
            }
            else if (!Tithes.IsOn(Tithes.HeavyCarapace)) logged = -1;
        }

        /// <summary>
        /// The legs at the run's pace: the Knight's running, walking and sprinting clips play slower
        /// by the same share as the run. 0.9.133 set the playing clip's speed each frame and it
        /// didn't hold (the game starts its clips again at their own speed); from 0.9.134 the clips'
        /// own speed in the Knight's animation library is lowered while the load is on, so however
        /// the game plays them, they play slow. Nothing else (slashes, casts) is touched.
        /// </summary>
        private void Legs(int n)
        {
            if (heroAnim == null || heroAnim.Library == null) return;
            if (legClips.Count == 0)
            {
                foreach (tk2dSpriteAnimationClip c in heroAnim.Library.clips)
                    if (c != null && !string.IsNullOrEmpty(c.name) && IsMoveClip(c.name)) legClips[c] = c.fps;
                BorrowedLightMod.Instance.Scout($"Heavy Carapace: the legs' clips: {string.Join(", ", legClips.Select(kv => $"{kv.Key.name} ({kv.Value:0.#} fps)").ToArray())}");
            }
            float f = n > 0 ? RunFactor(n) : 1f;
            if (!Mathf.Approximately(f, legFactor))
            {
                legFactor = f;
                foreach (var kv in legClips) kv.Key.fps = kv.Value * f;
            }
            // The clip playing now picks its new speed up at once.
            tk2dSpriteAnimationClip now = heroAnim.CurrentClip;
            if (now != null && legClips.ContainsKey(now) && !Mathf.Approximately(heroAnim.ClipFps, now.fps)) heroAnim.ClipFps = now.fps;
        }

        private readonly Dictionary<tk2dSpriteAnimationClip, float> legClips = new Dictionary<tk2dSpriteAnimationClip, float>();
        private float legFactor = 1f;

        private void LateUpdate()
        {
            if (hero != null) Legs(Masks);
        }

        private static bool IsMoveClip(string name) =>
            name.IndexOf("Run", StringComparison.Ordinal) >= 0 || name.IndexOf("Walk", StringComparison.Ordinal) >= 0
            || name.IndexOf("Sprint", StringComparison.Ordinal) >= 0;

        /// <summary>A new Knight (a load): everything found afresh, and what was found logged once.</summary>
        private void Meet(HeroController h)
        {
            hero = h;
            audioCtrl = h != null ? h.GetComponent<HeroAudioController>() : null;
            // The old Knight's clips back to their own speed before the new one's are looked at.
            foreach (var kv in legClips) if (kv.Key != null) kv.Key.fps = kv.Value;
            legClips.Clear();
            legFactor = 1f;
            heroAnim = h != null ? h.GetComponent<tk2dSpriteAnimator>() : null;
            setRun = setRunCh = setRunCombo = setJump = -1f;
            layer = null;
            pitch0.Clear();
            heavySources.Clear();
            fsmPitch0.Clear();
            fsmPitchFor = -1;
            superdash = null;
            sdSpeed = sdSpeedNeg = null;
            sdSet = sdNegSet = float.NaN;
            wingsField = null;
            wingsClip = null;
            wingsHeld = false;
            if (h == null) return;

            if (audioCtrl != null)
            {
                if (audioCtrl.dash != null) heavySources.Add(audioCtrl.dash);
                if (audioCtrl.backDash != null) heavySources.Add(audioCtrl.backDash);
            }
            foreach (AudioSource a in h.GetComponentsInChildren<AudioSource>(true))
                if (a != null && a.gameObject.name.StartsWith("SuperDash", StringComparison.OrdinalIgnoreCase) && !heavySources.Contains(a)) heavySources.Add(a);

            superdash = h.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Superdash");
            if (superdash != null)
            {
                sdSpeed = superdash.FsmVariables.FindFsmFloat("Superdash Speed");
                sdSpeedNeg = superdash.FsmVariables.FindFsmFloat("Superdash Speed neg");
            }
            wingsField = typeof(HeroController).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(f => f.FieldType == typeof(AudioClip) && f.Name.IndexOf("doubleJump", StringComparison.OrdinalIgnoreCase) >= 0);

            if (!told)
            {
                told = true;
                string clips = string.Join(", ", typeof(HeroController).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(f => f.FieldType == typeof(AudioClip)).Select(f => $"{f.Name}={(f.GetValue(h) as AudioClip)?.name ?? "none"}").ToArray());
                string floats = superdash == null ? "no \"Superdash\" machine" :
                    string.Join(", ", superdash.FsmVariables.FloatVariables.Select(v => $"{v.Name}={v.Value:0.##}").ToArray());
                BorrowedLightMod.Instance.Scout($"Heavy Carapace: sounds pitched with the load: {string.Join(", ", heavySources.Select(a => $"{a.gameObject.name} ({a.clip?.name ?? "no clip"})").ToArray())}; " +
                    $"Monarch Wings' clip field: {wingsField?.Name ?? "not found"}; the Knight's own clips: {clips}");
                BorrowedLightMod.Instance.Log($"Heavy Carapace: Crystal Heart's machine: {floats}; its speed {(sdSpeed != null && sdSpeedNeg != null ? "found" : "NOT found: it keeps its pace")}");
            }
        }

        private static bool told;

        /// <summary>A field scaled from its base; changed by anything else since, that's its new base.</summary>
        private static void Scale(ref float field, ref float baseValue, ref float lastSet, float factor)
        {
            if (lastSet < 0f || !Mathf.Approximately(field, lastSet)) baseValue = field;
            field = baseValue * factor;
            lastSet = field;
        }

        private static void Restore(ref float field, float baseValue, ref float lastSet)
        {
            if (lastSet < 0f) return;
            if (Mathf.Approximately(field, lastSet)) field = baseValue;
            lastSet = -1f;
        }

        /// <summary>The same for one of a machine's float variables (NaN: not set by us yet).</summary>
        private static void ScaleVar(FsmFloat v, ref float baseValue, ref float lastSet, float factor, bool on)
        {
            if (v == null) return;
            if (on)
            {
                if (float.IsNaN(lastSet) || !Mathf.Approximately(v.Value, lastSet)) baseValue = v.Value;
                v.Value = baseValue * factor;
                lastSet = v.Value;
            }
            else if (!float.IsNaN(lastSet))
            {
                if (Mathf.Approximately(v.Value, lastSet)) v.Value = baseValue;
                lastSet = float.NaN;
            }
        }

        /// <summary>A sound source pitched down with the load, from its own pitch; put back when it's off.</summary>
        private void Pitched(AudioSource a, bool on, float pitch)
        {
            if (a == null) return;
            if (on)
            {
                if (!pitch0.ContainsKey(a)) pitch0[a] = a.pitch;
                float want = pitch0[a] * pitch;
                if (!Mathf.Approximately(a.pitch, want)) a.pitch = want;
            }
            else if (pitch0.TryGetValue(a, out float p0))
            {
                a.pitch = p0;
                pitch0.Remove(a);
            }
        }

        /// <summary>
        /// Crystal Heart, heavier (0.9.133): its flight slower by the run's share (its machine's
        /// "Superdash Speed" and "Superdash Speed neg"), and the sounds its machine plays itself
        /// (one-shots with a pitch range of their own) pitched down with the rest.
        /// </summary>
        private void Superdash(int n, float run, float pitch)
        {
            if (superdash == null) return;
            ScaleVar(sdSpeed, ref sdBase, ref sdSet, run, n > 0);
            ScaleVar(sdSpeedNeg, ref sdNegBase, ref sdNegSet, run, n > 0);
            if (n == fsmPitchFor) return;
            fsmPitchFor = n;
            if (fsmPitch0.Count == 0)
                foreach (FsmState st in superdash.FsmStates)
                    foreach (FsmStateAction act in st.Actions ?? new FsmStateAction[0])
                        foreach (FieldInfo f in act.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                            if (f.FieldType == typeof(FsmFloat) && f.Name.IndexOf("pitch", StringComparison.OrdinalIgnoreCase) >= 0
                                && f.GetValue(act) is FsmFloat ff && !fsmPitch0.ContainsKey(ff))
                                fsmPitch0[ff] = ff.Value;
            foreach (var kv in fsmPitch0) kv.Key.Value = kv.Value * pitch;
        }

        /// <summary>
        /// Monarch Wings, heavier: the controller plays its clip itself, on the Knight's own source
        /// (which carries many other sounds), so the clip is held back while the load is on and
        /// played here, pitched, as the double jump starts.
        /// </summary>
        private void Wings(int n, float pitch)
        {
            if (wingsField == null) return;
            if (n > 0 && !wingsHeld)
            {
                wingsClip = wingsField.GetValue(hero) as AudioClip;
                if (wingsClip != null) { wingsField.SetValue(hero, null); wingsHeld = true; }
            }
            else if (n <= 0 && wingsHeld)
            {
                wingsField.SetValue(hero, wingsClip);
                wingsHeld = false;
            }
            bool dj = hero.cState.doubleJumping;
            if (dj && !wasDoubleJumping && wingsHeld && wingsClip != null) Sfx.PlayPitched(wingsClip, 1f, pitch);
            wasDoubleJumping = dj;
        }

        /// <summary>
        /// The game's own footsteps, heavier: pitched down with the run (so the loop keeps time with
        /// the slowed legs), and a second source playing the same loop in step with them (same clip,
        /// same place in it, same pitch), so they add up louder rather than doubling the steps.
        /// Through the same mixer group, so the volume setting holds.
        /// </summary>
        private void Steps(int n)
        {
            AudioSource run = audioCtrl != null ? audioCtrl.footStepsRun : null;
            AudioSource walk = audioCtrl != null ? audioCtrl.footStepsWalk : null;
            float p = Pitch(n);
            Pitched(run, n > 0, p);
            Pitched(walk, n > 0, p);

            AudioSource src = run != null && run.isPlaying ? run : walk != null && walk.isPlaying ? walk : null;
            float extra = StepLouder(n);
            if (src == null || src.clip == null || extra <= 0f)
            {
                if (layer != null && layer.isPlaying) layer.Stop();
                return;
            }
            if (layer == null)
            {
                var go = new GameObject("BorrowedLight Carapace Steps");
                go.transform.SetParent(hero.transform, false);
                layer = go.AddComponent<AudioSource>();
                layer.playOnAwake = false;
                layer.loop = true;
            }
            layer.outputAudioMixerGroup = src.outputAudioMixerGroup;
            layer.spatialBlend = src.spatialBlend;
            layer.pitch = src.pitch;
            layer.volume = src.volume * extra;
            if (layer.clip != src.clip) { layer.Stop(); layer.clip = src.clip; }
            int at = Mathf.Clamp(src.timeSamples, 0, src.clip.samples - 1);
            if (!layer.isPlaying) { layer.timeSamples = at; layer.Play(); }
            else if (Mathf.Abs(layer.timeSamples - at) > src.clip.frequency / 20) layer.timeSamples = at;   // drifted past 50 ms
        }
    }
}
