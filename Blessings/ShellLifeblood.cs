using System.Collections;
using System.Linq;
using Modding;
using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// The Shell and lifeblood: a big blue porcupine.
    ///
    /// Bloodbank (the Shell's own, from the start): lifeblood picked up in the wild during a loop
    /// (cocoons, mostly) that's still on the Knight when they come home is banked for good. Every
    /// bench sit then tops the Knight's lifeblood up to the charms' own (Lifeblood Heart, Lifeblood
    /// Core, Joni's Blessing) plus the bank, the way Lifeblood Core does: a charm-free Lifeblood
    /// Core that grows with each loop. Wild masks still held also survive a bench in the middle of a
    /// loop (the game would wipe them); they're banked only once the Knight is home.
    ///
    /// Bursting Blue (the Shell's right favor): each lifeblood mask that breaks releases a pulse that
    /// hurts every enemy within ShellBurstRadius, for ShellBurstNailMultiple times the nail's damage.
    ///
    /// Lifeblood is counted from the save's healthBlue each frame. Wild masks are taken to sit on
    /// top: a hit takes them first.
    /// </summary>
    internal static class ShellLifeblood
    {
        private static bool InRun => DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun;
        public static bool IsShell => InRun && BlessingRules.Current?.Id == "Shell";
        public static bool BurstActive => IsShell && (DeityRunMod.LS.RightFavor || DeityRunMod.GS.TestRightFavor);

        /// <summary>Wild lifeblood picked up this loop and not yet lost. Gone with a quit (so is the lifeblood).</summary>
        private static int wildHeld;
        private static int lastBlue = -1;
        private static bool refilling;

        public static void Hook()
        {
            ModHooks.HeroUpdateHook += Watch;
            ModHooks.SavegameLoadHook += _ => { wildHeld = 0; lastBlue = -1; };
            ModHooks.NewGameHook += () => { wildHeld = 0; lastBlue = -1; };
            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value && IsShell && !refilling)
                    GameManager.instance.StartCoroutine(Refill());
                return value;
            };
            On.HeroController.TakeDamage += OnTakeDamage;
        }

        // ---- Bloodbank ----

        private static void Watch()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !IsShell) { lastBlue = -1; return; }
            int blue = pd.healthBlue;
            if (lastBlue < 0 || refilling || pd.atBench) { lastBlue = blue; return; }
            if (blue > lastBlue && DeityRunMod.LS.LoopActive)
            {
                wildHeld += blue - lastBlue;
                DeityRunMod.Instance.Log($"Shell: wild lifeblood picked up ({wildHeld} held this loop)");
            }
            else if (blue < lastBlue && wildHeld > 0)
            {
                wildHeld = Mathf.Max(0, wildHeld - (lastBlue - blue));
            }
            lastBlue = blue;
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
                DeityRunMod.Instance.Log($"Shell: no wild lifeblood brought home (bank stays {DeityRunMod.LS.ShellBankedBlue})");
                return;
            }
            int max = DeityRunMod.GS.ShellBankMax;
            int before = DeityRunMod.LS.ShellBankedBlue;
            DeityRunMod.LS.ShellBankedBlue = max > 0 ? Mathf.Min(max, before + brought) : before + brought;
            DeityRunMod.Instance.Log($"Shell: {brought} wild lifeblood brought home; bank {before} -> {DeityRunMod.LS.ShellBankedBlue}");
        }

        /// <summary>What the charms give at a bench, as the game counts it.</summary>
        private static int CharmBlue(PlayerData pd)
        {
            int blue = 0;
            if (pd.GetBool("equippedCharm_8")) blue += 2;    // Lifeblood Heart
            if (pd.GetBool("equippedCharm_9")) blue += 4;    // Lifeblood Core
            if (pd.GetBool("equippedCharm_27")) blue += pd.joniHealthBlue;   // Joni's Blessing
            return blue;
        }

        /// <summary>
        /// After the game's own bench refresh has played out: lifeblood up to the charms' plus the
        /// bank (plus, mid-loop, the wild masks still held). Masks are added the way a lifeblood
        /// cocoon adds them, so the HUD shows them.
        /// </summary>
        private static IEnumerator Refill()
        {
            refilling = true;
            yield return new WaitForSeconds(1f);
            PlayerData pd = PlayerData.instance;
            if (pd == null || !IsShell) { refilling = false; yield break; }

            int bank = DeityRunMod.LS.ShellBankedBlue;
            int keep = DeityRunMod.LS.LoopActive ? wildHeld : 0;
            int target = CharmBlue(pd) + bank + keep;
            int missing = target - pd.healthBlue;
            if (missing > 0)
            {
                int before = pd.healthBlue;
                for (int i = 0; i < missing; i++)
                {
                    EventRegister.SendEvent("ADD BLUE HEALTH");
                    yield return new WaitForSeconds(0.08f);
                }
                yield return new WaitForSeconds(0.3f);
                if (pd.healthBlue < target)
                {
                    DeityRunMod.Instance.Log($"Shell: the HUD added {pd.healthBlue - before} of {missing}; setting the rest directly");
                    pd.healthBlue = target;
                }
                DeityRunMod.Instance.Log($"Shell: bench lifeblood {before} -> {pd.healthBlue} (charms {CharmBlue(pd)}, bank {bank}{(keep > 0 ? $", {keep} wild kept" : "")})");
            }
            lastBlue = pd.healthBlue;
            refilling = false;
        }

        // ---- Bursting Blue ----

        private static void OnTakeDamage(On.HeroController.orig_TakeDamage orig, HeroController self,
            GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType)
        {
            int before = PlayerData.instance != null ? PlayerData.instance.healthBlue : 0;
            orig(self, go, damageSide, damageAmount, hazardType);
            if (!BurstActive || PlayerData.instance == null) return;
            int broken = before - PlayerData.instance.healthBlue;
            if (broken > 0) Burst(self, broken);
        }

        private static void Burst(HeroController hero, int masks)
        {
            PlayerData pd = PlayerData.instance;
            float radius = Mathf.Max(0.5f, DeityRunMod.GS.ShellBurstRadius);
            int damage = Mathf.Max(1, Mathf.RoundToInt(pd.nailDamage * DeityRunMod.GS.ShellBurstNailMultiple)) * masks;
            Vector2 at = hero.transform.position;
            string scene = GameManager.instance.sceneName;

            int struck = 0;
            foreach (HealthManager h in Object.FindObjectsOfType<HealthManager>()
                .Where(h => h != null && !h.isDead && h.gameObject.activeInHierarchy && SceneObjects.IsLive(h.gameObject, scene)))
            {
                Vector2 to = (Vector2)h.transform.position - at;
                if (to.magnitude > radius) continue;
                h.Hit(new HitInstance
                {
                    Source = hero.gameObject,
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
            DeityRunMod.Instance.Log($"Shell: {masks} lifeblood burst for {damage}, {struck} enemies within {radius:0.0}");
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
            var go = new GameObject("DeityRun Lifeblood Burst");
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
