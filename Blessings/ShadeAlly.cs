using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BorrowedLight.Generation;
using BorrowedLight.Guardians;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Brood's Easter egg (0.9.33): "Never fight alone". A Brood run that goes into the final
    /// fight with no summons on (Glowing Womb, Weaversong, Grimmchild: ShadeAllySummonCharms) isn't
    /// alone after all. At the first blow, struck or taken, the Knight's own Shade bursts in and
    /// fights beside them: the rival from every other run, on your side for once.
    ///
    /// The final fight is loop 12's guardian until the finale is built. TestShadeAlly brings it to
    /// any guardian fight (any deity, any loop; still only with no summons on), and dev mode's
    /// "Call the Shade" brings it into any room, now.
    ///
    /// The Shade is the game's own (the prefab every room's scene manager keeps for a Shade left
    /// behind), copied with its machines, its health and its harm to the Knight taken out, and
    /// driven by this class instead: quicker than it ever is when you chase it down, it flies to
    /// the guardian's far side (a pincer with the Knight), slashes, lunges from afar and casts its
    /// spell if it has one. Its slashes hit for the Knight's nail damage, its lunges for 1.25 times
    /// that, its spell for the Knight's own (15, or 30 with Shade Soul). It can't be hurt.
    /// When the guardian falls it comes back to the Knight, lingers a moment, and fades.
    ///
    /// The first time it comes in a session, everything about it is logged (its parts, its
    /// animations, its machines' states, sounds and spell), so the next version can use more of it.
    /// </summary>
    internal static class ShadeAlly
    {
        private static bool calledHere;   // it came this visit to the room (or a call is on its way)
        private static bool scouted;

        // Soul Master's reveal (0.9.37, found by 0.9.36's sound scouting): his "Mage Lord" machine
        // plays mage_lord_onscreen_appear in "Teleport In", as the fight starts. His fight lives in
        // Ruins1_24_boss; the Mage Lord is preloaded from there so the sound is loaded everywhere.
        private const string ShakeScene = "Ruins1_24_boss";
        private const string ShakePath = "Mage Lord";

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (ShakeScene, ShakePath) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            string want = BorrowedLightMod.GS.ShadeAllyShakeSound;
            if (preloaded == null || !preloaded.TryGetValue(ShakeScene, out var objects) || !objects.TryGetValue(ShakePath, out GameObject mage) || mage == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Shade: no Mage Lord preloaded from {ShakeScene}; the entrance's thunder is looked for by name instead");
                return;
            }
            var clips = ShadeAllyBody.FsmValues(mage).Select(x => x.value).OfType<AudioClip>().Where(c => c != null).Distinct().ToList();
            ShadeAllyBody.KeptShake = clips.FirstOrDefault(c => string.Equals(c.name, want, System.StringComparison.OrdinalIgnoreCase))
                                      ?? clips.FirstOrDefault(c => c.name == "mage_lord_onscreen_appear");
            BorrowedLightMod.Instance.Log(ShadeAllyBody.KeptShake != null
                ? $"Shade: the entrance's thunder kept from Soul Master: {ShadeAllyBody.KeptShake.name}"
                : $"Shade: the Mage Lord had no {want}; its sounds: {string.Join(", ", clips.Select(c => c.name))}");
        }

        public static void Hook()
        {
            On.HealthManager.Hit += OnHit;
            ModHooks.AfterTakeDamageHook += OnKnightHurt;
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => calledHere = false;
        }

        // ---------------------------------------------------------------- when it comes

        private static List<int> SummonsOn()
        {
            PlayerData pd = PlayerData.instance;
            var on = new List<int>();
            if (pd == null) return on;
            foreach (string s in (BorrowedLightMod.GS.ShadeAllySummonCharms ?? "").Split(','))
                if (int.TryParse(s.Trim(), out int n) && pd.GetBool($"equippedCharm_{n}")) on.Add(n);
            return on;
        }

        // The final fight: the Pure Vessel (0.9.65; loop 12's guardian before the finale was built).
        private static bool Finale(LocalSettings ls) =>
            BlessingRules.Current?.Id == "Brood" && Run.Finale.InFight;

        /// <summary>The first blow of this fight will bring it.</summary>
        private static bool Armed()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (calledHere || ls == null || !ls.IsBorrowedLight || ls.GuardianDefeated || GuardianTracker.Current == null) return false;
            return (Finale(ls) || BorrowedLightMod.GS.TestShadeAlly) && SummonsOn().Count == 0;
        }

        /// <summary>Entering a guardian's arena: say whether the Shade is waiting.</summary>
        public static void OnArena()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || ls.GuardianDefeated || !(Finale(ls) || BorrowedLightMod.GS.TestShadeAlly)) return;
            List<int> on = SummonsOn();
            BorrowedLightMod.Instance.Log(on.Count == 0
                ? $"Shade: no summons on{(Finale(ls) ? " in the final fight" : " (TestShadeAlly)")}; it comes at the first blow"
                : $"Shade: summons on (charm {string.Join(", ", on)}); they fight with you instead");
        }

        private static void OnHit(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            orig(self, hit);
            try { if (Armed() && GuardianTracker.IsBoss(self)) Call($"the first blow, on {self.name}"); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Shade: {e}"); }
        }

        private static int OnKnightHurt(int hazardType, int damage)
        {
            try { if (damage > 0 && Armed()) Call("the first blow, on the Knight"); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Shade: {e}"); }
            return damage;
        }

        private static void Call(string why)
        {
            calledHere = true;
            GameManager.instance.StartCoroutine(Arrive(why, BorrowedLightMod.GS.ShadeAllyDelay));
        }

        /// <summary>
        /// The finale's opening (0.9.69): if the Shade would come at the first blow, it comes now,
        /// before the fight starts, and holds by the Knight until let go. True if it's coming.
        /// </summary>
        public static bool CallBeforeTheFight()
        {
            if (!Armed()) return false;
            calledHere = true;
            ShadeAllyBody.Held = true;
            GameManager.instance.StartCoroutine(Arrive("before the final fight", 0f));
            return true;
        }

        /// <summary>Dev mode: the Shade comes now, wherever the Knight is.</summary>
        public static void CallByHand()
        {
            if (ShadeAllyBody.Here != null) { BorrowedLightMod.Instance.LogWarn("Dev: the Shade is already here"); return; }
            calledHere = true;
            GameManager.instance.StartCoroutine(Arrive("called by hand (dev mode)", 0f));
        }

        private static IEnumerator Arrive(string why, float delay)
        {
            string scene = GameManager.instance.sceneName;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (GameManager.instance.sceneName != scene || HeroController.instance == null) yield break;

            GameObject prefab = FindPrefab();
            if (prefab == null)
            {
                BorrowedLightMod.Instance.LogWarn("Shade: the game's Shade wasn't found (the scene manager's hollowShadeObject, or Hollow Shade); it can't come");
                yield break;
            }
            ShadeAllyBody body = null;
            try { body = ShadeAllyBody.Make(prefab, scene, scout: !scouted); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Shade: couldn't be made: {e}"); }
            scouted = true;
            if (body == null) yield break;
            BorrowedLightMod.Instance.Log($"Shade: joins the fight in {scene} ({why})");
            ShadeBanner.Show();
        }

        /// <summary>The Shade the game leaves behind when the Knight dies: every room's scene manager keeps it.</summary>
        internal static GameObject FindPrefab()
        {
            foreach (MonoBehaviour mb in Object.FindObjectsOfType<MonoBehaviour>())
            {
                if (mb == null || mb.GetType().Name != "SceneManager") continue;
                FieldInfo f = mb.GetType().GetField("hollowShadeObject", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f?.GetValue(mb) is GameObject g && g != null) return g;
            }
            return Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g != null && g.name == "Hollow Shade" && !g.scene.IsValid())
                ?? Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g != null && g.name.StartsWith("Hollow Shade"));
        }
    }

    /// <summary>The Shade itself, in the room: its look is the game's, its mind is this.</summary>
    internal sealed class ShadeAllyBody : MonoBehaviour
    {
        public static ShadeAllyBody Here;
        /// <summary>While true it keeps by the Knight and doesn't strike (the finale's opening, 0.9.69).</summary>
        public static bool Held;

        private string scene;
        private bool fightsGuardian;               // came for a guardian: stays till it falls
        private tk2dSpriteAnimator anim;
        private tk2dSpriteAnimationClip idle, fly, slashAntic, slash, lunge, castAntic, cast, appear, vanish, slashArc, ringClip;
        private GameObject slashFx, castRing;   // its own parts: the slash's arc, the ring as it casts
        private bool busy;                      // an attack or a scene of its own is playing its animations
        private Dictionary<string, List<AudioClip>> sounds = new Dictionary<string, List<AudioClip>>();
        private GameObject spellTemplate;
        private Vector3 baseScale;
        private float size = 1f;
        private bool facingRight;
        private Vector3 goal, vel;
        private bool dashing;
        private float dashSpeed;
        private float bob = 1f;
        private float spellReadyAt;
        private HealthManager target;

        private static GlobalSettings GS => BorrowedLightMod.GS;

        // ---------------------------------------------------------------- making it

        public static ShadeAllyBody Make(GameObject prefab, string scene, bool scout)
        {
            HeroController hero = HeroController.instance;
            var holder = new GameObject("BorrowedLight Shade Holder");
            holder.SetActive(false);   // nothing in the copy wakes while it's taken apart
            GameObject shade = Instantiate(prefab, holder.transform);
            shade.name = "BorrowedLight Shade (ally)";

            if (scout) Scout(shade);
            Dictionary<string, List<AudioClip>> sounds = Sounds(shade);
            GameObject spell = FindSpell(shade, out string spellFrom);
            Strip(shade, "the Shade");

            Vector3 k = hero.transform.position;
            shade.transform.SetParent(null);
            shade.transform.position = new Vector3(k.x + (hero.cState.facingRight ? -3f : 3f), k.y + 3.5f, k.z + 0.002f);
            Destroy(holder);

            var body = shade.AddComponent<ShadeAllyBody>();
            body.scene = scene;
            body.sounds = sounds;
            body.spellTemplate = spell;
            body.fightsGuardian = GuardianTracker.Current != null && !(BorrowedLightMod.LS?.GuardianDefeated ?? true);
            body.baseScale = new Vector3(Mathf.Abs(shade.transform.localScale.x), Mathf.Abs(shade.transform.localScale.y), shade.transform.localScale.z);
            body.goal = shade.transform.position;
            // Its own animator, on itself (0.9.33 took the one with the most animations: a spell
            // part's "Spells Anim", so the Shade itself never moved).
            body.anim = shade.GetComponent<tk2dSpriteAnimator>()
                ?? shade.GetComponentsInChildren<tk2dSpriteAnimator>(true).FirstOrDefault(a => a.Library != null && a.Library.name == "Hollow Shade");
            Transform Part(string name) => shade.transform.Cast<Transform>().FirstOrDefault(t => t.name == name);
            body.slashFx = Part("Slash")?.gameObject;
            body.castRing = Part("Shade Cast Ring")?.gameObject;
            body.FindClips();
            // Its machine shows it as it wakes; with the machine gone, it's shown here.
            if (body.anim != null)
            {
                MeshRenderer mr = body.anim.GetComponent<MeshRenderer>();
                if (mr != null && !mr.enabled) { mr.enabled = true; BorrowedLightMod.Instance.Log("Shade: its picture started hidden; shown"); }
                tk2dBaseSprite sprite = body.anim.GetComponent<tk2dBaseSprite>();
                if (sprite != null && sprite.color.a < 0.5f)
                {
                    sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, 1f);
                    BorrowedLightMod.Instance.Log("Shade: its picture started see-through; made solid");
                }
            }
            Here = body;
            shade.SetActive(true);

            BorrowedLightMod.Instance.Log($"Shade: made from {prefab.name}; animations {(body.anim?.Library != null ? body.anim.Library.name : "none")}; " +
                $"spell {(spell != null ? $"{spell.name} (from {spellFrom})" : "none, so slashes and lunges only")}; " +
                $"sounds: {(sounds.Count == 0 ? "none" : string.Join(", ", sounds.Select(kv => $"{kv.Key} {string.Join("/", kv.Value.Select(c => c.name))}")))}");
            return body;
        }

        // Machines and harm come out; anything that would make it an enemy (health, hit and death
        // effects, recoil, Dream Nail reactions) comes out with them.
        private static readonly string[] StripWords = { "Health", "Damage", "Recoil", "Enemy", "Dreamnail", "Persistent", "Geo" };

        internal static void Strip(GameObject go, string what)
        {
            foreach (PlayMakerFSM fsm in go.GetComponentsInChildren<PlayMakerFSM>(true))
                try { DestroyImmediate(fsm); } catch { if (fsm != null) fsm.enabled = false; }
            for (int pass = 0; pass < 3; pass++)   // a part another part needs goes on a later pass
                foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb is ShadeAllyBody || mb is ShadeBolt) continue;
                    string n = mb.GetType().Name;
                    if (StripWords.Any(w => n.Contains(w))) try { DestroyImmediate(mb); } catch { }
                }
            var left = new List<string>();
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && StripWords.Any(w => mb.GetType().Name.Contains(w))) { mb.enabled = false; left.Add(mb.GetType().Name); }
            foreach (Collider2D c in go.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
            foreach (Rigidbody2D rb in go.GetComponentsInChildren<Rigidbody2D>(true))
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.velocity = Vector2.zero;
            }
            if (left.Count > 0) BorrowedLightMod.Instance.Log($"Shade: couldn't take {string.Join(", ", left.Distinct())} off {what}; switched off instead");
        }

        private static readonly (string role, string[] words)[] SoundRoles =
        {
            // By the state that plays them (0.9.34: by clip name too picked up the quake's and scream's).
            ("appear", new[] { "startle" }),
            ("slash", new[] { "slash" }),
            ("cast", new[] { "charge wait", "fireball", "cast" }),
            ("vanish", new[] { "depart", "killed", "death" }),
        };

        /// <summary>The sounds its machines play, by what they play them for.</summary>
        private static Dictionary<string, List<AudioClip>> Sounds(GameObject shade)
        {
            var found = new List<(string state, AudioClip clip)>();
            foreach (var (state, value) in FsmValues(shade))
                if (value is AudioClip c && c != null) found.Add((state, c));
            var byRole = new Dictionary<string, List<AudioClip>>();
            foreach (var (role, words) in SoundRoles)
            {
                var clips = found.Where(x => words.Any(w => x.state.ToLower().Contains(w)))
                    .Select(x => x.clip).Distinct().ToList();
                if (clips.Count > 0) byRole[role] = clips;
            }
            return byRole;
        }

        /// <summary>Its spell: a fireball-like object its machines throw, a prefab or one of its own parts.</summary>
        private static GameObject FindSpell(GameObject shade, out string from)
        {
            string[] words = { "fireball", "ball", "spell", "soul" };
            var parts = new HashSet<Transform>(shade.GetComponentsInChildren<Transform>(true));
            GameObject best = null;
            from = "";
            foreach (var (state, value) in FsmValues(shade))
            {
                if (!(value is GameObject g) || g == null || g == shade) continue;
                if (!words.Any(w => g.name.ToLower().Contains(w))) continue;
                if (g.GetComponentsInChildren<Renderer>(true).Length == 0) continue;
                bool prefab = !parts.Contains(g.transform);
                if (best == null || (prefab && parts.Contains(best.transform)))
                {
                    best = g;
                    from = $"{(prefab ? "prefab" : "its own part")}, state {state}";
                }
            }
            if (best == null)
            {
                Transform child = parts.FirstOrDefault(t => t != shade.transform && words.Any(w => t.name.ToLower().Contains(w))
                    && t.GetComponentsInChildren<Renderer>(true).Length > 0);
                if (child != null) { best = child.gameObject; from = "its own part, by name"; }
            }
            return best;
        }

        /// <summary>Every value in its machines' actions, with the state it's in.</summary>
        internal static IEnumerable<(string state, object value)> FsmValues(GameObject go)
        {
            foreach (PlayMakerFSM fsm in go.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    foreach (FsmStateAction action in actions)
                    {
                        if (action == null) continue;
                        foreach (FieldInfo f in action.GetType().GetFields())
                        {
                            object v;
                            try { v = f.GetValue(action); } catch { continue; }
                            foreach (object x in Unwrap(v)) yield return (state.Name, x);
                        }
                    }
                }
        }

        private static IEnumerable<object> Unwrap(object v)
        {
            switch (v)
            {
                case null: yield break;
                case FsmGameObject fg: if (fg.Value != null) yield return fg.Value; break;
                case FsmObject fo: if (fo.Value != null) yield return fo.Value; break;
                case FsmObject[] arr: foreach (FsmObject a in arr) if (a?.Value != null) yield return a.Value; break;
                case FsmGameObject[] garr: foreach (FsmGameObject a in garr) if (a?.Value != null) yield return a.Value; break;
                case AudioClip[] carr: foreach (AudioClip c in carr) if (c != null) yield return c; break;
                case Object o: yield return o; break;
            }
        }

        /// <summary>The first time: what the Shade is made of, for the next version.</summary>
        private static void Scout(GameObject shade)
        {
            var lines = new List<string>();
            foreach (Transform t in shade.GetComponentsInChildren<Transform>(true))
            {
                int depth = 0;
                for (Transform p = t; p != shade.transform && p != null; p = p.parent) depth++;
                if (depth > 3) continue;
                lines.Add($"{new string(' ', depth * 2)}{t.name}{(t.gameObject.activeSelf ? "" : " (off)")}: " +
                    string.Join(", ", t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name)));
            }
            BorrowedLightMod.Instance.Log("Shade scouting: its parts:\n    " + string.Join("\n    ", lines));

            foreach (tk2dSpriteAnimator a in shade.GetComponentsInChildren<tk2dSpriteAnimator>(true))
                if (a.Library != null)
                    BorrowedLightMod.Instance.Log($"Shade scouting: {a.name}'s animations ({a.Library.name}): " +
                        string.Join(", ", a.Library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name))
                            .Select(c => $"{c.name} {c.frames?.Length ?? 0}f@{c.fps:0}{(c.wrapMode == tk2dSpriteAnimationClip.WrapMode.Loop ? " loop" : "")}")));

            foreach (PlayMakerFSM fsm in shade.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                var states = new List<string>();
                foreach (FsmState s in fsm.FsmStates)
                {
                    string acts;
                    try { acts = string.Join(" ", (s.Actions ?? new FsmStateAction[0]).Where(a => a != null).Select(a => a.GetType().Name)); }
                    catch { acts = "?"; }
                    states.Add($"{s.Name} [{acts}]");
                }
                BorrowedLightMod.Instance.Log($"Shade scouting: {fsm.gameObject.name} \"{fsm.FsmName}\" states:\n    " + string.Join("\n    ", states));
            }

            var objects = FsmValues(shade).Where(x => x.value is GameObject || x.value is AudioClip)
                .Select(x => $"{x.state}: {(x.value as Object).name} ({(x.value is AudioClip ? "sound" : "object")})").Distinct();
            BorrowedLightMod.Instance.Scout("Shade scouting: what its machines use:\n    " + string.Join("\n    ", objects));
        }

        private void FindClips()
        {
            // Its library ("Hollow Shade", from 0.9.33's scouting): Idle, Fly, Slash Antic, Slash,
            // Slash Effect (the arc, on its "Slash" part), Cast Antic, Cast, Cast Ring (its "Shade Cast
            // Ring" part), Startle, Depart, Death, Retreat…
            idle = Clip("Idle");
            fly = Clip("Fly", "Idle");
            slashAntic = Clip("Slash Antic");
            slash = Clip("Slash");
            lunge = Clip("Slash");
            castAntic = Clip("Cast Antic");
            cast = Clip("Cast");
            appear = Clip("Startle", "Appear");
            vanish = Clip("Depart", "Death");
            slashArc = Clip("Slash Effect");
            ringClip = Clip("Cast Ring");
            string N(tk2dSpriteAnimationClip c) => c?.name ?? "—";
            BorrowedLightMod.Instance.Log($"Shade: animations used: idle {N(idle)}, fly {N(fly)}, slash {N(slashAntic)} > {N(slash)} (arc {N(slashArc)} on {(slashFx != null ? slashFx.name : "no part")}), lunge {N(lunge)}, " +
                $"cast {N(castAntic)} > {N(cast)} (ring {N(ringClip)} on {(castRing != null ? castRing.name : "no part")}), appear {N(appear)}, vanish {N(vanish)}");
        }

        /// <summary>The first of these names its animations have (exactly, then as part of a name).</summary>
        private tk2dSpriteAnimationClip Clip(params string[] names)
        {
            tk2dSpriteAnimationClip[] all = anim?.Library?.clips;
            if (all == null) return null;
            foreach (string n in names)
            {
                var c = all.FirstOrDefault(x => x != null && string.Equals(x.name, n, System.StringComparison.OrdinalIgnoreCase));
                if (c != null) return c;
            }
            foreach (string n in names)
            {
                var c = all.FirstOrDefault(x => x != null && x.name != null && x.name.ToLower().Contains(n.ToLower()));
                if (c != null) return c;
            }
            return null;
        }

        // ---------------------------------------------------------------- moving

        private void Start() => StartCoroutine(Brain());

        private void OnDestroy()
        {
            if (Here == this) Here = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            Vector3 g = goal;
            g.z = p.z;
            if (dashing) p = Vector3.MoveTowards(p, g, dashSpeed * dt);
            else
            {
                g.y += Mathf.Sin(Time.time * 3.1f) * 0.18f * bob;
                p = Vector3.SmoothDamp(p, g, ref vel, 0.12f, GS.ShadeAllySpeed, dt);
            }
            transform.position = p;
            if (!busy && anim != null)
            {
                tk2dSpriteAnimationClip want = vel.magnitude > 4f ? fly : idle;
                if (want != null && anim.CurrentClip != want) Play(want, 1f);
            }
            // Its pictures face left, like the Knight's: facing right flips it.
            float sign = facingRight == GS.ShadeAllyFacesLeft ? -1f : 1f;
            transform.localScale = new Vector3(baseScale.x * size * sign, baseScale.y * size, baseScale.z);
        }

        private void Face(Vector3 at) => facingRight = at.x > transform.position.x;

        private float Play(tk2dSpriteAnimationClip clip, float speed = -1f)
        {
            if (anim == null || clip == null) return 0f;
            if (speed <= 0f) speed = GS.ShadeAllyAnimSpeed;
            float fps = Mathf.Max(1f, clip.fps * speed);
            anim.Play(clip, 0f, fps);
            return clip.frames != null ? clip.frames.Length / fps : 0f;
        }

        /// <summary>One of its own parts (the slash's arc, the cast ring), shown with its animation.</summary>
        private void ShowPart(GameObject part, tk2dSpriteAnimationClip clip)
        {
            if (part == null) return;
            part.SetActive(true);
            tk2dSpriteAnimator a = part.GetComponent<tk2dSpriteAnimator>();
            if (a != null && clip != null) a.Play(clip, 0f, clip.fps * GS.ShadeAllyAnimSpeed);
        }

        private static void HidePart(GameObject part)
        {
            if (part != null) part.SetActive(false);
        }

        // The noise with the entrance's shake: a sound of the game's, by name (ShadeAllyShakeSound).
        private static AudioClip shakeClip;
        private static string shakeClipName;

        /// <summary>Soul Master's appearance (mage_lord_onscreen_appear), kept from the preloaded Mage Lord.</summary>
        internal static AudioClip KeptShake;

        private void ShakeSound()
        {
            string name = GS.ShadeAllyShakeSound;
            if (string.IsNullOrEmpty(name)) return;
            if (shakeClipName != name || shakeClip == null)
            {
                shakeClipName = name;
                if (KeptShake != null && string.Equals(KeptShake.name, name, System.StringComparison.OrdinalIgnoreCase))
                    shakeClip = KeptShake;
                else
                {
                    AudioClip[] all = Resources.FindObjectsOfTypeAll<AudioClip>();
                    shakeClip = all.FirstOrDefault(c => c != null && c.name == name)
                                ?? all.FirstOrDefault(c => c != null && c.name.ToLower() == name.ToLower());
                }
                BorrowedLightMod.Instance.Log(shakeClip != null
                    ? $"Shade: the shake's sound is {shakeClip.name}"
                    : $"Shade: no sound named {name} is loaded here; the shake is silent");
            }
            if (shakeClip != null && HeroController.instance != null)
                Sfx.Play(shakeClip, GS.ShadeAllyShakeVolume);   // flat (0.9.64): placed in the room it was faint
        }

        private IEnumerator PlayAndWait(tk2dSpriteAnimationClip clip, float least, float most)
        {
            float d = Play(clip);
            yield return new WaitForSeconds(Mathf.Clamp(d, least, most));
        }

        private void Sound(string role, float volume = 1f)
        {
            if (!sounds.TryGetValue(role, out List<AudioClip> clips) || clips.Count == 0) return;
            AudioClip c = clips[Random.Range(0, clips.Count)];
            if (c != null) Sfx.Play(c, volume);   // flat (0.9.64): placed in the room it was faint
        }

        // ---------------------------------------------------------------- fighting

        private IEnumerator Brain()
        {
            yield return Entrance();
            float idleFor = 0f;
            while (true)
            {
                if (GameManager.instance == null || GameManager.instance.sceneName != scene || HeroController.instance == null) yield break;
                if (fightsGuardian && (BorrowedLightMod.LS?.GuardianDefeated ?? true)) break;
                if (Held)
                {
                    HoverBy(HeroController.instance.transform.position, true);
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }

                HealthManager t = PickTarget(out bool hittable);
                if (!hittable)
                {
                    // Nothing to strike right now (a guardian between phases, or none left): keep by the Knight.
                    idleFor += 0.2f;
                    if (!fightsGuardian && idleFor >= 5f) break;
                    HoverBy(t != null ? Centre(t.gameObject) : HeroController.instance.transform.position, t == null);
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }
                idleFor = 0f;
                target = t;
                float dist = Vector2.Distance(transform.position, Centre(t.gameObject));
                busy = true;
                if (dist > GS.ShadeAllyLungeRange) yield return Lunge(t);
                else if (spellTemplate != null && Time.time >= spellReadyAt && Random.value < GS.ShadeAllySpellChance) yield return Cast(t);
                else yield return Slash(t);
                busy = false;
                yield return new WaitForSeconds(GS.ShadeAllyAttackPause);
            }
            busy = false;
            yield return Farewell();
        }

        private IEnumerator Entrance()
        {
            busy = true;
            size = 0f;
            Play(appear, 1f);
            Sound("appear");
            Shake("BigShake");
            ShakeSound();
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                float u = t / 0.4f;
                size = u < 0.7f ? Mathf.Lerp(0f, 1.25f, u / 0.7f) : Mathf.Lerp(1.25f, 1f, (u - 0.7f) / 0.3f);
                yield return null;
            }
            size = 1f;
            HealthManager first = PickTarget(out _);
            if (first != null) Face(Centre(first.gameObject));
            yield return new WaitForSeconds(0.45f);   // a look at what it came for
            busy = false;
        }

        private IEnumerator Slash(HealthManager t)
        {
            for (float waited = 0f; waited < 0.6f && Valid(t); waited += Time.deltaTime)
            {
                goal = FlankSpot(t);
                Face(Centre(t.gameObject));
                if (Vector2.Distance(transform.position, goal) < 0.8f) break;
                yield return null;
            }
            if (!Valid(t)) yield break;
            Face(Centre(t.gameObject));
            yield return PlayAndWait(slashAntic, 0.08f, 0.2f);
            float d = Play(slash);
            Sound("slash");
            ShowPart(slashFx, slashArc);
            float dir = facingRight ? 1f : -1f;
            var box = new Rect(transform.position.x + (dir > 0 ? 0f : -GS.ShadeAllyReach), transform.position.y - 1.4f, GS.ShadeAllyReach, 2.8f);
            HitIn(box, Damage(1f), AttackTypes.Generic, dir, null);
            yield return new WaitForSeconds(Mathf.Clamp(d, 0.12f, 0.3f));
            HidePart(slashFx);
        }

        private IEnumerator Lunge(HealthManager t)
        {
            Vector3 c = Centre(t.gameObject);
            Face(c);
            yield return PlayAndWait(slashAntic, 0.08f, 0.18f);
            if (!Valid(t)) yield break;
            c = Centre(t.gameObject);
            float dir = c.x > transform.position.x ? 1f : -1f;
            facingRight = dir > 0f;
            goal = c + new Vector3(dir * 2.5f, 0f, 0f);
            dashing = true;
            dashSpeed = GS.ShadeAllySpeed * 2.2f;
            Play(lunge);
            Sound("slash");
            ShowPart(slashFx, slashArc);
            var struck = new HashSet<HealthManager>();
            for (float waited = 0f; waited < 0.6f && Vector2.Distance(transform.position, goal) > 0.3f; waited += Time.deltaTime)
            {
                HitIn(new Rect(transform.position.x - 1.3f, transform.position.y - 1.3f, 2.6f, 2.6f), Damage(1.25f), AttackTypes.Generic, dir, struck);
                yield return null;
            }
            dashing = false;
            vel = Vector3.zero;
            goal = transform.position;
            HidePart(slashFx);
        }

        private IEnumerator Cast(HealthManager t)
        {
            spellReadyAt = Time.time + GS.ShadeAllySpellCooldown;
            // Level with it, a little way off, so the spell flies straight at it.
            for (float waited = 0f; waited < 0.35f && Valid(t); waited += Time.deltaTime)
            {
                Vector3 c = Centre(t.gameObject);
                float side = transform.position.x > c.x ? 1f : -1f;
                goal = new Vector3(c.x + side * 5f, c.y + 0.2f, transform.position.z);
                Face(c);
                yield return null;
            }
            if (!Valid(t)) yield break;
            Face(Centre(t.gameObject));
            yield return PlayAndWait(castAntic, 0.1f, 0.25f);
            float d = Play(cast);
            Sound("cast");
            ShowPart(castRing, ringClip);
            float dir = facingRight ? 1f : -1f;
            ShadeBolt.Fire(spellTemplate, transform.position + new Vector3(dir * 1.2f, 0f, -0.01f), dir, SpellDamage(), gameObject);
            yield return new WaitForSeconds(Mathf.Clamp(d, 0.15f, 0.35f));
        }

        private IEnumerator Farewell()
        {
            dashing = false;
            target = null;
            BorrowedLightMod.Instance.Log("Shade: the fight is won; it comes back to the Knight");
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                if (HeroController.instance == null) break;
                HoverBy(HeroController.instance.transform.position, true);
                Face(HeroController.instance.transform.position);
                yield return null;
            }
            // A nod: down and back up.
            bob = 0f;
            Vector3 hold = goal;
            goal = hold + new Vector3(0f, -0.35f, 0f);
            yield return new WaitForSeconds(0.25f);
            goal = hold;
            yield return new WaitForSeconds(0.7f);

            busy = true;
            Play(vanish, 1f);
            Sound("vanish");
            foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>())
            {
                var em = ps.emission;
                em.enabled = false;
            }
            var sprites = GetComponentsInChildren<tk2dBaseSprite>().Select(s => (s, s.color)).ToList();
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float a = 1f - t / 1.2f;
                foreach (var (s, c) in sprites) if (s != null) s.color = new Color(c.r, c.g, c.b, c.a * a);
                size = 1f + 0.25f * (1f - a);
                goal += new Vector3(0f, Time.deltaTime * 0.6f, 0f);
                yield return null;
            }
            BorrowedLightMod.Instance.Log("Shade: it fades");
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- where and what

        /// <summary>Beside the Knight (or a guardian it can't strike yet), above.</summary>
        private void HoverBy(Vector3 at, bool knight)
        {
            float side = transform.position.x > at.x ? 1f : -1f;
            goal = at + new Vector3(side * (knight ? 2f : 4f), knight ? 1.2f : 2.5f, 0f);
            bob = 1f;
        }

        /// <summary>Just past the far side of what it's fighting from the Knight: the two of them close in.</summary>
        private Vector3 FlankSpot(HealthManager t)
        {
            Bounds b = BoundsOf(t.gameObject);
            float knightX = HeroController.instance.transform.position.x;
            float side = knightX < b.center.x ? 1f : -1f;
            if (Mathf.Abs(knightX - b.center.x) > 14f) side = transform.position.x > b.center.x ? 1f : -1f;
            float x = side > 0f ? b.max.x + GS.ShadeAllyReach * 0.55f : b.min.x - GS.ShadeAllyReach * 0.55f;
            bob = 0.4f;
            return new Vector3(x, b.center.y + 0.2f, transform.position.z);
        }

        private HealthManager PickTarget(out bool hittable)
        {
            Vector3 me = transform.position;
            Vector3 knight = HeroController.instance.transform.position;
            if (Valid(target) && !Invincible(target)) { hittable = true; return target; }

            List<HealthManager> live = FindObjectsOfType<HealthManager>()
                .Where(h => h != null && !h.isDead && h.hp > 0 && h.gameObject.activeInHierarchy && InRoom(h.gameObject, scene)
                            && Vector2.Distance(Centre(h.gameObject), knight) < 30f)
                .ToList();
            float From(HealthManager h) => Vector2.Distance(me, Centre(h.gameObject));
            List<HealthManager> bosses = live.Where(GuardianTracker.IsBoss).ToList();
            HealthManager pick = bosses.Where(h => !Invincible(h)).OrderBy(From).FirstOrDefault()
                                 ?? live.Where(h => !Invincible(h) && !GuardianTracker.IsBoss(h)).OrderBy(From).FirstOrDefault();
            hittable = pick != null;
            return pick ?? bosses.OrderBy(From).FirstOrDefault();
        }

        // HealthManager's invincibility, read by name: a guardian between phases, a Watcher Knight asleep.
        private static readonly PropertyInfo invincibleProp = typeof(HealthManager).GetProperty("IsInvincible", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo invincibleField = typeof(HealthManager).GetField("invincible", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        private static bool Invincible(HealthManager h)
        {
            try
            {
                if (invincibleProp != null) return (bool)invincibleProp.GetValue(h);
                if (invincibleField != null) return (bool)invincibleField.GetValue(h);
            }
            catch { }
            return false;
        }

        private static bool Valid(HealthManager h) => h != null && !h.isDead && h.hp > 0 && h.gameObject.activeInHierarchy;

        private int Damage(float times)
        {
            int nail = PlayerData.instance != null ? PlayerData.instance.GetInt(nameof(PlayerData.nailDamage)) : 5;
            return Mathf.Max(1, Mathf.RoundToInt(nail * GS.ShadeAllyDamageScale * times));
        }

        private int SpellDamage()
        {
            int level = PlayerData.instance != null ? PlayerData.instance.GetInt(nameof(PlayerData.fireballLevel)) : 1;
            return Mathf.Max(1, Mathf.RoundToInt((level >= 2 ? 30 : 15) * GS.ShadeAllyDamageScale));
        }

        /// <summary>Strikes every enemy touching the box (each once, if a set is given).</summary>
        internal static int HitIn(Rect box, int damage, AttackTypes type, float dir, HashSet<HealthManager> struck, GameObject source = null)
        {
            int n = 0;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            source = source ?? Here?.gameObject;
            foreach (HealthManager h in FindObjectsOfType<HealthManager>())
            {
                if (!Valid(h) || !InRoom(h.gameObject, scene)) continue;
                if (struck != null && struck.Contains(h)) continue;
                Bounds b = BoundsOf(h.gameObject);
                if (b.max.x < box.xMin || b.min.x > box.xMax || b.max.y < box.yMin || b.min.y > box.yMax) continue;
                h.Hit(new HitInstance
                {
                    Source = source,
                    AttackType = type,
                    DamageDealt = damage,
                    Multiplier = 1f,
                    MagnitudeMultiplier = 1f,
                    Direction = dir > 0f ? 0f : 180f,
                    IgnoreInvulnerable = false,
                });
                struck?.Add(h);
                n++;
            }
            return n;
        }

        /// <summary>In the room: its live copy, or a fight loaded on top of it (the Watcher Knights' Ruins2_03_boss).</summary>
        private static bool InRoom(GameObject go, string scene)
        {
            string s = go.scene.name;
            if (s == null) return false;
            return s == scene ? SceneObjects.IsLive(go, scene) : s.StartsWith(scene + "_");
        }

        internal static Bounds BoundsOf(GameObject go)
        {
            Collider2D own = go.GetComponent<Collider2D>();
            if (own != null && own.enabled) return own.bounds;
            Collider2D[] cs = go.GetComponentsInChildren<Collider2D>().Where(c => c.enabled).ToArray();
            if (cs.Length == 0) return new Bounds(go.transform.position, new Vector3(1.5f, 1.5f, 1f));
            Bounds b = cs[0].bounds;
            foreach (Collider2D c in cs) b.Encapsulate(c.bounds);
            return b;
        }

        private static Vector3 Centre(GameObject go) => BoundsOf(go).center;

        private static void Shake(string kind)
        {
            try
            {
                var fsm = typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM;
                fsm?.SendEvent(kind);
            }
            catch { }
        }
    }

    /// <summary>The Shade's spell, flying straight: through enemies (each struck once), stopped by walls.</summary>
    internal sealed class ShadeBolt : MonoBehaviour
    {
        private float dir;
        private int damage;
        private GameObject source;
        private float life;
        private readonly HashSet<HealthManager> struck = new HashSet<HealthManager>();
        private static bool logged;

        public static void Fire(GameObject template, Vector3 at, float dir, int damage, GameObject source)
        {
            var holder = new GameObject("BorrowedLight Shade Spell Holder");
            holder.SetActive(false);
            GameObject ball = Instantiate(template, holder.transform);
            ball.name = "BorrowedLight Shade Spell";
            ShadeAllyBody.Strip(ball, "the spell");
            ball.transform.SetParent(null);
            Destroy(holder);
            ball.transform.position = at;
            Vector3 s = ball.transform.localScale;
            ball.transform.localScale = new Vector3(Mathf.Abs(s.x) * (BorrowedLightMod.GS.ShadeAllySpellFacesLeft ? -dir : dir), s.y, s.z);
            var bolt = ball.AddComponent<ShadeBolt>();
            bolt.dir = dir;
            bolt.damage = damage;
            bolt.source = source;
            ball.SetActive(true);
            foreach (tk2dSpriteAnimator a in ball.GetComponentsInChildren<tk2dSpriteAnimator>(true))
            {
                var clips = a.Library?.clips?.Where(x => x != null && x.frames != null && x.frames.Length > 0).ToList();
                tk2dSpriteAnimationClip c = clips?.FirstOrDefault(x => x.wrapMode == tk2dSpriteAnimationClip.WrapMode.Loop) ?? clips?.FirstOrDefault();
                if (c != null) a.Play(c);
            }
            if (!logged)
            {
                logged = true;
                BorrowedLightMod.Instance.Log($"Shade: its spell flies ({ball.name}, renderers: {string.Join(", ", ball.GetComponentsInChildren<Renderer>(true).Select(r => $"{r.name}{(r.enabled ? "" : " off")}"))})");
            }
        }

        private void Update()
        {
            float step = BorrowedLightMod.GS.ShadeAllySpellSpeed * Time.deltaTime;
            RaycastHit2D wall = Physics2D.Raycast(transform.position, new Vector2(dir, 0f), step + 0.4f, 1 << 8);
            transform.position += new Vector3(dir * step, 0f, 0f);
            Vector3 p = transform.position;
            ShadeAllyBody.HitIn(new Rect(p.x - 1f, p.y - 0.7f, 2f, 1.4f), damage, AttackTypes.Spell, dir, struck, source != null ? source : gameObject);
            life += Time.deltaTime;
            if (wall.collider != null || life > 1.6f) Destroy(gameObject);
        }
    }

    /// <summary>The Shade's entrance card: three lines in the middle of the screen, like a boss's name.</summary>
    internal sealed class ShadeBanner : MonoBehaviour
    {
        private static ShadeBanner instance;
        private CanvasGroup group;
        private Text super, main, sub;
        private float shownAt = -100f;

        public static void Show()
        {
            if (instance == null)
            {
                GameObject go = Hud.Canvas("BorrowedLight Shade Banner", 70, out CanvasGroup group);
                instance = go.AddComponent<ShadeBanner>();
                instance.group = group;
                var at = new Vector2(0.5f, 0.74f);
                var mid = new Vector2(0.5f, 0.5f);
                instance.super = Hud.Label(go.transform, "Super", at, mid, new Vector2(0f, 88f), 30, TextAnchor.MiddleCenter);
                instance.main = Hud.Label(go.transform, "Main", at, mid, Vector2.zero, 84, TextAnchor.MiddleCenter);
                instance.sub = Hud.Label(go.transform, "Sub", at, mid, new Vector2(0f, -86f), 30, TextAnchor.MiddleCenter);
                instance.super.color = instance.sub.color = new Color(0.82f, 0.82f, 0.88f, 1f);
            }
            instance.super.text = BorrowedLightMod.GS.ShadeAllyTitleSuper ?? "";
            instance.main.text = BorrowedLightMod.GS.ShadeAllyTitle ?? "";
            instance.sub.text = BorrowedLightMod.GS.ShadeAllyTitleSub ?? "";
            instance.shownAt = Time.unscaledTime;
        }

        private void Update()
        {
            float t = Time.unscaledTime - shownAt;
            float hold = BorrowedLightMod.GS.ShadeAllyTitleHold;
            float a = t < 0.5f ? t / 0.5f : t < 0.5f + hold ? 1f : 1f - (t - 0.5f - hold) / 1f;
            group.alpha = Mathf.Clamp01(a) * (Hud.Playing() ? 1f : 0f);
            // The main line settles in from a little larger.
            float s = t < 0.5f ? Mathf.Lerp(1.15f, 1f, t / 0.5f) : 1f;
            main.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
