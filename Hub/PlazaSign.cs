using System;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// A sign right of the well (0.9.95), pointing on toward Jiji's old door, which leads to the
    /// market plaza: nothing else in Dirtmouth points players there. It's one of the town's own
    /// signs, copied (the first object in the room named for a sign with a picture; every such one
    /// is logged the first time, so a better one can be chosen), stood on the street a few steps
    /// right of the well and turned to face the door.
    /// </summary>
    internal static class PlazaSign
    {
        private static bool scouted;
        private const string TroupeSign = "Grimm_town_signs_0000_2";

        public static void OnTown()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || !BorrowedLightMod.GS.PlazaSign) return;
            GameManager.instance.StartCoroutine(Place());
        }

        /// <summary>
        /// (0.9.229) After the first descent the sign twinkles like a lore tablet (a City of Tears
        /// tablet's sparkles, copied onto it, 0.9.230) and can be read: an Inspect prompt, and a
        /// box saying where the plaza is.
        /// </summary>
        private static void Readable(GameObject sign, float dir)
        {
            Renderer r = sign.GetComponent<Renderer>() ?? sign.GetComponentInChildren<Renderer>();
            Bounds b = r != null ? r.bounds : new Bounds(sign.transform.position, Vector3.one * 2f);
            string twinkle = "none (0.9.232: the twinkle's source is still to be chosen)";
            if (PromptArrow.Twinkle != null)
            {
                // 0.9.230: a City of Tears tablet's sparkles, always on (the tablet itself lights them as the Knight nears).
                GameObject g = UnityEngine.Object.Instantiate(PromptArrow.Twinkle);
                g.name = "BorrowedLight Plaza Sign Twinkle";
                g.transform.position = new Vector3(b.center.x, b.center.y, sign.transform.position.z - 0.2f);
                g.transform.SetParent(sign.transform, true);
                g.SetActive(true);
                foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.loop = true;
                    ps.Clear();
                    ps.Play();
                }
                twinkle = PromptArrow.Twinkle.name;
            }
            var read = sign.AddComponent<Inspectable>();
            read.Name = "the plaza sign";
            read.Range = Mathf.Max(1.2f, b.extents.x + 0.6f);
            read.ArrowAt = new Vector3(b.center.x, b.max.y + 0.9f, -2.5f);
            string side = dir > 0 ? "right" : "left";
            read.Text = () => $"MARKET PLAZA<page>The plaza lies to the {side}, through the door ahead.";
            BorrowedLightMod.Instance.Log($"Plaza sign: readable now; twinkle {twinkle}; the Inspect arrow {(PromptArrow.Prefab != null ? "ready" : "missing")}");
        }

        private static Color ParseTint(string s)
        {
            try
            {
                float[] v = (s ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(float.Parse).ToArray();
                if (v.Length >= 3) return new Color(v[0], v[1], v[2], 1f);
            }
            catch (Exception) { }
            return Color.white;
        }

        private static System.Collections.IEnumerator Place()
        {
            yield return new WaitForSeconds(0.3f);
            if (GameManager.instance.sceneName != LoopChain.HubScene) yield break;
            try
            {
                TransitionPoint well = UnityEngine.Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => t.gameObject.name == LoopChain.HubReturnGate);
                TransitionPoint door = UnityEngine.Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => t.gameObject.name == "door_jiji");
                if (well == null || door == null) { BorrowedLightMod.Instance.LogWarn($"Plaza sign: no {(well == null ? "well" : "door_jiji")} found"); yield break; }

                // Switched-off ones too (0.9.133): before the Troupe comes to town its signs are in the
                // room but off, and the first sign found then was Sly's.
                var signs = UnityEngine.Object.FindObjectsOfType<Renderer>(true)
                    .Where(r => r != null && r.gameObject.scene.name == LoopChain.HubScene && r.gameObject.name.IndexOf("sign", StringComparison.OrdinalIgnoreCase) >= 0
                        && (r is SpriteRenderer || r.GetComponent<tk2dSprite>() != null) && !r.gameObject.name.StartsWith("BorrowedLight"))
                    .ToList();
                if (!scouted)
                {
                    scouted = true;
                    BorrowedLightMod.Instance.Log($"Plaza sign: signs in Dirtmouth: {(signs.Count == 0 ? "none" : string.Join(", ", signs.Select(s => $"{s.gameObject.name}{(s.gameObject.activeInHierarchy ? "" : " (off)")} at ({s.transform.position.x:0.0}, {s.transform.position.y:0.0}), {s.bounds.size.x:0.0}x{s.bounds.size.y:0.0}")))}");
                }
                // Always the Troupe's sign, flipped and tinted (0.9.133), whether the Troupe is in town or not.
                string want = string.IsNullOrEmpty(BorrowedLightMod.GS.PlazaSignObject) ? TroupeSign : BorrowedLightMod.GS.PlazaSignObject;
                Renderer source = signs.FirstOrDefault(s => s.gameObject.name.Equals(want, StringComparison.OrdinalIgnoreCase));
                if (source == null)
                {
                    source = signs.FirstOrDefault();
                    BorrowedLightMod.Instance.LogWarn($"Plaza sign: no {want} in Dirtmouth, on or off; {source?.gameObject.name ?? "nothing"} stands in");
                }
                if (source == null) { BorrowedLightMod.Instance.LogWarn("Plaza sign: Dirtmouth has no sign to copy"); yield break; }

                float dir = Mathf.Sign(door.transform.position.x - well.transform.position.x);
                float x = well.transform.position.x + dir * BorrowedLightMod.GS.PlazaSignFromWell;
                GameObject bench = GameObject.Find("RestBench");
                float? street = FigureBuilder.FloorBelow(new Vector2(x, (bench != null ? bench.transform.position.y : well.transform.position.y) + 4f), 14f);

                // Made inside a switched-off holder and stripped of everything but its pictures before
                // it's switched on: the Troupe's sign carries whatever keeps it off until they come.
                var holder = new GameObject("BorrowedLight Plaza Sign holder");
                holder.SetActive(false);
                GameObject copy = UnityEngine.Object.Instantiate(source.gameObject, holder.transform);
                copy.name = "BorrowedLight Plaza Sign";
                foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true))
                    if (!(mb is tk2dBaseSprite) && !(mb is tk2dSpriteAnimator)) UnityEngine.Object.DestroyImmediate(mb);
                foreach (Collider2D c in copy.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
                copy.transform.SetParent(null, true);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                UnityEngine.Object.Destroy(holder);
                copy.SetActive(true);
                Renderer own = copy.GetComponent<Renderer>();
                if (own != null) own.enabled = true;   // its picture, in case it was kept off rather than its object
                Vector3 s = copy.transform.localScale;
                // Pointing toward the door: flipped if the original points the other way.
                float facing = BorrowedLightMod.GS.PlazaSignPointsRight ? 1f : -1f;
                copy.transform.localScale = new Vector3(Mathf.Abs(s.x) * dir * facing, s.y, s.z);
                copy.transform.position = new Vector3(x, street ?? well.transform.position.y, source.transform.position.z);
                Renderer r = copy.GetComponent<Renderer>();
                if (street.HasValue && r != null) copy.transform.position += new Vector3(0f, street.Value - r.bounds.min.y, 0f);
                // Not the Troupe's red (0.9.96): a tint over the sign's own picture, toward the
                // town's pale blue. A tint only multiplies, so the red becomes a cool lilac-grey,
                // not a new hue (PlazaSignTint, r g b).
                Color tint = ParseTint(BorrowedLightMod.GS.PlazaSignTint);
                foreach (SpriteRenderer sr in copy.GetComponentsInChildren<SpriteRenderer>(true)) sr.color = sr.color * tint;
                foreach (tk2dSprite ts in copy.GetComponentsInChildren<tk2dSprite>(true)) ts.color = ts.color * tint;
                BorrowedLightMod.Instance.Log($"Plaza sign: {source.gameObject.name} copied, {BorrowedLightMod.GS.PlazaSignFromWell:0} {(dir > 0 ? "right" : "left")} of the well at ({copy.transform.position.x:0.0}, {copy.transform.position.y:0.0}), toward door_jiji");
                if (BorrowedLightMod.LS.LoopsCompleted >= 1) Readable(copy, dir);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Plaza sign: {e.Message}"); }
        }
    }
}
