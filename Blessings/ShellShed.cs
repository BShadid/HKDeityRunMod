using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.285 (the user's design): shedding weight. Under Heavy Carapace, holding Focus with Up channels
    /// (the Dream Gate's use pose, "DG Warp Charge") and sheds one lifeblood mask per focus's time into the
    /// Bloodbank, again and again while it's held. A wild mask goes first and is banked for good (as resting
    /// at a bench would bank it); any other mask is simply off the bar until the next bench puts it back.
    /// Each costs a focus's soul (33); with no soul left it takes twice as long and costs nothing. The main
    /// soul vessel isn't topped up from the reserve vessels until the button is let go. This is what lets
    /// the room logic stay as it is for a weighed-down Knight: they can always shed back to full speed.
    ///
    /// A tap of Focus with Up still casts Howling Wraiths: the channel takes over only once the game's
    /// own Focus begins (the button held), or after <see cref="GlobalSettings.ShellShedHold"/> s held
    /// with too little soul for the game's Focus to begin at all.
    /// </summary>
    internal sealed class ShellShed : MonoBehaviour
    {
        private readonly FocusTakeover focus = new FocusTakeover("Shed");
        private bool channeling;
        private float progress, soulOwed, sinceBegin;
        private int reserveStash;   // 0.9.288: the reserve vessels set aside while channelling (see Begin)
        private bool soulMask;          // this mask is paid for with soul (else twice as long)
        private int shed, shedWild, mpAtStart, reserveAtStart;
        private bool clipLogged;

        private static GlobalSettings GS => BorrowedLightMod.GS;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Shed Weight");
            DontDestroyOnLoad(go);
            go.AddComponent<ShellShed>();
        }

        private static bool Allowed(HeroController hero, PlayerData pd) =>
            GS.ShellShed && ShellLifeblood.IsShell && Run.Tithes.IsOn(Run.Tithes.HeavyCarapace) && pd != null && pd.healthBlue > 0
            && hero != null && !hero.cState.dead && !hero.cState.transitioning && !hero.cState.hazardDeath && !hero.cState.hazardRespawning
            && GameManager.instance != null && !GameManager.instance.isPaused;

        private void Update()
        {
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (hero == null || pd == null || a == null) { if (channeling) End(hero, "the Knight is gone"); return; }

            if (channeling) { Channel(hero, pd, a); return; }

            if (!Allowed(hero, pd)) { focus.Reset(); return; }
            if (focus.Ready(hero, pd, a, true, Cost(), out string state)) Begin(hero, pd, state);
        }

        private static int Cost() => Mathf.Max(0, GS.ShellShedSoul);

        /// <summary>One mask's time: a focus's, with Quick Focus and Deep Focus as the game has them; twice that without soul.</summary>
        private float MaskTime(PlayerData pd)
        {
            float t = Mathf.Max(0.1f, GS.ShellShedTime);
            if (pd.GetBool("equippedCharm_7")) t *= Mathf.Max(0.05f, GS.ShellShedQuickFocus);
            if (pd.GetBool("equippedCharm_34")) t *= Mathf.Max(0.05f, GS.ShellShedDeepFocus);
            if (!soulMask) t *= Mathf.Max(1f, GS.ShellShedNoSoul);
            return t;
        }

        private void Begin(HeroController hero, PlayerData pd, string from)
        {
            // The game's own Focus is called off before it heals or drains anything more (and its sound stopped).
            focus.Begin(hero);
            sinceBegin = 0f;
            // 0.9.288 (user: the soul vessel never showed the cost): soul is now taken as a spell takes it, which
            // redraws the vessel; that also tops the vessel up from the reserve at once, so the reserve is set
            // aside until the button is let go (End puts it back and the vessel refills from it then).
            reserveStash = pd.MPReserve;
            pd.MPReserve = 0;
            hero.cState.focusing = true;
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            string clip = new[] { GS.ShellShedClip, "DG Warp Charge", "Focus" }.FirstOrDefault(c => !string.IsNullOrEmpty(c) && anim != null && anim.GetClipByName(c) != null);
            if (clip != null) anim.Play(clip);
            if (!clipLogged)
            {
                clipLogged = true;
                tk2dSpriteAnimationClip c = clip != null ? anim.GetClipByName(clip) : null;
                BorrowedLightMod.Instance.Log($"Shed: the pose is {clip ?? "none found"}{(c != null ? $" ({c.frames.Length}f at {c.fps} fps, {c.wrapMode})" : "")}; " +
                    $"the Knight's DG clips: {string.Join(", ", anim?.Library?.clips?.Where(x => x != null && x.name != null && x.name.StartsWith("DG")).Select(x => x.name) ?? new string[0])}");
            }
            channeling = true;
            shed = 0; shedWild = 0; progress = 0f; soulOwed = 0f;
            mpAtStart = pd.MPCharge; reserveAtStart = reserveStash;
            soulMask = pd.MPCharge >= Cost();
            BorrowedLightMod.Instance.Log($"Shed: channelling (from {from}; {pd.healthBlue} lifeblood, soul {pd.MPCharge} + {pd.MPReserve} in reserve; the first mask {(soulMask ? "paid with soul" : "without soul, twice as long")}, {MaskTime(pd):0.00}s)");
        }

        private void Channel(HeroController hero, PlayerData pd, HeroActions a)
        {
            if (!a.cast.IsPressed) { End(hero, "let go"); return; }
            if (!Allowed(hero, pd)) { End(hero, pd.healthBlue <= 0 ? "no lifeblood left" : "interrupted"); return; }
            if (hero.cState.recoiling || !hero.cState.onGround) { End(hero, hero.cState.recoiling ? "struck" : "off the ground"); return; }
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
            hero.cState.focusing = true;
            sinceBegin += Time.deltaTime;
            if (sinceBegin < 0.6f) focus.Hush(hero, false);   // a focus sound the game starts a frame late

            float time = MaskTime(pd);
            float step = Time.deltaTime / time;
            progress += step;
            if (soulMask && Cost() > 0)
            {
                soulOwed += Cost() * step;
                // In steps of at least 2: the game redraws the vessel ("MP LOSE") only for those.
                int take = Mathf.Min(Mathf.FloorToInt(soulOwed), pd.MPCharge);
                if (take >= 2 || (take > 0 && take == pd.MPCharge)) { TakeSoul(hero, pd, take); soulOwed -= take; }
            }
            if (progress < 1f) return;

            // One mask off.
            progress = 0f;
            soulOwed = 0f;
            bool wild = ShellLifeblood.Shed();
            shed++;
            if (wild) shedWild++;
            Vector3 at = hero.transform.position + new Vector3(0f, 0.4f, -0.02f);
            ShellGrenade.Splash(at, small: true);
            ShedSeeds.CocoonBurst(at);
            if (wild) ShedSeeds.Spawn(at + new Vector3(0f, 0.6f, 0f));
            if (ShellGrenade.BurstSound != null) Sfx.PlayPitched(ShellGrenade.BurstSound, GS.ShellShedVolume, Random.Range(0.95f, 1.08f));
            soulMask = pd.MPCharge >= Cost();
            BorrowedLightMod.Instance.Log($"Shed: a {(wild ? "wild" : "banked or charm")} mask shed ({pd.healthBlue} lifeblood left; soul {pd.MPCharge}); the next {(soulMask ? "paid with soul" : "without soul, twice as long")}");
            if (pd.healthBlue <= 0) End(hero, "no lifeblood left");
        }

        private static void TakeSoul(HeroController hero, PlayerData pd, int take)
        {
            pd.TakeMP(take);
            SoulOrbEvent("MP LOSE");
        }

        private static void SoulOrbEvent(string ev)
        {
            try { (GameCameras.instance != null ? GameCameras.instance.soulOrbFSM : null)?.SendEvent(ev); }
            catch (System.Exception) { }
        }

        private void End(HeroController hero, string why)
        {
            if (!channeling) return;
            channeling = false;
            focus.Reset();
            PlayerData pd = PlayerData.instance;
            if (hero != null)
            {
                hero.cState.focusing = false;
                focus.Hush(hero, false);
                hero.StartAnimationControl();
                hero.RegainControl();
            }
            // The reserve back, and the vessel told to refill from it, as after a spell.
            if (pd != null) { pd.MPReserve += reserveStash; reserveStash = 0; }
            SoulOrbEvent("MP LOSE");
            BorrowedLightMod.Instance.Log($"Shed: stopped ({why}): {shed} mask(s) shed ({shedWild} wild, banked), " +
                $"soul {mpAtStart} -> {pd?.MPCharge ?? 0}, reserve {reserveAtStart} -> {pd?.MPReserve ?? 0} (it refills the vessel from now)");
        }
    }
}
