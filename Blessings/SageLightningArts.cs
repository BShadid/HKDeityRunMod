using System.Collections;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using System.Linq;
using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// The Sage's right favor (0.9.18, replacing 0.9.14's chain lightning): the nail arts cast
    /// lightning, for soul. As an art starts, if the Knight has SageArtSoul soul it's spent and
    /// every enemy in the art's shape, in sight of the Knight, is struck:
    ///   Cyclone Slash: a circle around the Knight, wider than the spin itself.
    ///   Great Slash:   a cone in front.
    ///   Dash Slash:    a narrower, longer cone in front.
    /// Without the soul the art is just the art.
    ///
    /// An art is seen starting when its attack object under the Knight (Attacks/Cyclone Slash,
    /// Great Slash, Dash Slash) turns on.
    ///
    /// The look is the game's own (0.9.20, from the scouting): each bolt is the Baldur Shell's
    /// "Crack" (Knight/Charm Effects/Blocker Shield/Shell Anim, library "Charm Blocker Anim"),
    /// stretched from the Knight to where it lands; where it strikes an enemy, a Charged Lumafly's
    /// "Zap" then "Zap End" (library "Zap Cloud") with a burst of its electric particles
    /// (Particle_elec), and its zap sound. The lumafly is preloaded from Uumuu's room
    /// (Fungus3_archive_02, "Zap Cloud"). Anything missing falls back to drawn bolts and flashes.
    /// </summary>
    internal sealed class SageLightningArts : MonoBehaviour
    {
        private enum Art { Cyclone, Great, Dash }

        private static SageLightningArts instance;
        private static GameObject source;   // the lightning's hits come from here

        private HeroController hero;
        private readonly Dictionary<Art, GameObject> arts = new Dictionary<Art, GameObject>();
        private readonly Dictionary<Art, bool> wasOn = new Dictionary<Art, bool>();
        private readonly Dictionary<Art, float> lastCast = new Dictionary<Art, float>();
        private readonly HashSet<string> scouted = new HashSet<string>();
        private readonly List<tk2dSpriteAnimation> libraries = new List<tk2dSpriteAnimation>();
        private AudioClip crackle;
        private bool lookedForSound;

        private static readonly Color Bolt = new Color(0.75f, 0.9f, 1f, 1f);

        // ---------------------------------------------------------------- the game's own lightning

        private const string ZapScene = "Fungus3_archive_02";
        private const string ZapPath = "Zap Cloud";
        private static tk2dSpriteAnimation zapLibrary;      // a Charged Lumafly's animations
        private static GameObject zapParticles;             // its electric particles (Particle_elec)
        private static readonly List<AudioClip> zapSounds = new List<AudioClip>();
        private tk2dSpriteAnimation crackLibrary;           // the Baldur Shell's, on the Knight
        private bool loggedCrackSize;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (ZapScene, ZapPath) };

        /// <summary>Keeps what the lightning needs from the preloaded Charged Lumafly.</summary>
        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded == null || !preloaded.TryGetValue(ZapScene, out var objects) || !objects.TryGetValue(ZapPath, out GameObject zap) || zap == null)
            {
                DeityRunMod.Instance.LogWarn($"Sage: no Charged Lumafly preloaded from {ZapScene}/{ZapPath}; the lightning lands as drawn flashes");
                return;
            }
            zapLibrary = zap.GetComponent<tk2dSpriteAnimator>()?.Library;
            zapParticles = zap.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.gameObject).FirstOrDefault(g => g.name == "Zaps")
                           ?? zap.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.gameObject).FirstOrDefault();

            // Its sounds, by the state that plays them: the ones from zapping states first.
            var byState = new List<(string state, AudioClip clip)>();
            foreach (PlayMakerFSM fsm in zap.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    foreach (var action in actions)
                    {
                        if (action == null) continue;
                        foreach (var f in action.GetType().GetFields())
                        {
                            object v;
                            try { v = f.GetValue(action); } catch { continue; }
                            if (v is AudioClip c) byState.Add((state.Name, c));
                            else if (v is FsmObject fo && fo.Value is AudioClip fc) byState.Add((state.Name, fc));
                            else if (v is FsmObject[] arr) foreach (var a in arr) if (a != null && a.Value is AudioClip ac) byState.Add((state.Name, ac));
                        }
                    }
                }
            foreach (var (state, clip) in byState.OrderBy(x => x.state.ToLower().Contains("zap") && !x.state.ToLower().Contains("antic") ? 0 : x.clip.name.ToLower().Contains("zap") ? 1 : 2))
                if (!zapSounds.Contains(clip) && (state.ToLower().Contains("zap") || state.ToLower().Contains("attack") || clip.name.ToLower().Contains("zap"))) zapSounds.Add(clip);

            DeityRunMod.Instance.Log($"Sage: Charged Lumafly kept: animations {(zapLibrary != null ? zapLibrary.name : "none")}, particles {(zapParticles != null ? zapParticles.name : "none")}; " +
                $"sounds by state: {(byState.Count == 0 ? "none" : string.Join(", ", byState.Select(x => $"{x.state}: {x.clip.name}").Distinct()))}; zap sounds used: {(zapSounds.Count == 0 ? "none" : string.Join(", ", zapSounds.Select(c => c.name)))}");
        }

        public static bool Active =>
            DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun && BlessingRules.Current?.Id == "Sage"
            && (DeityRunMod.LS.RightFavor || DeityRunMod.GS.TestRightFavor);

        public static void Hook()
        {
            var go = new GameObject("DeityRun Lightning Arts");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SageLightningArts>();
            source = go;
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => instance.ScoutScene(to);
        }

        // ---------------------------------------------------------------- watching the arts

        private void Update()
        {
            SweepShowing();
            HeroController h = HeroController.instance;
            if (h == null) return;
            if (h != hero) FindArts(h);
            if (!Active) { foreach (Art a in arts.Keys.ToList()) wasOn[a] = arts[a] != null && arts[a].activeInHierarchy; return; }

            foreach (var kv in arts)
            {
                bool on = kv.Value != null && kv.Value.activeInHierarchy;
                bool before = wasOn.TryGetValue(kv.Key, out bool b) && b;
                wasOn[kv.Key] = on;
                if (!on || before) continue;
                if (lastCast.TryGetValue(kv.Key, out float t) && Time.time - t < 0.3f) continue;
                lastCast[kv.Key] = Time.time;
                Discharge(kv.Key);
            }
        }

        private void FindArts(HeroController h)
        {
            hero = h;
            arts.Clear();
            wasOn.Clear();
            var all = h.GetComponentsInChildren<Transform>(true);
            GameObject Named(string name) => all.FirstOrDefault(t => t.name == name)?.gameObject;
            arts[Art.Cyclone] = Named("Cyclone Slash");
            arts[Art.Great] = Named("Great Slash");
            arts[Art.Dash] = Named("Dash Slash");
            DeityRunMod.Instance.Log("Sage: nail art objects: " + string.Join(", ", arts.Select(kv => $"{kv.Key} {(kv.Value != null ? Path(kv.Value.transform) : "not found")}")));
            if (arts.Values.Any(v => v == null))
            {
                Transform attacks = all.FirstOrDefault(t => t.name == "Attacks");
                if (attacks != null)
                    DeityRunMod.Instance.Log("Sage: the Knight's attacks: " + string.Join(", ", attacks.Cast<Transform>().Select(t => t.name)));
            }

            // The Baldur Shell's shield lives on the Knight: its animations, for the lightning.
            if (DeityRunMod.GS.ScoutLightning)
                foreach (Transform t in all)
                    if (Lightningish(t)) Scout(t.gameObject, "the Knight");
            crackLibrary = all.Where(t => t.parent != null && t.parent.name == "Blocker Shield")
                .Select(t => t.GetComponent<tk2dSpriteAnimator>()?.Library).FirstOrDefault(l => l != null);
            DeityRunMod.Instance.Log($"Sage: the Baldur Shell's animations for the bolts: {(crackLibrary != null ? crackLibrary.name : "not found; drawn bolts instead")}");
        }

        // ---------------------------------------------------------------- the lightning

        private void Discharge(Art art)
        {
            PlayerData pd = PlayerData.instance;
            int cost = Mathf.Max(0, DeityRunMod.GS.SageArtSoul);
            if (pd == null || pd.GetInt(nameof(PlayerData.MPCharge)) < cost)
            {
                DeityRunMod.Instance.Log($"Sage: {art} Slash without the soul for lightning ({pd?.GetInt(nameof(PlayerData.MPCharge)) ?? 0} of {cost})");
                return;
            }
            hero.TakeMP(cost);

            Vector3 at = Centre(hero.gameObject);
            bool right = hero.cState.facingRight;
            Sparks(new Vector3(at.x, at.y, hero.transform.position.z - 0.05f));
            float reach, halfAngle; int damage, bolts;
            switch (art)
            {
                case Art.Cyclone:
                    reach = DeityRunMod.GS.SageArtCycloneRadius; halfAngle = 180f; damage = DeityRunMod.GS.SageArtCycloneDamage; bolts = 7; break;
                case Art.Great:
                    reach = DeityRunMod.GS.SageArtGreatRange; halfAngle = DeityRunMod.GS.SageArtGreatAngle; damage = DeityRunMod.GS.SageArtGreatDamage; bolts = 4; break;
                default:
                    reach = DeityRunMod.GS.SageArtDashRange; halfAngle = DeityRunMod.GS.SageArtDashAngle; damage = DeityRunMod.GS.SageArtDashDamage; bolts = 3; break;
            }

            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            var struck = new List<string>();
            foreach (HealthManager h in FindObjectsOfType<HealthManager>())
            {
                if (h == null || h.isDead || !h.gameObject.activeInHierarchy || !SceneObjects.IsLive(h.gameObject, scene)) continue;
                Collider2D col = h.GetComponent<Collider2D>();
                Vector3 c = Centre(h.gameObject);
                Vector3 near = col != null ? col.bounds.ClosestPoint(at) : c;
                if (Vector2.Distance(at, near) > reach) continue;
                if (halfAngle < 180f && !InCone(at, c, right, halfAngle)) continue;
                if (Physics2D.Linecast(at, c, 1 << 8).collider != null) continue;   // terrain in the way

                Strike(at, c);
                h.Hit(new HitInstance
                {
                    Source = source,
                    AttackType = AttackTypes.Spell,
                    DamageDealt = Mathf.Max(1, damage),
                    Multiplier = 1f,
                    MagnitudeMultiplier = 0.5f,
                    Direction = c.x >= at.x ? 0f : 180f,
                    IgnoreInvulnerable = false,
                });
                struck.Add(h.name);
            }

            // Bolts into the shape itself, so the lightning shows even with nothing to hit.
            for (int i = 0; i < bolts; i++)
            {
                float spread = halfAngle >= 180f ? Random.Range(0f, 360f) : Random.Range(-halfAngle, halfAngle);
                float angle = (halfAngle >= 180f ? 0f : (right ? 0f : 180f)) + spread;
                Vector3 dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
                float len = reach * Random.Range(0.6f, 1f);
                RaycastHit2D wall = Physics2D.Raycast(at, dir, len, 1 << 8);
                Strike(at, at + dir * (wall.collider != null ? wall.distance : len), flash: false);
            }
            PlayCrackle(at);

            DeityRunMod.Instance.Log($"Sage: {art} Slash lightning for {cost} soul: " +
                (struck.Count > 0 ? $"{string.Join(", ", struck)} for {damage} each" : "nothing in reach"));
        }

        private static bool InCone(Vector3 from, Vector3 to, bool facingRight, float halfAngle)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.25f) return true;   // on top of the Knight
            float angle = Vector2.Angle(facingRight ? Vector2.right : Vector2.left, d);
            return angle <= halfAngle;
        }

        private static Vector3 Centre(GameObject go)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            return col != null ? col.bounds.center : go.transform.position;
        }

        private void Strike(Vector3 a, Vector3 b, bool flash = true)
        {
            float z = hero != null ? hero.transform.position.z - 0.05f : -0.05f;
            a.z = b.z = z;
            bool cracked = CrackBolt(a, b);
            if (!cracked || DeityRunMod.GS.SageArtDrawnBolts)
                new GameObject("DeityRun Bolt").AddComponent<BoltLine>().Init(a, b, Bolt);
            if (flash)
            {
                if (!ZapAt(b)) Flash(b, z);
                Sparks(b);
            }
            else Sparks(b, 0.12f);
        }

        private static void Sort(Renderer r, int above)
        {
            Renderer h = HeroController.instance != null ? HeroController.instance.GetComponent<MeshRenderer>() : null;
            if (h != null && r != null) { r.sortingLayerID = h.sortingLayerID; r.sortingOrder = h.sortingOrder + above; }
        }

        /// <summary>The Baldur Shell's crack, stretched and turned to run from a to b.</summary>
        private bool CrackBolt(Vector3 a, Vector3 b)
        {
            tk2dSpriteAnimationClip clip = crackLibrary?.GetClipByName(DeityRunMod.GS.SageArtBoltClip);
            if (clip == null || clip.frames == null || clip.frames.Length == 0 || clip.frames[0].spriteCollection == null) return false;

            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.2f) return true;
            var go = new GameObject("DeityRun Crack Bolt");
            go.transform.position = (a + b) / 2f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var sprite = go.AddComponent<tk2dSprite>();
            sprite.SetSprite(clip.frames[0].spriteCollection, clip.frames[0].spriteId);
            Bounds native = sprite.GetUntrimmedBounds();
            float w = Mathf.Max(0.05f, native.size.x);
            float thick = DeityRunMod.GS.SageArtBoltThickness * (Random.value < 0.5f ? 1f : -1f);   // flipped at random, for variety
            sprite.scale = new Vector3(len / w, thick, 1f);
            sprite.color = new Color(0.85f, 0.95f, 1f, 1f);
            if (!loggedCrackSize)
            {
                loggedCrackSize = true;
                DeityRunMod.Instance.Log($"Sage: the bolt is the Baldur Shell's \"{clip.name}\" ({clip.frames.Length} frames @{clip.fps:0}), {native.size.x:0.00} x {native.size.y:0.00} units, stretched along each bolt");
            }
            var anim = go.AddComponent<tk2dSpriteAnimator>();
            anim.Library = crackLibrary;
            anim.Play(clip);
            Sort(go.GetComponent<MeshRenderer>(), 11);
            Destroy(go, Mathf.Max(0.2f, clip.frames.Length / Mathf.Max(1f, clip.fps) + 0.05f));
            return true;
        }

        /// <summary>A Charged Lumafly's zap where a bolt strikes: its "Zap", then "Zap End".</summary>
        private bool ZapAt(Vector3 at)
        {
            tk2dSpriteAnimationClip zap = zapLibrary?.GetClipByName(DeityRunMod.GS.SageArtHitClip);
            if (zap == null || zap.frames == null || zap.frames.Length == 0 || zap.frames[0].spriteCollection == null) return false;
            var go = new GameObject("DeityRun Zap");
            go.transform.position = at;
            var sprite = go.AddComponent<tk2dSprite>();
            sprite.SetSprite(zap.frames[0].spriteCollection, zap.frames[0].spriteId);
            sprite.scale = Vector3.one * DeityRunMod.GS.SageArtZapScale;
            var anim = go.AddComponent<tk2dSpriteAnimator>();
            anim.Library = zapLibrary;
            anim.Play(zap);
            Sort(go.GetComponent<MeshRenderer>(), 10);
            StartCoroutine(ThenEnd(go, anim, zap, zapLibrary.GetClipByName(DeityRunMod.GS.SageArtHitClip + " End")));
            return true;
        }

        private static IEnumerator ThenEnd(GameObject go, tk2dSpriteAnimator anim, tk2dSpriteAnimationClip first, tk2dSpriteAnimationClip end)
        {
            yield return new WaitForSeconds(first.frames.Length / Mathf.Max(1f, first.fps));
            if (go == null) yield break;
            if (end != null && end.frames != null && end.frames.Length > 0)
            {
                anim.Play(end);
                yield return new WaitForSeconds(end.frames.Length / Mathf.Max(1f, end.fps));
            }
            if (go != null) Destroy(go);
        }

        /// <summary>A short burst of the lumafly's electric particles.</summary>
        private void Sparks(Vector3 at, float seconds = 0.25f)
        {
            if (zapParticles == null) return;
            GameObject p = Instantiate(zapParticles, at, Quaternion.identity);
            p.name = "DeityRun Sparks";
            p.SetActive(true);
            foreach (ParticleSystem ps in p.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                ps.Play(true);
                Sort(ps.GetComponent<ParticleSystemRenderer>(), 9);
            }
            StartCoroutine(StopSoon(p, seconds));
        }

        private static IEnumerator StopSoon(GameObject p, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (p == null) yield break;
            foreach (ParticleSystem ps in p.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(p, 1.5f);
        }

        private static void Flash(Vector3 at, float z)
        {
            var go = new GameObject("DeityRun Bolt Flash");
            go.transform.position = new Vector3(at.x, at.y, z + 0.01f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShieldAura.Soft();
            sr.color = new Color(Bolt.r, Bolt.g, Bolt.b, 0.8f);
            Sort(sr, 10);
            go.AddComponent<Fade>().Init(sr, 0.25f, 1.6f);
        }

        private void PlayCrackle(Vector3 at)
        {
            if (zapSounds.Count > 0)
            {
                AudioClip zap = zapSounds[Random.Range(0, zapSounds.Count)];
                if (zap != null) { Sfx.Play(zap, 0.9f); return; }   // flat (0.9.64): placed in the room it was faint
            }
            if (!lookedForSound || crackle == null)
            {
                bool first = !lookedForSound;
                lookedForSound = true;
                crackle = Resources.FindObjectsOfTypeAll<AudioClip>()
                    .Where(c => c != null)
                    .OrderBy(c => c.name.ToLower().Contains("zap") ? 0 : c.name.ToLower().Contains("lightning") ? 1 : c.name.ToLower().Contains("electr") ? 2 : 9)
                    .FirstOrDefault(c => { string n = c.name.ToLower(); return n.Contains("zap") || n.Contains("lightning") || n.Contains("electr"); });
                if (first || crackle != null)
                    DeityRunMod.Instance.Log($"Sage: the lightning's crackle: {(crackle != null ? crackle.name : "none loaded yet (Fog Canyon's lumaflies bring one)")}");
            }
            if (crackle != null) Sfx.Play(crackle, 0.8f);
        }

        // ---------------------------------------------------------------- scouting the game's own lightning

        // Names that mark the game's own lightning: Charged Lumaflies ("Zap Bug"), Uumuu ("Mega
        // Jellyfish") and their shocks, the Baldur Shell's shield.
        private static readonly string[] LightningWords = { "zap", "jelly", "lumafly", "lightning", "electr", "shock", "spark", "charged", "uumuu", "blocker", "baldur" };

        private static bool Lightningish(Transform t)
        {
            for (int i = 0; t != null && i < 4; i++, t = t.parent)   // the object or a near parent
            {
                string n = t.name.ToLower();
                if (LightningWords.Any(w => n.Contains(w))) return true;
            }
            return false;
        }

        private float nextSweep;

        /// <summary>
        /// Scouting runs in any save, not only a Deity Run (0.9.19: a Randomizer run through the
        /// Archives logged nothing): it only writes to the log. Each room is searched when it loads,
        /// inactive objects too; and every 1.5 s whatever is showing, for effects spawned mid-fight.
        /// </summary>
        private void ScoutScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!DeityRunMod.GS.ScoutLightning || !scene.IsValid()) return;
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        if (Lightningish(t)) Scout(t.gameObject, scene.name);
            }
            catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"Sage: couldn't scout {scene.name}: {e.Message}"); }
        }

        private void SweepShowing()
        {
            if (!DeityRunMod.GS.ScoutLightning || Time.unscaledTime < nextSweep) return;
            nextSweep = Time.unscaledTime + 1.5f;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "?";
            try
            {
                foreach (tk2dSpriteAnimator a in FindObjectsOfType<tk2dSpriteAnimator>())
                    if (a != null && Lightningish(a.transform)) Scout(a.gameObject, scene + ", showing");
                foreach (Animator a in FindObjectsOfType<Animator>())
                    if (a != null && Lightningish(a.transform)) Scout(a.gameObject, scene + ", showing");
                foreach (ParticleSystem p in FindObjectsOfType<ParticleSystem>())
                    if (p != null && Lightningish(p.transform)) Scout(p.gameObject, scene + ", showing");
            }
            catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"Sage: scouting sweep failed: {e.Message}"); }
        }

        /// <summary>One object's look and sound into the log, once per object name and animation library.</summary>
        private void Scout(GameObject go, string where)
        {
            tk2dSpriteAnimator anim = go.GetComponent<tk2dSpriteAnimator>();
            Animator mecanim = go.GetComponent<Animator>();
            ParticleSystem particles = go.GetComponent<ParticleSystem>();
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            tk2dSprite tk = go.GetComponent<tk2dSprite>();
            AudioSource audio = go.GetComponent<AudioSource>();
            if (anim == null && mecanim == null && particles == null && sr == null && tk == null && audio == null) return;   // a plain holder

            string key = go.name + "|" + (anim != null && anim.Library != null ? anim.Library.name : "") + "|" + (sr != null && sr.sprite != null ? sr.sprite.name : "");
            if (!scouted.Add(key)) return;
            if (anim != null && anim.Library != null && !libraries.Contains(anim.Library)) libraries.Add(anim.Library);

            var parts = new List<string>();
            if (anim != null && anim.Library != null)
                parts.Add($"tk2d library {anim.Library.name}: " + string.Join(", ", anim.Library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name))
                    .Select(c => $"{c.name} ({c.frames?.Length ?? 0}f @{c.fps:0}{FirstSprite(c)})")));
            else if (tk != null && tk.Collection != null)
                parts.Add($"tk2d sprite {tk.Collection.spriteDefinitions[tk.spriteId].name}");
            if (mecanim != null && mecanim.runtimeAnimatorController != null)
                parts.Add("animator clips: " + string.Join(", ", mecanim.runtimeAnimatorController.animationClips.Select(c => $"{c.name} ({c.length:0.00}s)")));
            if (sr != null && sr.sprite != null) parts.Add($"sprite {sr.sprite.name} ({sr.sprite.texture?.name})");
            if (particles != null)
            {
                Renderer pr = go.GetComponent<ParticleSystemRenderer>();
                parts.Add($"particles (material {(pr != null && pr.sharedMaterial != null ? pr.sharedMaterial.name : "none")})");
            }
            if (audio != null && audio.clip != null) parts.Add($"sound {audio.clip.name}");
            DeityRunMod.Instance.Log($"Sage scout ({where}): {Path(go.transform)}{(go.activeInHierarchy ? "" : " (inactive)")}; {string.Join("; ", parts)}");
        }

        private static string FirstSprite(tk2dSpriteAnimationClip c)
        {
            if (c.frames == null || c.frames.Length == 0 || c.frames[0].spriteCollection == null) return "";
            var defs = c.frames[0].spriteCollection.spriteDefinitions;
            int id = c.frames[0].spriteId;
            return id >= 0 && id < defs.Length ? $", {defs[id].name}" : "";
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

        // ---------------------------------------------------------------- drawn bolts

        /// <summary>A jagged bolt between two points that flickers into new shapes, then fades.</summary>
        private sealed class BoltLine : MonoBehaviour
        {
            private LineRenderer line;
            private Vector3 a, b;
            private float age;
            private const float Life = 0.18f;
            private const int Points = 10;

            public void Init(Vector3 from, Vector3 to, Color color)
            {
                a = from; b = to;
                line = gameObject.AddComponent<LineRenderer>();
                line.positionCount = Points;
                line.useWorldSpace = true;
                line.material = new Material(Shader.Find("Sprites/Default"));
                line.startColor = color;
                line.endColor = color;
                line.startWidth = 0.14f;
                line.endWidth = 0.06f;
                line.numCapVertices = 2;
                Renderer h = HeroController.instance != null ? HeroController.instance.GetComponent<MeshRenderer>() : null;
                if (h != null) { line.sortingLayerID = h.sortingLayerID; line.sortingOrder = h.sortingOrder + 11; }
                Jag();
            }

            private void Jag()
            {
                Vector3 dir = b - a;
                Vector3 side = new Vector3(-dir.y, dir.x, 0f).normalized;
                float spread = Mathf.Clamp(dir.magnitude * 0.12f, 0.15f, 0.6f);
                for (int i = 0; i < Points; i++)
                {
                    float t = i / (float)(Points - 1);
                    float off = (i == 0 || i == Points - 1) ? 0f : Random.Range(-spread, spread) * Mathf.Sin(t * Mathf.PI);
                    line.SetPosition(i, Vector3.Lerp(a, b, t) + side * off);
                }
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= Life) { Destroy(gameObject); return; }
                Jag();
                float k = 1f - age / Life;
                Color c = line.startColor; c.a = k;
                line.startColor = c; line.endColor = c;
                line.widthMultiplier = 0.6f + 0.4f * k;
            }
        }

        /// <summary>A sprite that swells a little and fades out, then is gone.</summary>
        private sealed class Fade : MonoBehaviour
        {
            private SpriteRenderer sr;
            private float life, age, size;
            private Color start;

            public void Init(SpriteRenderer r, float seconds, float scale)
            {
                sr = r; life = seconds; size = scale; start = r.color;
                transform.localScale = Vector3.one * size;
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= life) { Destroy(gameObject); return; }
                float k = age / life;
                sr.color = new Color(start.r, start.g, start.b, start.a * (1f - k));
                transform.localScale = Vector3.one * size * (1f + 0.5f * k);
            }
        }
    }
}
