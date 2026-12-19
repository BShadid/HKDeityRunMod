using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Shell's right favor (0.9.4): a riot shield made from the Dreamshield.
    ///
    /// Holding Dream Nail with Down (Y + Down on a pad; from 0.9.38, as Dream Nail alone is the Shell's
    /// lifeseed grenade and Dream Nail + Up the Dream Gate return) braces: the
    /// Knight stands still in the Focus pose and the shield assembles in front of them at arm's
    /// length from its scattered petals (its Form animation); letting go, it comes apart again (its
    /// Disappear animation). It isn't worn otherwise (0.9.9: the shield on the back is gone).
    ///
    /// Anything that would hurt the Knight touching the braced shield, or a blow from in front that
    /// gets through, is taken by the shield: it plays its attack, every enemy just in front of it is
    /// bashed back a little (ShellShieldPush, stopping at walls) and stunned for ShellShieldStun
    /// seconds on a single frame of animation. Then the shield breaks away as the Dreamshield does,
    /// and is ready again after ShellShieldRecharge seconds. Hazards (spikes, acid) aren't blocked,
    /// nor blows from behind.
    ///
    /// Its readiness shows on screen as the Dreamshield charm's icon (ShieldHud): bright when ready,
    /// dimmed with a countdown while it recharges.
    ///
    /// The shield's look and sounds are the game's own: the Knight carries the Dreamshield's spawner,
    /// and the shield it spawns is copied with its own behaviour taken out; the sounds its state
    /// machines play are kept by the state they belong to (all logged the first time). If it can't
    /// be found, the Dreamshield charm's picture stands in.
    /// </summary>
    internal sealed class ShellRiotShield : MonoBehaviour
    {
        private static ShellRiotShield instance;

        public static bool Active => ShellLifeblood.IsShell && (BorrowedLightMod.LS.RightFavor || BorrowedLightMod.GS.TestRightFavor);

        /// <summary>Ready to brace behind: recharged and not mid-strike.</summary>
        public static bool Ready => instance != null && instance.charge >= 1f && !instance.striking;

        /// <summary>Seconds until the shield is ready again; 0 when it is.</summary>
        public static float SecondsLeft => instance == null || Ready ? 0f
            : (1f - instance.charge) * Mathf.Max(0.1f, BorrowedLightMod.GS.ShellShieldRecharge);

        /// <summary>Set the moment the shield comes back, for the HUD's swell.</summary>
        public static bool JustReady;

        private enum Guard { Down, Braced }
        private Guard guard = Guard.Down;
        private float charge = 1f;            // 0 just broke, 1 ready
        private bool striking;

        private Transform holder;              // child of the Knight; local space: -x is in front
        private GameObject look;
        private tk2dSpriteAnimator shieldAnim;
        private Renderer[] lookRenderers = new Renderer[0];
        private readonly List<GameObject> sparkles = new List<GameObject>();   // the shield's idle particles
        private string idleClip, strikeClip, breakClip, formClip;
        private Vector3 baseScale = Vector3.one;
        private HeroController builtFor;
        private Renderer heroRenderer;
        private readonly Dictionary<string, List<AudioClip>> sounds = new Dictionary<string, List<AudioClip>>();
        private Coroutine showing;             // assembling or coming apart
        private ShieldAura aura;               // the glow and the wind off the shield while it's raised
        // Bulwark's sounds (0.9.56): the Dreamshield's hum while the shield is held out, and its
        // attack when a blow stuns what's in front.
        private AudioClip loopClip, attackClip;
        private AudioSource loopSource;
        private bool breakingAway;
        private const string LoopName = "dreamshield_loop", AttackName = "dreamshield_attack";

        // Knight-local place, braced: centred on the Knight's head height, at arm's length.
        // The Knight faces -x at a scale of +1.
        private static readonly Vector3 InFront = new Vector3(-1.35f, -0.2f, -0.006f);
        private const float FrontScale = 0.9f;
        private const float FormTime = 0.25f, ApartTime = 0.2f;   // seconds to assemble and come apart

        // Where a braced shield meets enemies: a box over the shield, in world units.
        private static readonly Vector2 GuardBox = new Vector2(1.1f, 2.4f);

        // Which of the Dreamshield's animations and sounds do what, best first.
        private static readonly string[] StrikeClips = { "Attack", "Enemy Hit", "Block" };
        private static readonly string[] BreakClips = { "Disappear" };
        private static readonly string[] FormClips = { "Form", "Reform" };
        private static readonly string[] StrikeSounds = { "Hit", "Slash Anim", "Block Effect", "Pulse Block", "Tink" };
        private static readonly string[] BreakSounds = { "Break", "Disappear", "Down" };
        private static readonly string[] ReadySounds = { "Reform", "Up" };

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Riot Shield");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ShellRiotShield>();
            go.AddComponent<ShieldHud>();
            On.HeroController.TakeDamage += OnTakeDamage;
        }

        // ---- The shield's look and sound ----

        private void Build(HeroController hero)
        {
            builtFor = hero;
            heroRenderer = hero.GetComponent<MeshRenderer>();
            holder = new GameObject("BorrowedLight Riot Shield Holder").transform;
            holder.SetParent(hero.transform, false);
            holder.localPosition = InFront;
            sparkles.Clear();
            sounds.Clear();
            showing = null;

            GameObject prefab = FindDreamshield(hero);
            if (prefab != null)
            {
                GameObject copy = Instantiate(prefab);
                copy.SetActive(false);
                CollectSounds(copy);
                // The hum is the Dreamshield's own looping audio, before the copy's sources go.
                loopClip = copy.GetComponentsInChildren<AudioSource>(true).Select(src => src.clip).FirstOrDefault(c => c != null && c.name == LoopName);
                attackClip = sounds.Values.SelectMany(l => l).FirstOrDefault(c => c != null && c.name == AttackName);
                shieldAnim = copy.GetComponentsInChildren<tk2dSpriteAnimator>(true).FirstOrDefault();
                if (shieldAnim != null)
                {
                    look = shieldAnim.gameObject;
                    look.transform.SetParent(holder, false);
                    baseScale = new Vector3(Mathf.Abs(look.transform.localScale.x), Mathf.Abs(look.transform.localScale.y), 1f);
                    look.transform.localPosition = Vector3.zero;
                    look.transform.localRotation = Quaternion.identity;
                    Strip(look);
                    foreach (Transform t in look.GetComponentsInChildren<Transform>(true))
                        if (t != look.transform && t.name.EndsWith(" Pt")) sparkles.Add(t.gameObject);
                    var clips = shieldAnim.Library != null ? shieldAnim.Library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name)).Select(c => c.name).ToList() : new List<string>();
                    idleClip = clips.FirstOrDefault(c => c.ToLower().Contains("idle")) ?? clips.FirstOrDefault();
                    strikeClip = StrikeClips.FirstOrDefault(clips.Contains);
                    breakClip = BreakClips.FirstOrDefault(clips.Contains);
                    formClip = FormClips.FirstOrDefault(clips.Contains);
                    look.SetActive(true);
                    BorrowedLightMod.Instance.Scout($"Riot shield: made from {prefab.name}/{look.name}; clips: {string.Join(", ", clips)}; idle {idleClip ?? "none"}, strike {strikeClip ?? "none"}, apart {breakClip ?? "none"}, form {formClip ?? "none"}");
                    LogFrames();
                }
                Destroy(copy);
            }
            if (look == null)
            {
                look = new GameObject("Shield");
                look.transform.SetParent(holder, false);
                var sr = look.AddComponent<SpriteRenderer>();
                sr.sprite = Economy.CharmExchange.Icon(38);
                if (sr.sprite != null) baseScale = Vector3.one * (1.6f / sr.sprite.bounds.size.y);
                BorrowedLightMod.Instance.LogWarn("Riot shield: no Dreamshield found on the Knight; the charm's picture stands in");
            }
            look.transform.localScale = baseScale * FrontScale;
            lookRenderers = look.GetComponentsInChildren<Renderer>(true);
            // On the Knight's own drawing layer and order, so depth puts it a hair in front of them
            // but still behind foreground scenery. (The Dreamshield's own copy drew above everything.)
            foreach (Renderer r in lookRenderers)
                if (r != null && heroRenderer != null) { r.sortingLayerID = heroRenderer.sortingLayerID; r.sortingOrder = heroRenderer.sortingOrder; }
            if (loopClip == null) loopClip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == LoopName);
            if (attackClip == null) attackClip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == AttackName);
            loopSource = holder.gameObject.AddComponent<AudioSource>();
            loopSource.loop = true;
            loopSource.playOnAwake = false;
            loopSource.spatialBlend = 0f;
            AudioSource heroAudio = hero.GetComponent<AudioSource>();
            if (heroAudio != null) loopSource.outputAudioMixerGroup = heroAudio.outputAudioMixerGroup;   // the game's sound volume
            loopSource.volume = BorrowedLightMod.GS.ShellShieldHumVolume;
            BorrowedLightMod.Instance.Log($"Bulwark: hum {(loopClip != null ? loopClip.name : "not found")}, stun sound {(attackClip != null ? attackClip.name : "not found (the Dreamshield's strike sounds stand in)")}");
            string heard = sounds.Count == 0 ? "none" : string.Join("; ", sounds.Select(kv => $"{kv.Key}: {string.Join(", ", kv.Value.Select(c => c.name).Distinct())}"));
            BorrowedLightMod.Instance.Scout($"Riot shield: sounds by state: {heard}; drawn on {(heroRenderer != null ? heroRenderer.sortingLayerName + " " + heroRenderer.sortingOrder : "no Knight renderer")}");
            aura = ShieldAura.Make(holder, heroRenderer, sparkles.Select(g => g.GetComponent<ParticleSystemRenderer>()).FirstOrDefault(r => r != null));
            Show(false);
        }

        /// <summary>The shield the Knight's Dreamshield spawner makes: a game object held by one of its state machines.</summary>
        private static GameObject FindDreamshield(HeroController hero)
        {
            foreach (PlayMakerFSM fsm in hero.GetComponentsInChildren<PlayMakerFSM>(true))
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
                            GameObject go = (v as FsmGameObject)?.Value ?? v as GameObject;
                            if (go == null) continue;
                            string n = go.name.ToLower();
                            if (n.Contains("shield") && (n.Contains("orbit") || n.Contains("dream")))
                            {
                                BorrowedLightMod.Instance.Scout($"Riot shield: the Dreamshield is {go.name}, from {fsm.gameObject.name}/{fsm.FsmName} ({state.Name})\n{Hub.NpcRoster.Describe(go)}");
                                return go;
                            }
                        }
                    }
                }
            return null;
        }

        /// <summary>Every sound the Dreamshield's state machines play, kept by the name of the state that plays it.</summary>
        private void CollectSounds(GameObject root)
        {
            foreach (PlayMakerFSM fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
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
                            foreach (AudioClip clip in ClipsIn(v))
                            {
                                if (!sounds.TryGetValue(state.Name, out var list)) sounds[state.Name] = list = new List<AudioClip>();
                                if (!list.Contains(clip)) list.Add(clip);
                            }
                        }
                    }
                }
        }

        private static IEnumerable<AudioClip> ClipsIn(object v)
        {
            if (v is AudioClip c) yield return c;
            else if (v is FsmObject fo && fo.Value is AudioClip fc) yield return fc;
            else if (v is AudioClip[] arr) { foreach (var a in arr) if (a != null) yield return a; }
            else if (v is FsmObject[] farr) { foreach (var a in farr) if (a != null && a.Value is AudioClip ac) yield return ac; }
        }

        private void PlaySound(string[] states)
        {
            foreach (string s in states)
                if (sounds.TryGetValue(s, out var list) && list.Count > 0)
                {
                    AudioClip clip = list[Random.Range(0, list.Count)];
                    AudioSource src = HeroController.instance != null ? HeroController.instance.GetComponent<AudioSource>() : null;
                    if (src != null) src.PlayOneShot(clip);
                    return;
                }
        }

        /// <summary>The copy keeps its look and animations only: no state machines, hitboxes, damage or sound of its own.</summary>
        private static void Strip(GameObject go)
        {
            foreach (PlayMakerFSM f in go.GetComponentsInChildren<PlayMakerFSM>(true)) Destroy(f);
            foreach (Collider2D c in go.GetComponentsInChildren<Collider2D>(true)) Destroy(c);
            foreach (Rigidbody2D r in go.GetComponentsInChildren<Rigidbody2D>(true)) Destroy(r);
            foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && !(mb is tk2dBaseSprite) && !(mb is tk2dSpriteAnimator)) Destroy(mb);
        }

        /// <summary>Every clip's frames by number and sprite name, so a still one can be picked for the back.</summary>
        private void LogFrames()
        {
            if (shieldAnim?.Library == null) return;
            foreach (var c in shieldAnim.Library.clips)
            {
                if (c == null || string.IsNullOrEmpty(c.name) || c.frames == null) continue;
                var names = c.frames.Select((f, i) =>
                {
                    var defs = f?.spriteCollection?.spriteDefinitions;
                    string n = defs != null && f.spriteId >= 0 && f.spriteId < defs.Length ? defs[f.spriteId].name : "?";
                    return $"{i} {n}";
                });
                BorrowedLightMod.Instance.Scout($"Riot shield:   {c.name} ({c.fps:0} fps, {c.wrapMode}): {string.Join("; ", names)}");
            }
        }

        private void Show(bool on)
        {
            foreach (Renderer r in lookRenderers) if (r != null) r.enabled = on;
            foreach (GameObject s in sparkles) if (s != null && s.activeSelf != on) s.SetActive(on);
        }

        /// <summary>Plays a clip squeezed or stretched to last the given time.</summary>
        private void PlayFor(string clip, float seconds)
        {
            var c = shieldAnim != null && clip != null ? shieldAnim.GetClipByName(clip) : null;
            if (c == null || c.frames == null || c.frames.Length == 0) return;
            shieldAnim.Play(c, 0f, c.frames.Length / Mathf.Max(0.05f, seconds));
        }

        private static float Length(tk2dSpriteAnimator anim, string clip)
        {
            var c = anim != null && clip != null ? anim.GetClipByName(clip) : null;
            return c == null || c.frames == null || c.fps <= 0f ? 0f : c.frames.Length / c.fps;
        }

        /// <summary>The petals gather into the shield in front of the Knight, then it idles.</summary>
        private IEnumerator Assemble()
        {
            Show(true);
            if (aura != null) aura.On = true;
            if (shieldAnim != null && formClip != null)
            {
                PlayFor(formClip, FormTime);
                yield return new WaitForSeconds(FormTime);
            }
            if (shieldAnim != null && idleClip != null) shieldAnim.Play(idleClip);
            showing = null;
        }

        /// <summary>The shield scatters into petals and is gone.</summary>
        private IEnumerator ComeApart(float seconds)
        {
            foreach (GameObject s in sparkles) if (s != null) s.SetActive(false);
            if (aura != null) aura.On = false;
            if (shieldAnim != null && breakClip != null)
            {
                PlayFor(breakClip, seconds);
                yield return new WaitForSeconds(seconds);
            }
            Show(false);
            showing = null;
        }

        private void StartShowing(IEnumerator routine)
        {
            if (showing != null) StopCoroutine(showing);
            showing = StartCoroutine(routine);
        }

        // ---- Bracing ----

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null || !Active || BorrowedLightMod.LS == null)
            {
                if (guard == Guard.Braced) Lower(hero, "favor gone");
                if (holder != null) holder.gameObject.SetActive(false);
                return;
            }
            if (holder == null || builtFor != hero) { holder = null; look = null; shieldAnim = null; Build(hero); }
            holder.gameObject.SetActive(!hero.cState.dead);

            // The hum plays exactly while the shield is held out (braced, and not yet broken away).
            bool humming = guard == Guard.Braced && !breakingAway && !hero.cState.dead;
            if (loopSource != null && loopClip != null)
            {
                if (humming && !loopSource.isPlaying) { loopSource.clip = loopClip; loopSource.Play(); }
                else if (!humming && loopSource.isPlaying) loopSource.Stop();
            }

            bool wasReady = Ready;
            charge = Mathf.MoveTowards(charge, 1f, Time.deltaTime / Mathf.Max(0.1f, BorrowedLightMod.GS.ShellShieldRecharge));
            if (!wasReady && Ready && !striking) { JustReady = true; PlaySound(ReadySounds); }

            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            bool paused = GameManager.instance == null || GameManager.instance.isPaused;
            bool wantBrace = a != null && !paused && a.dreamNail.IsPressed && a.down.IsPressed;   // 0.9.38: Dream Nail + Down (Dream Nail alone is the lifeseed grenade)

            if (guard == Guard.Down)
            {
                if (wantBrace && Ready && hero.cState.onGround && hero.acceptingInput && !hero.cState.transitioning)
                    Brace(hero);
            }
            else if (!striking)
            {
                if (!wantBrace || !hero.cState.onGround || hero.cState.transitioning || hero.cState.dead) Lower(hero, "let go");
                else
                {
                    Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
                    GameObject attacker = SomethingAtTheShield();
                    if (attacker != null) StartCoroutine(Strike(hero, attacker));
                }
            }
        }

        private void Brace(HeroController hero)
        {
            guard = Guard.Braced;
            breakingAway = false;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            if (anim != null) anim.Play(anim.GetClipByName("Focus") != null ? "Focus" : "Idle");
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
            StartShowing(Assemble());
        }

        private void Lower(HeroController hero, string why)
        {
            if (guard != Guard.Braced) return;
            guard = Guard.Down;
            if (!striking) StartShowing(ComeApart(ApartTime));
            if (hero == null) return;
            hero.StartAnimationControl();
            hero.RegainControl();
        }

        // ---- A blow on the shield ----

        private static void OnTakeDamage(On.HeroController.orig_TakeDamage orig, HeroController self,
            GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType)
        {
            ShellRiotShield s = instance;
            // A stunned enemy is harmless while it's held: its body and any attack it was in the
            // middle of (a slash hitbox is one of its children) stay where they froze, and walking
            // into them mustn't hurt (0.9.13: a Great Shield Zombie's frozen Slash1 did).
            if (go != null && hazardType <= 1 && go.GetComponentInParent<EnemyStun>() != null) return;
            // Mid-strike, the Knight's moment of grace (set by Strike) turns away anything else.
            if (s != null && s.striking) { orig(self, go, damageSide, damageAmount, hazardType); return; }
            // hazardType 1 is an ordinary blow; above that are spikes, acid and the like.
            if (s != null && s.guard == Guard.Braced && Active && hazardType <= 1 && Ready && go != null && InFront_(self, go.transform.position))
            {
                s.StartCoroutine(s.Strike(self, go));
                return;   // the shield takes it
            }
            if (s != null && s.guard == Guard.Braced) s.Lower(self, "hit from behind");
            orig(self, go, damageSide, damageAmount, hazardType);
        }

        /// <summary>
        /// Anything that would hurt the Knight touching the braced shield itself, so the bash
        /// happens where the shield is rather than when the blow reaches the Knight. (A blow that
        /// still gets through to the Knight from in front is caught by OnTakeDamage as before.)
        /// </summary>
        private GameObject SomethingAtTheShield()
        {
            if (holder == null) return null;
            foreach (Collider2D c in Physics2D.OverlapBoxAll(holder.position, GuardBox, 0f))
            {
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                DamageHero d = c.GetComponent<DamageHero>();
                if (d == null || d.damageDealt <= 0 || d.hazardType > 1) continue;
                HealthManager h = c.GetComponentInParent<HealthManager>();
                if (h != null && (h.isDead || h.GetComponent<EnemyStun>() != null)) continue;
                return c.gameObject;
            }
            return null;
        }

        private static bool InFront_(HeroController hero, Vector3 from)
        {
            float dir = hero.cState.facingRight ? 1f : -1f;
            return (from.x - hero.transform.position.x) * dir > -0.3f;
        }

        private IEnumerator Strike(HeroController hero, GameObject source)
        {
            striking = true;
            charge = 0f;
            hero.cState.invulnerable = true;   // a moment's grace, so the same blow doesn't land next frame
            if (showing != null) { StopCoroutine(showing); showing = null; }
            Show(true);
            if (aura != null) aura.Flare();

            // The strike: the Dreamshield's own attack and its sound.
            float strikeTime = 0.2f;
            if (shieldAnim != null && strikeClip != null)
            {
                shieldAnim.Play(strikeClip);
                strikeTime = Mathf.Clamp(Length(shieldAnim, strikeClip), 0.1f, 0.5f);
            }
            // The stun's sound: the Dreamshield's attack (0.9.56), or its strike sounds if that isn't found.
            AudioSource heroSrc = hero.GetComponent<AudioSource>();
            if (attackClip != null && heroSrc != null) heroSrc.PlayOneShot(attackClip);
            else PlaySound(StrikeSounds);

            // The bash: everything just in front is knocked back and held still for a moment.
            Vector3 front = holder.position;
            float dir = hero.cState.facingRight ? 1f : -1f;
            float reach = Mathf.Max(0.5f, BorrowedLightMod.GS.ShellShieldReach);
            float stun = Mathf.Max(0.05f, BorrowedLightMod.GS.ShellShieldStun);
            float push = Mathf.Max(0f, BorrowedLightMod.GS.ShellShieldPush);
            string scene = GameManager.instance.sceneName;
            var stunned = new List<string>();
            var hit = new HashSet<HealthManager>();
            HealthManager src = source.GetComponentInParent<HealthManager>();
            if (src != null) hit.Add(src);
            foreach (HealthManager h in FindObjectsOfType<HealthManager>())
                if (h != null && !h.isDead && h.gameObject.activeInHierarchy && SceneObjects.IsLiveFoe(h.gameObject, scene)
                    && Vector2.Distance(h.transform.position, front) <= reach)
                    hit.Add(h);
            foreach (HealthManager h in hit)
            {
                if (h == null || h.isDead) continue;
                if (Challenges.HollowKnightBoss.IsHeld(h.gameObject)) continue;   // 0.9.269: not out of Hornet's threads
                float moved = EnemyStun.Apply(h.gameObject, stun, new Vector2(dir, 0f), push);
                stunned.Add($"{h.name} (pushed {moved:0.0})");
            }
            BorrowedLightMod.Instance.Log($"Riot shield: took a blow from {source.name}; stunned {(stunned.Count > 0 ? string.Join(", ", stunned) : "nothing")} for {stun:0.0} s");

            yield return new WaitForSeconds(strikeTime);

            // Then it breaks away, as the Dreamshield does, until it's recharged.
            breakingAway = true;
            PlaySound(BreakSounds);
            yield return ComeApart(Mathf.Clamp(Length(shieldAnim, breakClip), 0.05f, 0.6f));
            Lower(hero, "struck");   // nothing to brace behind until it's back (still striking: no second scatter)
            hero.cState.invulnerable = false;
            striking = false;
            breakingAway = false;
        }
    }

    /// <summary>
    /// The power coming off the raised shield (0.9.12): a warm glow behind it that breathes in time
    /// with the Focus pose and flares when it takes a blow, and a wind of light streaming from it
    /// past the Knight, the way their cloak is already blowing back in the Focus animation. The
    /// motes use the Dreamshield's own particle material where it has one.
    /// </summary>
    internal sealed class ShieldAura : MonoBehaviour
    {
        public bool On;
        private SpriteRenderer glow, core;
        private ParticleSystem wind;
        private float level, flare;
        private static Sprite soft;

        private static readonly Color Warm = new Color(1f, 0.9f, 0.7f);
        private const float GlowAlpha = 0.35f, CoreAlpha = 0.45f;

        public void Flare() => flare = 1f;

        public static ShieldAura Make(Transform holder, Renderer hero, ParticleSystemRenderer dreamshieldMotes)
        {
            var go = new GameObject("BorrowedLight Shield Aura");
            go.transform.SetParent(holder, false);
            var a = go.AddComponent<ShieldAura>();
            a.glow = Light(go.transform, "Glow", 4.2f, 0.004f, hero);
            a.core = Light(go.transform, "Core", 2.0f, 0.002f, hero);
            a.wind = Wind(go.transform, hero, dreamshieldMotes);
            a.Apply();
            BorrowedLightMod.Instance.Log($"Riot shield: aura made; wind motes use {(dreamshieldMotes != null && dreamshieldMotes.sharedMaterial != null ? "the Dreamshield's " + dreamshieldMotes.sharedMaterial.name : "a plain soft dot")}");
            return a;
        }

        /// <summary>A soft round light: brightest in the middle, gone at the edge.</summary>
        internal static Sprite Soft()
        {
            if (soft != null) return soft;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - 0.5f, n / 2f - 0.5f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * n + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            tex.SetPixels(px);
            tex.Apply();
            soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return soft;
        }

        private static SpriteRenderer Light(Transform parent, string name, float size, float z, Renderer hero)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);   // a hair behind the shield
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Soft();
            sr.color = new Color(Warm.r, Warm.g, Warm.b, 0f);
            if (hero != null) { sr.sortingLayerID = hero.sortingLayerID; sr.sortingOrder = hero.sortingOrder; }
            return sr;
        }

        /// <summary>Streaks of light leaving the shield and blowing back past the Knight.</summary>
        private static ParticleSystem Wind(Transform parent, Renderer hero, ParticleSystemRenderer motes)
        {
            var go = new GameObject("Wind");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0.3f, 0f, 0.001f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;   // turns with the Knight
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(Warm.r, Warm.g, Warm.b, 0.85f);
            main.maxParticles = 120;

            var emission = ps.emission;
            emission.rateOverTime = 45f;

            // A tall thin line over the shield's face, blowing toward +x: behind the Knight.
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.1f, 2.2f, 0f);
            shape.rotation = new Vector3(0f, 90f, 0f);    // the box's forward (z) turned to +x

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Warm, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;   // streaks, like wind
            r.velocityScale = 0.04f;
            r.lengthScale = 2f;
            if (motes != null && motes.sharedMaterial != null) r.sharedMaterial = motes.sharedMaterial;
            else
            {
                var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = Soft().texture };
                r.sharedMaterial = m;
            }
            if (hero != null) { r.sortingLayerID = hero.sortingLayerID; r.sortingOrder = hero.sortingOrder; }
            return ps;
        }

        private void Update() => Apply();

        private void Apply()
        {
            level = Mathf.MoveTowards(level, On ? 1f : 0f, Time.deltaTime * (On ? 5f : 7f));
            flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 2.5f);
            // A slow breath, close to the Focus pose's own sway.
            float breath = 0.85f + 0.15f * Mathf.Sin(Time.time * 5f);
            if (glow != null)
            {
                glow.color = new Color(Warm.r, Warm.g, Warm.b, Mathf.Clamp01(level * GlowAlpha * breath + flare * 0.5f));
                glow.transform.localScale = Vector3.one * 4.2f * (1f + 0.6f * flare);
            }
            if (core != null)
                core.color = new Color(1f, 0.97f, 0.9f, Mathf.Clamp01(level * CoreAlpha * breath + flare * 0.6f));
            if (wind != null)
            {
                bool blowing = On && level > 0.5f;
                if (blowing && !wind.isEmitting) wind.Play(true);
                else if (!blowing && wind.isEmitting) wind.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    /// <summary>
    /// The riot shield's readiness on screen: the Dreamshield charm's icon under the soul vessel,
    /// bright when the shield is ready, dimmed with the seconds left on it while it recharges, and a
    /// quick swell the moment it's back (0.9.9).
    /// </summary>
    internal sealed class ShieldHud : MonoBehaviour
    {
        private CanvasGroup group;
        private Image icon;
        private Text count;
        private RectTransform iconRect;
        private float swell;
        private const float Size = 78f;
        private static readonly Color Dim = new Color(0.32f, 0.32f, 0.36f, 0.75f);

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Shield HUD", 50, out group);
            var go = new GameObject("Dreamshield", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            iconRect = go.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(BorrowedLightMod.GS.ShellShieldHudLeft + Size / 2f, BorrowedLightMod.GS.ShellShieldHudTop - Size / 2f);
            iconRect.sizeDelta = new Vector2(Size, Size);
            icon = go.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.useSpriteMesh = true;   // the sprite's own shape: its rectangle catches a speck of the next icon in the atlas
            icon.sprite = Economy.CharmExchange.Icon(38);
            count = Hud.Label(iconRect, "Countdown", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 40, TextAnchor.MiddleCenter);
            count.rectTransform.sizeDelta = new Vector2(Size, Size);
        }

        private void Update()
        {
            bool want = BorrowedLightMod.LS != null && ShellRiotShield.Active;
            if (group == null)
            {
                if (!want || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, want);
            if (group.alpha == 0f) return;
            if (icon.sprite == null) icon.sprite = Economy.CharmExchange.Icon(38);

            bool ready = ShellRiotShield.Ready;
            icon.color = ready ? Color.white : Dim;
            float left = ShellRiotShield.SecondsLeft;
            count.text = ready || left <= 0f ? "" : Mathf.CeilToInt(left).ToString();

            if (ShellRiotShield.JustReady) { ShellRiotShield.JustReady = false; swell = 1f; }
            swell = Mathf.MoveTowards(swell, 0f, Time.unscaledDeltaTime * 3f);
            iconRect.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(swell * Mathf.PI));
        }
    }

    /// <summary>
    /// An enemy bashed: knocked back a short way (stopping short of walls), with its animation
    /// paused on the frame it's on and its body held still, then everything as it was.
    /// </summary>
    internal sealed class EnemyStun : MonoBehaviour
    {
        private const float PushTime = 0.12f;

        private float start, until;
        private Vector3 from, to;
        private Rigidbody2D rb;
        private bool wasKinematic;
        private Vector2 velocity;     // the speed it had, or the last one its own behaviour gave it while held
        // Every animation on the enemy and its parts (an attack's slash has its own), so the whole
        // thing holds on one frame.
        private readonly List<tk2dSpriteAnimator> anims = new List<tk2dSpriteAnimator>();
        private readonly List<(Animator a, float speed)> animators = new List<(Animator, float)>();

        /// <summary>Stuns the enemy and knocks it up to `distance` along `direction`; returns how far it'll actually go.</summary>
        public static float Apply(GameObject enemy, float seconds, Vector2 direction, float distance)
        {
            EnemyStun s = enemy.GetComponent<EnemyStun>();
            if (s != null) { s.until = Mathf.Max(s.until, Time.time + seconds); return 0f; }
            s = enemy.AddComponent<EnemyStun>();
            s.start = Time.time;
            s.until = Time.time + seconds;
            s.from = enemy.transform.position;
            float room = RoomToMove(enemy, direction, distance);
            if (HugsSurfaces(enemy) && !FloorUnder(enemy, direction, room)) room = 0f;
            s.to = s.from + (Vector3)(direction.normalized * room);
            s.rb = enemy.GetComponent<Rigidbody2D>();
            if (s.rb != null) { s.wasKinematic = s.rb.isKinematic; s.velocity = s.rb.velocity; s.rb.velocity = Vector2.zero; s.rb.isKinematic = true; }
            foreach (tk2dSpriteAnimator a in enemy.GetComponentsInChildren<tk2dSpriteAnimator>())
                if (a != null && !a.Paused) { a.Pause(); s.anims.Add(a); }
            foreach (Animator a in enemy.GetComponentsInChildren<Animator>())
                if (a != null) { s.animators.Add((a, a.speed)); a.speed = 0f; }
            return room;
        }

        /// <summary>
        /// Crawlers and Climbers cling to walls and ceilings with no gravity, steering by what they
        /// touch: pushed off their surface they'd hang in the air for good. They're only pushed when
        /// upright on a floor that carries on under where they'd land.
        /// </summary>
        private static bool HugsSurfaces(GameObject enemy) =>
            enemy.GetComponent("Crawler") != null || enemy.GetComponent("Climber") != null;

        private static bool FloorUnder(GameObject enemy, Vector2 direction, float room)
        {
            if (room <= 0f || enemy.transform.up.y < 0.7f) return false;
            Collider2D col = enemy.GetComponent<Collider2D>();
            Vector2 c = col != null ? (Vector2)col.bounds.center : (Vector2)enemy.transform.position;
            float drop = (col != null ? col.bounds.extents.y : 0.5f) + 0.6f;
            return Physics2D.Raycast(c + direction.normalized * room, Vector2.down, drop, 1 << 8).collider != null;
        }

        /// <summary>How far the enemy can go before its body meets a wall (terrain is layer 8).</summary>
        private static float RoomToMove(GameObject enemy, Vector2 direction, float distance)
        {
            if (distance <= 0f) return 0f;
            Collider2D col = enemy.GetComponent<Collider2D>();
            Vector2 origin = col != null ? (Vector2)col.bounds.center : (Vector2)enemy.transform.position;
            float half = col != null ? col.bounds.extents.x : 0.3f;
            RaycastHit2D wall = Physics2D.Raycast(origin, direction.normalized, distance + half, 1 << 8);
            return wall.collider == null ? distance : Mathf.Max(0f, wall.distance - half - 0.05f);
        }

        private void LateUpdate()
        {
            if (Time.time >= until) { Destroy(this); return; }
            float t = Mathf.Clamp01((Time.time - start) / PushTime);
            transform.position = Vector3.Lerp(from, to, 1f - (1f - t) * (1f - t));   // fast, then easing to a stop
            if (rb != null)
            {
                if (rb.velocity.sqrMagnitude > 0.0001f) velocity = rb.velocity;   // its behaviour asked to move: keep that for after
                rb.velocity = Vector2.zero;
            }
        }

        private void OnDestroy()
        {
            // Give its speed back. Crawlers, Climbers and their like set a speed once and coast on it,
            // so without this they'd stand still with their legs going (0.9.6).
            if (rb != null) { rb.isKinematic = wasKinematic; rb.velocity = velocity; }
            foreach (tk2dSpriteAnimator a in anims) if (a != null) a.Resume();
            foreach (var (a, speed) in animators) if (a != null) a.speed = speed;
        }
    }
}
