using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.10.3 (user, with Mitosis): keeps the charms' companions in order, originals and twins alike.
    ///
    /// Glowing Womb taken off: its machine calls every hatchling away once. One that misses the call stayed for
    /// good, so any still about WombStrayTime later is sent off.
    ///
    /// Defender's Crest put on or taken off: a hatchling takes its form only as it hatches, so those already out kept
    /// the old one. They change where they are.
    ///
    /// Drawing order: Grimmchild and its twin sat at exactly the same depth, and hatchlings and weaverlings at random
    /// ones that could fall together, so two crossing sprites flickered. Each gets a depth of its own, within the
    /// range the game gives its kind: resting hatchlings and weaverlings before the Knight (0.004), the rest behind.
    /// </summary>
    internal sealed class Companions : MonoBehaviour
    {
        private const int Womb = 22, Weaver = 39, Grimm = 40;
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly FieldInfo Details = typeof(KnightHatchling).GetField("details", Any);
        private static readonly FieldInfo Plain = typeof(KnightHatchling).GetField("normalDetails", Any);
        private static readonly FieldInfo Crested = typeof(KnightHatchling).GetField("dungDetails", Any);
        private static readonly FieldInfo IsDung = Details?.FieldType.GetField("dung", Any);
        private static readonly FieldInfo FlyClip = Details?.FieldType.GetField("flyAnim", Any);
        private static readonly FieldInfo Motes = typeof(KnightHatchling).GetField("dungPt", Any);
        private static readonly FieldInfo StartZ = typeof(KnightHatchling).GetField("startZ", Any);
        private static readonly FieldInfo SleepZ = typeof(KnightHatchling).GetField("sleepZ", Any);
        private static readonly PropertyInfo State = typeof(KnightHatchling).GetProperty("CurrentState", Any);

        private float next, wombOff;
        private bool warned;
        private static int changes, sendings;
        private readonly Dictionary<int, int> hatchlingSlots = new Dictionary<int, int>(), weaverSlots = new Dictionary<int, int>();
        private readonly List<(Transform t, float z)> kept = new List<(Transform, float)>();   // held to their depth every frame

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Companions");
            DontDestroyOnLoad(go);
            go.AddComponent<Companions>();
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            const float step = 0.5f;
            next = Time.unscaledTime + step;
            kept.Clear();
            GameManager gm = GameManager.instance;
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (gm == null || hero == null || pd == null || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight
                || gm.gameState != GlobalEnums.GameState.PLAYING || hero.cState.transitioning) return;
            try
            {
                bool womb = pd.GetBool($"equippedCharm_{Womb}");
                wombOff = womb ? 0f : wombOff + step;
                float stray = Mathf.Max(1f, BorrowedLightMod.GS.WombStrayTime);
                // Off for a while and nobody left: nothing to look for until it's worn again.
                if (womb || wombOff <= stray + 30f) Hatchlings(pd, !womb && wombOff >= stray);
                if (DevouringSwarm.Active) SwarmWeaver.SendStarvedOff(pd.GetBool($"equippedCharm_{Weaver}"));
                if (pd.GetBool($"equippedCharm_{Weaver}")) Weaverlings();
                if (pd.GetBool($"equippedCharm_{Grimm}")) Grimmchildren();
            }
            catch (Exception e)
            {
                if (!warned) BorrowedLightMod.Instance.LogWarn($"Companions: {e.Message}");
                warned = true;
            }
        }

        private void LateUpdate()
        {
            foreach (var (t, z) in kept)
                if (t != null) SetZ(t, z);
        }

        private static void SetZ(Transform t, float z)
        {
            Vector3 p = t.position;
            float off = Mathf.Abs(p.z - z);
            // Farther off, something has put it there on purpose (in Grimm's hand, it's drawn before him).
            if (off > 0.000005f && off < 0.02f) t.position = new Vector3(p.x, p.y, z);
        }

        // ---- The Womb's hatchlings ----

        private void Hatchlings(PlayerData pd, bool strays)
        {
            KnightHatchling[] all = FindObjectsOfType<KnightHatchling>();
            if (strays)
            {
                if (all.Length == 0) return;
                foreach (KnightHatchling h in all)
                {
                    if (h.GetComponent<BroodMitosis.Twin>() != null) Destroy(h.gameObject);
                    else ObjectPoolExtensions.Recycle(h.gameObject);
                }
                if (sendings++ < 10) BorrowedLightMod.Instance.Log($"Companions: {all.Length} hatchling(s) still about {wombOff:0.#} s after Glowing Womb came off; sent away");
                return;
            }

            bool crest = pd.GetBool(nameof(PlayerData.equippedCharm_10));
            int changed = 0;
            Slots(hatchlingSlots, all.Select(h => h.GetInstanceID()));
            foreach (KnightHatchling h in all)
            {
                string state = State.GetValue(h, null).ToString();
                if (Form(h, crest, state)) changed++;
                int slot = hatchlingSlots[h.GetInstanceID()];
                float fly = 0.0041f + 0.0001f * Mathf.Min(slot, 15), rest = 0.003f + 0.00005f * Mathf.Min(slot, 9);
                StartZ.SetValue(h, fly);
                SleepZ.SetValue(h, rest);
                SetZ(h.transform, state == "BenchRestLower" || state == "BenchResting" ? rest : fly);
            }
            if (changed > 0 && changes++ < 10) BorrowedLightMod.Instance.Log($"Companions: {changed} hatchling(s) changed form where they were (Defender's Crest {(crest ? "on" : "off")})");
        }

        /// <summary>Into the form Defender's Crest calls for now, if it isn't. Not while hatching or leaving (state "None").</summary>
        private static bool Form(KnightHatchling h, bool crest, string state)
        {
            object now = Details.GetValue(h);
            if ((bool)IsDung.GetValue(now) == crest || (h.enabled && state == "None")) return false;
            object form = (crest ? Crested : Plain).GetValue(h);
            Details.SetValue(h, form);
            var motes = Motes.GetValue(h) as ParticleSystem;
            if (motes != null)
            {
                if (crest) motes.Play();
                else motes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            // At rest by the bench: down again from where it is, which curls it up in its new form at that form's height.
            if (h.enabled && (state == "BenchResting" || state == "BenchRestLower"))
                State.SetValue(h, Enum.Parse(State.PropertyType, "BenchRestLower"), null);
            tk2dSpriteAnimator anim = h.GetComponent<tk2dSpriteAnimator>();
            var clip = FlyClip.GetValue(form) as string;
            if (anim != null && !string.IsNullOrEmpty(clip) && anim.GetClipByName(clip) != null) anim.Play(clip);
            return true;
        }

        // ---- Weaversong's and Grimmchild ----

        private void Weaverlings()
        {
            List<Transform> all = FindObjectsOfType<WeaverlingEnemyList>().Select(w => w.transform.parent).Where(p => p != null).ToList();
            Slots(weaverSlots, all.Select(t => t.GetInstanceID()));
            foreach (Transform t in all)
            {
                float z = 0.0035f + 0.00004f * Mathf.Min(weaverSlots[t.GetInstanceID()], 11);
                foreach (PlayMakerFSM f in t.GetComponents<PlayMakerFSM>())
                {
                    FsmFloat own = f.FsmVariables.FloatVariables.FirstOrDefault(v => v.Name == "zPos");
                    if (own != null) own.Value = z;   // its machine puts it back there now and then
                }
                kept.Add((t, z));
            }
        }

        private void Grimmchildren()
        {
            foreach (GrimmEnemyRange g in FindObjectsOfType<GrimmEnemyRange>())
            {
                Transform t = g.transform.parent;
                if (t == null) continue;
                bool twin = t.GetComponent<BroodMitosis.Twin>() != null;
                kept.Add((t, twin ? 0.0059f : 0.0058f));   // 0.0058 is the game's own
            }
        }

        /// <summary>A number of its own for each, kept as long as it's about; those of the ones gone are free again.</summary>
        private static void Slots(Dictionary<int, int> slots, IEnumerable<int> ids)
        {
            var here = new HashSet<int>(ids);
            foreach (int gone in slots.Keys.Where(k => !here.Contains(k)).ToList()) slots.Remove(gone);
            foreach (int id in here)
            {
                if (slots.ContainsKey(id)) continue;
                int slot = 0;
                while (slots.ContainsValue(slot)) slot++;
                slots[id] = slot;
            }
        }
    }
}
