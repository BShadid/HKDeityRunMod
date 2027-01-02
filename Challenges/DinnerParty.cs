using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using BorrowedLight.Run;
using BorrowedLight.Hub;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The Excess's medium course (0.11.29, user): a royal dinner party, in the Pale King's throne room, upstairs in White_Palace_09.
    /// The King has long since gone, and a Gorgeous Husk has his seat. He rings for a course, the Retainers bow, and the City's
    /// nobles come in from both ends: starters, a main, and then himself.
    ///
    /// While they dine the throne, the host and his bell stand in the background, a little out of focus (user): they're moved back
    /// past the game's own blur plane, and scaled to match. Once he's beaten the throne comes forward into focus, the Knight takes
    /// it (it's a seat in the game already, once the King's remains are struck), and the bell with it: Midnight Snack.
    /// </summary>
    internal static class DinnerParty
    {
        public const string Id = "DinnerParty";
        public const string Scene = "White_Palace_09", Gate = "bot1";
        internal const float Low = 93f, Floor = 97f, Middle = 60.5f;   // the hall's floor, the dais's, and the throne
        internal const float DaisLeft = 43f, DaisRight = 77f;          // the dais's edges
        private const float HoleX = 14f, DoorY = 88.5f;   // the hole runs from x 11 to 17; the picture ends at about y 90.5

        private static void Log(string s) => BorrowedLightMod.Instance.Log("Dinner party: " + s);

        public static void OnStart() => Log($"begins at course {Mathf.Clamp(BorrowedLightMod.GS.DinnerStart, 1, 4)} ({Forget()} things in the room made whole)");

        /// <summary>Whatever was done in the room before never was.</summary>
        internal static int Forget()
        {
            SceneData data = SceneData.instance;
            return data == null ? 0 : data.persistentBoolItems.RemoveAll(p => p.sceneName == Scene) + data.persistentIntItems.RemoveAll(p => p.sceneName == Scene);
        }

        /// <summary>
        /// The room's one door is at its foot, on the far right. In the King's day one climbs from there and comes up through the
        /// hole at the hall's left end. So that hole gets a door of its own (0.11.30, user; it was at the hall's edge, where a step to
        /// the left led out): a copy of the other, below the floor and out of view, made before the game looks for where the Knight
        /// comes in. They jump up through it, and dropping back down is the way out.
        /// </summary>
        public static void Prepare(string scene)
        {
            if (scene != Scene) return;
            UnityEngine.SceneManagement.Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            GameObject[] roots = s.GetRootGameObjects();
            if (roots.Any(g => g.name == Gate)) return;
            Brighten(roots);
            GameObject from = roots.FirstOrDefault(g => g.name == "right1" && g.GetComponent<TransitionPoint>() != null);
            if (from == null) { BorrowedLightMod.Instance.LogWarn("Dinner party: no door to copy; the Knight is carried up instead"); return; }
            GameObject door = Object.Instantiate(from);
            door.name = Gate;
            GateSnap snap = door.GetComponent<GateSnap>();
            if (snap != null) Object.DestroyImmediate(snap);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(door, s);
            door.transform.position = new Vector3(HoleX, DoorY, 0f);
            TransitionPoint tp = door.GetComponent<TransitionPoint>();
            // The game starts a Knight 3 over such a door, going up at 9.4 and sideways at 6: from just under the floor's edge they
            // clear it with about 1.1 to spare, and land on the right side.
            tp.entryOffset = new Vector2(1f, Low + 0.5f - 3f - DoorY);
            tp.alwaysEnterRight = true;
            tp.alwaysEnterLeft = false;
            if (tp.respawnMarker != null) tp.respawnMarker.transform.position = new Vector3(21f, Low + 1.5f, 0f);
            BoxCollider2D box = door.GetComponent<BoxCollider2D>();
            if (box != null) { box.size = new Vector2(7f, 2f); box.offset = Vector2.zero; }
            foreach (Transform t in door.transform) if (t.GetComponent<SpriteRenderer>() != null) t.gameObject.SetActive(false);   // the other door's light

            // The camera stays up in the hall over the hole, as it does in the rest of it: the door is under the picture's edge.
            GameObject view = roots.FirstOrDefault(g => g.name == "CameraLockArea (2)");
            if (view == null) { BorrowedLightMod.Instance.LogWarn("Dinner party: no camera area to copy; the shaft shows"); return; }
            GameObject over = Object.Instantiate(view);
            over.name = "BorrowedLight Dinner View";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(over, s);
            over.transform.localScale = Vector3.one;
            over.transform.position = new Vector3(12.5f, 99f, 0f);
            BoxCollider2D area = over.GetComponent<BoxCollider2D>();
            if (area != null) { area.offset = Vector2.zero; area.size = new Vector2(20f, 24f); }
            // The view is level over the whole dais, now that it can be walked to its edges (0.11.31). It used to drop near each end.
            Cover("CameraLockArea (1)", DaisLeft - 1f, DaisRight + 1f);
            Cover("CameraLockArea (2)", 21f, DaisLeft - 0.5f);
            Cover("CameraLockArea (3)", DaisRight + 0.5f, 96.7f);

            void Cover(string name, float x0, float x1)
            {
                BoxCollider2D b = roots.FirstOrDefault(g => g.name == name)?.GetComponent<BoxCollider2D>();
                if (b == null) return;
                float wide = Mathf.Abs(b.transform.lossyScale.x);
                b.size = new Vector2((x1 - x0) / wide, b.size.y);
                b.offset = new Vector2(((x0 + x1) / 2f - b.transform.position.x) / wide, b.offset.y);
            }
        }

        /// <summary>
        /// 0.11.31 (user): the throne taken, it ends as a dream does: the view goes white, and the Knight wakes on Dirtmouth's bench.
        /// Run by the game's own manager, since the room goes in the middle of it.
        /// </summary>
        /// <param name="behind">Done behind the white, where nobody sees it.</param>
        public static IEnumerator Wake(Action behind = null)
        {
            GameManager gm = GameManager.instance;
            HeroController hero = HeroController.instance;
            if (hero != null) hero.cState.invulnerable = true;
            Finale.Blank("FADE IN");
            yield return new WaitForSeconds(1.3f);
            if (gm.sceneName != Scene) { Finale.ClearWhite(); yield break; }
            try { behind?.Invoke(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Dinner party: behind the white: {e}"); }
            Log("it ends as a dream does; the Knight wakes at home");
            PlayerData.instance.SetBool(nameof(PlayerData.atBench), false);
            BenchWaking.Go(report: false);
            for (float t = 0f; t < 20f && gm.sceneName != LoopChain.HubScene; t += Time.unscaledDeltaTime) yield return null;
            Finale.ClearWhiteSoon();
            if (HeroController.instance != null) HeroController.instance.cState.invulnerable = false;
        }

        /// <summary>
        /// 0.11.30 (user): the hall without its dark. A region round the dais closes the view in on the Knight, as in a cave without a
        /// lantern. It goes, and the room is set to the game's own brightest. The dark round the edges is put away by DinnerRoom.
        /// </summary>
        private static void Brighten(GameObject[] roots)
        {
            GameObject region = roots.FirstOrDefault(g => g.name == "Darkness Region");
            if (region != null) region.SetActive(false);
            global::SceneManager own = roots.Select(g => g.GetComponent<global::SceneManager>()).FirstOrDefault(m => m != null);
            if (own != null) own.darknessLevel = -1;
            PlayMakerFSM dark = HeroController.instance != null ? HeroController.instance.vignetteFSM : null;
            HutongGames.PlayMaker.FsmInt level = dark != null ? dark.FsmVariables.FindFsmInt("Darkness Level") : null;
            if (level != null) { level.Value = -1; dark.SendEvent("SCENE RESET"); }
            BorrowedLightMod.Instance.Log($"Dinner party: the hall's dark {(region != null ? "put away" : "NOT found")}");
        }

        /// <param name="hard">The hard course (0.11.36): the same hall, with the Knight as its host (<see cref="HighTable"/>).</param>
        public static void OnRoomEntered(string scene, bool hard = false)
        {
            UnityEngine.SceneManagement.Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            if (!s.IsValid() || scene != Scene) return;
            var go = new GameObject("BorrowedLight Dinner Room");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<DinnerRoom>().Begin(s, hard);
        }
    }

    internal sealed partial class DinnerRoom : MonoBehaviour
    {
        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Dinner party: " + s);
        private static void Warn(string s) => BorrowedLightMod.Instance.LogWarn("Dinner party: " + s);

        private Scene scene;
        private readonly List<Retainer> staff = new List<Retainer>();
        private readonly List<Backdrop> back = new List<Backdrop>();
        private Transform host;
        private tk2dSpriteAnimator hostLooks;
        private tk2dSpriteAnimator bell;
        private GameObject seat;
        private readonly List<GameObject> walls = new List<GameObject>();
        private DinnerBell prize;
        private SpriteRenderer edges;
        private bool hard;

        /// <summary>Something that stands further back while they dine.</summary>
        private sealed class Backdrop
        {
            public Transform T;
            public Vector3 Home, Size;

            /// <param name="far">0: at home. 1: all the way back.</param>
            public void Put(float far)
            {
                if (T == null) return;
                // Seen from the camera as if it were `a` its size about the throne's foot, and so much deeper in the room.
                float a = Mathf.Lerp(1f, Mathf.Clamp(GS.DinnerThroneSize, 0.3f, 1.5f), far), deep = Mathf.Max(0f, GS.DinnerThroneDepth) * far;
                float from = 38.1f + Home.z, k = (from + deep) / from;
                Vector2 foot = new Vector2(DinnerParty.Middle, DinnerParty.Floor), eye = new Vector2(60.75f, 102f);
                Vector2 seen = foot + ((Vector2)Home - foot) * a, real = eye + (seen - eye) * k;
                T.position = new Vector3(real.x, real.y, Home.z + deep);
                T.localScale = new Vector3(Size.x * a * k, Size.y * a * k, Size.z);
            }
        }

        public void Begin(Scene s, bool hosting = false)
        {
            scene = s;
            hard = hosting;
            GameObject[] roots = s.GetRootGameObjects();
            GameObject Root(string n) => roots.FirstOrDefault(g => g.name == n);

            // The King's remains, and what they'd give. His seat stays for later.
            GameObject king = Root("White King Corpse");
            seat = king != null ? king.transform.Find("Throne Sit")?.gameObject : null;
            if (seat == null) Warn("the throne can't be sat on here");
            else
            {
                seat.SetActive(false);
                seat.transform.SetParent(null, true);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(seat, s);
            }
            king?.SetActive(false);
            Root("White Charm")?.SetActive(false);
            GameObject wall = Root("Breakable Wall Waterways");   // at the right end; it holds tonight
            if (wall != null) foreach (PlayMakerFSM f in wall.GetComponents<PlayMakerFSM>()) f.enabled = false;

            GameObject throne = Root("throne");
            if (throne == null) Warn("no throne");
            else Further(throne.transform);

            // None of these is worth losing the evening over.
            Try("tables", () => Lay(Root("cloth_furniture_set")));
            Try("staff", Staff);
            if (!hard) Try("host", Host);
            Try("bell", Bell);
            foreach (Backdrop b in back) b.Put(hard ? 0f : 1f);
            if (hard && bell != null) bell.GetComponent<Renderer>().enabled = false;   // the Knight has it
            edges = Knight != null ? Knight.vignette : null;
            Log($"the hall is laid{(hard ? " for the Knight" : "")}: {staff.Count} Retainers, {(host != null ? "the host" : hard ? "no host but them" : "NO host")}, {(bell != null ? "his bell" : "no bell")}, {(throne != null ? "the throne behind them" : "no throne")}");
            StartCoroutine(hard ? Trial() : Evening());
        }

        private static void Try(string what, Action lay)
        {
            try { lay(); }
            catch (Exception e) { Warn($"the {what} couldn't be laid: {e}"); }
        }

        /// <summary>No darkened edges in here (0.11.30, user). The vignette's own machine switches them on as it starts over, so it's held.</summary>
        private void LateUpdate() { if (edges != null && edges.enabled) edges.enabled = false; }
        private void OnDestroy() { if (edges != null) edges.enabled = true; ClearTable(); }

        private Backdrop Further(Transform t)
        {
            var b = new Backdrop { T = t, Home = t.position, Size = t.localScale };
            back.Add(b);
            return b;
        }

        /// <summary>The palace's own furniture, under its sheets: something square, as long as a table for two.</summary>
        private void Lay(GameObject set)
        {
            Transform table = set != null ? set.transform.Find("wp_cloth_furniture5") : null;
            if (table == null) { Warn("no tables"); return; }
            int i = 0;
            // In front of everything of the throne's, which comes forward behind them (0.11.31, user), and with room for the bell.
            foreach (float x in new[] { 49.2f, 53.8f, 67.2f, 71.8f })
            {
                GameObject t = Instantiate(table.gameObject);
                t.name = "BorrowedLight Table";
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t, scene);
                t.transform.localScale = new Vector3((i++ % 2 == 0 ? 1f : -1f) * 0.85f, 0.85f, 1f);
                t.transform.position = new Vector3(x, DinnerParty.Floor + 1.5f, 0.16f);
                t.SetActive(true);
                Renderer r = t.GetComponent<Renderer>();
                if (r != null) t.transform.position += new Vector3(x - r.bounds.center.x, DinnerParty.Floor - 0.08f - r.bounds.min.y, 0f);
            }
        }

        private void Staff()
        {
            (float x, int kind)[] places = { (46.9f, 0), (51.5f, 1), (56.3f, 2), (64.7f, 0), (69.5f, 1), (74.1f, 2) };
            foreach (var p in places)
            {
                Retainer r = Retainer.Make(scene, p.kind, p.x, DinnerParty.Floor, p.x < DinnerParty.Middle, 0.09f, 0.95f);
                if (r != null) staff.Add(r);
            }
        }

        /// <summary>All of them at once, with the cry they give the Knight in the King's palace, as one (0.11.30, user: "YES CHEF").</summary>
        private void Bow(float held = 0.7f)
        {
            foreach (Retainer r in staff) if (r != null) r.Bow(held);
            if (staff.Count > 0) Retainer.Chorus(GS.DinnerCryVolume);
        }

        /// <summary>The host as he sits it out: his picture alone.</summary>
        private void Host()
        {
            GameObject from = CellJobbers.Template("Gorgeous Husk");
            if (from == null) return;
            tk2dSprite his = from.GetComponent<tk2dSprite>();
            tk2dSpriteAnimator moves = from.GetComponent<tk2dSpriteAnimator>();
            if (his == null || moves == null) return;
            hostLooks = Figure("BorrowedLight Host", his, moves, out host);
            hostLooks.Play("Idle");
            host.localScale = new Vector3(1.15f, 1.15f, 1f);
            Stand(host, DinnerParty.Middle, DinnerParty.Floor + 0.35f, 0.1f);
            Further(host);
        }

        private void Bell()
        {
            GameObject from = Hub.ShellScouts.Bell;
            Transform rings = from != null ? from.transform.Find("Bell") : null;
            tk2dSprite post = from != null ? from.GetComponent<tk2dSprite>() : null, cup = rings != null ? rings.GetComponent<tk2dSprite>() : null;
            if (post == null || cup == null) { Warn("no bell to ring"); return; }
            tk2dSpriteAnimator stand = Figure("BorrowedLight Dinner Bell Stand", post, from.GetComponent<tk2dSpriteAnimator>(), out Transform foot);
            stand.Play("Bell_stand");
            bell = Figure("BorrowedLight Dinner Bell", cup, rings.GetComponent<tk2dSpriteAnimator>(), out Transform top);
            bell.Play("Bell_idle");
            top.SetParent(foot, false);
            top.localPosition = rings.localPosition;
            // Between the throne and the Retainer next to it, clear of the tables. Its foot is 2.17 under its middle, as drawn.
            foot.position = new Vector3(DinnerParty.Middle + 2.4f, DinnerParty.Floor - 0.03f + 2.17f, 0.19f);
            Further(foot);
        }

        /// <summary>A picture that moves, and nothing else, after one that does more.</summary>
        private tk2dSpriteAnimator Figure(string name, tk2dSprite like, tk2dSpriteAnimator moves, out Transform t)
        {
            var go = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            t = go.transform;
            var sprite = go.AddComponent<tk2dSprite>();
            sprite.SetSprite(like.Collection, like.spriteId);
            var a = go.AddComponent<tk2dSpriteAnimator>();
            a.Library = moves.Library;
            return a;
        }

        private static void Stand(Transform t, float x, float floor, float z)
        {
            t.position = new Vector3(x, floor + 1f, z);
            Renderer r = t.GetComponent<Renderer>();
            if (r != null) t.position += Vector3.up * (floor - r.bounds.min.y);
        }

        // ---------------------------------------------------------------- the evening

        private static HeroController Knight => HeroController.instance;

        private IEnumerator Evening()
        {
            // Carried up, if the door wasn't there in time.
            while (Knight == null || Knight.cState.transitioning || !Knight.isHeroInPosition) yield return null;
            if (Knight.transform.position.y < DinnerParty.Low - 12f)
            {
                Warn($"the Knight came in at ({Knight.transform.position.x:0}, {Knight.transform.position.y:0}); carried up to the hall");
                Knight.transform.position = new Vector3(22f, DinnerParty.Low + 1.5f, Knight.transform.position.z);
            }
            while (!(Knight.transform.position.y > DinnerParty.Floor && Knight.transform.position.x > 48.5f && Knight.transform.position.x < 72.5f && Knight.cState.onGround)) yield return null;

            Walls(true);
            int start = Mathf.Clamp(GS.DinnerStart, 1, 4);
            yield return new WaitForSeconds(0.4f);
            if (start <= 1) { yield return Call("starters"); yield return Serve(GS.DinnerStarters); }
            if (start <= 2) { yield return Call("the main"); yield return Serve(GS.DinnerMain); }
            if (start <= 3) { yield return Call("dessert"); yield return Dessert(); }
            else if (host != null) host.gameObject.SetActive(false);
            Log("the table is cleared");
            yield return new WaitForSeconds(1f);
            Walls(false);
            yield return Forward();
            yield return Crown();
        }

        /// <summary>The bell is rung, and the Retainers bow.</summary>
        private IEnumerator Call(string what)
        {
            Log($"the host rings for {what}");
            hostLooks?.Play("Attack Prepare");
            yield return new WaitForSeconds(0.25f);
            Ring();
            yield return new WaitForSeconds(0.15f);
            Bow();
            yield return new WaitForSeconds(0.5f);
            if (hostLooks != null) hostLooks.Play("Idle");
            yield return new WaitForSeconds(0.5f);
        }

        private void Ring()
        {
            MidnightSnack.Ring(1f);
            if (bell != null && (prize == null || !prize.Loose)) { bell.Play("Bell_ring L"); StartCoroutine(Settle()); }
        }

        private IEnumerator Settle()
        {
            yield return new WaitForSeconds(2.4f);
            if (bell != null && (prize == null || !prize.Loose)) bell.Play("Bell_idle");
        }

        /// <summary>The Knight stays at the table: a wall at each edge of the dais, flush with it (0.11.31, user).</summary>
        private void Walls(bool up)
        {
            foreach (GameObject w in walls) if (w != null) Destroy(w);
            walls.Clear();
            if (!up) return;
            foreach (float x in new[] { DinnerParty.DaisLeft - 0.5f, DinnerParty.DaisRight + 0.5f })
            {
                var w = new GameObject("BorrowedLight Dinner Wall") { layer = 8 };
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(w, scene);
                w.transform.position = new Vector3(x, DinnerParty.Floor + 9f, 0f);
                w.AddComponent<BoxCollider2D>().size = new Vector2(1f, 22f);
                walls.Add(w);
            }
        }

        // ---- The guests ----

        private sealed class Guest
        {
            public string Name;
            public GameObject Body;
            public HealthManager Health;
            public bool Arrived;   // not gone just because they aren't in yet
            public bool Gone => Body == null || Health == null || Arrived && (!Body.activeInHierarchy || Health.GetIsDead() || Body.transform.position.y < DinnerParty.Low - 6f);
        }

        /// <summary>One course: everybody in it comes in, from the left and the right by turns, and it's over when they are.</summary>
        private IEnumerator Serve(string list)
        {
            var guests = new List<Guest>();
            string[] names = (list ?? "").Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                Guest g = Invite(names[i]);
                if (g == null) continue;
                guests.Add(g);
                StartCoroutine(WalkIn(g, i % 2 == 0, i / 2 * 0.9f));
            }
            Log($"served: {string.Join(", ", guests.Select(g => g.Name).ToArray())}");
            float since = Time.time;
            yield return new WaitForSeconds(0.5f);
            while (guests.Any(g => !g.Gone)) yield return null;
            Log($"finished in {Time.time - since:0.0} s");
            yield return new WaitForSeconds(1.4f);
        }

        private Guest Invite(string name)
        {
            GameObject from = CellJobbers.Template(name);
            if (from == null) { Warn($"\"{name}\" isn't on the list"); return null; }
            GameObject go = Instantiate(from);
            go.name = $"BorrowedLight Guest ({name})";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            HealthManager h = go.GetComponent<HealthManager>();
            if (h != null) { h.SetGeoSmall(0); h.SetGeoMedium(0); h.SetGeoLarge(0); }   // the course can be tried every descent
            return new Guest { Name = name, Body = go, Health = h };
        }

        /// <summary>Its own mind waits until it's in its place: until then it's walked there.</summary>
        private sealed class Manners
        {
            private readonly List<Behaviour> minds;
            private readonly Rigidbody2D body;
            private readonly bool kinematic;
            public Manners(GameObject go)
            {
                minds = go.GetComponentsInChildren<Behaviour>(true).Where(b => (b is PlayMakerFSM || b is Walker) && b.enabled).ToList();
                foreach (Behaviour b in minds) b.enabled = false;
                body = go.GetComponent<Rigidbody2D>();
                if (body != null) { kinematic = body.isKinematic; body.isKinematic = true; }
            }
            public void Dropped()
            {
                if (body != null) { body.isKinematic = kinematic; body.velocity = Vector2.zero; }
                foreach (Behaviour b in minds) if (b != null) b.enabled = true;
            }
        }

        private static void Face(Transform t, bool right)
        {
            Vector3 s = t.localScale;   // drawn looking to the left
            t.localScale = new Vector3(Mathf.Abs(s.x) * (right ? -1f : 1f), s.y, s.z);
        }

        private static void Ground(GameObject go, float floor)
        {
            Collider2D c = go.GetComponent<Collider2D>();
            if (c == null) return;
            Physics2D.SyncTransforms();
            go.transform.position += Vector3.up * (floor + 0.02f - c.bounds.min.y);
        }

        /// <summary>The view's two sides, at the depth everybody stands at.</summary>
        private static (float left, float right) View()
        {
            Camera c = GameCameras.instance != null ? GameCameras.instance.mainCamera : null;
            if (c == null) return (45.5f, 75.5f);
            float deep = -c.transform.position.z;
            return (c.ViewportToWorldPoint(new Vector3(0f, 0.5f, deep)).x, c.ViewportToWorldPoint(new Vector3(1f, 0.5f, deep)).x);
        }

        /// <summary>
        /// In from one side. Where that end of the dais is out of view, from there. Where it isn't (0.11.31: the Knight can stand at
        /// the edge now), from further off, along the hall's floor and up on to the dais in a hop: nobody appears out of the air.
        /// </summary>
        private IEnumerator WalkIn(Guest g, bool left, float wait, string clip = "Walk", float speed = 3.2f, Action<Guest> seated = null)
        {
            yield return new WaitForSeconds(wait);
            var manners = new Manners(g.Body);
            float edge = left ? DinnerParty.DaisLeft : DinnerParty.DaisRight, into = left ? 1f : -1f;
            var view = View();
            bool hidden = left ? view.left > edge + 1.6f : view.right < edge - 1.6f;
            float from = hidden ? edge - into * 0.8f : left ? Mathf.Clamp(view.left - 2f, 19f, 40f) : Mathf.Clamp(view.right + 2f, 80f, 94f);
            Transform t = g.Body.transform;
            t.position = new Vector3(from, DinnerParty.Floor + 1.5f, t.position.z);
            Face(t, left);
            g.Body.SetActive(true);
            g.Arrived = true;
            Ground(g.Body, DinnerParty.Floor);
            float over = t.position.y - DinnerParty.Floor;   // its middle, over whatever floor it's on
            g.Body.GetComponent<tk2dSpriteAnimator>()?.Play(clip);
            if (!hidden)
            {
                float low = DinnerParty.Low + over, high = DinnerParty.Floor + over, foot = edge - into * 1.5f, top = edge + into * 1.5f, z = t.position.z;
                t.position = new Vector3(from, low, z);
                while (!g.Gone && Mathf.Abs(t.position.x - foot) > 0.05f)
                {
                    t.position = new Vector3(Mathf.MoveTowards(t.position.x, foot, Mathf.Max(speed, 6.5f) * Time.deltaTime), low, z);
                    yield return null;
                }
                const float hop = 0.5f;
                for (float s = 0f; s < hop && !g.Gone; s += Time.deltaTime)
                {
                    float k = s / hop;
                    t.position = new Vector3(Mathf.Lerp(foot, top, k), Mathf.Lerp(low, high, k) + 2.6f * Mathf.Sin(k * Mathf.PI), z);
                    yield return null;
                }
                if (!g.Gone) t.position = new Vector3(top, high, z);
            }
            float to = left ? 47.6f : 72.4f;
            while (!g.Gone && Mathf.Abs(t.position.x - to) > 0.05f)
            {
                Vector3 p = t.position;
                t.position = new Vector3(Mathf.MoveTowards(p.x, to, speed * Time.deltaTime), p.y, p.z);
                yield return null;
            }
            if (g.Gone) yield break;
            manners.Dropped();
            seated?.Invoke(g);
        }

        // ---- One more, in the middle of dessert (0.11.31, user) ----

        private Guest guard;

        /// <summary>
        /// A Kingsmould's armour flies apart into twelve pieces, all at one depth. Where two came to rest over each other, the game
        /// couldn't settle which to draw on top, and they flickered (0.11.35, user). Each gets a depth of its own, a hair behind the last.
        /// </summary>
        private IEnumerator Remains(Guest g)
        {
            while (!g.Gone) yield return null;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                List<SpriteRenderer> pieces = Armour();
                if (pieces.Count > 0)
                {
                    for (int i = 0; i < pieces.Count; i++) pieces[i].transform.position += Vector3.forward * (0.0015f * i);
                    Log($"its armour lies in {pieces.Count} pieces, each at a depth of its own (from {pieces[0].transform.position.z:0.0000})");
                    yield break;
                }
                yield return null;
            }
        }

        /// <summary>He stops to ring, which is a moment to strike him in. The Retainers answer, and a Kingsmould comes from the right.</summary>
        private IEnumerator Order(Guest him, PlayMakerFSM mind, tk2dSpriteAnimator looks)
        {
            Log($"the host rings for a {GS.DinnerGuard} ({him.Health.hp} health left)");
            bool again = mind.Fsm.RestartOnEnable;
            mind.Fsm.RestartOnEnable = false;
            mind.enabled = false;
            Walker legs = him.Body.GetComponent<Walker>();
            bool walked = legs != null && legs.enabled;
            if (walked) legs.enabled = false;
            Rigidbody2D body = him.Body.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = new Vector2(0f, body.velocity.y);
            looks?.Play("Attack Prepare");
            yield return new WaitForSeconds(0.25f);
            Ring();
            yield return new WaitForSeconds(0.15f);
            Bow();
            guard = Invite(GS.DinnerGuard);
            if (guard != null)
            {
                if (guard.Health != null) guard.Health.hp = Mathf.Max(1, GS.DinnerGuardHealth);
                StartCoroutine(WalkIn(guard, false, 0.5f, "Run", 8f, g => StartCoroutine(Rouse(g))));
                StartCoroutine(Remains(guard));
            }
            yield return new WaitForSeconds(0.7f);
            if (him.Gone) yield break;
            looks?.Play("Idle");
            if (walked) legs.enabled = true;
            mind.enabled = true;
            mind.Fsm.RestartOnEnable = again;
        }

        /// <summary>In the palace they sit as empty armour until somebody is near. This one has come on his own feet.</summary>
        private static IEnumerator Rouse(Guest g)
        {
            PlayMakerFSM mind = g.Body != null ? g.Body.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Guard") : null;
            if (mind == null) yield break;
            for (float t = 0f; t < 0.5f && !g.Gone && mind.ActiveStateName != "Rest"; t += Time.deltaTime) yield return null;
            if (g.Gone) yield break;
            if (g.Health != null) g.Health.IsInvincible = false;
            if (mind.ActiveStateName == "Rest" || mind.ActiveStateName == "Init") mind.SetState("Idle");
            Log($"the {g.Name} is at the table ({g.Health?.hp ?? 0} health)");
        }

        /// <summary>He leaps from the back of the room, and comes down in the front of it.</summary>
        private IEnumerator Dessert()
        {
            Guest him = Invite("Gorgeous Husk");
            if (him == null) yield break;
            if (host != null)
            {
                hostLooks.Play("Attack Prepare");
                yield return new WaitForSeconds(0.4f);
                hostLooks.Play("Attack Air");
                back.RemoveAll(b => b.T == host);
                Vector3 from = host.position;
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    host.position = from + Vector3.up * 16f * (t / 0.45f);
                    yield return null;
                }
                host.gameObject.SetActive(false);
            }
            yield return new WaitForSeconds(0.5f);
            float away = Knight.transform.position.x > DinnerParty.Middle ? 53f : 68f;   // never on the Knight's head
            var manners = new Manners(him.Body);
            him.Body.transform.position = new Vector3(away, DinnerParty.Floor + 1.5f, him.Body.transform.position.z);
            Face(him.Body.transform, Knight.transform.position.x > away);
            him.Body.SetActive(true);
            him.Arrived = true;
            Ground(him.Body, DinnerParty.Floor);
            tk2dSpriteAnimator looks = him.Body.GetComponent<tk2dSpriteAnimator>();
            looks?.Play("Attack Air");
            Vector3 down = him.Body.transform.position;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                him.Body.transform.position = down + Vector3.up * 15f * (1f - t / 0.35f);
                yield return null;
            }
            him.Body.transform.position = down;
            looks?.Play("Attack Land");
            Slam(down.x);
            yield return new WaitForSeconds(0.45f);
            manners.Dropped();
            Log($"the host himself ({him.Health?.hp ?? 0} health)");
            float since = Time.time;
            PlayMakerFSM mind = him.Body.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Attack");
            if (mind == null) Warn("the host's own machine wasn't found; his landings do nothing");
            // Two leaps (0.11.31, user): his own, and a short one that looks the same until he's in the air. Never more than three alike.
            FsmFloat lift = mind?.FsmStates.FirstOrDefault(x => x.Name == "Dash")?.Actions.OfType<HutongGames.PlayMaker.Actions.SetVelocity2d>().FirstOrDefault()?.y;
            float full = lift != null ? lift.Value : 15f;
            if (lift == null) Warn("the host's leap wasn't found; it's always the same");
            int alike = 0, shorts = 0, all = him.Health != null ? him.Health.hp : 0;
            bool onFloor = false, readying = false, brief = false, ordered = string.IsNullOrEmpty(GS.DinnerGuard);
            while (!him.Gone)
            {
                string doing = mind != null ? mind.ActiveStateName : null;
                bool landed = doing == "Attack Recover", ready = doing == "Prepare Charge";
                if (landed && !onFloor) Slam(him.Body.transform.position.x);
                if (ready && !readying && lift != null)
                {
                    bool next = Random.value < GS.DinnerShortLeaps;
                    if (next == brief && alike >= 3 && GS.DinnerShortLeaps > 0f && GS.DinnerShortLeaps < 1f) next = !next;
                    alike = next == brief ? alike + 1 : 1;
                    brief = next;
                    if (brief) shorts++;
                    lift.Value = brief ? Mathf.Clamp(GS.DinnerShortLeap, 3f, full) : full;
                }
                onFloor = landed;
                readying = ready;
                if (!ordered && him.Health != null && him.Health.hp <= all * GS.DinnerGuardAt && (doing == "Idle" || doing == "Return to idle" || doing == "Movestart"))
                {
                    ordered = true;
                    yield return Order(him, mind, looks);
                }
                yield return null;
            }
            Log($"the host is beaten ({Time.time - since:0.0} s); {slams} landings, {staggers} of them felt; {shorts} short leaps");
            if (guard != null && !guard.Gone) Log($"the {guard.Name} is still at the table");
            while (guard != null && !guard.Gone) yield return null;
            yield return new WaitForSeconds(0.8f);
        }

        // ---- His weight (0.11.30, user: "He is quite large, so every jump of his should stagger the knight a bit") ----

        private int slams, staggers;

        /// <summary>He comes down. Whoever has their feet on the floor feels it; in the air, or in the middle of a dash, they don't.</summary>
        private void Slam(float x)
        {
            slams++;
            StormCourse.Shake("AverageShake");
            HeroController hero = Knight;
            if (hero == null) return;
            // The dust and the thud of the Knight's own hard landing, for somebody his size.
            if (hero.hardLandingEffectPrefab != null)
            {
                const float size = 1.9f;
                GameObject dust = Instantiate(hero.hardLandingEffectPrefab, new Vector3(x, DinnerParty.Floor + 1.3f * size, 0f), Quaternion.identity);
                dust.transform.localScale *= size;
                Destroy(dust, 3f);
            }
            AudioSource thud = hero.GetComponent<HeroAudioController>()?.hardLanding;
            if (thud != null) Sfx.PlayPitched(thud.clip, 1f, 0.7f);
            StartCoroutine(Stagger(hero));
        }

        private static readonly System.Reflection.MethodInfo HardLanding =
            typeof(HeroController).GetMethod("DoHardLanding", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        private static readonly System.Reflection.FieldInfo HardLandingTimer =
            typeof(HeroController).GetField("hardLandingTimer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        /// <summary>The game's own stagger, that of a hard landing, cut short. It costs no health, and a Focus is broken by it.</summary>
        private IEnumerator Stagger(HeroController hero)
        {
            float held = Mathf.Clamp(GS.DinnerStagger, 0f, hero.HARD_LANDING_TIME);
            if (held <= 0f || !hero.cState.onGround || hero.cState.dashing || hero.cState.recoiling || hero.cState.dead || hero.cState.invulnerable) yield break;
            if (hero.cState.focusing && hero.spellControl != null)
            {
                hero.spellControl.SendEvent("FSM CANCEL");
                for (float t = 0f; t < 0.2f && hero.controlReqlinquished; t += Time.deltaTime) yield return null;
            }
            if (hero.controlReqlinquished || !hero.acceptingInput || !hero.cState.onGround || hero.hero_state == GlobalEnums.ActorStates.hard_landing) yield break;
            if (HardLanding == null || HardLandingTimer == null) yield break;
            HardLanding.Invoke(hero, null);
            HardLandingTimer.SetValue(hero, hero.HARD_LANDING_TIME - held);
            staggers++;
        }

        // ---- The throne ----

        private IEnumerator Forward()
        {
            float over = Mathf.Max(0.1f, GS.DinnerThroneComes);
            for (float t = 0f; t < over; t += Time.deltaTime)
            {
                float far = 1f - Mathf.SmoothStep(0f, 1f, t / over);
                foreach (Backdrop b in back) b.Put(far);
                yield return null;
            }
            foreach (Backdrop b in back) b.Put(0f);
            Bow(0.9f);
            Log("the throne is free");
        }

        private bool Seated => seat != null && PlayerData.instance.atBench && Mathf.Abs(Knight.transform.position.x - seat.transform.position.x) < 2f;

        /// <summary>
        /// The bell is the Knight's, by either way: off its stand and picked up (0.11.30, user), or from the throne, which brings
        /// everything with it. The staff bow to them either way.
        /// </summary>
        private IEnumerator Crown()
        {
            if (seat != null) { seat.SetActive(true); StartCoroutine(Seat()); }
            if (bell != null) prize = DinnerBell.Free(bell);
            if (seat == null && prize == null) Warn("neither a throne nor a bell; the favor is given as it is");
            while (!Seated && (prize == null || !prize.Taken) && (seat != null || prize != null)) yield return null;

            if (prize != null && prize.Taken)
            {
                Log("the bell is picked up");
                yield return prize.PickUp(() => Card(1.2f));
                ChallengeRun.Finish("Left", true);
            }
            else
            {
                // Lying on the floor it isn't rung (0.11.32, user): nobody's at its cord.
                bool hung = prize == null || !prize.Loose;
                Log($"the throne is taken, and the bell with it ({(hung ? "on its stand" : "off its stand: not rung")})");
                prize?.Close();
                Settled();
                yield return new WaitForSeconds(0.7f);
                if (hung) Ring();
                yield return Card(1.2f);
                prize?.Gone();
                ChallengeRun.Finish("Left", true);
                yield return new WaitForSeconds(0.25f);
                Bow(3f);
                yield return new WaitForSeconds(0.5f);
                GameManager.instance.StartCoroutine(DinnerParty.Wake());
                yield break;
            }

            // With the bell in hand there are two ways home: the hole in the floor, or the throne.
            while (seat != null && !Seated) yield return null;
            if (seat == null) yield break;
            Settled();
            yield return new WaitForSeconds(0.6f);
            Bow(3f);
            yield return new WaitForSeconds(0.9f);
            GameManager.instance.StartCoroutine(DinnerParty.Wake());
        }

        /// <summary>There's no getting up again: the seat's own machine is stopped, with the Knight on it.</summary>
        private void Settled()
        {
            PlayMakerFSM sitting = seat != null ? seat.GetComponent<PlayMakerFSM>() : null;
            if (sitting == null) return;
            sitting.Fsm.RestartOnEnable = false;
            sitting.enabled = false;
        }

        /// <summary>The seat made ready (0.11.31, user): "Claim" over it in place of "Sit", and no Hollow Knight's theme for sitting a while.</summary>
        private IEnumerator Seat()
        {
            PlayMakerFSM sit = seat.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Sit");
            if (sit == null) { Warn("the throne has no machine"); yield break; }
            FsmBool played = sit.FsmVariables.FindFsmBool("Music Played");
            if (played != null) played.Value = true;
            if (hard || string.IsNullOrEmpty(GS.DinnerPrompt)) yield break;   // in the hard course it's a seat, and no more
            FsmGameObject arrow = sit.FsmVariables.FindFsmGameObject("Prompt");
            for (float t = 0f; t < 2f && arrow != null && arrow.Value == null; t += Time.deltaTime) yield return null;
            if (arrow == null || !PromptArrow.Reword(arrow.Value, GS.DinnerPrompt)) Warn("the throne's prompt keeps its own word");
        }

        private IEnumerator Card(float bow)
        {
            Deity d = DeityTable.Get(BorrowedLightMod.LS.Deity);
            return Card(bow, d.LeftName, d.LeftFavor, MidnightSnackHud.Icon ?? ShieldAura.Soft());
        }

        private IEnumerator Card(float bow, string title, string words, Sprite icon)
        {
            yield return new WaitForSeconds(0.15f);
            Bow(bow);
            yield return new WaitForSeconds(1.3f);
            bool read = false;
            MindRoom.Card(title, words, icon, MindRoom.Framed(icon), () => read = true);
            while (!read) yield return null;
        }
    }
}
