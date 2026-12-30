using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Shell and lifeblood: a big blue porcupine.
    ///
    /// Bloodbank (the Shell's own, from the start): lifeblood picked up in the wild during a loop
    /// (cocoons, mostly) that's still on the Knight when they sit at any bench (0.9.46; coming home
    /// before) is banked for good, with a notice saying what every bench now gives. Every
    /// bench sit then tops the Knight's lifeblood up to the charms' own (Lifeblood Heart, Lifeblood
    /// Core, Joni's Blessing) plus the bank, the way Lifeblood Core does: a charm-free Lifeblood
    /// Core that grows with each loop. Wild masks still held when a loop ends are banked too.
    ///
    /// Bloodburst (the Shell's own too, from 0.9.1; it was the right favor, "Bursting Blue", before):
    /// each lifeblood mask that breaks releases a pulse that
    /// hurts every enemy within ShellBurstRadius, for ShellBurstNailMultiple times the nail's damage.
    ///
    /// Lifeblood is counted from the save's healthBlue each frame. Wild masks are taken to sit on
    /// top: a hit takes them first.
    /// </summary>
    internal static class ShellLifeblood
    {
        private static bool InRun => BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight;
        public static bool IsShell => InRun && BlessingRules.Current?.Id == "Shell";
        public static bool BurstActive => IsShell;

        /// <summary>Wild lifeblood picked up this loop and not yet lost. Gone with a quit (so is the lifeblood).</summary>
        private static int wildHeld;
        private static int lastBlue = -1;
        private static bool refilling;
        // Masks a lifeseed is putting back (0.9.38): not wild pickups, though the bar grows.
        private static int returning;
        private static float returningUntil;
        // Hiveblood with Joni's Blessing (0.9.43): a Joni mask lost (to a blow or to a lifeseed)
        // grows back in its slot on the HUD. Until it has, a lifeseed put back waits, so its mask
        // doesn't land in the slot that's still growing; and the grown mask isn't a wild pickup.
        private static bool hiveGrowing;
        private static float hiveSince;
        private static readonly List<bool> waitingReturns = new List<bool>();
        private static bool HiveJoni(PlayerData pd) =>
            pd != null && pd.GetBool("equippedCharm_29") && pd.GetBool("equippedCharm_27");

        public static void Hook()
        {
            ModHooks.HeroUpdateHook += Watch;
            ModHooks.SavegameLoadHook += _ => Forget();
            ModHooks.NewGameHook += Forget;
            // 0.9.287 (user): the bench's first "charms can be changed here" hint (its "Charm Prompt?" state reads
            // charmBenchMsg) waits until the Bloodbank notice has faded, then is shown by putting the bench back
            // in that state.
            ModHooks.GetPlayerBoolHook += (name, orig) =>
            {
                if (name != nameof(PlayerData.charmBenchMsg) || orig || !IsShell || !BorrowedLightMod.GS.ShellCharmHintAfterBank) return orig;
                if (toAnnounce > 0 || noticeShowing || refilling)
                {
                    if (!charmHintHeld) BorrowedLightMod.Instance.Log("Shell: the bench's charm hint waits for the Bloodbank notice");
                    charmHintHeld = true;
                    return true;
                }
                return orig;
            };
            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value) hiveGrowing = false;
                if (name == nameof(PlayerData.atBench) && value && IsShell) { ReleaseWaiting("a bench"); BankAtBench(); }
                if (name == nameof(PlayerData.atBench) && value && IsShell && (!refilling || Time.time - refillSince > 15f))
                    GameManager.instance.StartCoroutine(Refill());
                return value;
            };
            On.HeroController.TakeDamage += OnTakeDamage;
            On.PlayerData.UpdateBlueHealth += (orig, self) => { orig(self); redrawnUntil = Time.time + 0.3f; };
        }

        private static void Forget()
        {
            wildHeld = 0; lastBlue = -1; hiveGrowing = false; waitingReturns.Clear();
            // 0.9.292: a quit mid-refill killed the refill (its coroutine dies with the GameManager) and left
            // "refilling" set for good: in the next save no pickup counted as wild and no bench refilled.
            refilling = false; releasing = false; noticeShowing = false; charmHintHeld = false;
            toAnnounce = 0; wildGrace = 0; underSince = -1f; redrawnUntil = 0f;
            Run.LifebloodBar.TakeOwn();
            ShedSeeds.Clear("a save was loaded");
        }

        // ---- Bloodbank ----

        private static void Watch()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !IsShell) { lastBlue = -1; return; }
            int blue = pd.healthBlue;
            if (refilling && Time.time - refillSince > 15f)
            {
                refilling = false;   // 0.9.292: a refill that never finished (its coroutine was stopped)
                BorrowedLightMod.Instance.LogWarn("Shell: a bench refill never finished; let go");
            }
            // 0.9.297: charms changed at the bench after its refill: the game redraws the bar without the bank. Filled again.
            if (pd.atBench && !refilling && blue < BenchTarget(pd))
            {
                if (underSince < 0f) underSince = Time.time;
                else if (Time.time - underSince > 0.5f) { underSince = -1f; GameManager.instance.StartCoroutine(Refill()); }
            }
            else underSince = -1f;
            int own = Run.LifebloodBar.TakeOwn();
            if (lastBlue < 0) { lastBlue = blue; return; }
            // 0.9.298 (user: wild masks sometimes in the bank's shade): lifeblood gained is wild wherever it's gained, in
            // Dirtmouth, at a bench or while a refill still runs; it went uncounted there, and a refill swallowed it. Not wild:
            // the refill's own masks, and the game setting the bar anew to what the charms give (a charm change, a rest).
            if (blue - own > lastBlue && Time.time < redrawnUntil && (blue - own == CharmBlue(pd) || blue - own == CharmBlue(pd, false))) { lastBlue = blue; return; }
            if (refilling || pd.atBench)
            {
                int gained = blue - own - lastBlue;
                if (gained > 0 && returning > 0 && Time.time < returningUntil)
                {
                    // A lifeseed's mask put back: counted as it was thrown (PutBackNow).
                    int back = Mathf.Min(returning, gained);
                    returning -= back;
                    gained -= back;
                }
                if (gained > 0 && !HiveJoni(pd))   // Hiveblood's own growth isn't wild
                {
                    wildHeld += gained;
                    BorrowedLightMod.Instance.Log($"Shell: wild lifeblood picked up at a bench ({wildHeld} held)");
                }
                lastBlue = blue;
                return;
            }
            if (blue > lastBlue && returning > 0 && Time.time < returningUntil)
            {
                int back = Mathf.Min(returning, blue - lastBlue);
                returning -= back;
                int rest = blue - lastBlue - back;
                if (rest > 0) wildHeld += rest;
            }
            else if (blue > lastBlue && hiveGrowing)
            {
                // Hiveblood's mask grown back: a Joni mask, not a wild one. A lifeseed waiting
                // to be put back goes on now, after it.
                hiveGrowing = false;
                int rest = blue - lastBlue - 1;
                if (rest > 0) wildHeld += rest;
                BorrowedLightMod.Instance.Log($"Shell: Hiveblood grew a Joni mask back after {Time.time - hiveSince:0.0}s");
                if (waitingReturns.Count > 0) GameManager.instance.StartCoroutine(ReleaseSoon());
            }
            else if (blue > lastBlue)
            {
                if (wildGrace > 0) wildGrace = Mathf.Max(0, wildGrace - (blue - lastBlue));
                wildHeld += blue - lastBlue;
                BorrowedLightMod.Instance.Log($"Shell: wild lifeblood picked up ({wildHeld} held {(BorrowedLightMod.LS.LoopActive ? "this loop" : "in Dirtmouth")})");
            }
            else if (blue < lastBlue && wildHeld > 0)
            {
                wildHeld = Mathf.Max(0, wildHeld - (lastBlue - blue));
            }
            lastBlue = blue;

            // Hiveblood gave up (taken off, or far longer than it takes): don't keep a mask waiting.
            if (hiveGrowing && (!HiveJoni(pd) || Time.time - hiveSince > BorrowedLightMod.GS.ShellHiveWait))
            {
                hiveGrowing = false;
                ReleaseWaiting("Hiveblood didn't grow it back in time");
            }
            else if (!hiveGrowing && waitingReturns.Count > 0 && !releasing) ReleaseWaiting("nothing growing");
        }

        private static bool releasing;

        private static IEnumerator ReleaseSoon()
        {
            releasing = true;
            yield return new WaitForSeconds(0.5f);   // the grown mask's own pop first
            releasing = false;
            ReleaseWaiting("Hiveblood's mask grew back");
        }

        private static void ReleaseWaiting(string why)
        {
            if (waitingReturns.Count == 0) return;
            BorrowedLightMod.Instance.Log($"Shell: the waiting lifeseed mask{(waitingReturns.Count > 1 ? "s go" : " goes")} back on the bar ({why})");
            foreach (bool wild in waitingReturns.ToList()) PutBackNow(wild);
            waitingReturns.Clear();
        }

        /// <summary>
        /// A lifeblood mask spent on a lifeseed grenade: off the bar (the HUD is told the way a blow
        /// tells it), without a Bloodburst. Returns whether it was a wild one (taken first, as a blow would).
        /// </summary>
        internal static bool SpendForGrenade()
        {
            PlayerData pd = PlayerData.instance;
            bool wild = wildHeld > 0;
            if (wild) wildHeld--;
            bool joniMask = HiveJoni(pd) && pd.healthBlue <= pd.joniHealthBlue;
            pd.healthBlue = Mathf.Max(0, pd.healthBlue - 1);
            lastBlue = pd.healthBlue;
            EventRegister.SendEvent("HERO DAMAGED");
            if (joniMask) { hiveGrowing = true; hiveSince = Time.time; }
            return wild;
        }

        /// <summary>
        /// 0.9.285: shedding weight (ShellShed). One lifeblood mask off the bar: a wild one first, banked for
        /// good (as resting at a bench would bank it); any other is put back by the next bench. True if wild.
        /// </summary>
        internal static int WildHeld => wildHeld;
        internal static int CharmMasks(PlayerData pd) => CharmBlue(pd);

        private static int wildGrace;

        /// <summary>0.9.291: a shed lifeseed struck back into a mask: the next rise in lifeblood counts as wild, wherever it happens.</summary>
        internal static void ExpectWild(int n)
        {
            wildGrace += n;
        }

        internal static bool Shed()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || pd.healthBlue <= 0) return false;
            bool wild = wildHeld > 0;
            if (wild) wildHeld--;
            pd.healthBlue = Mathf.Max(0, pd.healthBlue - 1);
            lastBlue = pd.healthBlue;
            EventRegister.SendEvent("HERO DAMAGED");   // the HUD redraws its masks, as for the grenade
            // 0.9.291 (user): a shed wild mask isn't banked; it becomes a lifeseed that follows the Knight (ShedSeeds).
            return wild;
        }

        /// <summary>
        /// 0.9.285: the Shell's hatching (Hub/ShellHatch): the cocoon's lifeseeds count as wild in Dirtmouth,
        /// before any descent, until the Knight leaves the room.
        /// </summary>
        internal static bool WildInTown;

        /// <summary>
        /// A lifeseed put back: its mask returns to the bar, wild again if it was. While Hiveblood is
        /// still growing a Joni mask back, it waits until that one's back (0.9.43): the HUD would put
        /// it in the growing mask's slot, the two drawn over each other.
        /// </summary>
        internal static void ReturnFromGrenade(bool wasWild)
        {
            if (hiveGrowing && HiveJoni(PlayerData.instance))
            {
                waitingReturns.Add(wasWild);
                BorrowedLightMod.Instance.Log("Shell: the lifeseed's mask waits for Hiveblood to grow its Joni mask back");
                return;
            }
            PutBackNow(wasWild);
        }

        private static void PutBackNow(bool wasWild)
        {
            if (wasWild) wildHeld++;
            returning++;
            returningUntil = Time.time + 2f;
            EventRegister.SendEvent("ADD BLUE HEALTH");
        }

        /// <summary>
        /// Sitting at any bench (0.9.46; it was only on coming home before): the wild lifeblood still
        /// held goes into the bank for good, and the bench's refill tops up to it at once, with a
        /// notice saying what every bench now gives.
        /// </summary>
        private static void BankAtBench()
        {
            if (wildHeld <= 0) return;
            int held = Mathf.Min(wildHeld, Mathf.Max(0, lastBlue) + returning);
            wildHeld = 0;
            Bank(held, "rested with at a bench");
        }

        /// <summary>Called as a loop ends: the wild lifeblood brought home goes into the bank.</summary>
        public static void BankOnReturn()
        {
            if (!IsShell) { wildHeld = 0; return; }
            PlayerData pd = PlayerData.instance;
            int brought = Mathf.Min(wildHeld, pd != null ? pd.healthBlue : 0);
            wildHeld = 0;
            if (brought <= 0)
            {
                BorrowedLightMod.Instance.Log($"Shell: no wild lifeblood brought home (bank stays {BorrowedLightMod.LS.ShellBankedBlue})");
                return;
            }
            Bank(brought, "brought home");
        }

        /// <summary>Banked masks not yet announced: the next bench's refill shows the notice.</summary>
        private static int toAnnounce;

        private static void Bank(int masks, string how)
        {
            if (masks <= 0) return;
            int max = BorrowedLightMod.GS.ShellBankMax;
            int before = BorrowedLightMod.LS.ShellBankedBlue;
            BorrowedLightMod.LS.ShellBankedBlue = max > 0 ? Mathf.Min(max, before + masks) : before + masks;
            int added = BorrowedLightMod.LS.ShellBankedBlue - before;
            toAnnounce += added;
            if (BorrowedLightMod.LS.Watch != null) BorrowedLightMod.LS.Watch.Banked += added;   // 0.9.293: for the room log
            BorrowedLightMod.Instance.Log($"Shell: {masks} wild lifeblood {how}; bank {before} -> {BorrowedLightMod.LS.ShellBankedBlue}" +
                (added < masks ? $" (the bank holds {max} at most)" : ""));
        }

        /// <summary>What the charms give at a bench, as the game counts it.</summary>
        private static int CharmBlue(PlayerData pd, bool joni = true)
        {
            int blue = 0;
            if (pd.GetBool("equippedCharm_8")) blue += 2;    // Lifeblood Heart
            if (pd.GetBool("equippedCharm_9")) blue += 4;    // Lifeblood Core
            if (joni && pd.GetBool("equippedCharm_27")) blue += pd.joniHealthBlue;   // Joni's Blessing
            return blue;
        }

        /// <summary>
        /// After the game's own bench refresh has played out: lifeblood up to the charms' plus the
        /// bank (plus, mid-loop, the wild masks still held). Masks are added the way a lifeblood
        /// cocoon adds them, so the HUD shows them.
        /// </summary>
        private static float refillSince;

        internal static bool Refilling => refilling;

        /// <summary>What a bench fills lifeblood up to: the charms' and the bank, and the wild masks still held.</summary>
        private static int BenchTarget(PlayerData pd) =>
            CharmBlue(pd) + BorrowedLightMod.LS.ShellBankedBlue + wildHeld;

        private static float underSince = -1f, redrawnUntil;

        /// <summary>
        /// 0.9.297 (user: a gap in the masks): the target is worked out again before each mask, since a charm put on
        /// or taken off meanwhile has the game redraw the bar at what the charms give. A mask counts only once the
        /// HUD has drawn it; the refill waits for a HUD that's still busy rather than setting the lifeblood unseen.
        /// </summary>
        private static IEnumerator Refill()
        {
            refilling = true;
            refillSince = Time.time;
            yield return new WaitForSeconds(1f);
            PlayerData pd = PlayerData.instance;
            if (pd == null || !IsShell) { refilling = false; yield break; }

            int before = pd.healthBlue, seen = pd.healthBlue;
            float stuck = 0f;
            while (true)
            {
                pd = PlayerData.instance;
                if (pd == null || !IsShell) { refilling = false; yield break; }
                refillSince = Time.time;
                if (!pd.atBench && pd.healthBlue < seen) break;   // up again, and struck since
                if (pd.healthBlue >= BenchTarget(pd)) break;
                if (Run.LifebloodBar.AddOne())
                {
                    stuck = 0f;
                    seen = pd.healthBlue;
                    yield return new WaitForSeconds(0.08f);
                    continue;
                }
                seen = pd.healthBlue;
                stuck += Time.deltaTime;
                if (stuck > 10f)
                {
                    BorrowedLightMod.Instance.LogWarn($"Shell: the HUD took no lifeblood for 10s (its machine: {Run.LifebloodBar.State}); set to {BenchTarget(pd)} from {pd.healthBlue}, to be drawn when it can");
                    pd.healthBlue = BenchTarget(pd);
                    lastBlue = pd.healthBlue;
                    break;
                }
                yield return null;
            }
            if (pd.healthBlue != before)
                BorrowedLightMod.Instance.Log($"Shell: bench lifeblood {before} -> {pd.healthBlue} (charms {CharmBlue(pd)}, bank {BorrowedLightMod.LS.ShellBankedBlue}{(wildHeld > 0 ? $", {wildHeld} wild kept" : "")})");
            lastBlue = pd.healthBlue;
            refilling = false;
            if (toAnnounce <= 0 && charmHintHeld) GameManager.instance.StartCoroutine(CharmHintNow());
            if (toAnnounce > 0)
            {
                int added = toAnnounce;
                toAnnounce = 0;
                GameManager.instance.StartCoroutine(BloodbankNotice(added, BorrowedLightMod.LS.ShellBankedBlue));
            }
        }

        /// <summary>
        /// "Bloodbank +2" in lifeblood blue in the middle of the screen, and under it what that
        /// means: every bench now gives that much more lifeblood. Rises a little and fades.
        /// </summary>
        private static bool noticeShowing, charmHintHeld;

        private static IEnumerator CharmHintNow()
        {
            charmHintHeld = false;
            // 0.9.295: the bench may still be settling ("Resting Init"): given a moment, not left for the next bench.
            for (float t = 0f; t < 3f; t += 0.3f)
            {
                yield return new WaitForSeconds(0.3f);
                PlayerData pd = PlayerData.instance;
                if (pd == null || !pd.atBench || pd.charmBenchMsg) break;
                if (Hub.CharmHint.ShowNow("after the Bloodbank notice")) yield break;
            }
            BorrowedLightMod.Instance.Log("Shell: the charm hint left for the next bench (the Knight got up, or it's been seen)");
        }

        private static IEnumerator BloodbankNotice(int added, int total)
        {
            noticeShowing = true;
            try { yield return BloodbankNoticeShown(added, total); }
            finally
            {
                noticeShowing = false;
            }
            if (charmHintHeld) GameManager.instance.StartCoroutine(CharmHintNow());
        }

        private static IEnumerator BloodbankNoticeShown(int added, int total)
        {
            BorrowedLightMod.Instance.Log($"Shell: notice: Bloodbank +{added} ({total} in all)");
            GameObject canvas = Hud.Canvas("BorrowedLight Bloodbank", 70, out CanvasGroup group);
            UnityEngine.UI.Text big = Hud.Label(canvas.transform, "Bank", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), 54, TextAnchor.MiddleCenter);
            big.text = $"Bloodbank +{added}";   // 0.9.298 (user): what was just banked; the line under it has the total
            big.color = new Color(0.55f, 0.85f, 1f);
            UnityEngine.UI.Text small = Hud.Label(canvas.transform, "Means", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), 30, TextAnchor.MiddleCenter);
            small.text = $"Banked for good: every bench now gives {total} more lifeblood";
            small.rectTransform.sizeDelta = new Vector2(1400f, 60f);
            big.rectTransform.sizeDelta = new Vector2(1000f, 80f);
            Vector2 bigStart = big.rectTransform.anchoredPosition, smallStart = small.rectTransform.anchoredPosition;
            const float fadeIn = 0.5f, hold = 3f, fadeOut = 1.2f;
            for (float t = 0f; t < fadeIn + hold + fadeOut; t += Time.unscaledDeltaTime)
            {
                if (canvas == null) yield break;
                float a = t < fadeIn ? t / fadeIn : t < fadeIn + hold ? 1f : 1f - (t - fadeIn - hold) / fadeOut;
                group.alpha = Hud.Playing() ? Mathf.Clamp01(a) : 0f;
                Vector2 rise = Vector2.up * 14f * Mathf.Clamp01(t / (fadeIn + hold));
                big.rectTransform.anchoredPosition = bigStart + rise;
                small.rectTransform.anchoredPosition = smallStart + rise;
                yield return null;
            }
            if (canvas != null) Object.Destroy(canvas);
        }

        // ---- Bloodburst ----

        private static void OnTakeDamage(On.HeroController.orig_TakeDamage orig, HeroController self,
            GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType)
        {
            int before = PlayerData.instance != null ? PlayerData.instance.healthBlue : 0;
            HashSet<int> shown = before > 0 && BurstActive && BorrowedLightMod.GS.ScoutLifebloodHit && !scoutedHit ? ActiveNow() : null;
            orig(self, go, damageSide, damageAmount, hazardType);
            if (!BurstActive || PlayerData.instance == null) return;
            int broken = before - PlayerData.instance.healthBlue;
            if (broken > 0) ShellGrenade.LookForSplatAgain();
            // A blow on the Joni masks with Hiveblood on starts it growing one back (or over again).
            if (broken > 0 && HiveJoni(PlayerData.instance) && before - broken < PlayerData.instance.joniHealthBlue)
            { hiveGrowing = true; hiveSince = Time.time; }
            if (broken > 0 && shown != null)
            {
                scoutedHit = true;
                GameManager.instance.StartCoroutine(ScoutHit(shown));
            }
            if (broken > 0) BurstAt(self.transform.position, broken, self.gameObject,
                BorrowedLightMod.GS.ShellBurstRadius, BorrowedLightMod.GS.ShellBurstNailMultiple, "lifeblood");
        }

        // ---- Scouting the game's own lifeblood break (0.9.40), for the grenade's look ----

        private static bool scoutedHit;

        private static HashSet<int> ActiveNow() =>
            new HashSet<int>(Object.FindObjectsOfType<Transform>().Select(t => t.GetInstanceID()));

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";

        /// <summary>What turned up in the moments after a lifeblood mask broke, and what it sounded like.</summary>
        private static IEnumerator ScoutHit(HashSet<int> before)
        {
            var seen = new HashSet<int>(before);
            var lines = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.05f + i * 0.1f);
                foreach (Transform t in Object.FindObjectsOfType<Transform>())
                {
                    if (t == null || !seen.Add(t.GetInstanceID())) continue;
                    if (lines.Count >= 80) continue;
                    string parts = string.Join(", ", t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name));
                    tk2dSpriteAnimator a = t.GetComponent<tk2dSpriteAnimator>();
                    string clip = a != null && a.CurrentClip != null ? $" playing {a.CurrentClip.name} ({a.Library?.name})" : "";
                    lines.Add($"{PathOf(t)} ({t.gameObject.scene.name}): {parts}{clip}");
                }
            }
            var sounds = Object.FindObjectsOfType<AudioSource>().Where(a => a != null && a.isPlaying && a.clip != null && !a.loop)
                .Select(a => $"{a.clip.name} from {PathOf(a.transform)}").Distinct();
            BorrowedLightMod.Instance.Log("Shell scouting: a lifeblood mask broke; what appeared:\n    " + string.Join("\n    ", lines) +
                "\n  playing: " + string.Join("; ", sounds));
        }

        /// <summary>A lifeblood burst: Bloodburst at the Knight, or a lifeseed grenade where it lands.</summary>
        internal static void BurstAt(Vector2 at, int masks, GameObject source, float reach, float nailMultiple, string what)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || GameManager.instance == null) return;
            float radius = Mathf.Max(0.5f, reach);
            int damage = Mathf.Max(1, Mathf.RoundToInt(pd.nailDamage * nailMultiple)) * masks;
            string scene = GameManager.instance.sceneName;

            int struck = 0;
            foreach (HealthManager h in Object.FindObjectsOfType<HealthManager>()
                .Where(h => h != null && !h.isDead && h.gameObject.activeInHierarchy && SceneObjects.IsLiveFoe(h.gameObject, scene)))
            {
                Vector2 to = (Vector2)h.transform.position - at;
                if (to.magnitude > radius) continue;
                h.Hit(new HitInstance
                {
                    Source = source,
                    AttackType = AttackTypes.Spell,
                    DamageDealt = damage,
                    Multiplier = 1f,
                    MagnitudeMultiplier = 1f,
                    Direction = to.x >= 0f ? 0f : 180f,
                    IgnoreInvulnerable = false,
                    CircleDirection = true,
                });
                struck++;
            }
            BorrowedLightMod.Instance.Log($"Shell: {masks} {what} burst for {damage}, {struck} enemies within {radius:0.0}");
            BlueRing.Play(at, radius);
        }
    }

    /// <summary>The burst's look: a pale blue ring that spreads to the burst's reach and fades.</summary>
    internal sealed class BlueRing : MonoBehaviour
    {
        private static Sprite ring;
        private SpriteRenderer sr;
        private float radius, t;
        private const float Duration = 0.35f;

        public static void Play(Vector2 at, float radius)
        {
            var go = new GameObject("BorrowedLight Lifeblood Burst");
            go.transform.position = new Vector3(at.x, at.y, -0.5f);
            var r = go.AddComponent<BlueRing>();
            r.radius = radius;
            r.sr = go.AddComponent<SpriteRenderer>();
            r.sr.sprite = Ring();
            r.sr.sortingOrder = 30;
            r.Step();
        }

        private static Sprite Ring()
        {
            if (ring != null) return ring;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;   // 0 at the centre, 1 at the edge
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.1f);       // a bright band near the rim
                    float fill = d < 1f ? 0.18f * d : 0f;                               // and a faint wash inside
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(edge, fill)));
                }
            tex.Apply();
            // 64 pixels to a unit: the ring is 2 units across at scale 1, so its scale is its radius.
            ring = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return ring;
        }

        private void Update()
        {
            t += Time.deltaTime;
            if (t >= Duration) { Destroy(gameObject); return; }
            Step();
        }

        private void Step()
        {
            float k = t / Duration;
            transform.localScale = Vector3.one * radius * Mathf.Lerp(0.3f, 1f, 1f - (1f - k) * (1f - k));
            sr.color = new Color(0.55f, 0.8f, 1f, 0.9f * (1f - k));
        }
    }
}
