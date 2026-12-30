using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.291 (the user's lifeblood exchange): a wild mask shed with Focus + Up isn't banked. It
    /// becomes a lifeseed (the game's own, flying with its "Flapper Fly" clip) that trails behind the
    /// Knight through every movement and every room. A blow of the Knight's own (nail, spell) bursts it
    /// back into a wild mask; any other harm (an enemy, a hazard) bursts it for nothing. Wild lifeblood
    /// is banked only at a bench. Seeds are gone when the loop ends or the Knight dies.
    /// </summary>
    internal sealed class ShedSeeds : MonoBehaviour
    {
        private static readonly List<ShedSeeds> seeds = new List<ShedSeeds>();
        private static GameObject holder;
        internal static int Count => seeds.Count;

        private Vector3 vel;
        private float born, phase;
        private string room;

        internal static void Spawn(Vector3 at)
        {
            GameObject t = ShellGrenade.SeedTemplate;
            if (t == null) { BorrowedLightMod.Instance.Log("Shed seeds: no lifeseed kept yet; the shed wild mask is lost"); return; }
            if (holder == null) { holder = new GameObject("BorrowedLight Shed Seeds"); DontDestroyOnLoad(holder); }
            GameObject g = Instantiate(t, holder.transform);
            g.name = "BorrowedLight Shed Seed";
            foreach (Collider2D c in g.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
            foreach (Rigidbody2D rb in g.GetComponentsInChildren<Rigidbody2D>(true)) { rb.isKinematic = true; rb.velocity = Vector2.zero; }
            g.transform.position = at;
            g.SetActive(true);
            var s = g.AddComponent<ShedSeeds>();
            s.born = Time.time;
            s.phase = Random.Range(0f, 6.28f);
            s.room = GameManager.instance != null ? GameManager.instance.sceneName : "";
            seeds.Add(s);
            tk2dSpriteAnimator a = g.GetComponentInChildren<tk2dSpriteAnimator>(true);
            tk2dSpriteAnimationClip fly = a?.Library?.clips?.FirstOrDefault(c => c != null && c.name == "Flapper Fly");
            if (fly != null) a.Play(fly);
            BorrowedLightMod.Instance.Log($"Shed seeds: a wild mask became a lifeseed ({seeds.Count} following)");
        }

        /// <summary>The loop ended, the Knight died, or the run was left: the seeds go.</summary>
        internal static void Clear(string why)
        {
            if (seeds.Count == 0) return;
            BorrowedLightMod.Instance.Log($"Shed seeds: {seeds.Count} lost ({why})");
            foreach (ShedSeeds s in seeds.ToList()) if (s != null) Destroy(s.gameObject);
            seeds.Clear();
        }

        private Vector3 Target(HeroController hero)
        {
            float facing = hero.cState.facingRight ? 1f : -1f;
            int i = seeds.IndexOf(this);
            float back = 0.9f + 0.55f * i;
            float t = Time.time * 2.2f + phase;
            return hero.transform.position + new Vector3(-facing * back + Mathf.Sin(t * 0.7f) * 0.15f, 1.1f + 0.25f * (i % 2) + Mathf.Sin(t) * 0.18f, -0.03f);
        }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (hero == null || pd == null || GameManager.instance == null) return;
            if (pd.health <= 0 || (!BorrowedLightMod.LS.LoopActive && !ShellLifeblood.WildInTown)) { Clear(pd.health <= 0 ? "the Knight died" : "the loop is over"); return; }

            string scene = GameManager.instance.sceneName;
            bool moving = hero.cState.transitioning;
            Vector3 want = Target(hero);
            if (scene != room || moving)
            {
                room = scene;
                transform.position = want;   // through the door with the Knight
                vel = Vector3.zero;
                return;
            }
            if ((transform.position - want).sqrMagnitude > 64f) { transform.position = want; vel = Vector3.zero; }
            else transform.position = Vector3.SmoothDamp(transform.position, want, ref vel, Mathf.Max(0.02f, BorrowedLightMod.GS.ShedSeedFollow));
            Vector3 sc = transform.localScale;
            float dx = want.x - transform.position.x + (hero.cState.facingRight ? 0.01f : -0.01f);
            transform.localScale = new Vector3(Mathf.Abs(sc.x) * (dx >= 0 ? -1f : 1f), sc.y, sc.z);

            if (Time.time - born < 0.5f) return;   // a moment to leave the Knight
            foreach (Collider2D c in Physics2D.OverlapCircleAll(transform.position, BorrowedLightMod.GS.ShedSeedRadius))
            {
                if (c == null || !c.enabled) continue;
                if (Mine(c, hero)) { Burst(true, c.name); return; }
                DamageHero dh = c.GetComponent<DamageHero>();
                if (dh != null && dh.damageDealt > 0 && !c.transform.IsChildOf(hero.transform)) { Burst(false, c.name); return; }
            }
        }

        private static bool Mine(Collider2D c, HeroController hero)
        {
            GameObject g = c.gameObject;
            if (g.CompareTag("Nail Attack") || g.CompareTag("Hero Spell")) return true;
            return g.GetComponent<DamageEnemies>() != null && g.transform.IsChildOf(hero.transform);
        }

        private void Burst(bool reclaimed, string by)
        {
            seeds.Remove(this);
            Vector3 at = transform.position;
            ShellGrenade.Splash(at, small: true);
            if (ShellGrenade.BurstSound != null) Sfx.PlayPitched(ShellGrenade.BurstSound, BorrowedLightMod.GS.ShellShedVolume, reclaimed ? 1.2f : 0.85f);
            BorrowedLightMod.Instance.Log($"Shed seeds: a lifeseed struck by {by}: {(reclaimed ? "back into a wild mask" : "lost")} ({seeds.Count} following)");
            if (reclaimed && GameManager.instance != null) GameManager.instance.StartCoroutine(GiveMask());
            Destroy(gameObject);
        }

        private static IEnumerator GiveMask()
        {
            PlayerData pd = PlayerData.instance;
            int want = pd.healthBlue + 1;
            ShellLifeblood.ExpectWild(1);
            if (!Hud.GameHudOut()) EventRegister.SendEvent("ADD BLUE HEALTH");
            yield return new WaitForSeconds(0.4f);
            if (pd.healthBlue < want) pd.healthBlue = want;
        }

        // The cocoon's own burst on the Knight as each mask is shed: its "Splat Effect" (or "Splat Sprite").
        private static GameObject cocoonSplat;
        private static bool lookedForCocoonSplat;

        internal static void CocoonBurst(Vector3 at)
        {
            if (!lookedForCocoonSplat && ShellGrenade.CocoonTemplate != null)
            {
                lookedForCocoonSplat = true;
                Transform[] all = ShellGrenade.CocoonTemplate.GetComponentsInChildren<Transform>(true);
                Transform t = all.FirstOrDefault(x => x.name == "Splat Effect") ?? all.FirstOrDefault(x => x.name == "Splat Sprite");
                cocoonSplat = t != null ? t.gameObject : null;
                BorrowedLightMod.Instance.Log(cocoonSplat != null ? $"Shed: each shed bursts like the cocoon ({cocoonSplat.name})" : "Shed: the cocoon has no Splat Effect; the shed splashes only");
            }
            if (cocoonSplat == null) return;
            GameObject g = Instantiate(cocoonSplat);
            g.transform.SetParent(null);
            g.transform.position = new Vector3(at.x, at.y, at.z - 0.03f);
            g.transform.localScale = Vector3.one * Mathf.Max(0.05f, BorrowedLightMod.GS.ShedSplatScale);
            g.SetActive(true);
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            tk2dSpriteAnimator a = g.GetComponentInChildren<tk2dSpriteAnimator>(true);
            if (a != null)
            {
                tk2dSpriteAnimationClip clip = a.DefaultClip ?? a.Library?.clips?.FirstOrDefault(c => c != null && c.name.ToLower().Contains("splat"));
                if (clip != null) { a.Play(clip); Destroy(g, Mathf.Clamp(clip.frames.Length / Mathf.Max(1f, clip.fps), 0.3f, 2f)); return; }
            }
            Destroy(g, 0.6f);
        }
    }
}
