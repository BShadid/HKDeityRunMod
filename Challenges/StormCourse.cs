using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BorrowedLight.Blessings;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The Sage's hard course (0.11.12, its first room), which will award Stormblade and Storm Cloak: a climb up the
    /// Watcher's Spire, whose maker doesn't want lightning learnt.
    ///
    /// The Knight has no lightning of their own yet, but they can carry it (user, Dec 31): the nail takes it from the storm
    /// and gives it to the eye of a statue of Lurien. It breaks him, and shocks go off about the stump that's left:
    /// that charges the nail again whenever it's struck (0.11.13, user). So there's one rule: the nail takes from what
    /// crackles, and gives to what doesn't. The charge is the static Stormblade has had since 0.9.204, lent here, and it runs
    /// out. In Lurien's own room they'll stand, with their eyes lit, as all of them did in 0.11.12 (StormEye's "breaks").
    ///
    ///   1. The stair (Ruins2_01), in by bot1, at the foot of it. The way up and on is shut by statues (B, C, D). The great
    ///      shaft leads to the top hall and out by left2, as in the base game, to the watchtower (Ruins1_18): a bench, and a
    ///      window with a storm behind it (0.11.14, user). Break the glass and the lightning comes in. Back with it, and not the
    ///      way they came (0.11.19, user): a gate has shut behind them in the top hall, and the way on is down through its floor
    ///      to the corridor below, past a statue there (A), and through the old arena, past another in its doorway (E), to the shaft. Then B, C, D, and out at the
    ///      top. It's dark: the light is what the stumps give off, and what the nail carries (<see cref="StormNight"/>).
    ///
    ///   2. The hall (Ruins2_03; 0.11.18): in by bot1, up in the lift, and two Watcher Knights, whom only lightning hurts
    ///      (<see cref="StormArena"/>). The top of the lift is the last place to turn back. Then up the shaft and out by top1.
    ///
    ///   3. Lurien's own room (Ruins2_Watcher_Room; 0.11.22): the lift, the telescope, and the two powers (<see cref="StormTop"/>).
    ///
    /// Descents use the first two rooms too, so nothing the course does to them stays.
    /// </summary>
    internal static class StormCourse
    {
        public const string Id = "StormCourse";
        public const string Stair = "Ruins2_01", Tower = "Ruins1_18", Hall = "Ruins2_03", Top = "Ruins2_Watcher_Room";
        private const string StatueScene = "Ruins2_Watcher_Room", StatuePath = "_Scenery/watcher_statue";

        private const string GlassScene = "Ruins1_30", GlassPath = "Quake Floor Glass";
        private const string RainScene = "GG_Atrium_Roof", RainPath = "Land of Storms Doors/GG_secret_door";

        internal static GameObject StatueTemplate;
        internal static GameObject Tink;
        /// <summary>The storm heard through the Land of Storms' door, "gg_land_of_storms_atmos": wind, and thunder a long way off.</summary>
        internal static AudioClip Storm;
        private static readonly List<AudioClip> claps = new List<AudioClip>();

        /// <summary>The statues given lightning in this attempt.</summary>
        internal static readonly HashSet<string> Lit = new HashSet<string>();

        /// <summary>The watchtower's window has been broken in this attempt.</summary>
        internal static bool Broken;

        /// <summary>The Watcher Knights' doors have shut in this attempt: no turning back. And they've fallen.</summary>
        internal static bool Fighting, Won;

        /// <summary>The course's room an attempt begins in: the first, but for dev mode.</summary>
        public static int FirstRoom => BorrowedLightMod.GS.DevMode ? Mathf.Clamp(BorrowedLightMod.GS.StormStart, 1, 3) - 1 : 0;

        /// <summary>What the course has given so far in this attempt: Stormblade at the telescope, Storm Cloak on the way down. Theirs to use at once; the favor itself comes with the second.</summary>
        internal static bool Learnt, Cloaked;

        /// <summary>How often lightning has struck about the watchtower in this attempt.</summary>
        internal static int Strikes;

        /// <summary>The watchtower's bench has been struck, and broken; and it still holds what struck it.</summary>
        internal static bool Bench, BenchHolds;

        private const string BenchScene = "Ruins2_07", BenchPath = "broken_bench_02";
        /// <summary>The game's own picture of this very bench, broken.</summary>
        internal static GameObject BrokenBench;

        /// <summary>Godhome's round switch, "gg_sphere_switch", for an eye that lights by itself (0.11.24). It hangs in the room the storm's from.</summary>
        private const string SwitchPath = "gg_roof_lever";
        internal static AudioClip Switch;
        /// <summary>The switch itself, for the training ground's fresh start (0.11.28).</summary>
        internal static GameObject SwitchTemplate;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (StatueScene, StatuePath), (RainScene, RainPath), (GlassScene, GlassPath), (BenchScene, BenchPath), (RainScene, SwitchPath) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            Storm = Loaded(preloaded, RainScene, RainPath)?.GetComponent<AudioSource>()?.clip;
            if (Storm == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: the Land of Storms' sound isn't there; Soul Master's thunder, turned down, stands in");
            StormGlass.Template = Loaded(preloaded, GlassScene, GlassPath);
            if (StormGlass.Template != null)
            {
                Object.DontDestroyOnLoad(StormGlass.Template);
                StormGlass.Template.SetActive(false);
                StormGlass.Breaks.AddRange(ShadeAllyBody.FsmValues(StormGlass.Template).Select(x => x.value).OfType<AudioClip>()
                    .Where(c => c != null && c.name.StartsWith("crystal_break")).Distinct());
                // The floor's two halves sleep inside it until it breaks: awake, so that a copy of a piece is.
                foreach (string half in new[] { "Effects", "Debris" }) StormGlass.Template.transform.Find(half)?.gameObject.SetActive(true);
            }
            GameObject lever = Loaded(preloaded, RainScene, SwitchPath);
            if (lever != null)
            {
                Switch = ShadeAllyBody.FsmValues(lever).Select(x => x.value).OfType<AudioClip>().FirstOrDefault(c => c != null && c.name == "gg_sphere_switch");
                if (Switch == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: the roof's lever has no gg_sphere_switch; Lurien's eyes light with the totem's sound alone");
                Object.DontDestroyOnLoad(lever);
                lever.SetActive(false);
                SwitchTemplate = lever;
            }
            BrokenBench = Loaded(preloaded, BenchScene, BenchPath);
            if (BrokenBench != null)
            {
                Object.DontDestroyOnLoad(BrokenBench);
                BrokenBench.SetActive(false);
            }
            StatueTemplate = Loaded(preloaded, StatueScene, StatuePath);
            if (StatueTemplate == null) return;
            Object.DontDestroyOnLoad(StatueTemplate);
            StatueTemplate.SetActive(false);
        }

        private static GameObject Loaded(Dictionary<string, Dictionary<string, GameObject>> preloaded, string scene, string path)
        {
            if (preloaded != null && preloaded.TryGetValue(scene, out var objects) && objects.TryGetValue(path, out GameObject go) && go != null) return go;
            BorrowedLightMod.Instance.LogWarn($"Sage's climb: {scene}'s {path} didn't load");
            return null;
        }

        /// <summary>Nothing breaks the climb's statues but lightning.</summary>
        public static void Hook()
        {
            On.Breakable.Hit += (orig, self, hit) => { if (self.GetComponent<StormEye>() == null) orig(self, hit); };
            On.HealthManager.Hit += StormArmor.OnHit;
            On.Breakable.BreakSelf += (orig, self) => { if (self.GetComponent<StormEye>() == null) orig(self); };
        }

        public static void OnStart()
        {
            Lit.Clear();
            Learnt = Cloaked = Broken = Fighting = Won = false;
            Strikes = 0;
            Bench = BenchHolds = false;
            SageLightningArts.Lent = true;   // all through the attempt: a charge goes from room to room
            Forget("as it begins");
            Cut();
        }

        public static void OnRoomEntered(string scene)
        {
            Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            if (!s.IsValid()) return;
            var go = new GameObject("BorrowedLight Storm Room");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<StormRoom>().Begin(s);
        }

        public static void OnEnd()
        {
            SageLightningArts.Lent = false;
            if (BorrowedLightMod.LS?.ChallengeSide == "Right" && ChallengeRun.Current?.Id == Id) { SageLightningArts.Release(); Forget("as it ends"); }
            Lit.Clear();
            Learnt = Cloaked = Broken = Fighting = Won = false;
            Strikes = 0;
            Bench = BenchHolds = false;
        }

        /// <summary>What's broken, opened or beaten in the course's rooms is forgotten: an attempt finds them whole, and so does a descent after it.</summary>
        private static void Forget(string when)
        {
            SceneData data = SceneData.instance;
            if (data == null) return;
            int n = data.persistentBoolItems.RemoveAll(p => p.sceneName == Stair || p.sceneName == Tower || p.sceneName == Hall || p.sceneName == Top)
                + data.persistentIntItems.RemoveAll(p => p.sceneName == Stair || p.sceneName == Tower || p.sceneName == Hall || p.sceneName == Top);
            BorrowedLightMod.Instance.Log($"Sage's climb: {n} things in its rooms made whole {when}");
        }

        // Where the thunder rolls in the storm's 26 seconds: from, and for how long (measured).
        private static readonly float[,] rolls = { { 6.55f, 2.3f }, { 18.55f, 1.9f }, { 20.3f, 2.3f } };

        /// <summary>The thunder by itself, cut out of the storm.</summary>
        private static void Cut()
        {
            if (Storm == null || claps.Any(c => c != null)) return;
            claps.Clear();
            try
            {
                int channels = Storm.channels, rate = Storm.frequency;
                for (int i = 0; i < rolls.GetLength(0); i++)
                {
                    int from = (int)(rolls[i, 0] * rate), n = (int)(rolls[i, 1] * rate), fade = (int)(0.9f * rate);
                    if (from + n > Storm.samples) continue;
                    var all = new float[n * channels];
                    if (!Storm.GetData(all, from)) break;
                    for (int k = 0; k < all.Length; k++)
                    {
                        int at = k / channels;
                        all[k] *= Mathf.Min(1f, at / (0.02f * rate)) * Mathf.Min(1f, (n - at) / (float)fade);
                    }
                    AudioClip c = AudioClip.Create("BorrowedLight Thunder", n, channels, rate, false);
                    c.SetData(all, 0);
                    c.hideFlags = HideFlags.HideAndDontSave;
                    claps.Add(c);
                }
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Sage's climb: the thunder couldn't be cut out of the storm: {e.Message}"); }
            BorrowedLightMod.Instance.Log($"Sage's climb: {claps.Count} claps of thunder from the storm");
        }

        /// <summary>A clap of thunder: the storm's own, far quieter than Soul Master's (0.11.13, user).</summary>
        internal static void Thunder(float share)
        {
            float gain = BorrowedLightMod.GS.StormThunder * share;
            if (claps.Count > 0) Sfx.PlayLoud(claps[Random.Range(0, claps.Count)], gain);
            else if (ShadeAllyBody.KeptShake != null) Sfx.PlayPitched(ShadeAllyBody.KeptShake, Mathf.Clamp01(gain * 0.15f), 0.9f);
        }

        /// <summary>Lightning that strikes right here: Soul Master's thunder, which 0.11.12 had, at full volume (0.11.23, user), over the storm's own.</summary>
        internal static void Crash(float share = 1f)
        {
            Thunder(1.4f * share);
            if (ShadeAllyBody.KeptShake != null) Sfx.PlayPitched(ShadeAllyBody.KeptShake, Mathf.Clamp01(share), 0.9f);
        }

        internal static void Shake(string how) => GameCameras.instance?.cameraShakeFSM?.SendEvent(how);
    }

    /// <summary>A room of the climb while the Knight is in it.</summary>
    internal sealed class StormRoom : MonoBehaviour
    {
        private Scene scene;
        private readonly List<StormEye> eyes = new List<StormEye>();
        private MindGate behind;                                         // the stair's: in the top hall
        private bool past;

        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Sage's climb: " + s);

        public void Begin(Scene s)
        {
            scene = s;
            StormDark.Make(scene);
            StormGlow.Make(scene);
            StormHush.Make(scene);
            if (scene.name == StormCourse.Tower)
            {
                StormWindow.Make(scene);
                StartCoroutine(Settled());
                return;
            }
            if (scene.name == StormCourse.Hall)
            {
                StormNight.Make(scene);
                StormArena.Make(scene);
                StartCoroutine(Settled());
                return;
            }
            if (scene.name == StormCourse.Top)
            {
                StormNight.Make(scene);
                eyes.AddRange(StormTop.Make(scene));
                StartCoroutine(Settled());
                return;
            }
            if (StormCourse.Tink == null)
                StormCourse.Tink = Root("Ruins Gate 1")?.GetComponent<TinkEffect>()?.blockEffect;

            // The City's nobles have gone; the tower's own sentries are still at their posts. Its levers are dead, and a
            // statue stands where its low gate was.
            Away("Royal Zombie 1 (1)", "Royal Zombie 1 (4)", "Royal Zombie Coward (1)", "Royal Zombie Coward (2)", "Royal Zombie Coward (3)",
                "Royal Zombie Fat (2)", "Royal Zombie Fat (3)", "Ruins Sentry 1", "Battle Scene", "Ruins Lever", "Ruins Lever (1)", "Ruins Gate 1", "Geo Rock City 1", "Battle Gate", "Battle Gate (1)");

            // The way back from the watchtower is another than the way there (0.11.19, user). In the top hall a gate shuts behind
            // the Knight, and only the gap in the floor is left: down to A in the corridor below it, and so round by the old arena.
            // Where the arena's lever and gates were, another statue stands in the doorway to the shaft (E; 0.11.20, user). Once A has
            // the lightning the gate in the top hall opens, in case the charge has run out and they have to come round again.
            behind = MindGate.Make(scene, 14f, 83f, 1.3f);
            behind.Set(true, Vector3.zero);
            StormNight.Make(scene);
            StormLamps.PutOut(scene);

            // Each faces the way the lightning comes from. Shorter than the real ones, and behind the floor's own picture (z 0.1)
            // and whatever hangs in their doorways, so that they stand in the room (0.11.15, user). Nobody gets over them all the same.
            Eye("A", 20f, 78f, false, 0.72f, 0.15f, true);
            Eye("E", 33.6f, 56f, false, 0.72f, 0.15f, true);
            Eye("B", 54.3f, 48f, false, 0.82f, 0.15f, true);
            Eye("C", 68.9f, 55f, true, 0.82f, 0.15f, true);
            Eye("D", 56.9f, 67f, true, 0.72f, 0.15f, true);

            StormWind.Make(scene, new Vector2(0f, 85f), 55f, 0.8f, true);
            StormFar.Make(scene, new Vector2(0f, 85.5f));
            StartCoroutine(Settled());
        }

        private static Vector3 Knight => HeroController.instance != null ? HeroController.instance.transform.position : Vector3.zero;

        private GameObject Root(string name) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);

        private void Away(params string[] names)
        {
            foreach (string n in names)
            {
                GameObject g = Root(n);
                if (g != null) g.SetActive(false);
                else Log($"{n} isn't in {scene.name}");
            }
        }

        private void Eye(string name, float x, float floor, bool right, float size, float depth, bool bars)
        {
            StormEye e = StormEye.Make(scene, name, x, floor, right, size, depth, bars, true);
            if (e != null) eyes.Add(e);
            else BorrowedLightMod.Instance.LogWarn($"Sage's climb: no statue for {name}; its doorway stands open");
        }

        private IEnumerator Settled()
        {
            yield return new WaitForSeconds(0.5f);
            int foes = 0;
            foreach (HealthManager h in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HealthManager>()))
            {
                h.SetGeoSmall(0); h.SetGeoMedium(0); h.SetGeoLarge(0);   // the climb can be tried again and again
                foes++;
            }
            Log($"{scene.name} is ready: {eyes.Count} statue(s), {eyes.Count(e => e.Live)} struck already; {foes} sentries; the Knight at {Knight.x:0.0}, {Knight.y:0.0}");
        }

        private void Update()
        {
            Vector3 k = Knight;
            if (k == Vector3.zero) return;
            if (behind == null) return;
            if (k.x < 12f && k.y > 82.5f) past = true;
            StormEye a = eyes.FirstOrDefault(e => e.Key == "A");
            bool through = a == null || a.Live;
            behind.Set(through || !past, k);
        }

    }

    /// <summary>
    /// A statue of Lurien. Its eye takes what the nail holds. On the climb that breaks him, by the game's own way of breaking,
    /// and his stump is an outlet from then on (<see cref="StormOutlet"/>). One that doesn't break lights
    /// his eye as somebody passes, and that's all he does (Lurien's own room; 0.11.23, user).
    /// </summary>
    internal sealed class StormEye : MonoBehaviour
    {
        // In the statue's own picture (140 x 318 at 64 to the unit), from its middle; it looks to the left.
        private static readonly Vector2 socket = new Vector2(-0.79f, 1.72f);
        internal const float Middle = 2.38f;   // above the floor, as they stand in Lurien's tower

        private string key;
        private bool breaks;
        private SpriteRenderer eye, halo;
        private Collider2D body;
        private float blaze, touchedAt = -1f;

        /// <summary>How much light a struck eye gives at its brightest.</summary>
        public const float Bright = 0.9f;
        // The sound of a struck eye (0.11.20, user), the game's "dream_gate_fail": 1.77 s, at its loudest up to half a second, and
        // all but gone by 1.5. The light goes by it. One source for all the statues, so that it's never heard over itself.
        private static AudioSource stir;
        private static float stirredAt = -10f;
        private const float Stirs = 1.2f;
        private float glintAt = -10f;
        /// <summary>One that lights by itself comes up over half a second.</summary>
        private float Risen => Mathf.Clamp01((Time.time - glintAt) / 0.5f);
        private float Glint
        {
            get
            {
                float t = Time.time - glintAt;
                return t < 0.05f ? t / 0.05f : t < 0.5f ? 1f : Mathf.Max(0f, 1f - (t - 0.5f));
            }
        }

        public bool Live { get; private set; }
        public string Key => key;
        private Vector3 EyeAt => eye.transform.position;

        public static StormEye Make(Scene scene, string name, float x, float floor, bool right, float size, float depth, bool bars, bool breaks)
        {
            if (StormCourse.StatueTemplate == null) return null;
            GameObject go = Instantiate(StormCourse.StatueTemplate);
            go.name = $"BorrowedLight Storm Eye {name}";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(x, floor + Middle * size, depth);
            Vector3 s = go.transform.localScale;
            go.transform.localScale = new Vector3(Mathf.Abs(s.x) * (right ? -size : size), s.y * size, s.z);
            go.layer = 19;   // what the nail can strike
            var e = go.AddComponent<StormEye>();
            e.key = name;
            e.breaks = breaks;
            e.body = go.GetComponent<Collider2D>() ?? go.AddComponent<BoxCollider2D>();
            e.body.isTrigger = true;
            if (go.GetComponent<Rigidbody2D>() == null) go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            if (!bars) go.transform.Find("Active/solid collider")?.gameObject.SetActive(false);
            go.transform.Find("Base/Base_collider")?.gameObject.SetActive(false);   // nothing to climb over afterwards
            e.halo = Light(go.transform, "Halo", 5f, -0.01f);
            e.eye = Light(go.transform, "Eye", 1.1f, -0.02f);
            go.SetActive(true);
            if (StormCourse.Lit.Contains(name))
            {
                e.Live = true;
                if (breaks)
                {
                    Breakable b = go.GetComponent<Breakable>();
                    if (b != null) DestroyImmediate(b);   // its own start would make it whole
                    e.Gone();
                    e.Outlet();
                }
            }
            e.Show();
            return e;
        }

        /// <summary>A stump by itself, struck long ago: somewhere to charge at, outside the climb (0.11.26).</summary>
        public static StormEye Stump(Scene scene, string name, float x, float floor, float size, float depth)
        {
            bool lit = StormCourse.Lit.Add(name);
            try { return Make(scene, name, x, floor, false, size, depth, false, true); }
            finally { if (lit) StormCourse.Lit.Remove(name); }
        }

        private static SpriteRenderer Light(Transform on, string name, float size, float z)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(on, false);
            r.transform.localPosition = new Vector3(socket.x, socket.y, z);
            r.transform.localScale = Vector3.one * size;
            r.sprite = ShieldAura.Soft();
            return r;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Nail Attack") || Time.time - touchedAt < 0.25f) return;
            touchedAt = Time.time;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            Vector3 knight = hero.transform.position;
            if (!breaks)   // Lurien's own: stone, and nothing in it but the light of its eye (0.11.23, user)
            {
                if (StormCourse.Tink != null) StormCourse.Tink.Spawn(Vector3.Lerp(other.bounds.center, body.bounds.center, 0.5f));
                return;
            }
            if (Live) return;
            if (SageLightningArts.Release()) { StartCoroutine(Take(knight)); return; }
            // Stone, and nothing to give it: it rings, and the eye stirs.
            Stir();
            if (StormCourse.Tink != null) StormCourse.Tink.Spawn(Vector3.Lerp(other.bounds.center, body.bounds.center, 0.5f));
            BorrowedLightMod.Instance.Log($"Sage's climb: {key} struck with nothing on the nail");
        }

        /// <summary>The eye lights and is heard. While it's still being heard, more blows only ring (user: never several of it at once).</summary>
        private void Stir()
        {
            if (Time.time - stirredAt < Stirs) return;
            if (stir == null)
            {
                AudioClip clip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == "dream_gate_fail");
                if (clip == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: dream_gate_fail isn't loaded; the eyes are silent");
                var go = new GameObject("BorrowedLight Storm Stir");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
                stir = go.AddComponent<AudioSource>();
                stir.playOnAwake = false;
                stir.spatialBlend = 0f;
                stir.clip = clip;
            }
            stirredAt = glintAt = Time.time;
            stir.outputAudioMixerGroup = Sfx.Mixer;
            stir.Stop();
            if (stir.clip != null) stir.Play();
        }

        /// <summary>It lights by itself, for somebody passing (0.11.22): one that doesn't break, in Lurien's own room.</summary>
        public void Wake()
        {
            if (Live) return;
            // As a soul totem does for somebody coming near (0.11.23). But that sound is nearly all below 60 Hz, which few speakers
            // give, so it couldn't be heard (0.11.24, user): the round switch's is what's heard over it.
            Sfx.Play(MindCourse.TotemWakes);
            Sfx.PlayLoud(StormCourse.Switch, BorrowedLightMod.GS.StormEyeSound);
            Live = true;
            StormCourse.Lit.Add(key);
            glintAt = Time.time;
            BorrowedLightMod.Instance.Log($"Sage's climb: {key}'s eye lights");
        }

        private IEnumerator Take(Vector3 knight)
        {
            Live = true;
            glintAt = -10f;
            if (stir != null) stir.Stop();
            StormCourse.Lit.Add(key);
            BorrowedLightMod.Instance.Log($"Sage's climb: {key} takes the lightning ({StormCourse.Lit.Count} so far)");
            StormDark.Strike(EyeAt);
            SageLightningArts.Arc(knight, EyeAt);
            SageLightningArts.Arc(knight + Vector3.up * 0.4f, EyeAt, false, false);
            StormCourse.Thunder(0.8f);
            blaze = 1.6f;
            if (!breaks) { StormCourse.Shake("EnemyKillShake"); yield break; }
            yield return new WaitForSeconds(0.12f);   // seen in his eye first
            bool away = knight.x < transform.position.x;
            Breakable b = GetComponent<Breakable>();
            if (b != null) b.Break(away ? 30f : 110f, away ? 70f : 150f, 1f);
            Gone();
            yield return new WaitForSeconds(0.3f);
            Outlet();
        }

        /// <summary>The stump alone: what breaking leaves, whether or not it was seen to break.</summary>
        private void Gone()
        {
            SpriteRenderer whole = GetComponent<SpriteRenderer>();
            if (whole != null) whole.enabled = false;
            transform.Find("Active")?.gameObject.SetActive(false);
            transform.Find("Base")?.gameObject.SetActive(true);
            body.enabled = false;
        }

        private void Outlet() => StormOutlet.Make(gameObject.scene, key, transform.position + Vector3.down * Middle * transform.localScale.y, transform.localScale.y);

        private void Update()
        {
            blaze = Mathf.Max(0f, blaze - Time.deltaTime * (breaks ? 6f : 1.8f));
            float lit = breaks ? Mathf.Max(Glint * Bright, Mathf.Clamp01(blaze)) : 0f;   // as a light to see by (0.11.19, user)
            if (lit > 0f) StormNight.Light(EyeAt, blaze > 0f ? 15f : 10f, lit);
            if (Live && !breaks) StormNight.Light(EyeAt, 5f, 0.8f * Risen);
            Show();
        }

        private void Show()
        {
            Color c = SageLightningArts.Bolt;
            bool lit = Live && !breaks;
            float flicker = lit ? Risen : 0f;
            c.a = Mathf.Clamp01((lit ? 0.95f * flicker : 0.9f * Glint) + blaze);
            eye.color = c;
            c.a = Mathf.Clamp01((lit ? 0.14f * flicker : 0.3f * Glint) + blaze * 0.5f);
            halo.color = c;
        }
    }

    /// <summary>
    /// Uumuu's shocks going off behind something that holds lightning, now and then: small ones, and a great one. First behind the
    /// statues' stumps (0.11.13, user), and since 0.11.20 (user) behind the bench and the armour too, while they hold a charge.
    /// Only the clips with no lumafly in them (0.11.15, user), and nothing between two of them.
    /// </summary>
    internal sealed class StormShocks : MonoBehaviour
    {
        private tk2dSpriteAnimator swarm;
        private MeshRenderer shown;
        private float great, small, greatAt, smallAt;
        private Vector2 greatEvery, smallEvery;
        private bool was;

        public bool On;
        public bool Playing { get; private set; }
        /// <summary>Heard before each one that comes by itself: it gathers for this long before there's anything to see (0.11.24).</summary>
        public System.Action Gathering;
        private const float Gathers = 0.55f;
        private bool coming;

        public static StormShocks Make(Transform on, Vector3 at, float great, float small, Vector2 greatEvery, Vector2 smallEvery)
        {
            var go = new GameObject("Shock");
            go.transform.SetParent(on, false);
            go.transform.localPosition = at;
            var s = go.AddComponent<StormShocks>();
            s.great = great; s.small = small; s.greatEvery = greatEvery; s.smallEvery = smallEvery;
            tk2dSpriteAnimation library = SageLightningArts.ZapLibrary;
            tk2dSpriteAnimationClip first = library?.GetClipByName("Zap Antic");
            if (first == null || first.frames == null || first.frames.Length == 0) { BorrowedLightMod.Instance.LogWarn("Sage's climb: no shocks to go off behind things"); return s; }
            go.AddComponent<tk2dSprite>().SetSprite(first.frames[0].spriteCollection, first.frames[0].spriteId);
            s.swarm = go.AddComponent<tk2dSpriteAnimator>();
            s.swarm.Library = library;
            s.shown = go.GetComponent<MeshRenderer>();
            if (s.shown != null) s.shown.enabled = false;
            return s;
        }

        /// <summary>The great one, now.</summary>
        public void Great() => StartCoroutine(Play("Zap", great));

        private IEnumerator Heard(string clip, float size)
        {
            if (swarm == null || Playing || coming) yield break;
            if (Gathering != null)
            {
                coming = true;
                Gathering();
                yield return new WaitForSeconds(Gathers);
                coming = false;
            }
            yield return Play(clip, size);
        }

        /// <summary>One of them, once, from its first frame to its last; the great one dies away as Uumuu's does.</summary>
        private IEnumerator Play(string clip, float size)
        {
            if (swarm == null || Playing) yield break;
            Playing = true;
            foreach (string name in clip == "Zap" ? new[] { "Zap", "Zap End" } : new[] { clip })
            {
                tk2dSpriteAnimationClip c = swarm.Library.GetClipByName(name);
                if (c == null || c.frames == null || c.frames.Length == 0) continue;
                swarm.transform.localScale = new Vector3(Random.value < 0.5f ? size : -size, size, 1f);
                swarm.Play(c);
                if (shown != null) shown.enabled = true;
                yield return new WaitForSeconds(c.frames.Length / Mathf.Max(1f, c.fps) - 0.02f);
            }
            if (shown != null) shown.enabled = false;
            Playing = false;
        }

        private void Update()
        {
            if (On && !was) { greatAt = Time.time + Random.Range(greatEvery.x, greatEvery.y); smallAt = 0f; }
            was = On;
            if (!On) return;
            if (Time.time >= greatAt) { greatAt = Time.time + Random.Range(greatEvery.x, greatEvery.y); StartCoroutine(Heard("Zap", great)); }
            if (Time.time >= smallAt) { smallAt = Time.time + Random.Range(smallEvery.x, smallEvery.y); StartCoroutine(Heard("Zap Antic", small)); }
        }
    }

    /// <summary>
    /// What's left of a statue that took the lightning (0.11.13, user): shocks go off behind the stump, so that it looks
    /// to be sparking, and the nail takes a charge from it as often as it likes.
    /// </summary>
    internal sealed class StormOutlet : MonoBehaviour
    {
        private string key;
        private StormShocks shocks;
        private SpriteRenderer glow;
        private float touchedAt = -1f, flare, shock, born;

        public static void Make(Scene scene, string key, Vector3 floor, float size)
        {
            var go = new GameObject($"BorrowedLight Storm Outlet {key}") { layer = 19 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = floor + new Vector3(0f, 1.5f * size, 0f);
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.4f, 3f * size);
            box.isTrigger = true;
            var o = go.AddComponent<StormOutlet>();
            o.key = key;
            o.born = Time.time;
            o.glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            o.glow.transform.SetParent(go.transform, false);
            o.glow.transform.localPosition = new Vector3(0f, 0.3f, 0.03f);
            o.glow.transform.localScale = Vector3.one * 5f;
            o.glow.sprite = ShieldAura.Soft();
            o.shocks = StormShocks.Make(go.transform, new Vector3(0f, 0.3f * size, 0.02f), 1.3f, 1.5f, new Vector2(5f, 9f), new Vector2(1.4f, 2.4f));   // behind the stump, and up over its broken top
            o.shocks.On = true;
            o.shocks.Great();
            o.shocks.Gathering = o.Crackle;
        }

        /// <summary>The Charged Lumafly's "zap_bug_pt1", as it gathers itself (0.11.24, user; Uumuu's before). It swells just as the
        /// shock shows, and is a faint recording: four times as loud here as it's kept.</summary>
        private void Crackle()
        {
            if (HeroController.instance == null) return;
            float near = 1f - Mathf.Clamp01(Vector2.Distance(HeroController.instance.transform.position, transform.position) / 16f);
            Sfx.PlayLoud(SageLightningArts.GathersSound, 4f * BorrowedLightMod.GS.StormBuzz * near
                * (TrainingGround.Here ? Mathf.Clamp01(BorrowedLightMod.GS.StormTrainingBuzz) : 1f));   // 0.11.27 (user): a quiet room
        }

        private void Update()
        {
            flare = Mathf.Max(0f, flare - Time.deltaTime * 2f);
            Color c = SageLightningArts.Bolt;
            float risen = Mathf.Clamp01((Time.time - born) / 0.25f);   // it comes up, and isn't simply there (0.11.20, user)
            c.a = Mathf.Clamp01(0.36f + 0.06f * Mathf.PerlinNoise(Time.time * 8f, 0f) + 0.5f * flare) * risen;
            glow.color = c;
            // A torch of sorts (0.11.19, user), unsteady, and brighter for a moment with each shock. Never less bright than a
            // struck eye at its brightest (0.11.20, user).
            bool playing = shocks.Playing;
            shock = Mathf.MoveTowards(shock, playing ? 1f : 0f, Time.deltaTime * (playing ? 12f : 2.5f));
            float burns = StormEye.Bright + 0.05f * Mathf.PerlinNoise(Time.time * 6f, transform.position.x) + 0.05f * shock;
            StormNight.Light(transform.position, 11f + 2f * shock + 3f * flare, burns * risen);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Nail Attack") || Time.time - touchedAt < 0.25f || HeroController.instance == null) return;
            touchedAt = Time.time;
            SageLightningArts.Arc(transform.position, HeroController.instance.transform.position);
            flare = 1f;
            shocks.Great();
            // For practice, one of Resonance's charges and nothing on the nail (0.11.27, user: both before).
            if (TrainingGround.Here) { QuickenedMind.Give(); return; }
            SageLightningArts.Charge(BorrowedLightMod.GS.StormKeeps);
            BorrowedLightMod.Instance.Log($"Sage's climb: the nail charged at {key}'s stump");
        }
    }

    /// <summary>
    /// The watchtower (0.11.14, user: a room with a window, where it's storming outside): Ruins1_18's lower half. Lightning
    /// strikes its window from outside, and the glass keeps it out. The glass rings when it's struck, as it always has, but here
    /// it cracks, and the third blow breaks it, frame and all. From then on the lightning comes in, to the iron bench (0.11.15,
    /// user). It crackles there, and a nail swung at the bench as it falls, or into the crackle, takes the charge. Standing by
    /// the bench costs a mask. The Knight can walk out of the hole, and is put back once they've fallen.
    ///
    /// The bridge over it, the scene's upper half, is gone for the course (0.11.15, user), and in its place is the spiked roof
    /// of Lurien's own tower (0.11.16, user). Breaking the glass is a greater thing here than it'll be in the rooms above
    /// (0.11.16, user), since nothing else in Hallownest teaches it (<see cref="Burst"/>).
    /// </summary>
    internal sealed class StormWindow : MonoBehaviour
    {
        // The glass is at x 70.4, over a floor at y 9. The bench stands at x 77. The screen shows x 61 to 90, y 7 to 23.4.
        private const float Glass = 70.4f, Floor = 9f, Gathers = 0.8f, Reach = 3.6f, Hurts = 2f, Blows = 3f;
        private static readonly Vector3 sky = new Vector3(64f, 24f, 0f), opening = new Vector3(71f, 14.4f, 0f), pane = new Vector3(Glass - 0.3f, 12.6f, 0f);

        private Scene scene;
        private SpriteRenderer pool, core, flashes;
        private StormShocks shocks;
        private GameObject iron;
        private StormWind wind;
        private StormCracks cracks;
        private StormFlash far;
        private Collider2D wall, benchReach;
        private Vector3 bench = new Vector3(77.05f, 10f, 0f);   // the middle of it
        private float strikeAt = -1f, sparkAt, flash, swungAt = -1f, touchedAt = -1f;
        private int blows;
        private bool settled, bursting, first;
        private enum Where { Away, Down, In }
        private Where next;
        /// <summary>From a strike until the nail takes it, however long that is (0.11.20, user; 2 s before).</summary>
        private static bool Crackling { get => StormCourse.BenchHolds; set => StormCourse.BenchHolds = value; }
        private static bool Broken { get => StormCourse.Broken; set => StormCourse.Broken = value; }

        public static void Make(Scene scene)
        {
            var go = new GameObject("BorrowedLight Storm Window");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var w = go.AddComponent<StormWindow>();
            w.scene = scene;
            w.pool = Glow("BorrowedLight Storm Pool", new Vector3(w.bench.x, w.bench.y, -0.02f), new Vector3(7f, 4.4f, 1f));
            w.core = Glow("BorrowedLight Storm Core", new Vector3(w.bench.x, w.bench.y - 0.2f, -0.03f), new Vector3(3.6f, 2.2f, 1f));
            w.shocks = StormShocks.Make(go.transform, new Vector3(w.bench.x, w.bench.y, 0.05f), 0.9f, 1f, new Vector2(2.2f, 4f), new Vector2(0.7f, 1.2f));   // behind the bench
            w.flashes = Glow("BorrowedLight Storm Sky", new Vector3(64.5f, 13f, 1f), new Vector3(17f, 22f, 1f));
            foreach (SpriteRenderer r in new[] { w.pool, w.core, w.flashes }) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(r.gameObject, scene);
            StormTouch.Make(scene, "Glass", new Vector2(Glass + 1f, Floor + 3f), new Vector2(1.8f, 6f), other => w.Glassed(other), null);
            w.benchReach = StormTouch.Make(scene, "Bench", new Vector2(w.bench.x, w.bench.y), new Vector2(4.2f, 2.2f), other => w.Benched(other), other => w.Benched(other));
            w.wall = w.Root("Window Collider")?.GetComponent<Collider2D>();
            if (w.wall == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: no window in the watchtower; it stands open");
            StormBridge.Away(scene);
            w.wind = StormWind.Make(scene, new Vector2(Glass, Floor + 4f), 30f, 1f, !Broken);
            w.cracks = StormCracks.Make(scene, new Rect(Glass - 0.37f, Floor + 0.1f, 2.1f, 7.8f));
            w.far = StormFlash.Make(scene, 0.9f);
            StormRain.Make(scene, () => StormCourse.Broken);
            if (Broken || w.wall == null) w.Open();
        }

        private GameObject Root(string name) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);

        private static SpriteRenderer Glow(string name, Vector3 at, Vector3 size)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.position = at;
            r.transform.localScale = size;
            r.sprite = ShieldAura.Soft();
            r.color = Color.clear;
            return r;
        }

        /// <summary>The window is gone, and the bench is the storm's: nobody rests on it now.</summary>
        private void Open()
        {
            Broken = true;
            if (wall != null) wall.enabled = false;
            if (cracks != null) cracks.Clear();
            Root("ruins_mid_window_01")?.SetActive(false);
            Root("ruins_mid_window_02")?.SetActive(false);
            foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList())
                if (t.name == "window_rain 2 (1)" || t.name == "window_rain 2 (2)") t.gameObject.SetActive(false);   // the rain on that glass
            GameObject seat = Root("RestBench");
            SpriteRenderer look = seat != null ? seat.GetComponent<SpriteRenderer>() : null;
            if (look != null)
            {
                iron = new GameObject("BorrowedLight Storm Bench");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(iron, scene);
                iron.transform.position = seat.transform.position;
                iron.transform.localScale = seat.transform.localScale;
                SpriteRenderer r = iron.AddComponent<SpriteRenderer>();
                r.sprite = look.sprite;
                r.sharedMaterial = look.sharedMaterial;
                r.color = look.color;
            }
            else BorrowedLightMod.Instance.LogWarn("Sage's climb: no bench in the watchtower; the lightning strikes where it stood");
            if (seat != null) seat.SetActive(false);
            if (wind != null) wind.Muffled = false;
            if (StormCourse.Bench) Smash();
        }

        /// <summary>The first strike breaks the bench (0.11.20, user), so that nobody thinks it's there to be sat on: the game's own broken one, from Ruins2_07.</summary>
        private void Smash()
        {
            StormCourse.Bench = true;
            if (StormCourse.BrokenBench == null) return;
            GameObject b = Instantiate(StormCourse.BrokenBench);
            b.name = "BorrowedLight Storm Bench Broken";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(b, scene);
            b.transform.position = new Vector3(bench.x, Floor + 0.65f, 0.03f);
            b.SetActive(true);
            if (iron != null) iron.SetActive(false);
        }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            if (hero.cState.attacking) swungAt = Time.time;
            StormBridge.Follow(Broken && hero.transform.position.x < Glass);
            if (!settled)
            {
                settled = !hero.cState.transitioning && hero.CanInput();
                strikeAt = Time.time + Gathers + 0.6f;
                next = Choose();
                // Put back a little to the left of the bench, always: never on the roof (0.11.18, user).
                if (settled) Safety.SafeGround.Always(new Vector3(74.4f, Floor + 1.41f, 0f), true);
                return;
            }
            float left = strikeAt - Time.time;
            // 0.11.17 (user): no lightning from the second crack until the glass has gone.
            if (bursting || !Broken && blows >= Blows - 1f) strikeAt = Time.time + Gathers + 0.5f;
            else if (left <= 0f)
            {
                strikeAt = Time.time + Random.Range(2.5f, 4.5f);   // sooner after one that missed
                if (next == Where.Away) Far();
                else if (next == Where.Down) Miss();
                else Strike(hero);
                StormCourse.Strikes++;
                next = Choose();
            }
            else if (Broken && next == Where.In && left < Gathers && Time.time >= sparkAt)
            {
                sparkAt = Time.time + 0.25f;
                SageLightningArts.Spark(bench + new Vector3(Random.Range(-1.2f, 1.2f), 0.6f, 0f), 0.08f);
            }
            else if (Crackling && Time.time >= sparkAt)
            {
                sparkAt = Time.time + 0.07f;
                SageLightningArts.Spark(bench + new Vector3(Random.Range(-2f, 2f), Random.Range(-0.7f, 0.9f), 0f), 0.1f);
            }
            Color c = SageLightningArts.Bolt;
            float unsteady = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 9f, 3f);
            shocks.On = Crackling;
            c = Color.Lerp(c, Color.white, 0.45f);   // paler, and so brighter
            c.a = Crackling ? 0.75f * unsteady : Broken && next == Where.In && left < Gathers ? 0.25f * (1f - Mathf.Clamp01(left / Gathers)) : 0f;
            pool.color = c;
            c.a = Crackling ? 0.55f * unsteady : 0f;
            core.color = c;
            c = SageLightningArts.Bolt;
            flash = Mathf.Max(0f, flash - Time.deltaTime * 2.6f);
            c.a = 0.35f * flash;
            flashes.color = c;
        }

        /// <summary>
        /// Where the next one goes (0.11.19, user). The first two of an attempt are out of sight and the third is at the window; the
        /// first after the glass has gone is the bench's. Of all the others, half are out of sight, a quarter go to the ground
        /// outside, and a quarter are at the window, or the bench.
        /// </summary>
        private Where Choose()
        {
            if (first) return Where.In;
            if (!Broken && StormCourse.Strikes < 3) return StormCourse.Strikes < 2 ? Where.Away : Where.In;
            float r = Random.value;
            return r < 0.5f ? Where.Away : r < 0.75f ? Where.Down : Where.In;
        }

        /// <summary>In sight, but past the tower altogether: straight down to the City's floor, far below the view (0.11.19, user).</summary>
        private void Miss()
        {
            float x = Random.Range(62.5f, 67f);
            flash = 0.8f;
            StormDark.Strike(new Vector3(x, 14f, 0f));
            SageLightningArts.Arc(new Vector3(x + Random.Range(-1f, 1f), 27f, 0f), new Vector3(x, 1f, 0f), false, false);
            StartCoroutine(Late(0.1f, 0.6f));
        }

        /// <summary>Lightning somewhere off to the left: no more than a flash of white at the edge of the screen, and its thunder later.</summary>
        private void Far()
        {
            far.AtEdge(Random.Range(-3f, 6f), new Vector2(Random.Range(5f, 9f), Random.Range(9f, 15f)));
            StartCoroutine(Late(Random.Range(0.5f, 1.6f), Random.Range(0.2f, 0.4f)));
        }

        internal static IEnumerator Late(float seconds, float share)
        {
            yield return new WaitForSeconds(seconds);
            StormCourse.Thunder(share);
        }

        private void Strike(HeroController hero)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            strikeAt = Time.time + Mathf.Max(Gathers + 0.4f, gs.StormBetween);
            flash = 1f;
            StormDark.Strike(Broken ? bench : pane);
            StormCourse.Thunder(Broken ? 1f : 0.6f);
            if (!Broken) { SageLightningArts.Arc(sky, pane); return; }   // as far as the glass, and no further
            StormCourse.Shake(first ? "BigShake" : "AverageShake");
            if (!StormCourse.Bench) Smash();
            Vector3 top = bench + Vector3.up * 0.7f;
            SageLightningArts.Arc(sky, opening, false, false);
            SageLightningArts.Arc(opening, top);
            if (first)   // the one that the glass had been keeping out
            {
                SageLightningArts.Arc(opening + Vector3.down * 1.5f, top + Vector3.left * 1.1f, true, false);
                SageLightningArts.Arc(opening + Vector3.up, top + Vector3.right * 1.1f, true, false);
                first = false;
            }
            Vector3 knight = hero.transform.position;
            if (Time.time - swungAt < 0.2f && Vector2.Distance(knight, bench) < Reach)
            {
                StartCoroutine(Caught(top));
                BorrowedLightMod.Instance.Log("Sage's climb: the nail caught the strike");
                return;
            }
            Crackling = true;
            shocks.Great();
            if (Mathf.Abs(knight.x - bench.x) < Hurts && knight.y < Floor + 4f)
            {
                BorrowedLightMod.Instance.Log("Sage's climb: the strike hit the Knight");
                hero.TakeDamage(gameObject, knight.x < bench.x ? GlobalEnums.CollisionSide.right : GlobalEnums.CollisionSide.left, 1, 1);
            }
        }

        /// <summary>A moment after the strike (0.11.17, user): its own crackle had been left out, and would have been lost in the strike's.</summary>
        private IEnumerator Caught(Vector3 from)
        {
            SageLightningArts.Charge(BorrowedLightMod.GS.StormKeeps);
            yield return new WaitForSeconds(0.14f);
            if (HeroController.instance != null) SageLightningArts.Arc(from, HeroController.instance.transform.position);
        }

        private void Glassed(Collider2D other)
        {
            if (Broken || bursting || HeroController.instance == null || Time.time - touchedAt < 0.25f) return;
            touchedAt = Time.time;
            blows++;
            Vector3 at = new Vector3(Glass + 0.3f, Mathf.Clamp(other.bounds.center.y, Floor + 0.6f, Floor + 7f), 0f);
            StormGlass.Crack(scene, at, blows);
            cracks.Spread(at, blows);
            StormGlass.Creak(blows);
            if (wind != null) wind.Dull = blows == 1 ? 1100f : 2600f;   // it gets in by the cracks
            if (blows < Blows)
            {
                if (blows > 1) StormCourse.Shake("EnemyKillShake");
                BorrowedLightMod.Instance.Log($"Sage's climb: the window cracks ({blows} of {Blows})");
                return;
            }
            StartCoroutine(Burst());
        }

        /// <summary>
        /// The last blow (0.11.16, user). The world stops for a moment, and then the whole pane comes in, slowly at first. The
        /// Knight holds their place in the focus pose, braced against the wind, and the lanterns gutter. No lightning in any of it
        /// (0.11.17, user: a strike and a break are never at once): that comes after, and it's the bench's.
        /// </summary>
        private IEnumerator Burst()
        {
            bursting = true;
            GameManager gm = GameManager.instance;
            BorrowedLightMod.Instance.Log("Sage's climb: the window breaks; the storm is in");
            if (gm != null) gm.StartCoroutine(gm.FreezeMoment(0.01f, 0.25f, 0.05f, 0f));
            yield return new WaitForSeconds(0.1f);
            StartCoroutine(Slow(0.35f, 0.5f, 0.35f));
            Open();
            StormGlass.Burst(scene, Glass, Floor, Floor + 7.5f);
            StormLamps.Gutter(scene, p => p.y < 17.3f && p.x > 69f);
            StormCourse.Shake("BigShake");
            yield return Brace(1.5f);
            first = true;
            next = Choose();
            strikeAt = Time.time + Gathers + 0.5f;   // soon, so it's seen what the glass was keeping out
            bursting = false;
        }

        private bool braced;

        /// <summary>The Knight stays where they are, in the focus pose, for so long by the clock on the wall (a pause apart).</summary>
        private IEnumerator Brace(float seconds)
        {
            HeroController hero = HeroController.instance;
            tk2dSpriteAnimator look = hero != null ? hero.GetComponent<tk2dSpriteAnimator>() : null;
            if (look == null || hero.controlReqlinquished || hero.cState.transitioning || look.GetClipByName("Focus") == null)
            {
                yield return new WaitForSecondsRealtime(seconds);
                yield break;
            }
            braced = true;
            hero.RelinquishControl();
            Safety.SafeGround.StopMotion(hero, null);
            hero.StopAnimationControl();
            hero.AffectedByGravity(true);
            if (hero.transform.position.x > Glass) hero.FaceLeft();   // into it
            Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
            for (float t = 0f; t < seconds; t += Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f)
            {
                if (HeroController.instance == null) yield break;
                if (!look.IsPlaying("Focus")) look.Play("Focus");
                if (body != null) body.velocity = new Vector2(0f, Mathf.Min(0f, body.velocity.y));
                yield return null;
            }
            Unbrace();
        }

        private void Unbrace()
        {
            if (!braced) return;
            braced = false;
            HeroController hero = HeroController.instance;
            if (hero == null || hero.cState.dead || hero.cState.hazardDeath) return;
            hero.StartAnimationControl();
            if (!hero.cState.transitioning) hero.RegainControl();
        }

        private float pace = -1f, steps = -1f;   // what Slow has set the clock to, and the physics' own step before it

        /// <summary>
        /// Slow motion, by the clock on the wall: held, then back up to speed. The game's own FreezeMoment can only stop the world,
        /// whatever speed it's asked for. Anything else that sets the clock (a pause, a hit-stop) ends this.
        /// </summary>
        private IEnumerator Slow(float to, float holds, float back)
        {
            if (steps > 0f || Time.timeScale < 0.9f) yield break;
            steps = Time.fixedDeltaTime;
            for (float t = 0f; t < holds + back; t += Time.unscaledDeltaTime)
            {
                if (pace > 0f && !Mathf.Approximately(Time.timeScale, pace)) { pace = -1f; break; }
                pace = Mathf.Lerp(to, 1f, (t - holds) / back);
                Time.timeScale = pace;
                Time.fixedDeltaTime = steps * pace;
                yield return null;
            }
            Resume();
        }

        private void Resume()
        {
            if (steps <= 0f) return;
            if (pace > 0f && Mathf.Approximately(Time.timeScale, pace)) Time.timeScale = 1f;
            Time.fixedDeltaTime = steps;
            pace = steps = -1f;
        }

        private void OnDestroy() { Resume(); Unbrace(); }   // the room left in the middle of it

        /// <summary>A nail in the bench while it crackles, or already there as it's struck.</summary>
        private void Benched(Collider2D other)
        {
            if (!Broken || !Crackling || HeroController.instance == null) return;
            Crackling = false;   // the nail has it
            SageLightningArts.Arc(bench, HeroController.instance.transform.position);
            SageLightningArts.Charge(BorrowedLightMod.GS.StormKeeps);
            BorrowedLightMod.Instance.Log("Sage's climb: the nail took what the strike left on the bench");
        }
    }

    /// <summary>A place that the nail can strike, and nothing else.</summary>
    internal sealed class StormTouch : MonoBehaviour
    {
        private System.Action<Collider2D> enter, stay;

        public static Collider2D Make(Scene scene, string name, Vector2 at, Vector2 size, System.Action<Collider2D> enter, System.Action<Collider2D> stay)
        {
            var go = new GameObject("BorrowedLight Storm Touch " + name) { layer = 19 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = at;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<NonBouncer>();
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.isTrigger = true;
            var t = go.AddComponent<StormTouch>();
            t.enter = enter;
            t.stay = stay;
            return box;
        }

        private void OnTriggerEnter2D(Collider2D other) { if (other.CompareTag("Nail Attack")) enter?.Invoke(other); }
        private void OnTriggerStay2D(Collider2D other) { if (stay != null && other.CompareTag("Nail Attack")) stay(other); }
    }

    /// <summary>
    /// The watchtower without the bridge that crosses over it (0.11.15, user): its floor, its roof, its walls and all that hangs
    /// from them. Only the room with the bench is left, and outside its window a drop that puts the Knight back. So does going out
    /// of view to the left or over the top: nothing unseen stands in the way there (0.11.16, user).
    ///
    /// The roof (0.11.16, user: Lurien's) is the scene's own, which the bridge had, and it's the same one that Lurien's tower
    /// has: the end that curves down, and three lengths of it, as they stand there. The game's pictures of its spikes have no
    /// shape of their own, so they're given one (0.11.17, user): they hurt, and a nail rings and bounces off them.
    /// </summary>
    internal static class StormBridge
    {
        private const float Side = 70f, Ceiling = 17f;   // the room's left side, and the underside of what was the bridge's floor
        private const float Right = 95f;                  // past the right of the screen
        private const float Rest = 15.2f, Up = 19f;         // the middle of the view: in the room, and as high as it goes outside
        private static CameraLockArea view;

        public static void Away(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            int hidden = 0;
            foreach (Renderer r in roots.SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
            {
                if (r.name.StartsWith("BorrowedLight")) continue;
                Transform top = r.transform.root;
                if (top.name == "TileMap Render Data") continue;   // below
                Vector3 p = r.transform.position;
                bool over = p.y > 17.3f && p.z > -25f && p.z < 20f;   // what's further back is the City
                bool under = p.x < Side + 1f && p.y > 14f && p.z > -25f && p.z < 10f
                             && (r.name.StartsWith("ruind_bridge_base") || r.name.StartsWith("ruin_water_spill"));
                // 0.11.16 (user: some of it was still there): whatever hung under the bridge further out, and its pipes, near and far.
                bool hung = r.name.StartsWith("rags_") && p.x < Side - 1f;
                bool pipe = (r.name.StartsWith("pipe_bend") || r.name.StartsWith("ruin_layered_0050")) && Mathf.Abs(p.z) > 5f;
                if (!over && !under && !hung && !pipe) continue;
                r.enabled = false;
                hidden++;
            }
            int tiles = 0, walls = 0;
            foreach (GameObject map in roots.Where(g => g.name == "TileMap Render Data"))
            {
                foreach (MeshFilter f in map.GetComponentsInChildren<MeshFilter>(true)) tiles += Clear(f);
                foreach (EdgeCollider2D e in map.GetComponentsInChildren<EdgeCollider2D>(true))
                {
                    // Every outline but the room's own floor is the bridge's, or has the bridge in it: the room's ceiling is made again below.
                    if (e.points.Min(p => e.transform.TransformPoint(p).y) < 11f) continue;
                    e.enabled = false;
                    walls++;
                }
            }
            foreach (GameObject g in roots.Where(g => g.name == "Ruins Gate" || g.name == "Ruins Lever")) g.SetActive(false);
            // What can't be seen can't be touched either: its spikes, its lamps and poles, and the top of the scene.
            int shapes = 0;
            foreach (Collider2D c in roots.SelectMany(g => g.GetComponentsInChildren<Collider2D>(true)))
            {
                if (!c.enabled || c.name.StartsWith("BorrowedLight") || c.transform.root.name == "TileMap Render Data") continue;
                if (c.GetComponentInParent<TransitionPoint>() != null || c.GetComponent<CameraLockArea>() != null || c.name.EndsWith("Region")) continue;
                Vector3 p = c.transform.position;
                if (c.name != "roof_collider" && p.y < 17.3f) continue;
                c.enabled = false;
                shapes++;
            }

            Solid(scene, "Ceiling", Side + 0.6f, Ceiling, Right, 18.5f);
            Solid(scene, "Beam", 71f, 16f, 73f, Ceiling);
            Solid(scene, "Lintel", 88f, 12f, 90f, Ceiling);
            Roof(scene, roots);

            // Out of view, on any side, is out: put back, as from any way out that's shut.
            Rewiring.Fall(scene, new Bounds(new Vector3(63f, 1.5f, 0f), new Vector3(30f, 3.5f, 1f)), "the drop under the watchtower's window");
            Rewiring.Fall(scene, new Bounds(new Vector3(54.6f, 20f, 0f), new Vector3(10f, 40f, 1f)), "the sky outside the watchtower");
            Rewiring.Fall(scene, new Bounds(new Vector3(75f, 33.5f, 0f), new Vector3(50f, 10f, 1f)), "the sky over the watchtower");

            // The camera stays on the room, whether the Knight is in it or falling past it. Outside, it goes up with them, to
            // the top of the roof (Follow).
            view = null;
            foreach (CameraLockArea a in roots.SelectMany(g => g.GetComponentsInChildren<CameraLockArea>(true)))
            {
                BoxCollider2D box = a.GetComponent<BoxCollider2D>();
                if (a.name == "CameraLockArea") a.gameObject.SetActive(false);
                else if (a.name == "CameraLockArea (1)" && box != null)
                {
                    box.offset = a.transform.InverseTransformPoint(new Vector3(73f, 15f, 0f));
                    box.size = new Vector2(50f, 60f);
                    view = a;
                    a.cameraYMin = a.cameraYMax = Rest;
                    Apply();
                }
            }
            BorrowedLightMod.Instance.Log($"Sage's climb: the watchtower's bridge is gone: {hidden} pictures, {tiles} tiles, {walls} walls, {shapes} other shapes");
        }

        /// <summary>How high the view may go: with the Knight as they climb outside, and no higher than the room's while they're in it.</summary>
        public static void Follow(bool outside)
        {
            float most = outside ? Up : Rest;
            if (view == null || view.cameraYMax == most) return;
            view.cameraYMax = most;
            Apply();
        }

        /// <summary>The camera reads a part's limits as the Knight comes into it, and not again.</summary>
        private static void Apply()
        {
            CameraController c = GameManager.instance != null ? GameManager.instance.cameraCtrl : null;
            if (c == null || Safety.SafeGround.Holding(c) != view) return;
            c.yLockMin = view.cameraYMin;
            c.yLockMax = view.cameraYMax;
            if (c.camTarget == null) return;
            c.camTarget.yLockMin = view.cameraYMin;
            c.camTarget.yLockMax = view.cameraYMax;
        }

        // The roof, from left to right: the end's middle, and that of the first length after it. As they stand in Lurien's tower.
        private const float EndX = 72.2f, EndY = 19.4f, LengthX = 78f, LengthY = 20.125f, Length = 6.05f;

        private static void Roof(Scene scene, GameObject[] roots)
        {
            // Black behind it, where its edges don't meet the room's own.
            Black(scene, 70.7f, Ceiling - 0.1f, Right, 18.4f);
            Black(scene, 75f, 18.3f, Right, 21.9f);
            Transform end = Piece(scene, roots, "ruind_bridge_roof_08", new Vector3(EndX, EndY, -0.9f), new Vector3(-1.05f, 1f, 1f));
            for (int i = 0; i < 3; i++)
                if (Piece(scene, roots, "ruind_bridge_roof_04", new Vector3(LengthX + i * Length, LengthY, -0.91f - 0.01f * i), Vector3.one) == null) break;
            if (end == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: no roof to copy; the watchtower's is plain black");

            // Its own shape, under its spikes. Nobody hangs on to it, as on no roof in the City.
            var go = new GameObject("BorrowedLight Storm Roof Solid") { layer = 8 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<PolygonCollider2D>().points = new[]
            {
                new Vector2(69.5f, 16.8f), new Vector2(69.5f, 17.9f), new Vector2(70.2f, 19.2f), new Vector2(71.4f, 20.5f), new Vector2(73f, 21.5f),
                new Vector2(74.9f, 22f), new Vector2(74.9f, 22.2f), new Vector2(Right, 22.2f), new Vector2(Right, Ceiling), new Vector2(74.9f, Ceiling), new Vector2(74.9f, 16.8f),
            };
            go.AddComponent<NonSlider>();

            GameObject ring = roots.SelectMany(g => g.GetComponentsInChildren<TinkEffect>(true)).Select(t => t.blockEffect).FirstOrDefault(e => e != null);
            if (ring == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: nothing for the nail to ring with on the roof's spikes");
            Spikes(scene, ring, new Vector2(69.5f, 17.9f), new Vector2(69.5f, 19f), new Vector2(70f, 20f), new Vector2(71.1f, 21.2f), new Vector2(72.6f, 22.3f),
                new Vector2(74.5f, 23.1f), new Vector2(75.3f, 23.1f), new Vector2(75.3f, 22.2f), new Vector2(74.9f, 22f), new Vector2(73f, 21.5f), new Vector2(71.4f, 20.5f), new Vector2(70.2f, 19.2f));
            Spikes(scene, ring, new Vector2(75.3f, 22.2f), new Vector2(75.3f, 23.1f), new Vector2(Right, 23.1f), new Vector2(Right, 22.2f));

            // Rags that hang further forward than the roof would hang in front of it: back behind its edge.
            foreach (Renderer r in roots.SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
            {
                Vector3 p = r.transform.position;
                if (r.name.StartsWith("rags_") && r.enabled && p.x > Side && p.z < -0.8f && p.z > -4f && r.bounds.max.y > 16.6f) r.transform.position = new Vector3(p.x, p.y, -0.8f + 0.01f * p.z);
            }
        }

        /// <summary>Spikes as the game has them: on the layer of its own, which a downward slash bounces off, and hurting as theirs do.</summary>
        internal static void Spikes(Scene scene, GameObject ring, params Vector2[] shape)
        {
            var go = new GameObject("BorrowedLight Storm Roof Spikes") { layer = 17 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var c = go.AddComponent<PolygonCollider2D>();
            c.points = shape;
            c.isTrigger = true;
            var hurt = go.AddComponent<DamageHero>();
            hurt.damageDealt = 1;
            hurt.hazardType = 2;
            if (ring == null) return;
            var tink = go.AddComponent<TinkEffect>();
            tink.blockEffect = ring;
            tink.useNailPosition = true;
        }

        /// <summary>A copy of one piece of the scene's own roof, and its spikes.</summary>
        private static Transform Piece(Scene scene, GameObject[] roots, string name, Vector3 at, Vector3 size)
        {
            GameObject from = roots.FirstOrDefault(g => g.name == name);
            if (from == null) return null;
            GameObject g = Object.Instantiate(from);
            g.name = "BorrowedLight Storm Roof " + name;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
            g.transform.position = at;
            g.transform.localScale = size;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            foreach (Collider2D c in g.GetComponentsInChildren<Collider2D>(true)) c.enabled = true;
            g.SetActive(true);
            return g.transform;
        }

        private static void Black(Scene scene, float x0, float y0, float x1, float y1)
        {
            SpriteRenderer black = new GameObject("BorrowedLight Storm Roof Black").AddComponent<SpriteRenderer>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(black.gameObject, scene);
            black.sprite = StormDark.Plain;
            black.color = Color.black;
            black.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, -0.05f);
            black.transform.localScale = new Vector3(x1 - x0, y1 - y0, 1f);
        }

        /// <summary>Takes the bridge's tiles out of a piece of the room's black.</summary>
        private static int Clear(MeshFilter f)
        {
            if (f.sharedMesh == null) return 0;
            if (!f.sharedMesh.isReadable) { BorrowedLightMod.Instance.LogWarn($"Sage's climb: {f.name}'s tiles can't be read; the bridge's black stays"); return 0; }
            Mesh m = f.mesh;   // a copy, for this visit
            Vector3[] v = m.vertices;
            int gone = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                int[] t = m.GetTriangles(s);
                var kept = new List<int>(t.Length);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 mid = f.transform.TransformPoint((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f);
                    if (mid.y > 18f || mid.y > 15.5f && mid.x < Side) { gone++; continue; }
                    kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]);
                }
                if (kept.Count < t.Length) m.SetTriangles(kept, s);
            }
            return gone / 2;
        }

        internal static void Solid(Scene scene, string name, float x0, float y0, float x1, float y1)
        {
            var go = new GameObject("BorrowedLight Storm " + name) { layer = 8 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(x1 - x0, y1 - y0);
        }
    }

    /// <summary>The Soul Sanctum's glass floors, in pieces: their cracks, their shards and the sound of them breaking.</summary>
    internal static class StormGlass
    {
        internal static GameObject Template;
        internal static readonly List<AudioClip> Breaks = new List<AudioClip>();

        private static GameObject Copy(Scene scene, string path, Vector3 at, float size)
        {
            Transform from = Template != null ? Template.transform.Find(path) : null;
            if (from == null) return null;
            GameObject g = Object.Instantiate(from.gameObject);
            g.name = "BorrowedLight Storm Glass";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
            g.transform.position = at;
            g.transform.localScale = from.localScale * size;
            g.SetActive(true);
            return g;
        }

        public static void Crack(Scene scene, Vector3 at, int blows)
        {
            Copy(scene, "Effects/Crack 1", at + Vector3.back * 0.3f, 0.5f);
            Shards(scene, at, 1 + blows, 0.55f);
        }

        public static void Shatter(Scene scene, float x, float low, float high)
        {
            if (Breaks.Count > 0) foreach (AudioClip c in Breaks) Sfx.PlayLoud(c, 0.9f);
            for (int i = 0; i < 4; i++) Shards(scene, new Vector3(x + 0.4f, Mathf.Lerp(low + 0.8f, high, (i + 0.5f) / 4f), 0f), 4, 0.9f);
        }

        /// <summary>The watchtower's whole pane, coming in at once: the first glass broken on the climb, and the greatest (0.11.16, user).</summary>
        public static void Burst(Scene scene, float x, float low, float high)
        {
            foreach (AudioClip c in Breaks) { Sfx.PlayLoud(c, 1.3f); Sfx.PlayLoud(c, 0.9f, 0.75f); }
            for (int i = 0; i < 8; i++) Shards(scene, new Vector3(x + 0.3f, Mathf.Lerp(low + 0.6f, high, (i + 0.5f) / 8f), 0f), 5, 1.25f, 1.7f);
            foreach (string dust in new[] { "Effects/Pt Glass L", "Effects/Pt Glass S" })   // a floor's, so turned on its side
                for (int i = 0; i < 2; i++)
                {
                    GameObject g = Copy(scene, dust, new Vector3(x + 0.3f, Mathf.Lerp(low, high, i == 0 ? 0.28f : 0.75f), -0.2f), 1f);
                    if (g == null) continue;
                    g.transform.rotation = Quaternion.Euler(0f, 0f, -90f) * g.transform.rotation;
                    foreach (ParticleSystem p in g.GetComponentsInChildren<ParticleSystem>(true)) p.Play();
                    Object.Destroy(g, 6f);
                }
        }

        /// <summary>
        /// A great window's worth, coming down where the window stands (0.11.19, user: the hall's are too far back for any of it to
        /// reach the Knight): pictures of shards and no more, which fall out of sight. And the sound.
        /// </summary>
        public static void Fall(Scene scene, Rect from, float depth, int n)
        {
            foreach (AudioClip c in Breaks) { Sfx.PlayLoud(c, 1.2f); Sfx.PlayLoud(c, 0.9f, 0.7f); }
            Creak(3);
            for (int i = 0; i < n; i++)
                StormShard.Make(scene, Template?.transform.Find("Debris/" + pieces[Random.Range(0, pieces.Length)]),
                    new Vector3(Mathf.Lerp(from.xMin, from.xMax, (i + Random.value) / n), Random.Range(from.yMin, from.yMax), depth - Random.Range(0f, 0.3f)));
        }

        private static AudioClip lamp;

        /// <summary>
        /// The glass giving way a little (0.11.17, user: a cracking sound at every blow): "globe_break", which the City's lanterns
        /// make as they break, and this room has some. Higher for the first crack, and lower and louder as it goes on.
        /// </summary>
        public static void Creak(int blows)
        {
            if (lamp == null) lamp = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == "globe_break");
            if (lamp == null) { BorrowedLightMod.Instance.LogWarn("Sage's climb: the sound of glass cracking isn't loaded"); return; }
            Sfx.PlayLoud(lamp, blows == 1 ? 1.2f : 1.6f, blows == 1 ? 1.2f : blows == 2 ? 1f : 0.85f);
        }

        private static readonly string[] pieces = { "Bottle Glass L 2", "Bottle Glass L 4", "Bottle Glass S 1", "Bottle Glass S 3" };

        private static void Shards(Scene scene, Vector3 at, int n, float size, float force = 1f)
        {
            for (int i = 0; i < n; i++)
            {
                GameObject g = Copy(scene, "Debris/" + pieces[Random.Range(0, pieces.Length)], at + new Vector3(Random.Range(0f, 0.4f), Random.Range(-0.5f, 0.5f), 0f), size * Random.Range(0.6f, 1f));
                if (g == null) return;
                Rigidbody2D body = g.GetComponent<Rigidbody2D>();
                if (body != null) body.velocity = new Vector2(Random.Range(2f, 9f) * force, Random.Range(0f, 8f));   // in, with the wind
                Object.Destroy(g, Random.Range(5f, 8f));
            }
        }
    }

    /// <summary>A shard far behind the room: it falls, turning, and is gone.</summary>
    internal sealed class StormShard : MonoBehaviour
    {
        private Vector2 speed;
        private float turn, until;

        public static void Make(Scene scene, Transform like, Vector3 at)
        {
            SpriteRenderer look = like != null ? like.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (look == null || look.sprite == null) return;
            var go = new GameObject("BorrowedLight Storm Shard");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = at;
            go.transform.localScale = look.transform.lossyScale * Random.Range(0.8f, 2.2f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = look.sprite;
            r.sharedMaterial = look.sharedMaterial;
            r.color = look.color;
            var s = go.AddComponent<StormShard>();
            s.speed = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-1f, 4f));
            s.turn = Random.Range(-260f, 260f);
            s.until = Time.time + 2.5f;
        }

        private void Update()
        {
            speed.y = Mathf.Max(-26f, speed.y - 30f * Time.deltaTime);
            transform.position += (Vector3)speed * Time.deltaTime;
            transform.Rotate(0f, 0f, turn * Time.deltaTime);
            if (Time.time > until) Destroy(gameObject);
        }
    }

    /// <summary>A shade over everything behind a depth (0.11.19, user: the hall's background, once its windows have gone), soft at its edges.</summary>
    internal sealed class StormShade : MonoBehaviour
    {
        private SpriteRenderer shade;
        private float want, pace;

        public static StormShade Make(Scene scene, Rect over, float depth)
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y)) / 6f;
                    px[y * N + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, edge));
                }
            t.SetPixels(px);
            t.Apply();
            var go = new GameObject("BorrowedLight Storm Shade");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(over.center.x, over.center.y, depth);
            go.transform.localScale = new Vector3(over.width, over.height, 1f);
            var s = go.AddComponent<StormShade>();
            s.shade = go.AddComponent<SpriteRenderer>();
            s.shade.sprite = Sprite.Create(t, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), N);
            s.shade.color = Color.clear;
            return s;
        }

        public void To(float dark, float seconds)
        {
            want = Mathf.Clamp01(dark);
            pace = seconds > 0f ? want / seconds : 100f;
        }

        private void Update() => shade.color = new Color(0f, 0f, 0f, Mathf.MoveTowards(shade.color.a, want, pace * Time.deltaTime));

        private void OnDestroy()
        {
            if (shade == null || shade.sprite == null) return;
            Destroy(shade.sprite.texture);
            Destroy(shade.sprite);
        }
    }

    /// <summary>
    /// The stair in the dark (0.11.19, user: lit mostly by the stumps, and for a moment by an eye that's been struck. "Dungeon
    /// torches for the modern age"). A dark picture over the view, a few pixels wide and worked out afresh each frame: clear where
    /// something says that it shines (<see cref="Light"/>, every frame for as long as it does). Under the HUD and the bolts.
    /// </summary>
    internal sealed class StormNight : MonoBehaviour
    {
        private const int W = 72, H = 44;
        private const float Each = 0.5f;   // units to a pixel
        private static StormNight here;
        private readonly List<Vector4> lights = new List<Vector4>();   // x, y, how far, how bright
        private readonly Color32[] px = new Color32[W * H];
        private Texture2D picture;
        private SpriteRenderer dark;

        /// <summary>How dark each room of the spire is: a setting for each (0.11.20, user).</summary>
        private static float In(string scene) => Mathf.Max(Deep, Mathf.Clamp01(scene == StormCourse.Stair ? BorrowedLightMod.GS.StormNight
            : scene == StormCourse.Hall ? BorrowedLightMod.GS.StormNight2 : scene == StormCourse.Top ? BorrowedLightMod.GS.StormNight3 : 0f));

        /// <summary>For a moment, darker than the room is (0.11.23, user: as lightning comes down the telescope).</summary>
        internal static float Deep;

        /// <summary>
        /// What stays lit in that deeper dark, by its own shape (0.11.24, user: the telescope). Kept as how much of each of the
        /// dark's pixels it fills, so what stands before it is still before it.
        /// </summary>
        internal static void Spare(SpriteRenderer what)
        {
            spared = null;
            if (what == null || what.sprite == null) return;
            Vector2[] v = what.sprite.vertices.Select(p => (Vector2)what.transform.TransformPoint(p)).ToArray();
            ushort[] tri = what.sprite.triangles;
            sparedX = Mathf.FloorToInt(v.Min(p => p.x) / Each);
            sparedY = Mathf.FloorToInt(v.Min(p => p.y) / Each);
            int w = Mathf.FloorToInt(v.Max(p => p.x) / Each) - sparedX + 1, h = Mathf.FloorToInt(v.Max(p => p.y) / Each) - sparedY + 1;
            spared = new float[w, h];
            const int Fine = 4;
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    int filled = 0;
                    for (int i = 0; i < Fine * Fine; i++)
                    {
                        var p = new Vector2((sparedX + x + (i % Fine + 0.5f) / Fine) * Each, (sparedY + y + (i / Fine + 0.5f) / Fine) * Each);
                        for (int t = 0; t < tri.Length; t += 3)
                            if (Within(p, v[tri[t]], v[tri[t + 1]], v[tri[t + 2]])) { filled++; break; }
                    }
                    spared[x, y] = Mathf.Clamp01(2f * filled / (Fine * Fine));
                }
        }

        /// <summary>Whether it's lit just now: in the telescope's own strike, and not as the nail is raised (0.11.25, user).</summary>
        internal static bool Spares;

        private static float[,] spared;
        private static int sparedX, sparedY;

        private static bool Within(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float e = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
            float f = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            return d >= 0f && e >= 0f && f >= 0f || d <= 0f && e <= 0f && f <= 0f;
        }

        private string scene;

        public static void Make(Scene scene)
        {
            float deep = In(scene.name);
            if (deep <= 0f && scene.name != StormCourse.Top) return;
            var go = new GameObject("BorrowedLight Storm Night");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            here = go.AddComponent<StormNight>();
            here.scene = scene.name;
            here.picture = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            here.dark = go.AddComponent<SpriteRenderer>();
            here.dark.sprite = Sprite.Create(here.picture, new Rect(0f, 0f, W, H), new Vector2(0.5f, 0.5f), 1f / Each);
        }

        public static void Light(Vector3 at, float reach, float bright)
        {
            if (here != null && bright > 0f) here.lights.Add(new Vector4(at.x, at.y, reach, Mathf.Clamp01(bright)));
        }

        private void LateUpdate()
        {
            // The Knight's own light is added in the same pass of the frame as this one, so a light can come a frame late: no matter.
            if (GameCameras.instance == null || HeroController.instance == null) { lights.Clear(); return; }
            Renderer knight = HeroController.instance.GetComponent<MeshRenderer>();
            if (knight != null) { dark.sortingLayerID = knight.sortingLayerID; dark.sortingOrder = knight.sortingOrder + 1; }
            Vector3 eye = GameCameras.instance.mainCamera.transform.position;
            // On a grid of its own pixels, or the edges of the light would crawl as the view moves.
            float cx = Mathf.Round(eye.x / Each) * Each, cy = Mathf.Round(eye.y / Each) * Each;
            transform.position = new Vector3(cx, cy, 0f);
            float night = In(scene), x0 = cx - W * Each / 2f + Each / 2f, y0 = cy - H * Each / 2f + Each / 2f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float left = 1f, px0 = x0 + x * Each, py0 = y0 + y * Each;
                    for (int i = 0; i < lights.Count; i++)
                    {
                        Vector4 l = lights[i];
                        float dx = px0 - l.x, dy = py0 - l.y, d = (dx * dx + dy * dy) / (l.z * l.z);
                        if (d < 1f) left *= 1f - l.w * (1f - d) * (1f - d);
                    }
                    if (Spares && Deep > 0f && spared != null)
                    {
                        int sx = Mathf.FloorToInt(px0 / Each) - sparedX, sy = Mathf.FloorToInt(py0 / Each) - sparedY;
                        if (sx >= 0 && sy >= 0 && sx < spared.GetLength(0) && sy < spared.GetLength(1)) left *= 1f - spared[sx, sy];
                    }
                    px[y * W + x] = new Color32(0, 0, 4, (byte)(255f * night * left));
                }
            picture.SetPixels32(px);
            picture.Apply(false);
            lights.Clear();
        }

        private void OnDestroy()
        {
            if (here == this) { here = null; Deep = 0f; spared = null; Spares = false; }
            if (dark != null && dark.sprite != null) Destroy(dark.sprite);
            if (picture != null) Destroy(picture);
        }
    }

    /// <summary>The cracks in the watchtower's pane, which stay there and spread (0.11.16): drawn, since the game has none that stay.</summary>
    internal sealed class StormCracks : MonoBehaviour
    {
        private Rect pane;
        private readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();
        private static readonly Color still = new Color(0.97f, 0.98f, 1f, 1f);

        public static StormCracks Make(Scene scene, Rect pane)
        {
            var go = new GameObject("BorrowedLight Storm Cracks");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 0f, -0.1f);   // on the glass, behind its frame
            var c = go.AddComponent<StormCracks>();
            c.pane = pane;
            return c;
        }

        /// <summary>A star of them, where the nail struck. The second blow's reach up the whole of the pane, and start others there.</summary>
        public void Spread(Vector3 from, int blows)
        {
            if (blows == 1) { Star(from, 7, 3); return; }
            if (blows != 2) return;
            const int Out = 40;   // as far as the edge, on every side (0.11.17, user)
            Star(from, 9, Out);
            Star(new Vector2(pane.center.x + 0.3f, pane.yMin + pane.height * 0.52f), 7, Out);
            Star(new Vector2(pane.center.x - 0.3f, pane.yMin + pane.height * 0.83f), 7, Out);
        }

        private void Star(Vector2 from, int rays, int steps)
        {
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < rays; i++) Run(from, turn + (i + Random.Range(-0.3f, 0.3f)) * 360f / rays, steps, true);
        }

        private void Run(Vector2 at, float way, int steps, bool forks)
        {
            for (int i = 0; i < steps; i++)
            {
                way += Random.Range(-12f, 12f);
                Vector2 to = at + new Vector2(Mathf.Cos(way * Mathf.Deg2Rad), Mathf.Sin(way * Mathf.Deg2Rad)) * Random.Range(0.2f, 0.5f);
                bool edge = !pane.Contains(to);
                to = new Vector2(Mathf.Clamp(to.x, pane.xMin, pane.xMax), Mathf.Clamp(to.y, pane.yMin, pane.yMax));
                Line(at, to, Mathf.Lerp(0.05f, 0.02f, Mathf.Min(1f, i / 6f)));
                if (edge) return;
                at = to;
                if (forks && Random.value < 0.25f) Run(at, way + (Random.value < 0.5f ? 42f : -42f), 2, false);
            }
        }

        private void Line(Vector2 a, Vector2 b, float width)
        {
            var r = new GameObject("Crack").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            r.transform.localPosition = (a + b) / 2f;
            r.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            r.transform.localScale = new Vector3(Vector2.Distance(a, b) + width * 0.5f, width, 1f);
            r.sprite = StormDark.Plain;
            r.color = new Color(still.r, still.g, still.b, Mathf.Clamp01(BorrowedLightMod.GS.StormCrackLight));   // 0.11.26 (user): they looked like white streaks
            lines.Add(r);
        }

        public void Clear()
        {
            foreach (SpriteRenderer r in lines) if (r != null) Destroy(r.gameObject);
            lines.Clear();
        }
    }

    /// <summary>The room's lanterns as the wind gets in (0.11.16): nearly out, and then back, unsteadily.</summary>
    internal sealed class StormLamps : MonoBehaviour
    {
        private readonly List<SpriteRenderer> lights = new List<SpriteRenderer>();
        private readonly List<float> full = new List<float>();
        private float since;
        private const float Out = 0.7f, Back = 1.8f;

        /// <summary>The lanterns of a whole room, out for good (0.11.19): all but the light in its doorways.</summary>
        public static void PutOut(Scene scene)
        {
            if (BorrowedLightMod.GS.StormNight <= 0f) return;
            int n = 0;
            foreach (SpriteRenderer r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>()))
            {
                if (r.name.StartsWith("shop_lamp_bug")) { r.color = new Color(0.22f, 0.24f, 0.32f, r.color.a); n++; }
                else if (r.name.StartsWith("haze") && r.GetComponentInParent<TransitionPoint>() == null) r.enabled = false;
            }
            BorrowedLightMod.Instance.Log($"Sage's climb: {n} lanterns out in {scene.name}");
        }

        public static void Gutter(Scene scene, System.Func<Vector3, bool> here)
        {
            var go = new GameObject("BorrowedLight Storm Lamps");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var l = go.AddComponent<StormLamps>();
            foreach (SpriteRenderer r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>()))
            {
                if (!r.enabled || r.name.StartsWith("BorrowedLight") || !(r.name.StartsWith("haze") || r.name.StartsWith("shop_lamp_bug"))) continue;
                if (!here(r.transform.position)) continue;
                l.lights.Add(r);
                l.full.Add(r.color.a);
            }
        }

        private void LateUpdate()
        {
            since += Time.deltaTime;
            float share = since < 0.1f ? 1f - since * 9f : since < Out ? 0.1f : Mathf.Lerp(0.1f, 1f, (since - Out) / Back);
            if (since > Out && since < Out + Back) share *= 0.55f + 0.45f * Mathf.PerlinNoise(since * 11f, 0f);
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] == null) continue;
                Color c = lights[i].color;
                c.a = full[i] * Mathf.Clamp01(share);
                lights[i].color = c;
            }
            if (since >= Out + Back) Destroy(gameObject);
        }
    }

    /// <summary>
    /// The City's rain in the watchtower (0.11.17, user): its indoor sound, and its outdoor one once the window has gone. They're
    /// the game's own loops, played louder than it plays them, since the storm is over them. The game's own are still meanwhile.
    /// </summary>
    internal sealed class StormRain : MonoBehaviour
    {
        private AudioSource inside, outside, inside2, outside2;
        private SfxGain insideGain, outsideGain, insideGain2, outsideGain2;
        private readonly List<AudioSource> stilled = new List<AudioSource>();
        private float heard;
        private bool looked;

        private System.Func<bool> outdoors;

        public static void Make(Scene scene, System.Func<bool> outdoors)
        {
            if (BorrowedLightMod.GS.StormRain <= 0f) return;
            var go = new GameObject("BorrowedLight Storm Rain");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var r = go.AddComponent<StormRain>();
            r.outdoors = outdoors;
            AudioClip[] all = Resources.FindObjectsOfTypeAll<AudioClip>();
            AudioClip indoors = all.FirstOrDefault(c => c != null && c.name == "ruins_rain_indoor_loop"), open = all.FirstOrDefault(c => c != null && c.name == "ruins_rain_outdoor_loop");
            (r.inside, r.insideGain) = r.Loop(indoors, 1f);
            (r.outside, r.outsideGain) = r.Loop(open, 1f);
            // Each twice, the second a little slower (0.11.25, user: something heard every ten seconds). The outdoor loop is ten seconds
            // to the sample, and four times as loud here as the game has it: loud enough for an ear to learn it. Together they
            // don't come round again for minutes.
            (r.inside2, r.insideGain2) = r.Loop(indoors, 0.93f);
            (r.outside2, r.outsideGain2) = r.Loop(open, 0.93f);
            BorrowedLightMod.Instance.Log($"Sage's climb: the City's rain: indoors {(r.inside != null ? "found" : "missing")}, outdoors {(r.outside != null ? "found" : "missing")}");
        }

        private (AudioSource, SfxGain) Loop(AudioClip clip, float pitch)
        {
            if (clip == null) return (null, null);
            var go = new GameObject("Loop");
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.outputAudioMixerGroup = Sfx.Mixer;
            SfxGain g = go.AddComponent<SfxGain>();
            s.pitch = pitch;
            if (pitch != 1f) s.time = clip.length * 0.4f;
            s.Play();
            return (s, g);
        }

        private void Update()
        {
            heard = Mathf.MoveTowards(heard, 1f, Time.unscaledDeltaTime);
            bool open = outdoors();
            float share = BorrowedLightMod.GS.StormRain;
            // Measured: indoors is 5 dB quieter than outdoors, and both are far below the storm.
            share *= 0.71f;   // two of each, as loud together as one was
            foreach (SfxGain g in new[] { insideGain, insideGain2 }) if (g != null) g.Gain = 5f * share;
            foreach (SfxGain g in new[] { outsideGain, outsideGain2 }) if (g != null) g.Gain = 4f * share;
            if (inside != null) inside.volume = Mathf.MoveTowards(inside.volume, open && outside != null ? 0f : heard, Time.unscaledDeltaTime * 2f);
            if (outside != null) outside.volume = Mathf.MoveTowards(outside.volume, open || inside == null ? heard : 0f, Time.unscaledDeltaTime * 4f);
            if (inside2 != null && inside != null) inside2.volume = inside.volume;
            if (outside2 != null && outside != null) outside2.volume = outside.volume;
            if (looked || heard < 1f) return;
            looked = true;
            foreach (AudioSource s in FindObjectsOfType<AudioSource>())
                if (!s.transform.IsChildOf(transform) && !s.mute && s.clip != null && s.clip.name.StartsWith("ruins_rain_")) { s.mute = true; stilled.Add(s); }
            BorrowedLightMod.Instance.Log($"Sage's climb: {stilled.Count} of the game's own rain loops stilled in {gameObject.scene.name}");
        }

        private void OnDestroy()
        {
            foreach (AudioSource s in stilled) if (s != null) s.mute = false;
        }
    }

    /// <summary>
    /// No music in the climb, and a record of any that tries (0.11.25; the user heard what might be the City's first three notes, faint,
    /// every ten seconds or so). The climb's rooms are given silence for their cue (MindCourse.Quiet), but Lurien's has no cue of its
    /// own, so whatever was playing before it played on there, turned down. Now it's given one too, and anything musical that still
    /// plays is stopped and named in the log. Not while the Watcher Knights are fought: that music is meant.
    /// </summary>
    internal sealed class StormHush : MonoBehaviour
    {
        private const float Patience = 4f;   // for what's fading out by right, after a fight or a doorway
        private float quietSince, lookAt, givenAt;
        private bool given, listed;
        private readonly Dictionary<string, int> named = new Dictionary<string, int>();
        private readonly List<AudioSource> muted = new List<AudioSource>();
        private AudioSource[] music;

        public static void Make(Scene scene)
        {
            var go = new GameObject("BorrowedLight Storm Hush");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<StormHush>().quietSince = Time.unscaledTime;
        }

        private static void Log(string s) => BorrowedLightMod.Instance.Log("Sage's climb: " + s);

        private void Update()
        {
            if (!MindCourse.Quiet) { quietSince = Time.unscaledTime; given = false; return; }
            if (Time.unscaledTime - quietSince < Patience) return;
            AudioManager player = GameManager.instance != null ? GameManager.instance.AudioManager : null;
            if (player == null) return;
            if (music == null)
                music = typeof(AudioManager).GetField("musicSources", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(player) as AudioSource[] ?? new AudioSource[0];
            if (!given)
            {
                given = true;
                givenAt = Time.unscaledTime;
                foreach (AudioSource s in music) if (s != null && s.isPlaying && s.clip != null) Log($"the music \"{s.clip.name}\" was still playing in {gameObject.scene.name}, unheard or not; stopped");
                MusicCue none = MindCourse.Silence();
                if (none != null) player.ApplyMusicCue(none, 0f, 0f, false);
                return;
            }
            if (Time.unscaledTime - givenAt < 1f) return;   // the game takes a moment to stop what it was playing
            foreach (AudioSource s in music)
                if (s != null && s.isPlaying && s.clip != null) { Name(s, "the game's music"); s.Stop(); }
            if (Time.unscaledTime < lookAt) return;
            lookAt = Time.unscaledTime + 0.5f;
            AudioSource[] all = FindObjectsOfType<AudioSource>();
            // The Shade's music box goes round in every room of the game: it hangs on the game's own music player, not on a Shade. The
            // source is at full volume, and the mixer's "Away" turns it down by 71 dB, which is very little but not nothing. Its first
            // three notes come back every 6 s, which is what the user heard until it was muted here (0.11.26; confirmed in 0.11.27).
            foreach (AudioSource s in all)
                if (!s.mute && s.clip != null && s.clip.name == "Hollow Shade Music") { s.mute = true; muted.Add(s); Log("the Shade's music, unheard or not, is muted here"); }
            foreach (AudioSource s in all)
                if (s.isPlaying && !s.mute && s.clip != null && System.Array.IndexOf(music, s) < 0 && Musical(s.clip.name)) { Name(s, "another source"); s.mute = true; muted.Add(s); }
            if (listed) return;
            listed = true;
            Log($"sounds going round in {gameObject.scene.name}: " + string.Join(", ", all.Where(s => s.isPlaying && s.loop && !s.mute && s.clip != null && s.volume > 0.01f)
                .Select(s => $"{s.clip.name} ({s.clip.length:0.0} s, at {s.volume:0.00})").Distinct().ToArray()));
        }

        /// <summary>The game's music goes by its session's number: "S23-11 INSIDE LOOP".</summary>
        private static bool Musical(string clip) => clip.Length > 2 && clip[0] == 'S' && char.IsDigit(clip[1]);

        private void Name(AudioSource s, string by)
        {
            named.TryGetValue(s.clip.name, out int n);
            named[s.clip.name] = ++n;
            if (n <= 5) Log($"MUSIC where there should be none: \"{s.clip.name}\" from {by} ({s.gameObject.name}), {s.time:0.0} s in, at {s.volume:0.00}; stopped ({n})");
        }

        private void OnDestroy()
        {
            foreach (AudioSource s in muted) if (s != null) s.mute = false;
        }
    }

    /// <summary>
    /// Lightning that's out of sight (0.11.18, user): a small, short flash of white, twice, as far lightning flickers. At the edge
    /// of the screen it follows the view; or it stands somewhere, as behind a window.
    /// </summary>
    internal sealed class StormFlash : MonoBehaviour
    {
        private SpriteRenderer glow;
        private float since = 10f, most, edgeY;
        private bool edge;

        public static StormFlash Make(Scene scene, float depth)
        {
            var go = new GameObject("BorrowedLight Storm Flash");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 0f, depth);
            var f = go.AddComponent<StormFlash>();
            f.glow = go.AddComponent<SpriteRenderer>();
            f.glow.sprite = ShieldAura.Soft();
            f.glow.color = Color.clear;
            return f;
        }

        /// <summary>At the left edge of the view, so far above its middle.</summary>
        public void AtEdge(float up, Vector2 size) { edge = true; edgeY = up; Begin(size, 0.75f); }

        public void At(Vector2 where, Vector2 size, float bright)
        {
            edge = false;
            transform.position = new Vector3(where.x, where.y, transform.position.z);
            Begin(size, bright);
        }

        private void Begin(Vector2 size, float bright)
        {
            transform.localScale = new Vector3(size.x, size.y, 1f);
            most = bright;
            since = 0f;
        }

        private void LateUpdate()
        {
            if (since > 1f) return;
            since += Time.deltaTime;
            if (edge && GameCameras.instance != null)
            {
                Vector3 eye = GameCameras.instance.mainCamera.transform.position;
                transform.position = new Vector3(eye.x - 14.8f, eye.y + edgeY, transform.position.z);
            }
            float share = since < 0.06f ? 1f : since < 0.11f ? 0.25f : since < 0.15f ? 0.8f : Mathf.Max(0f, 0.8f * (1f - (since - 0.15f) / 0.22f));
            glow.color = new Color(0.94f, 0.97f, 1f, most * share);
            StormNight.Light(transform.position, Mathf.Max(transform.localScale.x, transform.localScale.y) * 0.7f, most * share);
        }
    }

    /// <summary>The storm's own sound, from where it gets in: louder the nearer the Knight is, and dulled behind glass.</summary>
    internal sealed class StormWind : MonoBehaviour
    {
        private AudioSource source;
        private AudioLowPassFilter glass;
        private Vector2 from;
        private float reach, most;
        public bool Muffled;
        /// <summary>How much of it a pane lets through: the lower, the duller.</summary>
        public float Dull = 500f;

        public static StormWind Make(Scene scene, Vector2 from, float reach, float most, bool muffled)
        {
            if (StormCourse.Storm == null) return null;
            var go = new GameObject("BorrowedLight Storm Wind");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var w = go.AddComponent<StormWind>();
            w.from = from; w.reach = reach; w.most = most; w.Muffled = muffled;
            w.source = go.AddComponent<AudioSource>();
            w.source.clip = StormCourse.Storm;
            w.source.loop = true;
            w.source.spatialBlend = 0f;
            w.source.volume = 0f;
            w.source.outputAudioMixerGroup = Sfx.Mixer;
            w.glass = go.AddComponent<AudioLowPassFilter>();
            w.glass.cutoffFrequency = muffled ? 500f : 22000f;
            w.source.Play();
            return w;
        }

        private void Update()
        {
            if (HeroController.instance == null) return;
            float near = 1f - Mathf.Clamp01(Vector2.Distance(HeroController.instance.transform.position, from) / reach);
            source.volume = Mathf.MoveTowards(source.volume, most * Mathf.Lerp(0.15f, 1f, near), Time.deltaTime * 0.6f);
            glass.cutoffFrequency = Mathf.MoveTowards(glass.cutoffFrequency, Muffled ? Dull : 22000f, Time.deltaTime * 60000f);
        }
    }

    /// <summary>The stair's way out to the watchtower: now and then a flash from in there, and its thunder after it.</summary>
    internal sealed class StormFar : MonoBehaviour
    {
        private SpriteRenderer glow;
        private float flashAt, rollAt = -1f, flash;
        private Vector2 door;

        public static void Make(Scene scene, Vector2 door)
        {
            var go = new GameObject("BorrowedLight Storm Far");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(door.x, door.y, 0.3f);
            go.transform.localScale = new Vector3(13f, 8f, 1f);
            var f = go.AddComponent<StormFar>();
            f.door = door;
            f.glow = go.AddComponent<SpriteRenderer>();
            f.glow.sprite = ShieldAura.Soft();
            f.glow.color = Color.clear;
            f.flashAt = Time.time + 3f;
        }

        private void Update()
        {
            if (HeroController.instance == null) return;
            if (Time.time >= flashAt)
            {
                flashAt = Time.time + Random.Range(5f, 8f);
                if (Vector2.Distance(HeroController.instance.transform.position, door) < 34f) { flash = 1f; rollAt = Time.time + 0.7f; }
            }
            if (rollAt > 0f && Time.time >= rollAt) { rollAt = -1f; StormCourse.Thunder(0.3f); }
            flash = Mathf.Max(0f, flash - Time.deltaTime * 2.2f);
            Color c = SageLightningArts.Bolt;
            c.a = 0.35f * flash;
            glow.color = c;
            if (flash > 0f) StormNight.Light(door, 17f, 0.9f * flash);
        }
    }

    /// <summary>
    /// The screen goes dark as lightning strikes within view (0.11.13, user), all but the lightning and a light about it. In the
    /// Knight's sorting layer, one above everything in the room: the bolts are drawn higher still, and the HUD isn't touched.
    /// </summary>
    internal sealed class StormDark : MonoBehaviour
    {
        private static StormDark here;
        private static Sprite plain;
        /// <summary>A white square, a unit each way.</summary>
        internal static Sprite Plain
        {
            get
            {
                if (plain != null) return plain;
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                t.SetPixels(Enumerable.Repeat(Color.white, 16).ToArray());
                t.Apply();
                plain = Sprite.Create(t, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                plain.hideFlags = HideFlags.HideAndDontSave;
                return plain;
            }
        }
        private SpriteRenderer dark, light;
        private float struck = -10f;
        private const float Holds = 0.16f, Lifts = 0.5f;

        public static void Make(Scene scene)
        {
            _ = Plain;
            var go = new GameObject("BorrowedLight Storm Dark");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            here = go.AddComponent<StormDark>();
            here.dark = go.AddComponent<SpriteRenderer>();
            here.dark.sprite = plain;
            go.transform.localScale = new Vector3(70f, 45f, 1f);
            here.light = new GameObject("BorrowedLight Storm Strike Light").AddComponent<SpriteRenderer>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(here.light.gameObject, scene);
            here.light.sprite = ShieldAura.Soft();
            here.light.transform.localScale = Vector3.one * 8f;
            here.dark.enabled = here.light.enabled = false;
        }

        public static void Strike(Vector3 at)
        {
            if (here == null || GameCameras.instance == null || BorrowedLightMod.GS.StormDim <= 0f) return;
            Vector3 eye = GameCameras.instance.mainCamera.transform.position;
            if (Mathf.Abs(at.x - eye.x) > 15.5f || Mathf.Abs(at.y - eye.y) > 9.5f) return;   // out of view
            here.InFront();
            here.light.transform.position = new Vector3(at.x, at.y, 0f);
            here.struck = Time.time;
        }

        private void InFront()
        {
            Renderer knight = HeroController.instance != null ? HeroController.instance.GetComponent<MeshRenderer>() : null;
            if (knight == null) return;
            dark.sortingLayerID = light.sortingLayerID = knight.sortingLayerID;
            dark.sortingOrder = knight.sortingOrder + 1;
            light.sortingOrder = knight.sortingOrder + 2;
        }

        private void LateUpdate()
        {
            float since = Time.time - struck, share = since < Holds ? 1f : 1f - (since - Holds) / Lifts;
            bool on = share > 0f && GameCameras.instance != null;
            if (dark.enabled != on) dark.enabled = light.enabled = on;
            if (!on) return;
            Vector3 eye = GameCameras.instance.mainCamera.transform.position;
            transform.position = new Vector3(eye.x, eye.y, 0f);
            dark.color = new Color(0f, 0f, 0.02f, Mathf.Clamp01(BorrowedLightMod.GS.StormDim) * share);
            Color c = SageLightningArts.Bolt;
            c.a = 0.3f * share;
            light.color = c;
        }

        private void OnDestroy() { if (here == this) here = null; }
    }

    /// <summary>The charge on the Knight, as a light that dies with it, and stutters over its last two seconds.</summary>
    internal sealed class StormGlow : MonoBehaviour
    {
        private SpriteRenderer glow;
        private float shown;

        public static void Make(Scene scene)
        {
            var go = new GameObject("BorrowedLight Storm Glow");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var g = go.AddComponent<StormGlow>();
            g.glow = go.AddComponent<SpriteRenderer>();
            g.glow.sprite = ShieldAura.Soft();
            g.glow.color = Color.clear;
            go.transform.localScale = Vector3.one * 4f;
        }

        private void LateUpdate()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            transform.position = hero.transform.position + new Vector3(0f, -0.2f, 0.01f);
            float left = SageLightningArts.ChargeLeft;
            float want = left <= 0f ? 0f : 0.2f + 0.4f * left;
            if (left > 0f && left * BorrowedLightMod.GS.StormKeeps < 2f && Mathf.Repeat(Time.time * 5f, 1f) < 0.45f) want *= 0.25f;
            shown = Mathf.MoveTowards(shown, want, Time.deltaTime * 5f);
            Color c = SageLightningArts.Bolt;
            c.a = shown;
            glow.color = c;
            // In the dark: enough to see where to put their feet, and far more with lightning on the nail (0.11.19).
            StormNight.Light(hero.transform.position, 5.5f, 0.55f);
            if (shown > 0f) StormNight.Light(hero.transform.position, 9f, Mathf.Clamp01(shown * 1.5f));
        }
    }
}
