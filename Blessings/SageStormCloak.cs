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
    /// Storm Cloak: Dream Nail with Down, with a full soul vessel (<see cref="GlobalSettings.SageCloakSoul"/>),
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

        private static bool Clings(HealthManager h) => h.GetComponent("Crawler") != null || h.GetComponent("Climber") != null;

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
            int damage = Spell(gs.SageMagnetDamage);
            var struck = new List<string>();
            foreach (HealthManager h in Foes().Where(f => Reach(at, f) <= radius && InSight(at, Aim(at, f))))
            {
                Vector3 c = Centre(h.gameObject);
                Strike(at, c);
                Zap(h, damage, at);
                struck.Add(h.name);
            }
            Sparks(at, 0.35f);
            PlayCrackle(at);
            BorrowedLightMod.Instance.Log($"Sage: Cyclone Slash's magnet pulled {moves.Count} ({string.Join(", ", moves.Select(m => m.h != null ? m.h.name : "?"))})" +
                $"{(stayed.Count > 0 ? $", couldn't move {string.Join(", ", stayed)}" : "")}; the discharge struck {struck.Count} for {damage} each");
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
                if (Time.time >= nextCloakFx)
                {
                    // Draped in lightning: small arcs flicker over the Knight.
                    nextCloakFx = Time.time + 0.14f;
                    Vector3 c = Centre(hero.gameObject);
                    Vector2 a = Random.insideUnitCircle.normalized * 0.75f, b = Random.insideUnitCircle.normalized * 0.75f;
                    Strike(c + (Vector3)a, c + (Vector3)b, flash: false);
                    if (Random.value < 0.35f) Sparks(c + (Vector3)(Random.insideUnitCircle * 0.5f), 0.1f);
                }
                return;
            }

            HeroActions input = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (input == null || GameManager.instance == null || GameManager.instance.isPaused || !Hud.Playing()) return;
            if (!(input.dreamNail.WasPressed && input.down.IsPressed)) return;
            if (!hero.acceptingInput || hero.cState.transitioning || hero.cState.dead) return;
            PlayerData pd = PlayerData.instance;
            int cost = Mathf.Max(0, gs.SageCloakSoul);
            if (Time.time < cooldownUntil)
            {
                BorrowedLightMod.Instance.Log($"Sage: Storm Cloak isn't ready ({cooldownUntil - Time.time:0}s)");
                return;
            }
            if (pd == null || pd.GetInt(nameof(PlayerData.MPCharge)) < cost)
            {
                BorrowedLightMod.Instance.Log($"Sage: Storm Cloak needs {cost} soul ({pd?.GetInt(nameof(PlayerData.MPCharge)) ?? 0})");
                return;
            }
            hero.TakeMP(cost);
            cloakCharges = Mathf.Max(1, gs.SageCloakCharges);
            worn = true;
            cloakUntil = Time.time + Mathf.Max(1f, gs.SageCloakDuration);
            Vector3 at = Centre(hero.gameObject);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                Strike(at, at + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 1.4f, flash: false);
            }
            Sparks(at, 0.35f);
            PlayCrackle(at);
            BorrowedLightMod.Instance.Log($"Sage: Storm Cloak on for {cost} soul: the next {cloakCharges} blows are turned back ({gs.SageCloakDuration:0}s at most)");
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
            Vector3 k = Centre(self.gameObject), c = Centre(h.gameObject);
            Strike(k, c);
            Strike(k + Vector3.up * 0.25f, c);
            PlayCrackle(c);
            int damage = Spell(gs.SageCloakDamage);
            Zap(h, damage, k);
            bool big = Big(h), clings = Clings(h);
            if (!h.isDead && !big)
                EnemyStun.Apply(h.gameObject, Mathf.Max(0.05f, gs.SageCloakStun), new Vector2(Mathf.Sign(c.x - k.x == 0f ? 1f : c.x - k.x), 0.15f), gs.SageCloakPush);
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
    /// recovers, plain when it's ready (a little faded while the soul vessel isn't full).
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

        private Image back, front;
        private static readonly Color BackTint = new Color(0.55f, 0.8f, 1f, 0.55f);
        private static readonly Color FrontTint = new Color(0.8f, 0.95f, 1f, 0.8f);

        /// <summary>
        /// A lightning picture at the icon's place, a little larger than it: the Charged Lumafly's
        /// "Zap" clip (GS.SageArtHitClip), its frames turned into UI pictures. The one behind holds a
        /// single frame; the one over plays the clip on a loop. Null if the lumafly wasn't kept.
        /// </summary>
        private Image Lightning(Transform canvas, string name, bool animated)
        {
            tk2dSpriteAnimation lib = SageLightningArts.ZapLibrary;
            tk2dSpriteAnimationClip clip = lib?.GetClipByName(BorrowedLightMod.GS.SageArtHitClip) ?? lib?.clips?.FirstOrDefault(c => c != null && c.frames != null && c.frames.Length > 0);
            var frames = TkUi.Frames(clip);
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
            bool want = BorrowedLightMod.LS != null && SageLightningArts.Active;
            if (group == null)
            {
                if (!want || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, want);
            if (group.alpha == 0f) return;
            if (icon.sprite == null) icon.sprite = CloakIcon();
            // 0.10.23: below Quickened Mind's marks while they're up, under the soul vessel like them.
            float foot = QuickenedMindHud.Foot;
            iconRect.anchoredPosition = foot > 0f
                ? new Vector2(BorrowedLightMod.GS.QuickenedMindHudMiddle, -foot - 6f - Size / 2f)
                : new Vector2(BorrowedLightMod.GS.ShellShieldHudLeft + Size / 2f, BorrowedLightMod.GS.ShellShieldHudTop - Size / 2f);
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
                bool full = pd != null && pd.GetInt(nameof(PlayerData.MPCharge)) >= BorrowedLightMod.GS.SageCloakSoul;
                icon.color = full ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                count.text = "";
            }

            if (SageLightningArts.CloakJustReady) { SageLightningArts.CloakJustReady = false; swell = 1f; }
            swell = Mathf.MoveTowards(swell, 0f, Time.unscaledDeltaTime * 3f);
            iconRect.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(swell * Mathf.PI));
        }
    }
}
