using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Modding;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Pass 2's tithes in the world (0.9.81): Brittle's cracked charm and Infected's glowing foes.
    /// (Ascended Dreams is one number: Tithes.BossLevel.)
    /// </summary>
    internal static class TitheEffects
    {
        private const int VoidHeart = 36;   // Kingsoul's last form can't be taken off
        private const int WaywardCompass = 2;   // free in a run and of no use: never the one that cracks (0.9.169)

        public static void Hook()
        {
            // Brittle (0.9.86): the cracked charm stays worn, notches and all, but does nothing: its
            // equippedCharm_N reads false for everything but the inventory (which shows it worn).
            // And while it's cracked, charms can't be changed at a bench: atBench reads false to the
            // charm screen. Only as read: the save keeps the charm, so a quit or a crash loses nothing.
            ModHooks.GetPlayerBoolHook += (name, orig) =>
            {
                if (!orig) return orig;
                int n = CrackedNow();
                if (n == 0) return orig;
                if (name == nameof(PlayerData.atBench)) return !Hud.InventoryShowing();
                if (name == $"equippedCharm_{n}") return Hud.InventoryShowing();
                return orig;
            };

            // The charm screen while a charm is cracked (0.9.87): the bench tip names Dirtmouth's
            // bench, the cracked charm's description says so, and its icon in the Equipped row is
            // dimmed like an equipped charm in the collection below.
            ModHooks.LanguageGetHook += (key, sheet, orig) =>
            {
                int n = CrackedNow();
                if (n == 0 || orig == null) return orig;
                if (orig.Contains("resting at a bench"))
                {
                    if (!loggedTipKey) { loggedTipKey = true; BorrowedLightMod.Instance.Log($"Tithes: Brittle: the bench tip is {sheet}/{key}"); }
                    return orig.Replace("resting at a bench", "resting at the bench in Dirtmouth");
                }
                if (sheet == "UI" && (key == $"CHARM_DESC_{n}" || key.StartsWith($"CHARM_DESC_{n}_")))
                    return orig + "\n\n<color=#e8c860>Cracked: it does nothing until this descent's guardian falls.</color>";
                return orig;
            };
            var go = new GameObject("BorrowedLight Brittle Icon");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<CrackedIcon>();
        }

        private static bool loggedTipKey;

        /// <summary>
        /// Dims the cracked charm's icon in the charm screen's Equipped row while the inventory is
        /// open (found by its sprite, under Inventory/Charms/Equipped Charms), and puts its colour
        /// back once the charm is whole.
        /// </summary>
        private sealed class CrackedIcon : MonoBehaviour
        {
            private static readonly Color Dim = new Color(0.4f, 0.4f, 0.4f, 1f);
            private readonly Dictionary<SpriteRenderer, Color> dimmed = new Dictionary<SpriteRenderer, Color>();
            private Transform equipped;
            private float next;
            private bool logged, described;

            private void Update()
            {
                int n = CrackedNow();
                if (n == 0) { Restore(); return; }
                if (!Hud.InventoryShowing() || Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.15f;
                if (equipped == null)
                {
                    equipped = GameCameras.instance?.hudCamera?.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(t => t.name == "Equipped Charms" && t.parent != null && t.parent.name == "Charms");
                    if (equipped == null) return;
                }
                Sprite icon = null;
                try { icon = CharmIconList.Instance != null ? CharmIconList.Instance.GetSprite(n) : null; } catch (Exception) { }
                if (icon == null) return;
                SpriteRenderer[] all = equipped.GetComponentsInChildren<SpriteRenderer>(true);
                if (!described)
                {
                    // Once a session: what the Equipped row holds (0.9.87 matched every icon by its
                    // sprite's name, so all were dimmed: the names aren't the charms').
                    described = true;
                    BorrowedLightMod.Instance.Log($"Tithes: Brittle: the Equipped row for {CharmName(n)} (icon \"{icon.name}\"): " + string.Join("; ",
                        all.Where(r => r != null).Select(r => $"{r.transform.parent?.name}/{r.name} \"{r.sprite?.name}\"{(r.sprite == icon ? " = it" : "")}")));
                }
                foreach (SpriteRenderer r in all)
                {
                    if (r == null || r.sprite == null) continue;
                    bool match = r.sprite == icon;   // the same sprite, not the same name (0.9.88)
                    if (match && !dimmed.ContainsKey(r))
                    {
                        dimmed[r] = r.color;
                        if (!logged) { logged = true; BorrowedLightMod.Instance.Log($"Tithes: Brittle: dimmed {CharmName(n)} in the Equipped row ({r.name})"); }
                    }
                    if (match) r.color = Dim;
                    else if (dimmed.TryGetValue(r, out Color c)) { r.color = c; dimmed.Remove(r); }   // the row was rebuilt
                }
            }

            private void Restore()
            {
                if (dimmed.Count == 0) return;
                foreach (var kv in dimmed) if (kv.Key != null) kv.Key.color = kv.Value;
                dimmed.Clear();
                logged = false;
            }
        }

        // ---- Brittle ----

        /// <summary>
        /// The charm cracked now, or 0: from the descent's start (or its trial) until its guardian
        /// falls, so the guardian's offer and the hub see the charm as it is.
        /// </summary>
        public static int CrackedNow()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || ls.CrackedCharm == 0 || !ls.LoopActive || ls.GuardianDefeated) return 0;
            return ls.CrackedLoop == ls.LoopsCompleted + 1 ? ls.CrackedCharm : 0;
        }

        /// <summary>A descent begins: with Brittle on, a charm cracks, and the card says which once the Knight lands.</summary>
        public static void OnLoopStart(int loop)
        {
            if (Tithes.IsOn(Tithes.Brittle)) Crack(loop, 0f);
            Hesitation.OnLoopStart(loop);
            if (Tithes.IsOn(Tithes.Uncontrolled)) Uncontrolled.OnLoopStart(loop);   // 0.9.233: two more buttons trade
        }

        /// <summary>
        /// One worn charm cracks (0.9.86): it stays worn and keeps its notches, dead weight, but does
        /// nothing until the guardian falls, and charms can't be changed at a bench till then. Drawn
        /// from the run's seed. Nothing worn, nothing cracks.
        /// </summary>
        public static void Crack(int loop, float cardDelay)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            PlayerData pd = PlayerData.instance;
            if (ls == null || pd == null) return;
            if (ls.CrackedLoop == loop && ls.CrackedCharm != 0 && ls.CrackedCharm != WaywardCompass && pd.equippedCharms.Contains(ls.CrackedCharm))
            {
                // A replayed descent keeps its crack, if the charm is still worn (charms can be changed
                // at Dirtmouth's bench between): the card says so again.
                BorrowedLightMod.Instance.Log($"Tithes: Brittle: {CharmName(ls.CrackedCharm)} is still cracked for loop {loop} (replayed)");
                GameManager.instance.StartCoroutine(CrackCard(CharmName(ls.CrackedCharm), cardDelay));
                return;
            }

            // Never Wayward Compass (0.9.169): free here and of no use, cracking it costs nothing.
            List<int> worn = pd.equippedCharms.Where(n => n != VoidHeart && n != WaywardCompass).Distinct().OrderBy(n => n).ToList();
            if (worn.Count == 0)
            {
                BorrowedLightMod.Instance.Log($"Tithes: Brittle: no charm worn, so nothing cracks in loop {loop}");
                return;
            }
            int n = worn[new System.Random(unchecked(ls.RunSeed * 17 + loop * 7919)).Next(worn.Count)];
            ls.CrackedCharm = n;
            ls.CrackedLoop = loop;
            ls.CrackedWasWorn = true;
            RefreshCharms();
            string name = CharmName(n);
            BorrowedLightMod.Instance.Log($"Tithes: Brittle: {name} (charm {n}) cracks for loop {loop}: still worn, does nothing; charms fixed until the guardian falls");
            GameManager.instance.StartCoroutine(CrackCard(name, cardDelay));
        }

        private static IEnumerator CrackCard(string name, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            // Once the Knight has landed in the descent's first room.
            float waited = 0f;
            yield return new WaitForSeconds(1f);
            while (waited < 8f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.cState.onGround && !h.cState.transitioning && h.acceptingInput) break;
                waited += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            FinaleCard.Show("BRITTLE", $"{name.ToUpperInvariant()} CRACKS", "Dead weight until the guardian falls. No bench will loosen it.");
        }

        /// <summary>The guardian has fallen (or the descent ended without it): the cracked charm works again.</summary>
        public static void Mend()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            PlayerData pd = PlayerData.instance;
            if (ls == null || pd == null || ls.CrackedCharm == 0) return;
            int n = ls.CrackedCharm;
            // A crack from 0.9.83-0.9.84, which took the charm off: put it back on.
            if (ls.CrackedWasWorn && pd.GetBoolInternal($"gotCharm_{n}") && !pd.equippedCharms.Contains(n))
            {
                pd.SetBool($"equippedCharm_{n}", true);
                pd.equippedCharms.Add(n);
            }
            ls.CrackedCharm = 0;
            ls.CrackedLoop = 0;
            ls.CrackedWasWorn = false;
            ls.CrackedBuild = new List<int>();
            ls.CrackedOvercharmed = false;
            RefreshCharms();
            BorrowedLightMod.Instance.Log($"Tithes: Brittle: {CharmName(n)} is whole again");
        }

        public static string CharmName(int n)
        {
            try
            {
                string s = Language.Language.Get($"CHARM_NAME_{n}", "UI");
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("#")) return s.Replace("<br>", " ");
            }
            catch (Exception) { }
            return $"Charm {n}";
        }

        /// <summary>Owned count, notches used and the charms' effects, after a charm comes or goes (as the Exchange does).</summary>
        private static void RefreshCharms()
        {
            PlayerData pd = PlayerData.instance;
            pd.CountCharms();
            int filled = pd.equippedCharms.Sum(m => pd.GetInt($"charmCost_{m}"));
            pd.SetInt(nameof(PlayerData.charmSlotsFilled), filled);
            pd.SetBool(nameof(PlayerData.overcharmed), filled > pd.charmSlots);
            try { HeroController.instance?.CharmUpdate(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Tithes: charm update: {e.Message}"); }
            PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
            PlayMakerFSM.BroadcastEvent("CHARM EQUIP CHECK");
        }

        // ---- Infected ----

        /// <summary>A room of the descent: with Infected on, one or two of its foes glow orange, once they've settled.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (!Tithes.IsOn(Tithes.Infected)) return;
            if (scene == LoopChain.GuardianScene || Endless.InDream || Finale.InFight) return;
            GameManager.instance.StartCoroutine(Infect(scene));
        }

        private static IEnumerator Infect(string scene)
        {
            yield return new WaitForSeconds(0.5f);   // after each foe's own setup has set its health
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || GameManager.instance.sceneName != scene) yield break;

            List<HealthManager> foes = UnityEngine.Object.FindObjectsOfType<HealthManager>()
                .Where(h => h != null && !h.isDead && h.hp > 0 && h.hp < 300 && h.gameObject.activeInHierarchy
                    && !h.IsInvincible && h.gameObject.scene.name == scene && h.GetComponent<InfectedGlow>() == null)
                .OrderBy(h => h.gameObject.name).ThenBy(h => Mathf.RoundToInt(h.transform.position.x)).ThenBy(h => Mathf.RoundToInt(h.transform.position.y))
                .ToList();
            if (foes.Count == 0) yield break;

            // The same foes each visit in a descent: drawn from the run's seed, the loop and the room.
            var rng = new System.Random(unchecked(ls.RunSeed * 31 + (ls.LoopsCompleted + 1) * 977 + scene.GetHashCode()));
            int count = Math.Min(foes.Count, 1 + rng.Next(2));
            var picked = new List<string>();
            for (int i = 0; i < count; i++)
            {
                HealthManager h = foes[rng.Next(foes.Count)];
                foes.Remove(h);
                h.hp *= 2;
                foreach (string field in new[] { "smallGeoDrops", "mediumGeoDrops", "largeGeoDrops" })
                {
                    try { ReflectionHelper.SetField(h, field, ReflectionHelper.GetField<HealthManager, int>(h, field) * 2); }
                    catch (Exception) { }
                }
                h.gameObject.AddComponent<InfectedGlow>();
                picked.Add($"{h.gameObject.name} ({h.hp} hp)");
            }
            BorrowedLightMod.Instance.Log($"Tithes: Infected in {scene}: {string.Join(", ", picked)}");
        }

        /// <summary>
        /// An Infected foe (0.9.82): an orange pulse over its own colours, deep to bright and back
        /// about every two seconds, and a size 15% bigger, grown over half a second so the physics
        /// can settle. Its state machines may set its scale (turning to face the Knight resets it on
        /// some foes): each frame, after them, a size back at the original is made big again, the
        /// facing kept. A size changed to something else entirely (shrinking as it dies, say) is
        /// left alone.
        /// </summary>
        private sealed class InfectedGlow : MonoBehaviour
        {
            public const float Bigger = 1.15f;
            private const float GrowTime = 0.5f;
            private static readonly Color Deep = new Color(1f, 0.42f, 0.08f), Bright = new Color(1f, 0.88f, 0.62f);
            private tk2dSprite sprite;
            private SpriteRenderer plain;
            private Color baseColor = Color.white;
            private Vector3 baseSize;      // the original scale's size, without facing
            private float grown;           // 0 to 1 over GrowTime
            private float applied = 1f;    // the factor last applied

            private void Start()
            {
                sprite = GetComponent<tk2dSprite>() ?? GetComponentInChildren<tk2dSprite>();
                plain = sprite == null ? GetComponentInChildren<SpriteRenderer>() : null;
                baseColor = sprite != null ? sprite.color : plain != null ? plain.color : Color.white;
                Vector3 s = transform.localScale;
                baseSize = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), s.z);
                body = GetComponents<Collider2D>().FirstOrDefault(c => c != null && !c.isTrigger);
                foreach (PlayMakerFSM f in GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    if (f.transform == transform || f.FsmStates.All(st => st.Name != "Detect No Stay")) continue;
                    string enter = f.FsmVariables.FindFsmString("Enter Event")?.Value;
                    Collider2D zone = f.GetComponent<Collider2D>();
                    if (!string.IsNullOrEmpty(enter) && zone != null) zones.Add((zone, enter));
                }
            }

            // 0.11.35 (user: infected Sporgs on ceilings never attacked). A foe like that sleeps until a zone round it says the Knight
            // has come in, and it says so once. The zone grew with the foe, while the region round the camera that wakes foes' machines
            // didn't: coming up from below, the Knight was in the one before the other, and the foe slept through the news. So it's told
            // again, if the Knight is in the zone and the foe is still waiting to hear it.
            private readonly List<(Collider2D zone, string enter)> zones = new List<(Collider2D, string)>();
            private float inside, look;
            private bool heard, told;

            private void Listen()
            {
                if (zones.Count == 0 || Time.time < look) return;
                look = Time.time + 0.1f;
                HeroController hero = HeroController.instance;
                if (hero == null) return;
                var (zone, enter) = zones.FirstOrDefault(z => z.zone != null && z.zone.isActiveAndEnabled && z.zone.OverlapPoint(hero.transform.position));
                if (zone == null) { inside = 0f; heard = false; return; }
                if (heard) return;
                foreach (PlayMakerFSM f in GetComponents<PlayMakerFSM>())
                {
                    if (!f.enabled || string.IsNullOrEmpty(f.ActiveStateName) || f.ActiveStateName == f.Fsm.StartState) continue;   // not woken yet: it'll be told once it is
                    if (f.FsmStates.All(st => st.Transitions.All(t => t.EventName != enter))) continue;   // not one of those
                    HutongGames.PlayMaker.FsmState now = f.FsmStates.FirstOrDefault(st => st.Name == f.ActiveStateName);
                    // It has gone on from waiting, so it has heard; what it does for the rest of this visit is its own business.
                    if (now == null || now.Transitions.All(t => t.EventName != enter)) { heard = true; return; }
                    inside += 0.1f;
                    if (inside < 0.35f) return;
                    heard = true;
                    string was = f.ActiveStateName;
                    f.SendEvent(enter);
                    if (!told) BorrowedLightMod.Instance.Log($"Tithes: {name} had missed the Knight's coming ({was}); told again, now {f.ActiveStateName}");
                    told = true;
                    return;
                }
            }

            private void Update() => Listen();

            private Collider2D body;

            private void LateUpdate()
            {
                // The pulse: a slow sine, eased so it lingers at each end.
                float t = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI);
                t = t * t * (3f - 2f * t);
                Color c = Color.Lerp(Deep, Bright, t) * baseColor;
                c.a = baseColor.a;
                if (sprite != null) sprite.color = c;
                else if (plain != null) plain.color = c;

                // The size.
                if (baseSize.x < 0.0001f || baseSize.y < 0.0001f) return;
                grown = Mathf.Min(1f, grown + Time.deltaTime / GrowTime);
                float want = Mathf.Lerp(1f, Bigger, grown);
                Vector3 now = transform.localScale;
                float ax = Mathf.Abs(now.x), ay = Mathf.Abs(now.y);
                bool atOriginal = Near(ax, baseSize.x) && Near(ay, baseSize.y);
                bool atOurs = Near(ax, baseSize.x * applied) && Near(ay, baseSize.y * applied);
                if (!atOriginal && !atOurs) return;   // something else is sizing it
                // 0.9.221: growing around its middle pushed a foe's feet into the floor, and Kingdom's
                // Edge's Hoppers stuck there. While it grows, it's lifted by what its feet would sink.
                if (atOurs && want > applied && body != null)
                {
                    float below = transform.position.y - body.bounds.min.y;
                    if (below > 0f) transform.position += Vector3.up * below * (want / applied - 1f);
                }
                transform.localScale = new Vector3(Mathf.Sign(now.x) * baseSize.x * want, Mathf.Sign(now.y) * baseSize.y * want, now.z);
                applied = want;
            }

            private static bool Near(float a, float b) => Mathf.Abs(a - b) <= b * 0.02f;
        }
    }
}
