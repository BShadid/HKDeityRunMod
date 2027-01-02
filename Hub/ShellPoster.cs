using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// 0.9.283 (Shell in a Cell, piece 4): the poster. Bretta's poster of the Knight ("Room_Bretta",
    /// "Bedroom Items/Poster", sprite <c>bretta_0004_poster_02</c>) is the trophy of a Plancha knockout:
    /// a big item card right after the fight (once per save, <c>LS.ShellCellPoster</c>), and from then on a
    /// copy hangs in Dirtmouth, on Bretta's house beside her door, and in the Market Plaza, near the way
    /// in from Dirtmouth. Both can be read (Inspect). Each spot is "x lift z" in settings: x in the room,
    /// the poster's middle this far above the floor found below it, and its depth (behind the Knight,
    /// in front of the wall it hangs on).
    /// </summary>
    internal static class ShellPoster
    {
        private const string Scene = "Room_Bretta", Path = "Bedroom Items/Poster";
        private static GameObject template;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (Scene, Path) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded == null || !preloaded.TryGetValue(Scene, out var objs) || !objs.TryGetValue(Path, out GameObject p) || p == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Poster: {Scene}/{Path} didn't load; no Shell in a Cell poster");
                return;
            }
            UnityEngine.Object.DontDestroyOnLoad(p);
            p.SetActive(false);
            template = p;
            SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
            BorrowedLightMod.Instance.Scout($"Poster: kept {Scene}/{Path}: sprite {sr?.sprite?.name ?? "none"}, {sr?.sprite?.bounds.size.x:0.00}x{sr?.sprite?.bounds.size.y:0.00}");
        }

        internal static Sprite Picture => template != null ? template.GetComponent<SpriteRenderer>()?.sprite : null;

        private static bool Owned
        {
            get
            {
                LocalSettings ls = BorrowedLightMod.LS;
                return ls != null && ls.IsBorrowedLight && BorrowedLightMod.GS.ShellPoster && (ls.ShellCellPoster || BorrowedLightMod.GS.TestShellPoster);
            }
        }

        /// <summary>The card after a knockout: the first time in this save only. Calls <paramref name="done"/> when it's closed (or at once).</summary>
        internal static void Give(Action done)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !BorrowedLightMod.GS.ShellPoster || ls.ShellCellPoster)
            {
                BorrowedLightMod.Instance.Log($"Poster: no card ({(ls != null && ls.ShellCellPoster ? "this save has it already" : "ShellPoster is off")})");
                done?.Invoke();
                return;
            }
            ls.ShellCellPoster = true;
            Sprite pic = Picture;
            BorrowedLightMod.Instance.Log($"Poster: given (sprite {pic?.name ?? "missing"}); it hangs in Dirtmouth and the Market Plaza from now on");
            if (pic == null) { done?.Invoke(); return; }
            try
            {
                GlobalSettings gs = BorrowedLightMod.GS;
                var ui = new ItemChanger.UIDefs.BigUIDef
                {
                    name = new ItemChanger.BoxedString(gs.ShellPosterName),
                    shopDesc = new ItemChanger.BoxedString(""),
                    sprite = new Blessings.HeldSprite { Held = pic },
                    bigSprite = new Blessings.HeldSprite { Held = pic },
                    take = new ItemChanger.BoxedString(gs.ShellPosterTake),
                    descOne = new ItemChanger.BoxedString(gs.ShellPosterDescOne),
                    descTwo = new ItemChanger.BoxedString(gs.ShellPosterDescTwo),
                };
                foreach (System.Reflection.FieldInfo f in ui.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
                    if (f.FieldType == typeof(ItemChanger.IString) && f.GetValue(ui) == null) f.SetValue(ui, new ItemChanger.BoxedString(""));
                Safety.ControlRestore.Holding = true;
                Action pause = Safety.ControlRestore.NoPause();
                ui.SendMessage(ItemChanger.MessageType.Big, () => { Safety.ControlRestore.Holding = false; pause(); done?.Invoke(); });
            }
            catch (Exception e)
            {
                Safety.ControlRestore.Holding = false;
                BorrowedLightMod.Instance.LogWarn($"Poster: couldn't show its card: {e.Message}");
                done?.Invoke();
            }
        }

        /// <summary>Hangs a copy in Dirtmouth or the plaza, if this save has the poster.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (scene != LoopChain.HubScene && scene != Market.Plaza) return;
            if (!Owned || template == null) return;
            GameManager.instance.StartCoroutine(Hang(scene));
        }

        private static IEnumerator Hang(string scene)
        {
            yield return new WaitForSeconds(0.3f);
            if (GameManager.instance.sceneName != scene) yield break;
            bool town = scene == LoopChain.HubScene;
            string spot = town ? BorrowedLightMod.GS.ShellPosterTownSpot : BorrowedLightMod.GS.ShellPosterPlazaSpot;
            float[] v = Parse(spot);
            if (v == null) { BorrowedLightMod.Instance.LogWarn($"Poster: the spot \"{spot}\" isn't \"x lift z\"; not hung in {scene}"); yield break; }
            float x = v[0], lift = v[1], z = v[2];

            // Where to look down for the floor from: above the bench in Dirtmouth (as the plaza sign does),
            // above the way in from Dirtmouth in the plaza (its upper floors are left alone).
            float from;
            if (town)
            {
                GameObject bench = GameObject.Find("RestBench");
                from = (bench != null ? bench.transform.position.y : 10.7f) + 5f;
            }
            else
            {
                TransitionPoint entry = UnityEngine.Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => t.gameObject.name == Market.Entrance);
                from = (entry != null ? entry.transform.position.y : 4f) + 6f;
            }
            float? floor = FigureBuilder.FloorBelow(new Vector2(x, from), 20f);

            var holder = new GameObject("BorrowedLight Poster holder");
            holder.SetActive(false);
            GameObject copy = UnityEngine.Object.Instantiate(template, holder.transform);
            copy.name = "BorrowedLight Shell Poster";
            foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
            foreach (Collider2D c in copy.GetComponentsInChildren<Collider2D>(true)) UnityEngine.Object.DestroyImmediate(c);
            copy.transform.SetParent(null, false);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            UnityEngine.Object.Destroy(holder);
            float scale = town ? BorrowedLightMod.GS.ShellPosterTownScale : BorrowedLightMod.GS.ShellPosterPlazaScale;
            copy.transform.localScale = new Vector3(scale, scale, 1f);
            copy.transform.rotation = Quaternion.identity;
            float y = (floor ?? from - 5f) + lift;
            copy.transform.position = new Vector3(x, y, z);
            copy.SetActive(true);
            SpriteRenderer sr = copy.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;

            UnityEngine.Bounds b = sr != null ? sr.bounds : new UnityEngine.Bounds(copy.transform.position, Vector3.one * 2f);
            var read = copy.AddComponent<Inspectable>();
            read.Name = "the Shell in a Cell poster";
            read.Range = Mathf.Max(1.2f, b.extents.x + 0.6f);
            read.ArrowAt = new Vector3(b.center.x, b.max.y + 0.9f, -2.5f);
            read.Text = () => BorrowedLightMod.GS.ShellPosterInspect;
            BorrowedLightMod.Instance.Log($"Poster: hung in {scene} at {x:0.0}, {y:0.0} (floor {(floor.HasValue ? floor.Value.ToString("0.00") : "not found; a guess")}, lift {lift:0.0}), depth {z:0.00}, scale {scale:0.00}, {b.size.x:0.0}x{b.size.y:0.0}");
        }

        private static float[] Parse(string s)
        {
            try
            {
                float[] v = (s ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
                return v.Length >= 3 ? v : null;
            }
            catch (Exception) { return null; }
        }
    }
}
