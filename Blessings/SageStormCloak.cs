using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Stormcaller's (the Sage's right favor) newer parts, 0.9.210.
    ///
    /// Cyclone Slash, Magnet: for 33 soul, foes within <see cref="GlobalSettings.SageMagnetRadius"/>
    /// and in sight are pulled in to the Knight over <see cref="GlobalSettings.SageMagnetPullTime"/>
    /// seconds, then one discharge strikes everything in reach (<see cref="GlobalSettings.SageMagnetDamage"/>
    /// each). Big foes and guardians aren't pulled (they're still struck), nor wall and ceiling
    /// crawlers (pulled off their surface they'd hang in the air); a pull stops short of walls, and
    /// a walking foe is only pulled along the ground. It gathers a crowd for Great Slash's chain.
    ///
    /// Storm Cloak: Dream Nail with Down, with three charges from Resonance (0.11.11) or a full soul vessel (<see cref="GlobalSettings.SageCloakSoul"/>),
    /// drapes the Knight in lightning. The next <see cref="GlobalSettings.SageCloakCharges"/> blows
    /// from an enemy's body or its attacks don't land: the enemy is zapped
    /// (<see cref="GlobalSettings.SageCloakDamage"/>) and pushed back, and the Knight has a moment's
    /// grace. Projectiles, spikes and acid still hurt. It fades after <see cref="GlobalSettings.SageCloakDuration"/>
    /// seconds if not spent; once it's gone it's ready again after <see cref="GlobalSettings.SageCloakCooldown"/>
    /// seconds. Its state is on the HUD (StormCloakHud): the charges while worn, the countdown while
    /// it recovers.
    /// </summary>
    internal sealed partial class SageLightningArts
    {
        // ---------------------------------------------------------------- Cyclone Slash: Magnet

        private static bool Big(HealthManager h)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            string guardianScene = ls?.Layout?.GuardianId != null ? Generation.GuardianPool.Get(ls.Layout.GuardianId)?.Scene : null;
            bool inArena = ls != null && ls.LoopActive && GameManager.instance != null && GameManager.instance.sceneName == guardianScene;
            return h.hp >= BorrowedLightMod.GS.SageStunBigHp || inArena;
        }

        /// <summary>Not to be moved: what clings to walls, and the practice dummy, which stands in the ground (0.11.27).</summary>
        private static bool Clings(HealthManager h) => Planted(h) || h.GetComponent("Crawler") != null || h.GetComponent("Climber") != null;

        private static bool Planted(HealthManager h) => h.GetComponent<Challenges.PracticeDummy>() != null;

        private IEnumerator Magnet(Vector3 at)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            float radius = gs.SageMagnetRadius;
            List<HealthManager> near = Foes().Where(h => Reach(at, h) <= radius && InSight(at, Aim(at, h))).ToList();
            if (near.Count == 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    RaycastHit2D wall = Physics2D.Raycast(at, dir, radius * 0.7f, 1 << 8);
                    Strike(at, at + dir * (wall.collider != null ? wall.distance : radius * 0.7f), flash: false);
                }
                PlayCrackle(at);
                BorrowedLightMod.Instance.Log("Sage: Cyclone Slash's magnet: nothing in reach");
                yield break;
            }

            // The pull: each foe that can be moved slides in toward the Knight, stopping short of
            // walls and a little way off the Knight.
            var moves = new List<(HealthManager h, Rigidbody2D rb, Vector3 from, Vector3 to)>();
            var stayed = new List<string>();
            foreach (HealthManager h in near)
            {
                if (Big(h) || Clings(h)) { stayed.Add(h.name); continue; }
                Vector3 c = Centre(h.gameObject);
                Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
                bool walks = rb != null && !rb.isKinematic && rb.gravityScale > 0f;
                Vector3 toKnight = at - c;
                if (walks) toKnight.y = 0f;
                toKnight.z = 0f;
                float dist = toKnight.magnitude;
                float travel = Mathf.Max(0f, dist - Mathf.Max(0.5f, gs.SageMagnetClose));
                if (travel <= 0.05f) continue;
                Vector3 dir = toKnight / dist;
                Collider2D col = h.GetComponent<Collider2D>();
                float half = col != null ? Mathf.Abs(Vector3.Dot(col.bounds.extents, new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), 0f))) : 0.5f;
                RaycastHit2D wall = Physics2D.Raycast(c, dir, travel + half, 1 << 8);
                if (wall.collider != null) travel = Mathf.Max(0f, wall.distance - half - 0.1f);
                Vector3 from = h.transform.position;
                moves.Add((h, rb, from, from + dir * travel));
                Strike(at, c, flash: false);
            }
            PlayCrackle(at);

            float T = Mathf.Max(0.05f, gs.SageMagnetPullTime), t = 0f;
            while (t < T)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / T));
                foreach (var m in moves)
                {
                    if (m.h == null || m.h.isDead) continue;
                    Vector3 p = Vector3.Lerp(m.from, m.to, k);
                    if (m.rb != null) { m.rb.velocity = Vector2.zero; m.rb.position = p; }
                    else m.h.transform.position = p;
                }
                yield return null;
            }

            // The discharge: everything in reach, pulled or not.
            int damage = Spell(gs.SageMagnetDamage), soul = 0;
            var struck = new List<string>();
            foreach (HealthManager h in Foes().Where(f => Reach(at, f) <= radius && InSight(at, Aim(at, f))))
            {
                Vector3 c = Centre(h.gameObject);
                Strike(at, c);
                Zap(h, damage, at);
                soul += Gives();
                struck.Add(h.name);
            }
            Sparks(at, 0.35f);
            PlayCrackle(at);
            BorrowedLightMod.Instance.Log($"Sage: Cyclone Slash's magnet pulled {moves.Count} ({string.Join(", ", moves.Select(m => m.h != null ? m.h.name : "?"))})" +
                $"{(stayed.Count > 0 ? $", couldn't move {string.Join(", ", stayed)}" : "")}; the discharge struck {struck.Count} for {damage} each; {soul} soul back");
        }

        // ---------------------------------------------------------------- Storm Cloak

        private int cloakCharges;
        private float cloakUntil, cooldownUntil, nextCloakFx;

        internal static bool CloakWorn => instance != null && instance.cloakCharges > 0;
        internal static int CloakCharges => instance != null ? instance.cloakCharges : 0;
        internal static float CloakCooldownLeft => instance == null ? 0f : Mathf.Max(0f, instance.cooldownUntil - Time.time);
        internal static bool CloakJustReady;
        private bool cooling;

        private void Cloak()
        {
            if (hero == null) return;
            GlobalSettings gs = BorrowedLightMod.GS;
            if (cooling && Time.time >= cooldownUntil) { cooling = false; CloakJustReady = true; BorrowedLightMod.Instance.Log("Sage: Storm Cloak is ready again"); }

            if (cloakCharges > 0)
            {
                if (hero.cState.dead || Time.time >= cloakUntil) { CloakOff(hero.cState.dead ? "the Knight fell" : "it faded"); return; }
                if (gs.SageCloakFlicker > 0f && Time.time >= nextCloakFx)
                {
                    // Draped in lightning: a small arc passes over the Knight now and then. 0.11.27 (user: too flashy): one at a
                    // time, fainter and without sparks. At seven a second, each with its sparks, the Knight couldn't be seen.
                    nextCloakFx = Time.time + gs.SageCloakFlicker * Random.Range(0.7f, 1.3f);
                    Vector3 c = Centre(hero.gameObject);
                    float from = Random.Range(0f, 360f), to = from + Random.Range(100f, 180f);
                    Arclet(c + Round(from, 0.65f), c + Round(to, 0.65f), Mathf.Clamp01(gs.SageCloakShine));
                }
                return;
            }

            HeroActions input = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (input == null || GameManager.instance == null || GameManager.instance.isPaused || !Hud.Playing()) return;
            if (!(input.dreamNail.WasPressed && input.down.IsPressed)) return;
            if (!hero.acceptingInput || hero.cState.transitioning || hero.cState.dead || !HasCloak) return;
            PlayerData pd = PlayerData.instance;
            int cost = Mathf.Max(0, gs.SageCloakSoul);
            if (Time.time < cooldownUntil)
            {
                BorrowedLightMod.Instance.Log($"Sage: Storm Cloak isn't ready ({cooldownUntil - Time.time:0}s)");
                return;
            }
            // 0.11.11 (user): everything stored first, and only without enough of it a full vessel.
            bool charged = pd != null && QuickenedMind.Spend(gs.SageCloakPrice);
            if (charged) cost = 0;
            else if (pd == null || pd.GetInt(nameof(PlayerData.MPCharge)) < cost)
            {
                BorrowedLightMod.Instance.Log($"Sage: Storm Cloak needs {gs.SageCloakPrice} charges ({QuickenedMind.Charges}) or {cost} soul ({pd?.GetInt(nameof(PlayerData.MPCharge)) ?? 0})");
                return;
            }
            if (cost > 0) hero.TakeMP(cost);
            cloakCharges = Mathf.Max(1, gs.SageCloakCharges);
            worn = true;
            cloakUntil = Time.time + Mathf.Max(1f, gs.SageCloakDuration);
            Vector3 at = Centre(hero.gameObject);
            for (int i = 0; i < 3; i++) Arclet(at, at + Round(90f + i * 120f, 1.2f), 0.85f);   // 0.11.27: three, for six and two lots of sparks
            Sparks(at, 0.15f);
            PlayCrackle(at);
            BorrowedLightMod.Instance.Log($"Sage: Storm Cloak on for {(charged ? $"{gs.SageCloakPrice} charges" : $"{cost} soul")}: the next {cloakCharges} blows are turned back ({gs.SageCloakDuration:0}s at most)");
        }

        private static Vector3 Round(float degrees, float far) => new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0f) * far;

        /// <summary>A bolt by itself, with nothing where it lands (0.11.27).</summary>
        private void Arclet(Vector3 a, Vector3 b, float shine)
        {
            a.z = b.z = hero != null ? hero.transform.position.z - 0.05f : -0.05f;
            if (!CrackBolt(a, b, shine)) new GameObject("BorrowedLight Bolt").AddComponent<BoltLine>().Init(a, b, Bolt);
        }

        // 0.9.211: whether the cloak is on, apart from its charges. CloakOff used to ask the charges,
        // which were already 0 once the last blow was turned back: a spent cloak started no cooldown
        // and could be put straight back on.
        private bool worn;

        private void CloakOff(string why)
        {
            if (!worn) return;
            worn = false;
            cloakCharges = 0;
            cooldownUntil = Time.time + Mathf.Max(0f, BorrowedLightMod.GS.SageCloakCooldown);
            cooling = true;
            BorrowedLightMod.Instance.Log($"Sage: Storm Cloak off ({why}); ready again in {BorrowedLightMod.GS.SageCloakCooldown:0}s");
        }

        /// <summary>The Cloak off and ready again at once, and nothing on the nail (the training ground's switch, 0.11.28).</summary>
        internal static void Fresh()
        {
            SageLightningArts s = instance;
            if (s == null) return;
            if (HasCloak && (s.worn || s.cooling)) CloakJustReady = true;   // the icon swells, as when it recovers by itself
            s.worn = s.cooling = s.charged = false;
            s.cloakCharges = 0;
            s.cooldownUntil = 0f;
        }

        /// <summary>A different spell has landed: the Cloak recovers a little sooner (0.11.11, user; never while it's worn).</summary>
        internal static void Quicken()
        {
            SageLightningArts s = instance;
            float by = BorrowedLightMod.GS.SageCloakQuicken;
            if (s == null || !s.cooling || by <= 0f || Time.time >= s.cooldownUntil) return;
            s.cooldownUntil -= by;
            BorrowedLightMod.Instance.Log($"Sage: Storm Cloak recovers {by:0.#}s sooner ({Mathf.Max(0f, s.cooldownUntil - Time.time):0}s left)");
        }

        private static void OnTakeDamageCloak(On.HeroController.orig_TakeDamage orig, HeroController self,
            GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType)
        {
            SageLightningArts s = instance;
            // hazardType 1 is an ordinary blow; above that are spikes, acid and the like.
            if (s != null && s.cloakCharges > 0 && Active && hazardType <= 1 && go != null && !self.cState.invulnerable)
            {
                HealthManager h = go.GetComponentInParent<HealthManager>();
                if (h != null && !h.isDead)
                {
                    s.TurnBack(self, h);
                    return;   // the cloak takes it
                }
            }
            orig(self, go, damageSide, damageAmount, hazardType);
        }

        private void TurnBack(HeroController self, HealthManager h)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            cloakCharges--;
            QuickenedMind.Sustain();   // 0.11.11: a blow turned back holds the spells' chain
            Vector3 k = Centre(self.gameObject), c = Centre(h.gameObject);
            Strike(k, c);   // one (0.11.27; two before)
            PlayCrackle(c);
            int damage = Spell(gs.SageCloakDamage);
            Zap(h, damage, k);
            bool big = Big(h), clings = Clings(h);
            if (!h.isDead && !big)
                EnemyStun.Apply(h.gameObject, Mathf.Max(0.05f, gs.SageCloakStun), new Vector2(Mathf.Sign(c.x - k.x == 0f ? 1f : c.x - k.x), 0.15f), Planted(h) ? 0f : gs.SageCloakPush);
            StartCoroutine(Grace(self, 0.4f));
            BorrowedLightMod.Instance.Log($"Sage: Storm Cloak turned back {h.name}: {damage} damage{(h.isDead ? ", felled" : big ? " (too big to push)" : clings ? ", held where it clings" : ", pushed back")}; {cloakCharges} left");
            if (cloakCharges <= 0) CloakOff("spent");
        }

        private static IEnumerator Grace(HeroController hero, float seconds)
        {
            if (hero == null || hero.cState.invulnerable) yield break;
            hero.cState.invulnerable = true;
            yield return new WaitForSeconds(seconds);
            if (hero != null) hero.cState.invulnerable = false;
        }
    }

    /// <summary>
    /// Storm Cloak on the HUD (0.9.210), where the Shell's shield icon would sit: the Sage's
    /// Shaman Stone icon, bright with the charges left while worn, dim with a countdown while it
    /// recovers, plain when it's ready (a little faded while there's neither the charges nor the soul for it). Under it, Resonance's charges (0.11.11).
    /// </summary>
    internal sealed class StormCloakHud : MonoBehaviour
    {
        private CanvasGroup group;
        private Image icon;
        private Text count;
        private RectTransform iconRect;
        private float swell;
        private const float Size = 78f;
        private static readonly Color Dim = new Color(0.32f, 0.32f, 0.36f, 0.75f);
        private static readonly Color Worn = new Color(0.65f, 0.85f, 1f, 1f);

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Storm Cloak HUD", 50, out group);
            var go = new GameObject("Storm Cloak", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            iconRect = go.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(BorrowedLightMod.GS.ShellShieldHudLeft + Size / 2f, BorrowedLightMod.GS.ShellShieldHudTop - Size / 2f);
            iconRect.sizeDelta = new Vector2(Size, Size);
            // 0.9.230: lightning behind the cloak (a Charged Lumafly's frame, still), and over it,
            // flickering, while the cloak is worn. Made first so the icon draws over the one behind.
            back = Lightning(canvas.transform, "Storm Cloak Lightning Behind", false);
            go.transform.SetAsLastSibling();
            icon = go.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.useSpriteMesh = true;
            icon.sprite = CloakIcon();
            front = Lightning(canvas.transform, "Storm Cloak Lightning Over", true);
            count = Hud.Label(iconRect, "Count", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 40, TextAnchor.MiddleCenter);
            count.rectTransform.sizeDelta = new Vector2(Size, Size);
            // The charges and countdown stay readable over the lightning (0.9.230).
            if (front != null) { count.transform.SetParent(canvas.transform, true); count.transform.SetAsLastSibling(); }
        }

        private readonly List<Image> pips = new List<Image>();   // Resonance's charges (0.11.11), over the icon since 0.11.27 (user)
        private int charges;
        private float pop;

        private static int Most => QuickenedMind.Stores || QuickenedMind.Charges > 0 ? Mathf.Clamp(BorrowedLightMod.GS.SageChargesMost, 0, 9) : 0;

        /// <summary>A row of small lights, one to a charge: faint outlines once the chain can store any, bright when stored.</summary>
        private void Pips(float middle, float y)
        {
            int most = Most;
            while (pips.Count < most)
            {
                var go = new GameObject("Charge", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(group.transform, false);
                Image p = go.GetComponent<Image>();
                p.sprite = ShieldAura.Soft();
                p.raycastTarget = false;
                p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0f, 1f);
                pips.Add(p);
            }
            int have = QuickenedMind.Charges;
            if (have > charges) pop = 1f;
            charges = have;
            pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 2.5f);
            for (int i = 0; i < pips.Count; i++)
            {
                Image p = pips[i];
                p.enabled = i < most;
                if (!p.enabled) continue;
                bool on = i < have;
                float size = on ? 30f + (i == have - 1 ? 26f * Mathf.Sin(pop * Mathf.PI) : 0f) : 16f;
                p.rectTransform.sizeDelta = new Vector2(size, size);
                p.rectTransform.anchoredPosition = new Vector2(middle + (i - (most - 1) / 2f) * 24f, y);
                p.color = on ? new Color(0.8f, 0.95f, 1f, 1f) : new Color(0.75f, 0.9f, 1f, QuickenedMind.Charging ? 0.5f : 0.14f);
            }
        }

        // ---- The nail arts (0.11.27, user's idea): what a charge can be spent on besides the Cloak ----

        // In the order of SageLightningArts.Art, and shown in the inventory's: the picture, and the save's flag for it.
        private static readonly string[] artItem = { "Cyclone_Slash", "Great_Slash", "Dash_Slash" };
        private static readonly string[] artFlag = { nameof(PlayerData.hasCyclone), nameof(PlayerData.hasDashSlash), nameof(PlayerData.hasUpwardSlash) };
        private readonly List<Image> arts = new List<Image>(), artGlows = new List<Image>();

        private static List<int> KnownArts()
        {
            var known = new List<int>();
            PlayerData pd = PlayerData.instance;
            if (pd == null || !BorrowedLightMod.GS.SageArtsHud || !SageLightningArts.Active) return known;
            for (int i = 0; i < artItem.Length; i++) if (pd.GetBool(artFlag[i])) known.Add(i);
            return known;
        }

        /// <summary>
        /// The game's own picture of each art the Knight knows. Lit while the art would call lightning, with a glow behind it if a
        /// charge would pay for that and not soul; faint while it would only be a nail art. It swells as it calls lightning.
        /// </summary>
        private void Arts(List<int> known, float middle, float y)
        {
            float size = Mathf.Max(12f, BorrowedLightMod.GS.SageArtsHudSize), each = size + 8f;
            while (arts.Count < artItem.Length)
            {
                Image glow = ArtPicture("Art Glow"), art = ArtPicture(artItem[arts.Count]);
                glow.sprite = ShieldAura.Soft();
                try { art.sprite = (ItemChanger.Finder.GetItem(artItem[arts.Count])?.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value; }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Storm Cloak HUD: no picture for {artItem[arts.Count]}: {e.Message}"); }
                artGlows.Add(glow);
                arts.Add(art);
            }
            PlayerData pd = PlayerData.instance;
            bool charge = QuickenedMind.Charges >= Mathf.Max(1, BorrowedLightMod.GS.SageArtCharges);
            bool soul = pd != null && pd.GetInt(nameof(PlayerData.MPCharge)) >= BorrowedLightMod.GS.SageArtSoul;
            for (int i = 0; i < arts.Count; i++)
            {
                int place = known.IndexOf(i);
                arts[i].enabled = place >= 0 && arts[i].sprite != null;
                artGlows[i].enabled = arts[i].enabled && charge;
                if (!arts[i].enabled) continue;
                var at = new Vector2(middle + (place - (known.Count - 1) / 2f) * each, y);
                float called = Mathf.Clamp01((Time.time - SageLightningArts.CalledAt(i)) / 0.5f);
                arts[i].rectTransform.sizeDelta = new Vector2(size, size);
                arts[i].rectTransform.anchoredPosition = artGlows[i].rectTransform.anchoredPosition = at;
                arts[i].rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(called * Mathf.PI));
                arts[i].color = called < 1f ? Color.Lerp(Worn, Color.white, called) : charge || soul ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                artGlows[i].rectTransform.sizeDelta = new Vector2(size, size) * 1.7f;
                artGlows[i].color = new Color(0.55f, 0.8f, 1f, 0.45f);
            }
        }

        private Image ArtPicture(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(group.transform, false);
            Image i = go.GetComponent<Image>();
            i.preserveAspect = true;
            i.raycastTarget = false;
            i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0f, 1f);
            return i;
        }

        private Image back, front;
        private static readonly Color BackTint = new Color(0.55f, 0.8f, 1f, 0.55f);
        private static readonly Color FrontTint = new Color(0.8f, 0.95f, 1f, 0.45f);   // 0.8 before 0.11.27 (user: calmer)

        /// <summary>
        /// A lightning picture at the icon's place, a little larger than it: the Charged Lumafly's
        /// "Zap" clip (GS.SageArtHitClip), its frames turned into UI pictures. The one behind holds a
        /// single frame; the one over plays the clip on a loop. Null if the lumafly wasn't kept.
        /// </summary>
        private Image Lightning(Transform canvas, string name, bool animated)
        {
            tk2dSpriteAnimation lib = SageLightningArts.ZapLibrary;
            tk2dSpriteAnimationClip clip = lib?.GetClipByName(BorrowedLightMod.GS.SageArtHitClip) ?? lib?.clips?.FirstOrDefault(c => c != null && c.frames != null && c.frames.Length > 0);
            var frames = TkUi.Frames(clip).ToList();
            // 0.11.23 and 0.11.24 (user): the clip's second picture is drawn on solid black, and its fourth has some round its edges.
            // The game's own shader never shows black, but a picture on the HUD does. Not here.
            if (animated && clip?.name == "Zap" && frames.Count == 5) { frames.RemoveAt(3); frames.RemoveAt(1); }
            if (!loggedLightning)
            {
                loggedLightning = true;
                BorrowedLightMod.Instance.Log($"Storm Cloak HUD: lightning from {(lib != null ? lib.name : "nothing (no Charged Lumafly kept)")}, clip {clip?.name ?? "none"}: {frames.Count} frame(s)" +
                    (frames.Count > 0 ? $", turned {string.Join("/", frames.Select(f => f.Turn.ToString("0")).Distinct().ToArray())}" : "") +
                    (lib != null ? $"; its clips: {string.Join(", ", lib.clips.Where(c => c != null).Select(c => c.name).ToArray())}" : ""));
            }
            if (frames.Count == 0) return null;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = iconRect.anchorMin;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = iconRect.anchoredPosition;
            float scale = Mathf.Max(0.5f, animated ? BorrowedLightMod.GS.StormCloakHudFrontScale : BorrowedLightMod.GS.StormCloakHudBackScale);
            r.sizeDelta = new Vector2(Size, Size) * scale;
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = animated ? FrontTint : BackTint;
            var anim = go.AddComponent<TkUiAnim>();
            anim.Frames = frames;
            anim.Fps = clip.fps > 0 ? clip.fps : 12f;
            anim.Playing = animated;
            anim.ShowFrame(animated ? 0 : Mathf.Clamp(BorrowedLightMod.GS.StormCloakHudBackFrame, 0, frames.Count - 1));
            if (animated) go.SetActive(false);
            return img;
        }
        private static bool loggedLightning;

        /// <summary>
        /// 0.9.222: the Mothwing Cloak's picture from the inventory (Inv_Items/Dash Cloak), not the
        /// Shaman Stone. ItemChanger's Mothwing Cloak picture if the inventory's isn't loaded, then the
        /// Shaman Stone as before.
        /// </summary>
        /// <summary>The icon as the HUD has it, its lightning behind it, in one picture for the item card (0.11.23, user).</summary>
        internal static Sprite CardPicture()
        {
            Sprite cloak = CloakIcon();
            if (cloak == null) return null;
            tk2dSpriteAnimation lib = SageLightningArts.ZapLibrary;
            List<TkUi.Frame> frames = TkUi.Frames(lib?.GetClipByName(BorrowedLightMod.GS.SageArtHitClip));
            RenderTexture rt = null, before = RenderTexture.active;
            Material paint = null;
            try
            {
                float each = cloak.pixelsPerUnit, size = Mathf.Max(cloak.bounds.size.x, cloak.bounds.size.y) * each;
                int n = Mathf.CeilToInt(size * 2f);
                paint = new Material(Shader.Find("Sprites/Default"));
                rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32);
                RenderTexture.active = rt;
                GL.Clear(true, true, Color.clear);
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, n, n, 0);
                if (frames.Count > 0)
                {
                    TkUi.Frame f = frames[Mathf.Clamp(BorrowedLightMod.GS.StormCloakHudBackFrame, 0, frames.Count - 1)];
                    float wide = Mathf.Max(f.Sprite.bounds.size.x, f.Sprite.bounds.size.y) * f.Sprite.pixelsPerUnit;
                    Lay(paint, f.Sprite, f.Sprite.pixelsPerUnit * size * Mathf.Max(0.5f, BorrowedLightMod.GS.StormCloakHudBackScale) / wide, f.Turn, new Color(BackTint.r, BackTint.g, BackTint.b, 0.8f), n);
                }
                Lay(paint, cloak, each, 0f, Color.white, n);
                GL.PopMatrix();
                var t = new Texture2D(n, n, TextureFormat.ARGB32, false);
                t.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                Color[] px = t.GetPixels();   // the sprites' shader leaves the colours multiplied by how solid they are
                for (int i = 0; i < px.Length; i++) if (px[i].a > 0.002f) px[i] = new Color(Mathf.Min(1f, px[i].r / px[i].a), Mathf.Min(1f, px[i].g / px[i].a), Mathf.Min(1f, px[i].b / px[i].a), px[i].a);
                t.SetPixels(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Storm Cloak: the card's picture couldn't be put together: {e.Message}");
                return null;
            }
            finally
            {
                RenderTexture.active = before;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (paint != null) Object.Destroy(paint);
            }
        }

        /// <summary>A sprite in the middle of a square of pixels, by its own shape: nothing of its neighbours on the sheet.</summary>
        private static void Lay(Material paint, Sprite s, float each, float turn, Color tint, int n)
        {
            Vector2[] at = s.vertices, uv = s.uv;
            ushort[] three = s.triangles;
            Vector2 middle = s.bounds.center;
            float c = Mathf.Cos(turn * Mathf.Deg2Rad), d = Mathf.Sin(turn * Mathf.Deg2Rad);
            paint.mainTexture = s.texture;
            paint.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            GL.Color(tint);
            foreach (ushort i in three)
            {
                Vector2 p = (at[i] - middle) * each;
                GL.TexCoord2(uv[i].x, uv[i].y);
                GL.Vertex3(n / 2f + p.x * c - p.y * d, n / 2f - (p.x * d + p.y * c), 0f);
            }
            GL.End();
        }

        internal static Sprite CardIcon => CloakIcon();

        private static Sprite cloakIcon;
        private static Sprite CloakIcon()
        {
            if (cloakIcon != null) return cloakIcon;
            string from = null;
            SpriteRenderer inv = Resources.FindObjectsOfTypeAll<SpriteRenderer>()
                .FirstOrDefault(r => r != null && r.sprite != null && r.gameObject.name == "Dash Cloak" && r.transform.parent != null && r.transform.parent.name == "Inv_Items");
            if (inv != null) { cloakIcon = inv.sprite; from = "the inventory's Dash Cloak"; }
            if (cloakIcon == null)
            {
                try { cloakIcon = (ItemChanger.Finder.GetItem("Mothwing_Cloak")?.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value; from = "ItemChanger's Mothwing Cloak"; }
                catch (System.Exception) { }
            }
            if (cloakIcon == null) return Economy.CharmExchange.Icon(19);
            BorrowedLightMod.Instance.Log($"Storm Cloak HUD: the icon is {cloakIcon.name}, from {from}");
            return cloakIcon;
        }

        private void Update()
        {
            // On the climb there's Stormblade before the Cloak, with charges to try it with: those alone, then (0.11.25).
            bool cloak = SageLightningArts.HasCloak;
            List<int> known = KnownArts();
            bool want = BorrowedLightMod.LS != null && (cloak || SageLightningArts.Active && QuickenedMind.Charges > 0 || known.Count > 0);
            if (group == null)
            {
                if (!want || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, want);
            if (group.alpha == 0f) return;
            if (icon.sprite == null) icon.sprite = CloakIcon();
            if (want) foreach (Graphic g in new Graphic[] { icon, back, count }) if (g != null) g.enabled = cloak;   // as they were while it fades
            // 0.10.23: below Resonance's marks while they're up, under the soul vessel like them.
            // 0.11.27 (user): from the top, what stores charges, the charges, and what they're for: the marks, the row, the Cloak, and
            // the nail arts. Each moves up into the place of whatever isn't there.
            float foot = QuickenedMindHud.Foot;
            float middle = foot > 0f ? BorrowedLightMod.GS.QuickenedMindHudMiddle : BorrowedLightMod.GS.ShellShieldHudLeft + Size / 2f;
            float y = foot > 0f ? -foot - 4f : BorrowedLightMod.GS.ShellShieldHudTop;
            bool row = Most > 0;
            Pips(middle, y - 12f);
            if (row) y -= 32f;
            iconRect.anchoredPosition = new Vector2(middle, y - Size / 2f);
            if (cloak) y -= Size + 14f;
            if (want) Arts(known, middle, y - BorrowedLightMod.GS.SageArtsHudSize / 2f);   // as they were while it fades
            foreach (Graphic g in new Graphic[] { back, front, count }) if (g != null) g.transform.position = iconRect.position;

            float left = SageLightningArts.CloakCooldownLeft;
            if (front != null && front.gameObject.activeSelf != SageLightningArts.CloakWorn) front.gameObject.SetActive(SageLightningArts.CloakWorn);
            if (back != null) back.color = new Color(BackTint.r, BackTint.g, BackTint.b, BackTint.a * (SageLightningArts.CloakWorn ? 1f : left > 0f ? 0.35f : 0.8f));
            if (SageLightningArts.CloakWorn)
            {
                icon.color = Worn;
                count.text = SageLightningArts.CloakCharges.ToString();
            }
            else if (left > 0f)
            {
                icon.color = Dim;
                count.text = Mathf.CeilToInt(left).ToString();
            }
            else
            {
                PlayerData pd = PlayerData.instance;
                bool full = QuickenedMind.Charges >= Mathf.Max(1, BorrowedLightMod.GS.SageCloakPrice) || pd != null && pd.GetInt(nameof(PlayerData.MPCharge)) >= BorrowedLightMod.GS.SageCloakSoul;
                icon.color = full ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                count.text = "";
            }

            if (SageLightningArts.CloakJustReady) { SageLightningArts.CloakJustReady = false; swell = 1f; }
            swell = Mathf.MoveTowards(swell, 0f, Time.unscaledDeltaTime * 3f);
            iconRect.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(swell * Mathf.PI));
        }
    }
}
