using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Shell's left favor (0.9.38, replacing "Defense charms can cost nothing"): the lifeseed
    /// grenade.
    ///
    /// Press Dream Nail (Y on a pad) and the Knight pulls a lifeseed out of a lifeblood mask: the
    /// mask leaves the bar, and the lifeseed squirms in the Knight's hand. Press Dream Nail again to
    /// throw it, in an arc the way the Knight faces; it bounces off walls and floors, and after
    /// ShellGrenadeFuse seconds it bursts like Bloodburst (every enemy within ShellGrenadeRadius,
    /// for ShellGrenadeNailMultiple times the nail's damage). Attacking while holding it puts it
    /// back: the mask returns to the bar. Being hit while holding it drops it, and it goes off where
    /// it falls. Leaving the room while holding it puts it back too.
    ///
    /// Dream Nail with Up is the Dream Gate return and Dream Nail with Down the riot shield (moved
    /// there in 0.9.38), so neither pulls out a lifeseed. Needs a lifeblood mask to spend.
    ///
    /// The lifeseed is the game's own ("Health Scuttler", from lifeblood cocoons): preloaded from
    /// the Ancestral Mound's cocoon if it's found there, otherwise copied from the first cocoon the
    /// Knight walks past. Until then, a blue drop stands in. What it's made of is logged the first
    /// time, so the next version can use more of it.
    /// </summary>
    internal sealed class ShellGrenade : MonoBehaviour
    {
        private static ShellGrenade instance;

        public static bool Active => ShellLifeblood.IsShell && (BorrowedLightMod.LS.LeftFavor || BorrowedLightMod.GS.TestLeftFavor);

        private GameObject held;          // the lifeseed in the Knight's hand
        private bool heldWasWild;         // the mask it came from was a wild one (for the Bloodbank)
        private Vector3 seedScale = Vector3.one;   // its own size, back once it's thrown
        private static GameObject template;   // a lifeseed, kept inactive: copied for each grenade
        private static tk2dSpriteAnimationClip squirm;
        private static bool scouted;

        // ---------------------------------------------------------------- the game's lifeseed

        // 0.9.38 preloaded Crossroads_ShamanTemple/Health Cocoon: the API couldn't load that path (the
        // cocoon isn't at the room's top level). Nothing is preloaded until the scouting below gives
        // the cocoon's full path; the lifeseed is copied from the first cocoon passed.
        // 0.9.39's scouting gave the path: the Ancestral Mound's cocoon is _Props/Health Cocoon (0.9.40).
        private const string CocoonScene = "Crossroads_ShamanTemple";
        private const string CocoonPath = "_Props/Health Cocoon";

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (CocoonScene, CocoonPath) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded != null && preloaded.TryGetValue(CocoonScene, out var objects) && objects.TryGetValue(CocoonPath, out GameObject cocoon) && cocoon != null)
            {
                Scout(cocoon, "the preloaded cocoon");
                KeepSound(cocoon);
                KeepSplash(cocoon);
                Transform seed = FindSeed(cocoon.transform);
                if (seed != null) Keep(seed.gameObject, $"{CocoonScene}/{CocoonPath}");
                else BorrowedLightMod.Instance.LogWarn("Shell: the preloaded cocoon has no lifeseed inside; one will be copied from the first cocoon passed");
            }
            else BorrowedLightMod.Instance.Log("Shell: no lifeblood cocoon preloaded; a lifeseed will be copied from the first cocoon passed (a blue drop until then)");
        }

        /// <summary>
        /// A lifeseed in or behind a cocoon: something with a picture, named like one. 0.9.38 took the
        /// cocoon's empty "Scuttlers" holder (the lifeseeds are made when it breaks), so nothing showed:
        /// the cocoon's own script is searched for what it spawns too.
        /// </summary>
        private static Transform FindSeed(Transform root)
        {
            bool Seen(GameObject g) => g != null && g.GetComponentsInChildren<Renderer>(true).Length > 0;
            bool Named(string n) { n = n.ToLower(); return n.Contains("scuttl") || n.Contains("lifeseed"); }
            Transform child = root.GetComponentsInChildren<Transform>(true)
                .Where(t => t != root && Named(t.name) && Seen(t.gameObject))
                .OrderByDescending(t => t.GetComponent<tk2dSpriteAnimator>() != null).FirstOrDefault();
            if (child != null) return child;
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                foreach (var (path, value) in ObjectsIn(mb, mb.GetType().Name, 0))
                    if (value is GameObject g && Named(g.name) && Seen(g)) return g.transform;
            return null;
        }

        /// <summary>Every Unity object a script holds, nested lists and plain classes included (two deep).</summary>
        private static IEnumerable<(string path, Object value)> ObjectsIn(object o, string path, int depth)
        {
            if (o == null || depth > 2) yield break;
            foreach (System.Reflection.FieldInfo f in o.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
            {
                if (f.DeclaringType == typeof(MonoBehaviour) || f.DeclaringType == typeof(Behaviour) || f.DeclaringType == typeof(Component) || f.DeclaringType == typeof(Object)) continue;
                object v;
                try { v = f.GetValue(o); } catch { continue; }
                string here = $"{path}.{f.Name}";
                if (v is Object uo) { if (uo != null) yield return (here, uo); }
                else if (v is System.Collections.IEnumerable list && !(v is string))
                {
                    int i = 0;
                    foreach (object item in list)
                    {
                        if (item is Object io) { if (io != null) yield return ($"{here}[{i}]", io); }
                        else if (item != null && !item.GetType().IsPrimitive && item.GetType().IsClass)
                            foreach (var x in ObjectsIn(item, $"{here}[{i}]", depth + 1)) yield return x;
                        i++;
                    }
                }
                else if (v != null && v.GetType().IsClass && v.GetType().IsSerializable && v.GetType().Assembly == typeof(HeroController).Assembly)
                    foreach (var x in ObjectsIn(v, here, depth + 1)) yield return x;
            }
        }

        /// <summary>Keeps a stripped, inactive copy of a lifeseed to throw.</summary>
        private static void Keep(GameObject seed, string from)
        {
            var holder = new GameObject("BorrowedLight Lifeseed Template");
            holder.SetActive(false);
            DontDestroyOnLoad(holder);
            if (seed.GetComponentsInChildren<Renderer>(true).Length == 0)
            {
                BorrowedLightMod.Instance.Log($"Shell: {seed.name} from {from} has nothing to see; not kept");
                Destroy(holder);
                return;
            }
            GameObject copy = Instantiate(seed, holder.transform);
            copy.name = "BorrowedLight Lifeseed";
            copy.SetActive(true);   // active itself; the holder keeps it asleep
            ShadeAllyBody.Strip(copy, "the lifeseed");
            template = copy;
            tk2dSpriteAnimator a = copy.GetComponentInChildren<tk2dSpriteAnimator>(true);
            tk2dSpriteAnimationClip[] clips = a?.Library?.clips;
            if (clips != null)
            {
                string[] want = { "run", "walk", "scuttle", "idle", "fly" };
                squirm = want.Select(w => clips.FirstOrDefault(c => c != null && c.name != null && c.name.ToLower().Contains(w))).FirstOrDefault(c => c != null)
                         ?? clips.FirstOrDefault(c => c != null && c.frames != null && c.frames.Length > 0);
            }
            BorrowedLightMod.Instance.Log($"Shell: lifeseed kept from {from} ({seed.name}); animations {(a?.Library != null ? $"{a.Library.name}: " + string.Join(", ", a.Library.clips.Where(c => c != null).Select(c => $"{c.name} {c.frames?.Length ?? 0}f")) : "none")}; squirming with {squirm?.name ?? "nothing"}");
        }

        private static void Scout(GameObject root, string what)
        {
            if (scouted && template != null) return;
            scouted = true;
            var lines = new List<string>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int depth = 0;
                for (Transform p = t; p != root.transform && p != null; p = p.parent) depth++;
                if (depth > 3) continue;
                lines.Add($"{new string(' ', depth * 2)}{t.name}{(t.gameObject.activeSelf ? "" : " (off)")}: " +
                    string.Join(", ", t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name)));
            }
            var sounds = ShadeAllyBody.FsmValues(root).Where(x => x.value is AudioClip)
                .Select(x => $"{x.state}: {((AudioClip)x.value).name}").Distinct();
            var held = root.GetComponentsInChildren<MonoBehaviour>(true).Where(mb => mb != null && !(mb is PlayMakerFSM))
                .SelectMany(mb => ObjectsIn(mb, $"{mb.gameObject.name}/{mb.GetType().Name}", 0))
                .Select(x => $"{x.path}: {x.value.name} ({x.value.GetType().Name})").Distinct();
            BorrowedLightMod.Instance.Log($"Shell scouting: {what} ({PathOf(root.transform)} in {root.scene.name}):\n    " + string.Join("\n    ", lines) +
                $"\n  its machines' sounds: {string.Join("; ", sounds)}" +
                $"\n  what its scripts hold:\n    " + string.Join("\n    ", held));
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";

        /// <summary>The cocoon's breaking sound (from its script), for the grenade's burst.</summary>
        internal static AudioClip BurstSound;

        private static void KeepSound(GameObject cocoon)
        {
            if (BurstSound != null) return;
            var clips = cocoon.GetComponentsInChildren<MonoBehaviour>(true).Where(mb => mb != null && !(mb is PlayMakerFSM))
                .SelectMany(mb => ObjectsIn(mb, mb.GetType().Name, 0)).Where(x => x.value is AudioClip).ToList();
            var pick = clips.OrderBy(x => { string n = x.path.ToLower() + " " + x.value.name.ToLower(); return n.Contains("death") || n.Contains("break") || n.Contains("burst") ? 0 : 1; }).FirstOrDefault();
            BurstSound = pick.value as AudioClip;
            if (BurstSound != null) BorrowedLightMod.Instance.Log($"Shell: the lifeseed's burst sounds like the cocoon breaking: {BurstSound.name} ({pick.path})");
        }

        // The blue liquid a cocoon flings as it breaks ("Spatter Blue", "Blue Glob"), for the burst.
        private static GameObject spatter, glob;

        private static void KeepSplash(GameObject cocoon)
        {
            if (spatter != null && glob != null) return;
            foreach (MonoBehaviour mb in cocoon.GetComponentsInChildren<MonoBehaviour>(true))
                foreach (var (path, value) in ObjectsIn(mb, mb.GetType().Name, 0))
                {
                    if (!(value is GameObject g)) continue;
                    string n = g.name.ToLower();
                    if (spatter == null && n.Contains("spatter")) spatter = KeepAsleep(g, "BorrowedLight Lifeseed Spatter");
                    else if (glob == null && n.Contains("glob")) glob = KeepAsleep(g, "BorrowedLight Lifeseed Glob");
                }
            BorrowedLightMod.Instance.Log($"Shell: the burst's blue liquid: spatter {(spatter != null ? "kept" : "not found")}, globs {(glob != null ? "kept" : "not found")}");
        }

        /// <summary>A copy kept asleep across rooms (its own behaviour left in: it knows how to fly and fade).</summary>
        private static GameObject KeepAsleep(GameObject g, string name)
        {
            var holder = new GameObject(name + " Holder");
            holder.SetActive(false);
            DontDestroyOnLoad(holder);
            GameObject copy = Instantiate(g, holder.transform);
            copy.name = name;
            copy.SetActive(true);
            return copy;
        }

        // The game's own lifeblood break (0.9.41, from 0.9.40's scouting of a hit on a lifeblood mask):
        // "Splat Explode Blue", a splash the Knight's own lifeblood throws when it breaks.
        private static GameObject splat;
        private static bool lookedForSplat;

        private static GameObject Splat()
        {
            if (splat != null || lookedForSplat) return splat;
            lookedForSplat = true;
            GameObject found = Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(g => g != null && g.name == "Splat Explode Blue")
                .OrderBy(g => g.scene.IsValid() ? 1 : 0).FirstOrDefault();   // the prefab before a pooled copy
            if (found != null) splat = KeepAsleep(found, "BorrowedLight Lifeseed Splat");
            BorrowedLightMod.Instance.Log(splat != null ? "Shell: the burst splashes like a lifeblood mask breaking (Splat Explode Blue)"
                : "Shell: Splat Explode Blue isn't loaded yet; the burst flings the cocoon's liquid only (looked for again after the next hit on lifeblood)");
            return splat;
        }

        /// <summary>A hit on lifeblood loads the splash, if it wasn't before: look again.</summary>
        internal static void LookForSplatAgain()
        {
            if (splat == null) lookedForSplat = false;
        }

        /// <summary>Blue liquid flung out from a burst, as a cocoon breaking flings it.</summary>
        internal static void Splash(Vector3 at)
        {
            GameObject s = Splat();
            if (s != null)
            {
                GameObject g = Instantiate(s);
                g.transform.SetParent(null);
                g.transform.position = new Vector3(at.x, at.y, at.z - 0.02f);
                g.transform.localScale = s.transform.localScale * Mathf.Max(0.1f, BorrowedLightMod.GS.ShellGrenadeSplatScale);
                g.SetActive(true);
                Destroy(g, 3f);
            }
            Fling(spatter, at, BorrowedLightMod.GS.ShellGrenadeSpatter, 8f, 18f);
            Fling(glob, at, BorrowedLightMod.GS.ShellGrenadeGlobs, 6f, 12f);
        }

        private static void Fling(GameObject template, Vector3 at, int count, float minSpeed, float maxSpeed)
        {
            if (template == null) return;
            for (int i = 0; i < count; i++)
            {
                GameObject g = Instantiate(template);
                g.transform.SetParent(null);
                g.transform.position = new Vector3(at.x + Random.Range(-0.3f, 0.3f), at.y + Random.Range(-0.2f, 0.4f), at.z);
                g.SetActive(true);
                float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float speed = Random.Range(minSpeed, maxSpeed);
                Rigidbody2D rb = g.GetComponent<Rigidbody2D>();
                if (rb != null) rb.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                Destroy(g, 5f);   // a safety: they normally fade or burst on their own
            }
        }

        // The explosion's sound: a game sound by name (ShellGrenadeSound), looked for once per room.
        private static AudioClip boom;
        private static string boomLookedIn;

        internal static AudioClip BoomSound()
        {
            string want = BorrowedLightMod.GS.ShellGrenadeSound;
            if (string.IsNullOrEmpty(want)) return BurstSound;
            if (boom != null && boom.name == want) return boom;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            if (boomLookedIn != scene)
            {
                boomLookedIn = scene;
                boom = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == want);
                BorrowedLightMod.Instance.Log(boom != null ? $"Shell: the lifeseed's burst sound is {boom.name}"
                    : $"Shell: no sound named {want} is loaded in {scene}; the burst uses {(BurstSound != null ? BurstSound.name : "no sound")}");
            }
            return boom ?? BurstSound;
        }

        /// <summary>No lifeseed kept yet: look for a cocoon in each room entered.</summary>
        private void LookForCocoon(UnityEngine.SceneManagement.Scene scene)
        {
            if ((template != null && spatter != null) || !scene.IsValid()) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform cocoon = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Health Cocoon"));
                if (cocoon == null) continue;
                Scout(cocoon.gameObject, $"a cocoon in {scene.name}");
                KeepSound(cocoon.gameObject);
                KeepSplash(cocoon.gameObject);
                Transform seed = FindSeed(cocoon);
                if (template != null) return;
                if (seed != null) { Keep(seed.gameObject, $"{scene.name}/{PathOf(cocoon)}"); return; }
                BorrowedLightMod.Instance.Log($"Shell: the cocoon in {scene.name} shows no lifeseed to copy (logged above); still a blue drop");
            }
        }

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Lifeseed Grenade");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ShellGrenade>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => instance.LookForCocoon(scene);
            ModHooks.AfterTakeDamageHook += (hazard, damage) =>
            {
                if (damage > 0 && instance != null && instance.held != null) instance.Drop("the Knight was hit");
                return damage;
            };
        }

        // ---------------------------------------------------------------- pulling, throwing, putting back

        private void Update()
        {
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (held != null && (hero == null || !Active || hero.cState.transitioning || hero.cState.dead || pd == null || pd.atBench))
            {
                PutBack(hero == null || hero.cState.transitioning ? "leaving the room" : "can't hold it now");
                return;
            }
            if (hero == null || pd == null || !Active) return;

            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (a == null || GameManager.instance == null || GameManager.instance.isPaused || !Hud.Playing()) return;

            if (held == null)
            {
                bool press = a.dreamNail.WasPressed && !a.up.IsPressed && !a.down.IsPressed;
                if (press && hero.acceptingInput && !hero.cState.transitioning && !hero.cState.dead)
                {
                    if (pd.healthBlue <= 0) { BorrowedLightMod.Instance.Log("Shell: no lifeblood mask to pull a lifeseed from"); return; }
                    PullOut(hero);
                }
                return;
            }

            // Holding: it squirms in the Knight's hand.
            float dir = hero.cState.facingRight ? 1f : -1f;
            Vector3 k = hero.transform.position;
            // At the Knight's hand, low in front of them (0.9.40; it was at head height), smaller while held.
            held.transform.position = new Vector3(k.x + dir * BorrowedLightMod.GS.ShellGrenadeHandX, k.y + BorrowedLightMod.GS.ShellGrenadeHandY, k.z - 0.01f);
            Face(held, dir);

            if (a.attack.WasPressed) PutBack("the Knight attacked");
            else if (a.dreamNail.WasPressed) Throw(hero, dir);
        }

        private void PullOut(HeroController hero)
        {
            heldWasWild = ShellLifeblood.SpendForGrenade();
            held = Make(hero.transform.position);
            seedScale = held.transform.localScale;
            held.transform.localScale = seedScale * Mathf.Max(0.1f, BorrowedLightMod.GS.ShellGrenadeHeldScale);
            BorrowedLightMod.Instance.Log($"Shell: a lifeseed pulled from a {(heldWasWild ? "wild" : "banked or charm")} lifeblood mask ({PlayerData.instance.healthBlue} left)");
        }

        private void PutBack(string why)
        {
            if (held != null) Destroy(held);
            held = null;
            ShellLifeblood.ReturnFromGrenade(heldWasWild);
            BorrowedLightMod.Instance.Log($"Shell: the lifeseed put back ({why}); its mask returns");
        }

        private void Throw(HeroController hero, float dir)
        {
            GameObject seed = held;
            held = null;
            seed.transform.localScale = seedScale;
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            float carry = rb != null ? rb.velocity.x * 0.4f : 0f;
            var v = new Vector2(dir * BorrowedLightMod.GS.ShellGrenadeThrowX + carry, BorrowedLightMod.GS.ShellGrenadeThrowY);
            seed.AddComponent<LifeseedGrenade>().Init(v, hero.gameObject);
            BorrowedLightMod.Instance.Log($"Shell: lifeseed thrown ({v.x:0.0}, {v.y:0.0})");
        }

        private void Drop(string why)
        {
            GameObject seed = held;
            held = null;
            seed.transform.localScale = seedScale;
            seed.AddComponent<LifeseedGrenade>().Init(new Vector2(0f, 2f), HeroController.instance != null ? HeroController.instance.gameObject : null);
            BorrowedLightMod.Instance.Log($"Shell: the lifeseed dropped ({why}); it goes off where it lands");
        }

        /// <summary>A lifeseed to hold: the game's, or a blue drop until one has been found.</summary>
        private static GameObject Make(Vector3 at)
        {
            GameObject seed;
            if (template != null)
            {
                seed = Instantiate(template);
                seed.name = "BorrowedLight Lifeseed";
                seed.transform.position = at;
                seed.SetActive(true);
                foreach (Renderer r in seed.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                tk2dSpriteAnimator a = seed.GetComponentInChildren<tk2dSpriteAnimator>();
                if (a != null && squirm != null) a.Play(squirm);
            }
            else
            {
                seed = new GameObject("BorrowedLight Lifeseed (drop)");
                seed.transform.position = at;
                var sr = seed.AddComponent<SpriteRenderer>();
                sr.sprite = DropSprite();
                sr.color = new Color(0.45f, 0.75f, 1f, 1f);
                sr.sortingOrder = 20;
            }
            return seed;
        }

        internal static void Face(GameObject seed, float dir)
        {
            // Lifeseeds' pictures face left, like most of the game's: moving right flips them.
            Vector3 s = seed.transform.localScale;
            seed.transform.localScale = new Vector3(Mathf.Abs(s.x) * (dir > 0f ? -1f : 1f), s.y, s.z);
        }

        private static Sprite drop;

        private static Sprite DropSprite()
        {
            if (drop != null) return drop;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d < 1f ? Mathf.Clamp01((1f - d) * 3f) : 0f));
                }
            tex.Apply();
            drop = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return drop;
        }
    }

    /// <summary>A thrown lifeseed: flies, bounces, and bursts when its fuse runs out.</summary>
    internal sealed class LifeseedGrenade : MonoBehaviour
    {
        private Vector2 v;
        private float t;
        private GameObject source;

        public void Init(Vector2 velocity, GameObject from)
        {
            v = velocity;
            source = from;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (t >= Mathf.Max(0.1f, BorrowedLightMod.GS.ShellGrenadeFuse))
            {
                ShellLifeblood.BurstAt(transform.position, 1, source != null ? source : gameObject,
                    BorrowedLightMod.GS.ShellGrenadeRadius, BorrowedLightMod.GS.ShellGrenadeNailMultiple, "lifeseed grenade");
                AudioClip boom = ShellGrenade.BoomSound();
                // Played flat, through the game's sound volume (0.9.63): PlayClipAtPoint made a 3D sound
                // at the burst, far from the camera's listener, so it was barely heard.
                if (boom != null) Sfx.Play(boom, BorrowedLightMod.GS.ShellGrenadeVolume);
                ShellGrenade.Splash(transform.position);
                Destroy(gameObject);
                return;
            }

            v.y -= BorrowedLightMod.GS.ShellGrenadeGravity * dt;
            Vector2 p = transform.position;
            Vector2 step = v * dt;
            RaycastHit2D hit = step.sqrMagnitude > 0f ? Physics2D.Raycast(p, step.normalized, step.magnitude + 0.25f, 1 << 8) : default;
            if (hit.collider != null)
            {
                // A bounce, losing most of its speed; resting once it's barely moving.
                p = hit.point + hit.normal * 0.25f;
                v = Vector2.Reflect(v, hit.normal) * 0.45f;
                if (Mathf.Abs(hit.normal.y) > 0.5f) v.x *= 0.7f;
                if (v.sqrMagnitude < 1f) v = Vector2.zero;
            }
            else p += step;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            if (Mathf.Abs(v.x) > 0.1f) ShellGrenade.Face(gameObject, v.x);
        }
    }
}
