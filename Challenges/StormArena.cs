using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The climb's second room (0.11.18): the Watcher Knights' hall, Ruins2_03. Only lightning hurts them (user): "Everything
    /// else just tinks right off."
    ///
    /// The fight is the game's own (Ruins2_03_boss, loaded on top of the room), ended after three (0.11.19, user): one, and when
    /// it's down two more, one right after the other. The Knight is left to find out for a few seconds that nothing they have
    /// hurts it. Then the hall's two great windows come in, and the storm with them (<see cref="Hopeless"/>). The suits of armour
    /// that don't wake are the iron in the room: lightning strikes one after another, as it did the bench, and the nail takes a
    /// charge from one as it's struck or while it crackles (<see cref="StormRod"/>). A charged blow on a knight is lightning, and
    /// so many fell one (<see cref="StormArmor"/>). The strikes themselves don't hurt a knight: that's the player's to do (user).
    /// Nor do they hurt the Knight, here alone (0.11.21, user): in the thick of it, armour about to be struck is too like armour
    /// that holds a charge.
    ///
    /// Save and Quit is allowed at the top of the lift, until the doors shut (user: the last chance to turn back).
    /// </summary>
    internal sealed class StormArena : MonoBehaviour
    {
        // The hall is x 24 to 63, over a floor at y 69. Its windows are far behind it (z 25), centred on x 34 and 54.9.
        private const float Left = 24f, Right = 63f, Floor = 69f, Gathers = 1f;
        private const int Fighters = 3;
        private static readonly float[] windows = { 34f, 54.9f };

        private Scene scene;
        private StormWind wind;
        private StormFlash far;
        private StormShade shade;
        private PlayMakerFSM battle;
        private readonly List<StormArmor> knights = new List<StormArmor>();
        private readonly List<StormRod> rods = new List<StormRod>();
        private StormRod next, last;
        private bool ready, begun, open;
        private float begunAt, strikeAt, farAt, swungAt = -1f, downAt = -1f, upAt = -1f;

        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Sage's climb: " + s);
        private static Vector3 Knight => HeroController.instance != null ? HeroController.instance.transform.position : Vector3.zero;
        private static bool InHall(Vector3 p) => p.x > Left - 7f && p.x < Right + 3f && p.y > Floor - 2f && p.y < 93f;

        public static void Make(Scene scene)
        {
            var go = new GameObject("BorrowedLight Storm Arena");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var a = go.AddComponent<StormArena>();
            a.scene = scene;
            GameObject[] roots = scene.GetRootGameObjects();
            if (StormCourse.Tink == null)
                StormCourse.Tink = roots.SelectMany(g => g.GetComponentsInChildren<TinkEffect>(true)).Select(t => t.blockEffect).FirstOrDefault(e => e != null);

            // Nothing to be had here but the way up: what could be taken would be there again for the next attempt. The ceiling
            // that leads over the hall breaks as it always has (0.11.21, user), but the chandelier's rope isn't there to be cut.
            foreach (string n in new[] { "Grub Scene", "Grub Shift", "Chest", "Shiny Item" })
                foreach (GameObject g in roots.Where(r => r.name == n)) g.SetActive(false);
            GameObject chandelier = roots.FirstOrDefault(g => g.name == "chandelier");
            if (chandelier != null)
            {
                foreach (PlayMakerFSM f in chandelier.GetComponents<PlayMakerFSM>()) Destroy(f);
                foreach (Collider2D c in chandelier.GetComponents<Collider2D>()) c.enabled = false;
                foreach (string n in new[] { "rope_top", "chandelier_0001_top4", "chandelier_0002_top3" })   // the rope, and the winch it runs over
                    chandelier.transform.Find("chandelier_top/" + n)?.gameObject.SetActive(false);
            }

            // The last chance to fill up (0.11.20): the game's own totem, as it is. Where the rope was (0.11.21, user), for those who
            // know of the place over the hall.
            if (MindCourse.RealTotem != null)
            {
                GameObject totem = Instantiate(MindCourse.RealTotem);
                totem.name = "BorrowedLight Storm Totem";
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(totem, scene);
                totem.transform.position = new Vector3(35.6f, 94f + 1.46f, MindCourse.RealTotem.transform.position.z);
                totem.SetActive(true);
            }
            a.wind = StormWind.Make(scene, new Vector2(44f, 80f), 48f, 0.9f, true);
            a.far = StormFlash.Make(scene, 26.5f);   // behind the windows' lead, before the City
            StormRain.Make(scene, () => a.open && InHall(Knight));
            a.shade = StormShade.Make(scene, new Rect(-4f, 62f, 73f, 36f), 2f);   // behind the armour (z 0.11), before the nearest of the background (3.5)
            // Foes nobody can reach from here, but can see on the way up (0.11.19, user). One by one: the fight wakes their holder again as it ends.
            GameObject others = roots.FirstOrDefault(g => g.name == "_Enemies");
            if (others != null) foreach (Transform t in others.transform) t.gameObject.SetActive(false);
            // And the knights asleep in the background, who never are in the fight (user).
            int asleep = 0;
            foreach (SpriteRenderer r in roots.SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true)).Where(r => r.name.StartsWith("rest_frame"))) { r.enabled = false; asleep++; }
            Log($"{asleep} knights gone from the background, and {(others != null ? others.transform.childCount : 0)} foes from the rooms beside the lift");
            a.farAt = Time.time + 2f;
            a.StartCoroutine(a.Find());
        }

        // ---------------------------------------------------------------- the game's own fight

        /// <summary>The fight's scene comes a little after the room's.</summary>
        private IEnumerator Find()
        {
            if (StormCourse.Won) { Break(true); Log("the Watcher Knights have fallen already"); yield break; }
            GameObject control = null;
            for (float t = 0f; t < 12f && control == null; t += 0.1f)
            {
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount && control == null; i++)
                {
                    Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                    if (s.isLoaded && s.name != null && s.name.StartsWith(StormCourse.Hall))
                        control = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Battle Control");
                }
                if (control == null) yield return new WaitForSeconds(0.1f);
            }
            battle = control != null ? control.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Battle Control") : null;
            if (battle == null) { BorrowedLightMod.Instance.LogWarn("Sage's climb: the Watcher Knights' fight didn't load; the hall is empty"); yield break; }
            for (float t = 0f; t < 3f && battle.ActiveStateName != "Idle" && battle.ActiveStateName != "Activate"; t += Time.deltaTime) yield return null;

            // Three of them. The game's own fight already goes one, and then two more a couple of seconds apart (its "Knight 2" waits
            // for five, which there are by then). What's changed: the second never comes before the first is down, which it would after
            // 20 s; the third comes whether or not a chandelier ever fell on it; and once all three are down it goes straight to its end.
            bool three = false;
            var one = battle.FsmStates.FirstOrDefault(s => s.Name == "Knight 1");
            var third = battle.FsmStates.FirstOrDefault(s => s.Name == "Knight 3");
            var end = battle.FsmStates.FirstOrDefault(s => s.Name == "Pause 5");
            if (one != null && third != null && end != null)
            {
                foreach (var wait in one.Actions.OfType<HutongGames.PlayMaker.Actions.Wait>()) wait.Enabled = false;
                foreach (var fell in third.Actions.OfType<HutongGames.PlayMaker.Actions.PlayerDataBoolTest>()) fell.Enabled = false;
                foreach (var count in third.Actions.OfType<HutongGames.PlayMaker.Actions.IntCompare>()) { count.integer2 = 6 - Fighters; three = true; }
                foreach (var t in third.Transitions.Where(t => t.EventName == "NEXT")) { t.ToState = end.Name; t.ToFsmState = end; }
            }
            if (!three) BorrowedLightMod.Instance.LogWarn("Sage's climb: the fight couldn't be cut to three; all six may wake");

            for (int i = 1; i <= 6; i++)
            {
                Transform k = control.transform.Find($"Black Knight {i}");
                if (k == null) { BorrowedLightMod.Instance.LogWarn($"Sage's climb: no Black Knight {i}"); continue; }
                var armour = k.gameObject.AddComponent<StormArmor>();
                if (i <= Fighters) { knights.Add(armour); continue; }
                armour.Husk = true;
                foreach (Collider2D c in k.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
                foreach (ParticleSystem p in k.GetComponentsInChildren<ParticleSystem>(true)) { var e = p.emission; e.enabled = false; }   // nothing waits to get in
                rods.Add(StormRod.Make(scene, this, i, k));
            }
            ready = true;
            Log($"the hall is ready: {knights.Count} Watcher Knights, {GS.StormKnightHits} bolts each; {rods.Count} empty suits of armour; the fight is at \"{battle.ActiveStateName}\"");
        }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            if (hero.cState.attacking) swungAt = Time.time;

            // Before the windows break, and between strikes: lightning a long way off, behind them.
            if (Time.time >= farAt)
            {
                farAt = Time.time + Random.Range(4f, 8f);
                if (InHall(Knight) && (!open || strikeAt - Time.time > 1.5f || StormCourse.Won))
                {
                    far.At(new Vector2(windows[Random.Range(0, 2)] + Random.Range(-5f, 5f), Random.Range(73f, 80f)), new Vector2(Random.Range(12f, 20f), Random.Range(12f, 18f)), open ? 0.8f : 0.5f);
                    StartCoroutine(StormWindow.Late(Random.Range(0.6f, 1.8f), Random.Range(0.15f, 0.35f)));
                }
            }
            if (!ready || battle == null || StormCourse.Won) return;

            string state = battle.ActiveStateName;
            if (!begun)
            {
                if (state != "Close" && state != "Start Notify" && !state.StartsWith("Knight ")) return;
                begun = StormCourse.Fighting = true;
                begunAt = Time.time;
                MindCourse.Quiet = false;   // the fight has its own music
                Log("the doors shut; no turning back");
            }
            if (!open && Hopeless())
            {
                Break(false);
                strikeAt = Time.time + Gathers + 1.4f;
            }

            bool down = knights.All(k => k == null || k.Down);
            if (state == "Pause 5" || state == "Music End" || state == "End") { Over(); return; }
            if (down)
            {
                // The fight ends itself by its own count. If it hasn't after a while, it's told.
                if (downAt < 0f) downAt = Time.time;
                else if (Time.time - downAt > 5f) { Log($"all are down, but the fight was still at \"{state}\"; ended"); battle.SetState("Pause 5"); }
                return;
            }
            if (open) Storm(hero);
        }

        /// <summary>
        /// The Knight has had a few seconds of finding out that nothing they do hurts it (0.11.19, user): at least three blows that
        /// rang off, and some seconds since the first. Or they've kept away, and it's gone on long enough.
        /// </summary>
        private bool Hopeless()
        {
            if (upAt < 0f && knights.Any(k => k != null && k.Up)) { upAt = Time.time; StormArmor.Rang = 0; }
            if (upAt < 0f) return Time.time - begunAt > 40f;   // it never got up: something's wrong, but the storm must come
            return StormArmor.Rang >= 3 && Time.time - StormArmor.RangAt > GS.StormKnightTries || Time.time - upAt > GS.StormKnightTries * 3.5f;
        }

        /// <summary>
        /// Lightning gives soul here (0.11.20, user: nothing else can, since nothing else does a knight any harm, and there was no way to
        /// mend). Taking a charge and landing it are worth a mask between them. And there's a soul totem hidden over the hall.
        /// </summary>
        internal static void Soul(int amount)
        {
            HeroController hero = HeroController.instance;
            if (hero == null || amount <= 0) return;
            hero.AddMPCharge(amount);
            hero.GetComponent<SpriteFlash>()?.flashSoulGet();
        }

        private void Over()
        {
            StormCourse.Won = true;
            MindCourse.Quiet = true;
            foreach (StormRod r in rods) r.Rest();
            Log($"the Watcher Knights have fallen, {Time.time - begunAt:0} s after the doors shut");
        }

        // ---------------------------------------------------------------- the storm

        private void Storm(HeroController hero)
        {
            float left = strikeAt - Time.time;
            if (next == null && left < Gathers)
            {
                List<StormRod> options = rods.Where(r => r != last).ToList();
                if (options.Count == 0) return;
                next = options[Random.Range(0, options.Count)];
                next.Gather(left);
            }
            if (left > 0f || next == null) return;
            StormRod rod = last = next;
            next = null;
            strikeAt = Time.time + Mathf.Max(Gathers + 0.4f, GS.StormKnightBetween);

            Vector3 top = rod.Middle;   // into the armour itself (0.11.20, user), not over it
            float window = Mathf.Abs(top.x - windows[0]) < Mathf.Abs(top.x - windows[1]) ? windows[0] : windows[1];
            Vector3 sky = new Vector3(window + Random.Range(-4f, 4f), 83f, 0f);
            far.At(new Vector2(window, 77f), new Vector2(20f, 18f), 1f);
            StormDark.Strike(rod.Middle);
            StormCourse.Thunder(0.9f);
            StormCourse.Shake("AverageShake");
            SageLightningArts.Arc(sky, top);

            Vector3 knight = hero.transform.position;
            if (Time.time - swungAt < 0.2f && Vector2.Distance(knight, rod.Middle) < 3.6f)
            {
                StartCoroutine(rod.Caught());
                return;
            }
            rod.Crackle(GS.StormArmourHolds);
        }

        // ---------------------------------------------------------------- the windows

        /// <summary>Lightning brings them in. Quietly, if it was done before the Knight came back.</summary>
        private void Break(bool quietly)
        {
            open = true;
            int panes = 0, rain = 0;
            foreach (SpriteRenderer r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true)))
            {
                Vector3 p = r.transform.position;
                if (p.z < 20f || p.y < 64f || p.y > 82f || p.x < Left - 3f || p.x > Right + 3f) continue;
                if (r.name.StartsWith("window_rain")) { r.enabled = false; rain++; }   // it ran down the glass
                else if (r.name.StartsWith("ruind_window_04_large"))
                {
                    r.enabled = false;   // whole and all: the game has no broken one, and ours waits for the user's own (0.11.21, user)
                    panes++;
                }
            }
            if (wind != null) wind.Muffled = false;
            shade.To(GS.StormHallDim, quietly ? 0f : 1.2f);   // (0.11.19, user)
            if (quietly) return;
            far.At(new Vector2(44.5f, 77f), new Vector2(44f, 24f), 0.9f);
            StormCourse.Thunder(1f);
            StormCourse.Shake("BigShake");
            foreach (float x in windows) StormGlass.Fall(scene, new Rect(x - 9.5f, 66f, 19f, 13f), 24.6f, 26);
            StormLamps.Gutter(scene, InHall);
            Log($"the storm brings the windows in, {Time.time - begunAt:0} s after the doors shut and {StormArmor.Rang} blows that rang off: {panes} panes, {rain} streams of rain off them");
        }
    }

    /// <summary>
    /// A Watcher Knight on the climb: whatever isn't lightning rings off it, and so many bolts fell it. Those that never wake
    /// have one too (Husk), so that the arts' lightning doesn't look for them.
    /// </summary>
    internal sealed class StormArmor : MonoBehaviour
    {
        public bool Husk;
        private HealthManager health;
        private Collider2D body;
        private int taken;
        private bool letting;
        private float struckAt = -10f;

        /// <summary>How much larger the shock on one is than on other foes (0.11.19, user).</summary>
        public const float Shock = 1.25f;
        /// <summary>Blows that have rung off a knight that was up, and when the first of them did.</summary>
        public static int Rang;
        public static float RangAt;

        private const int Whole = 9999;   // never its real health: only the bolts are counted

        private void Awake()
        {
            health = GetComponent<HealthManager>();
            body = GetComponent<Collider2D>();
        }

        public static bool Empty(HealthManager h) { StormArmor a = h.GetComponent<StormArmor>(); return a != null && a.Husk; }

        public bool Down => health == null || health.isDead;
        public Vector3 Middle => body != null && body.enabled ? body.bounds.center : transform.position;
        /// <summary>Up, and able to be hurt: the game marks each so as its roar ends.</summary>
        public bool Up => CompareTag("Spell Vulnerable");

        private void LateUpdate()
        {
            if (!Husk && health != null && !health.isDead) health.hp = Whole;   // the game sets its own as the fight begins; and flukes and clouds wear at it directly
        }

        public void Smite(Vector3 from) => SageLightningArts.Smite(health, from);

        /// <summary>A bolt has struck it.</summary>
        public void Struck(Vector3 from)
        {
            if (Husk || Down || !Up || Time.time - struckAt < 0.3f) return;
            struckAt = Time.time;
            taken++;
            int need = Mathf.Max(1, BorrowedLightMod.GS.StormKnightHits);
            bool last = taken >= need, shut = health.IsInvincible;
            BorrowedLightMod.Instance.Log($"Sage's climb: {name} struck by lightning, {taken} of {need}");
            StormArena.Soul(BorrowedLightMod.GS.StormKnightSoul);
            letting = true;
            try
            {
                health.IsInvincible = false;
                health.hp = last ? 1 : Whole;
                health.Hit(SageLightningArts.Bolted(last ? 10 : 1, Middle.x >= from.x));
            }
            finally { letting = false; }
            if (last || Down) return;
            health.IsInvincible = shut;
            SageLightningArts.Stun(health, BorrowedLightMod.GS.StormKnightStun);
        }

        /// <summary>Every hit on anything goes by here.</summary>
        public static void OnHit(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            StormArmor a = self.GetComponent<StormArmor>();
            if (a == null || a.letting) { orig(self, hit); return; }
            if (a.Husk) return;
            // A nail art with a charge on the nail (an ordinary slash has given its own by now).
            if (hit.AttackType == AttackTypes.Nail && a.Up && SageLightningArts.Release())
            {
                Vector3 knight = HeroController.instance != null ? HeroController.instance.transform.position : a.Middle;
                SageLightningArts.Arc(a.Middle + Vector3.up * 7f, a.Middle, true, true, Shock);
                a.Smite(knight);
                return;
            }
            if (a.Up && Rang++ == 0) RangAt = Time.time;
            bool shut = self.IsInvincible;
            int side = self.InvincibleFromDirection;
            self.IsInvincible = true;
            self.InvincibleFromDirection = 0;
            if (hit.AttackType != AttackTypes.Nail) hit.AttackType = AttackTypes.Generic;   // a spell would go through: the game marks them so
            try { orig(self, hit); }
            finally { self.IsInvincible = shut; self.InvincibleFromDirection = side; }
        }
    }

    /// <summary>An empty suit of armour: the iron the lightning finds. It's the watchtower's bench over again.</summary>
    internal sealed class StormRod : MonoBehaviour
    {
        private StormArena arena;
        private int number;
        private SpriteRenderer glow;
        private SpriteFlash skin;
        private StormShocks shocks;
        private float pulseAt;
        private float gatherUntil = -1f, gathers = 1f, liveUntil = -1f, sparkAt, touchedAt = -1f;

        public Vector3 Middle => transform.position;
        private bool Live => Time.time < liveUntil;

        public static StormRod Make(Scene scene, StormArena arena, int number, Transform armour)
        {
            var go = new GameObject($"BorrowedLight Storm Rod {number}");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            // The middle of the armour as it crouches, which is well below its own origin: its shape says where.
            BoxCollider2D shape = armour.GetComponent<BoxCollider2D>();
            Vector3 at = shape != null ? armour.TransformPoint(shape.offset) + Vector3.up * 0.2f : armour.position + Vector3.down;
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var r = go.AddComponent<StormRod>();
            r.arena = arena;
            r.number = number;
            r.skin = armour.GetComponent<SpriteFlash>();
            r.shocks = StormShocks.Make(go.transform, new Vector3(0f, 0.2f, 0.2f), 1.25f, 1.4f, new Vector2(1.2f, 2f), new Vector2(0.5f, 0.9f));   // behind the armour (z 0.11), and out past its edge
            r.glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            r.glow.transform.SetParent(go.transform, false);
            r.glow.transform.localPosition = new Vector3(0f, 0f, 0.06f);   // over the armour (z 0.11), behind the Knight
            r.glow.transform.localScale = new Vector3(6f, 6f, 1f);
            r.glow.sprite = ShieldAura.Soft();
            r.glow.color = Color.clear;
            StormTouch.Make(scene, $"Rod {number}", r.Middle, new Vector2(3.6f, 4f), other => r.Touched(other, true), other => r.Touched(other, false));
            return r;
        }

        /// <summary>It's next: sparks run over it, and it brightens until it's struck.</summary>
        public void Gather(float seconds) { gathers = Mathf.Max(0.1f, seconds); gatherUntil = Time.time + gathers; }

        public void Crackle(float seconds) { liveUntil = Time.time + seconds; shocks.Great(); }

        public void Rest() { gatherUntil = liveUntil = -1f; }

        /// <summary>The nail was already on its way as the lightning fell.</summary>
        public IEnumerator Caught()
        {
            SageLightningArts.Charge(BorrowedLightMod.GS.StormKeeps);
            StormArena.Soul(BorrowedLightMod.GS.StormArmourSoul);
            BorrowedLightMod.Instance.Log($"Sage's climb: the nail caught the strike on armour {number}");
            yield return new WaitForSeconds(0.14f);
            if (HeroController.instance != null) SageLightningArts.Arc(Middle, HeroController.instance.transform.position);
        }

        private void Touched(Collider2D other, bool first)
        {
            if (HeroController.instance == null) return;
            if (Live)
            {
                liveUntil = -1f;   // the nail has it
                touchedAt = Time.time;
                SageLightningArts.Arc(Middle, HeroController.instance.transform.position);
                SageLightningArts.Charge(BorrowedLightMod.GS.StormKeeps);
                StormArena.Soul(BorrowedLightMod.GS.StormArmourSoul);
                BorrowedLightMod.Instance.Log($"Sage's climb: the nail charged at armour {number}");
                return;
            }
            if (!first || Time.time - touchedAt < 0.25f) return;
            touchedAt = Time.time;
            if (StormCourse.Tink != null) StormCourse.Tink.Spawn(Vector3.Lerp(other.bounds.center, Middle, 0.5f));
        }

        private void Update()
        {
            float left = gatherUntil - Time.time;
            bool gathering = left > 0f;
            shocks.On = Live;
            if (Live && skin != null && Time.time >= pulseAt)   // the armour itself, lit faintly (0.11.20, user), by the game's own flash
            {
                pulseAt = Time.time + 0.5f;
                skin.flash(SageLightningArts.Bolt, 0.3f, 0.12f, 0.1f, 0.35f);
            }
            if (Live) StormNight.Light(Middle, 10f, 0.9f);
            else if (gathering) StormNight.Light(Middle, 7f, 0.6f * (1f - Mathf.Clamp01(left / gathers)));
            if ((gathering || Live) && Time.time >= sparkAt)
            {
                sparkAt = Time.time + (Live ? 0.16f : 0.2f);
                SageLightningArts.Spark(Middle + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1.4f, 1.5f), 0f), 0.08f);
            }
            Color c = SageLightningArts.Bolt;
            c.a = Live ? 0.45f * Mathf.Clamp01((liveUntil - Time.time) * 2f) * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 9f, number))
                : gathering ? 0.35f * (1f - Mathf.Clamp01(left / gathers)) : 0f;
            glow.color = c;
        }
    }
}
