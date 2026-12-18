using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Challenges;
using BorrowedLight.Generation;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// The challenges' call (0.9.203). Once the Knight has every ability a challenge course needs,
    /// the next time they're in Dirtmouth and free to move (landed home from the well with the
    /// loop report closed, out of Sly's shop, up off the bench after loading, off the stag), they
    /// stop where they stand, turn toward that course's side of town (left: the medium course,
    /// right: the hard one) and look up at the sky while a sound plays. Once a side, a run; both at
    /// once if both opened together, left first. Never during a descent, and not for a course
    /// whose favor is already earned.
    ///
    /// "Free to move" is the Knight on the ground, taking input, not resting, not in a
    /// transition, with nothing else holding them, for <see cref="GlobalSettings.ChallengeCallSettle"/>
    /// seconds in a row: long enough for the loop report or any other hold on the Knight to have
    /// taken them first.
    /// </summary>
    internal sealed class ChallengeCall : MonoBehaviour
    {
        private float settled;
        private bool calling;

        /// <summary>Dev (0.9.209): the next time the Knight is free in Dirtmouth, call every course whose abilities are in hand, earned favor or not.</summary>
        internal static bool Replay;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Challenge Call");
            DontDestroyOnLoad(go);
            go.AddComponent<ChallengeCall>();
        }

        /// <summary>The sides whose courses just opened: every ability in hand, not yet called, favor not yet earned.</summary>
        private static List<ChallengeCourse> Due()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            var due = new List<ChallengeCourse>();
            if (ls == null || !ls.IsBorrowedLight || ls.LoopActive) return due;
            Dictionary<string, int> have;
            try { have = Abilities.Current(); } catch { return due; }
            foreach (ChallengeCourse c in ChallengeCourses.All)
            {
                if (!Replay && ls.ChallengesCalled.Contains(c.Side)) continue;
                if (!Replay && ((c.Side == "Left" && ls.LeftFavor) || (c.Side == "Right" && ls.RightFavor))) continue;
                if (c.Needs.All(n => have.TryGetValue(n, out int v) && v > 0)) due.Add(c);
            }
            return due.OrderBy(c => c.Side == "Left" ? 0 : 1).ToList();
        }

        private void Update()
        {
            if (calling) return;
            GameManager gm = GameManager.instance;
            HeroController hero = HeroController.instance;
            bool free = gm != null && hero != null && gm.sceneName == LoopChain.HubScene && !gm.isPaused
                && hero.acceptingInput && !hero.controlReqlinquished && hero.cState.onGround && !hero.cState.transitioning
                && PlayerData.instance != null && !PlayerData.instance.atBench
                && !Safety.Popups.PostLoop;   // 0.9.229: the voucher's prompt too; the settle starts once all are closed
            if (!free) { settled = 0f; return; }
            settled += Time.deltaTime;
            if (settled < Mathf.Max(0.2f, BorrowedLightMod.GS.ChallengeCallSettle)) return;
            settled = 0f;
            List<ChallengeCourse> due = Due();
            if (Replay)
            {
                Replay = false;
                BorrowedLightMod.Instance.Log($"Challenge call (dev replay): {(due.Count == 0 ? "no course has its abilities in hand" : string.Join(", ", due.Select(c => c.Side)))}");
            }
            if (due.Count > 0) StartCoroutine(Call(hero, due));
        }

        private IEnumerator Call(HeroController hero, List<ChallengeCourse> courses)
        {
            calling = true;
            LocalSettings ls = BorrowedLightMod.LS;
            foreach (ChallengeCourse c in courses) ls.ChallengesCalled.Add(c.Side);   // marked first: a quit mid-call doesn't call again
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            try
            {
                hero.RelinquishControl();
                hero.StopAnimationControl();
                Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                if (rb != null) rb.velocity = Vector2.zero;
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Challenge call: couldn't stop the Knight ({e.Message})"); }

            foreach (ChallengeCourse c in courses)
            {
                if (hero == null) break;
                if (c.Side == "Left") hero.FaceLeft(); else hero.FaceRight();
                if (anim != null && anim.GetClipByName("Idle") != null) anim.Play("Idle");
                yield return new WaitForSeconds(0.25f);
                string look = LookClip(anim);
                if (look != null) anim.Play(look);
                // 0.9.229: the course opening is a gate's sound (switch_gate_gate, kept from Crossroads_03's
                // toll gate); then the beckon, a clip still to be chosen (ChallengeCallSound).
                AudioClip open = OpenSound();
                if (open != null) Sfx.Play(open, Mathf.Clamp01(BorrowedLightMod.GS.ChallengeOpenVolume));
                BorrowedLightMod.Instance.Log($"Challenge call: the {c.Side.ToLower()} course is open (needs {string.Join(", ", c.Needs)}); the Knight looks up {c.Side.ToLower()}" +
                    $" (clip {look ?? "none found"}; open sound {(open != null ? open.name : $"none (\"{BorrowedLightMod.GS.ChallengeOpenSound}\" not loaded)")})");
                float hold = Mathf.Max(0.5f, BorrowedLightMod.GS.ChallengeCallHold);
                float beckonAt = Mathf.Clamp(BorrowedLightMod.GS.ChallengeBeckonDelay, 0f, hold);
                yield return new WaitForSeconds(beckonAt);
                AudioClip beckon = Sound();
                if (beckon != null)
                {
                    Sfx.Play(beckon, Mathf.Clamp01(BorrowedLightMod.GS.ChallengeCallVolume));
                    BorrowedLightMod.Instance.Log($"Challenge call: the beckon, {beckon.name}");
                }
                else if (!string.IsNullOrEmpty(BorrowedLightMod.GS.ChallengeCallSound))
                    BorrowedLightMod.Instance.Log($"Challenge call: no beckon (\"{BorrowedLightMod.GS.ChallengeCallSound}\" not loaded)");
                yield return new WaitForSeconds(hold - beckonAt);
                if (anim != null && look != null && anim.GetClipByName(look + "End") != null)
                {
                    anim.Play(look + "End");
                    yield return new WaitForSeconds(0.25f);
                }
            }

            if (hero != null)
            {
                try
                {
                    hero.StartAnimationControl();
                    hero.RegainControl();
                }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Challenge call: couldn't hand control back ({e.Message})"); }
            }
            calling = false;
        }

        private static bool loggedClips;

        /// <summary>The Knight's look-up clip ("LookUp"), or the nearest by name; the candidates are logged once.</summary>
        private static string LookClip(tk2dSpriteAnimator anim)
        {
            if (anim == null || anim.Library == null) return null;
            var names = anim.Library.clips.Where(c => c != null && c.name != null).Select(c => c.name).ToList();
            if (!loggedClips)
            {
                loggedClips = true;
                BorrowedLightMod.Instance.Log("Challenge call: the Knight's look clips: " + string.Join(", ", names.Where(n => n.IndexOf("look", System.StringComparison.OrdinalIgnoreCase) >= 0)));
            }
            return names.FirstOrDefault(n => n == "LookUp")
                ?? names.FirstOrDefault(n => n.Replace(" ", "").Equals("LookUp", System.StringComparison.OrdinalIgnoreCase));
        }

        // ---- 0.9.229: the gate's sound, from Crossroads_03's toll gate ----

        private const string GateScene = "Crossroads_03", GatePath = "_Props/Toll Gate";
        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (GateScene, GatePath) };

        private static readonly List<AudioClip> kept = new List<AudioClip>();
        private static GameObject gate;

        /// <summary>The toll gate kept (inactive), and every clip its machines hold, so they stay loaded.</summary>
        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (!preloaded.TryGetValue(GateScene, out var objs) || !objs.TryGetValue(GatePath, out gate) || gate == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Challenge call: {GateScene}'s {GatePath} wasn't preloaded; no gate sound");
                return;
            }
            DontDestroyOnLoad(gate);
            gate.SetActive(false);
            foreach (PlayMakerFSM f in gate.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (HutongGames.PlayMaker.FsmState st in f.FsmStates)
                    foreach (HutongGames.PlayMaker.FsmStateAction a in st.Actions)
                        Blessings.BladeFeats.Clips(a, kept);
            foreach (AudioSource src in gate.GetComponentsInChildren<AudioSource>(true))
                if (src.clip != null) kept.Add(src.clip);
            BorrowedLightMod.Instance.Log($"Challenge call: the toll gate's sounds kept: {string.Join(", ", kept.Where(k => k != null).Select(k => k.name).Distinct().ToArray())}");
        }

        private static AudioClip open;
        private static string openFor;

        /// <summary>The course opening's sound (<see cref="GlobalSettings.ChallengeOpenSound"/>): the gate's, else any loaded clip by that name.</summary>
        private static AudioClip OpenSound()
        {
            string want = BorrowedLightMod.GS.ChallengeOpenSound ?? "";
            if (want.Length == 0) return null;
            if (open != null && openFor == want) return open;
            openFor = want;
            open = kept.FirstOrDefault(c => c != null && c.name == want)
                ?? Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == want);
            return open;
        }

        private static AudioClip sound;
        private static string soundFor;

        /// <summary>The beckon after the gate (<see cref="GlobalSettings.ChallengeCallSound"/>), by name, from whatever is loaded.</summary>
        private static AudioClip Sound()
        {
            string want = BorrowedLightMod.GS.ChallengeCallSound ?? "";
            if (want.Length == 0) return null;
            if (sound != null && soundFor == want) return sound;
            soundFor = want;
            sound = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == want);
            return sound;
        }
    }
}
