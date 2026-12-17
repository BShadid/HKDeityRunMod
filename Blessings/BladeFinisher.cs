using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Easter egg (0.9.187): a guardian finished by the Passing Cut (trained Dash Slash), shonen
    /// style. As the cut is made, the whole world stops (every actor, projectile and particle: the
    /// game's clock to 0) and the impact frames play: <see cref="GlobalSettings.BladeFinisherFrameCount"/>
    /// (4) frames of <see cref="GlobalSettings.BladeFinisherFrameSeconds"/> (0.14 s) each, the screen white
    /// with every actor on it a black silhouette, then black with them white, then red (0.9.190), with
    /// speed lines rushing in on the guardian and the cut's line across the screen; the HUD (the game's
    /// and the mod's) gone through the whole freeze, while the camera pushes in. Then the frozen scene in colour, in silence (the world's sound paused, music
    /// included), for <see cref="GlobalSettings.BladeFinisherHold"/> (1.8 s); then the clock runs, the
    /// cut lands, and once the guardian is down, a verdict: <see cref="GlobalSettings.BladeFinisherWords"/>.
    /// With Less Flashing Lights' nail art flashes off, the impact frames are left out; the freeze stays.
    /// </summary>
    internal static class BladeFinisher
    {
        /// <summary>This blow ends the guardian (its last body, out of health), or any foe for testing.</summary>
        public static bool Due(HealthManager foe, int damage)
        {
            if (!BorrowedLightMod.GS.BladeFinisher || foe == null || foe.isDead || foe.hp > damage) return false;
            return BorrowedLightMod.GS.BladeFinisherAnyFoe || Guardians.GuardianTracker.IsFinalBlow(foe);
        }

        public static IEnumerator Play(MonoBehaviour host, HealthManager foe, GameObject strike, AudioClip clip, Action land)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            HeroController h = HeroController.instance;
            string name = foe != null ? foe.name : "?";
            float scale = Time.timeScale > 0f ? Time.timeScale : 1f;
            bool guardian = Guardians.GuardianTracker.IsFinalBlow(foe) || gs.BladeFinisherAnyFoe;
            Time.timeScale = 0f;
            Camera hud = typeof(GameCameras).GetField("hudCamera")?.GetValue(GameCameras.instance) as Camera;
            bool hudWas = hud != null && hud.enabled;
            // 0.9.189: one Knight on screen. The cut's strike draws the Knight mid-cut over the guardian;
            // the real Knight, already past it, is hidden through the freeze and shows again as the cut lands.
            MeshRenderer body = h != null ? h.GetComponent<MeshRenderer>() : null;
            bool bodyWas = body != null && body.enabled;
            if (body != null && strike != null) body.enabled = false;
            Hud.HiddenUntil = Time.unscaledTime + gs.BladeFinisherFrameCount * gs.BladeFinisherFrameSeconds + gs.BladeFinisherHold + 3f;   // 0.9.190: the mod's own overlays go with the game's HUD
            Vector2 focus = foe != null ? (Vector2)BoundsOf(foe).center : (h != null ? (Vector2)h.transform.position : Vector2.zero);
            bool right = h == null || h.cState.facingRight;
            int seed = Environment.TickCount;

            if (clip != null) Loud(clip, 1f, 0.8f);
            int frames = LessFlashing.NailArtFlashesOff ? 0 : Mathf.Clamp(gs.BladeFinisherFrameCount, 0, 8);
            if (hud != null) hud.enabled = false;   // 0.9.190: the HUD gone through the whole freeze, not just the frames
            if (frames > 0)
            {
                var subjects = Subjects(foe, h, strike);
                // 0.9.191: the guardian drawn in two halves, cut along the slash, sliding apart through the frames.
                var guardianParts = new HashSet<Renderer>(foe != null && gs.BladeFinisherSplit > 0f ? subjects.Where(r => r != null && r.transform.IsChildOf(foe.transform)) : Enumerable.Empty<Renderer>());
                float slide = foe != null ? gs.BladeFinisherSplit * Mathf.Max(BoundsOf(foe).size.x, BoundsOf(foe).size.y) : 0f;
                float frameTime = Mathf.Max(0.02f, gs.BladeFinisherFrameSeconds), total = frameTime * frames, began = Time.unscaledTime;
                for (int i = 0; i < frames; i++)
                {
                    var trash = new List<UnityEngine.Object>();
                    var halves = new List<KeyValuePair<GameObject, Vector3>>();
                    List<GameObject> drawn = Draw(subjects, guardianParts, i, focus, right, seed + i, trash, halves);
                    Shake("AverageShake");
                    for (float t = 0f; t < frameTime; t += Time.unscaledDeltaTime)
                    {
                        if (!Paused()) Time.timeScale = 0f;
                        float k = Mathf.Clamp01((Time.unscaledTime - began) / Mathf.Max(0.01f, total));
                        float d = slide * (1f - (1f - k) * (1f - k));   // fast, then easing out
                        foreach (var half in halves) if (half.Key != null) half.Key.transform.position = half.Value * d;
                        yield return null;
                    }
                    foreach (GameObject g in drawn) if (g != null) UnityEngine.Object.Destroy(g);
                    foreach (UnityEngine.Object o in trash) if (o != null) UnityEngine.Object.Destroy(o);
                }
                if (!framesLogged)
                {
                    framesLogged = true;
                    BorrowedLightMod.Instance.Log($"Blade: the finisher's impact frames drew {subjects.Count} silhouettes with {matShader ?? "no shader"}");
                }
            }

            AudioListener.pause = true;   // the world goes quiet; our own sounds ignore it
            // 0.9.190: the camera pushes in on the frozen scene through the hold, and snaps back as the cut lands.
            Camera cam = GameCameras.instance != null && GameCameras.instance.mainCamera != null ? GameCameras.instance.mainCamera : Camera.main;
            float view = cam == null ? 0f : cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
            float hold = Mathf.Max(0f, gs.BladeFinisherHold), push = Mathf.Clamp(gs.BladeFinisherPushIn, 0f, 0.5f);
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                if (!Paused()) Time.timeScale = 0f;
                if (cam != null && push > 0f)
                {
                    float k = 1f - push * Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, hold));
                    if (cam.orthographic) cam.orthographicSize = view * k; else cam.fieldOfView = view * k;
                }
                yield return null;
            }
            if (cam != null && push > 0f) { if (cam.orthographic) cam.orthographicSize = view; else cam.fieldOfView = view; }
            AudioListener.pause = false;
            while (Paused()) yield return null;   // never set the game running under its pause menu
            Time.timeScale = scale;
            if (hud != null) hud.enabled = hudWas;
            Hud.HiddenUntil = 0f;

            if (body != null && bodyWas) body.enabled = true;
            if (strike != null) UnityEngine.Object.Destroy(strike);   // gone with the cut, so the two never share the screen
            land?.Invoke();
            BorrowedLightMod.Instance.Log($"Blade: the finisher on {name}: the world held {gs.BladeFinisherHold:0.0} s after {frames} impact frames");
            yield return new WaitForSeconds(0.9f);
            if (foe != null && !foe.isDead && foe.hp > 0) yield break;
            if (guardian && BorrowedLightMod.LS != null)
            {
                BorrowedLightMod.LS.JapaneseReportLoop = BorrowedLightMod.LS.LoopsCompleted + 1;   // 0.9.192: this descent's report, in Japanese
                BorrowedLightMod.Instance.Log($"Blade: the finisher took the guardian; descent {BorrowedLightMod.LS.JapaneseReportLoop}'s report will be in Japanese, stamped with the verdict");
                yield break;   // 0.9.194: the verdict is stamped on that report instead (LoopReportScreen)
            }
            // 0.9.190: after any card the fight's end puts up (Untouched, say) has gone.
            for (float t = 0f; t < 15f && Run.FinaleCard.Showing; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            host.StartCoroutine(Verdict());
        }

        private static Bounds BoundsOf(HealthManager f)
        {
            Collider2D col = f.GetComponent<Collider2D>();
            return col != null ? col.bounds : new Bounds(f.transform.position, Vector3.one);
        }

        private static void Shake(string which)
        {
            try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent(which); }
            catch (Exception) { }
        }

        /// <summary>Held on the real clock, with the game's kept at 0 (other things, a hit-stop, may set it back).</summary>
        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (!Paused()) Time.timeScale = 0f;
                yield return null;
            }
        }

        private static bool Paused() => GameManager.instance != null && GameManager.instance.gameState == GlobalEnums.GameState.PAUSED;

        // ---- The impact frames ----

        private static bool framesLogged;
        private static string matShader;
        private static Shader shader;
        private static Sprite square;

        /// <summary>What's drawn: the Knight, every live foe on screen (the guardian's parts too), and the cut's strike.</summary>
        private static List<Renderer> Subjects(HealthManager foe, HeroController h, GameObject strike)
        {
            var list = new List<Renderer>();
            void Add(GameObject go, bool children)
            {
                if (go == null) return;
                IEnumerable<Renderer> rs = children ? go.GetComponentsInChildren<Renderer>() : go.GetComponents<Renderer>();
                foreach (Renderer r in rs)
                    if (r != null && r.enabled && r.isVisible && (r is MeshRenderer || r is SpriteRenderer) && !list.Contains(r)) list.Add(r);
            }
            if (h != null) Add(h.gameObject, false);
            Add(strike, false);
            if (foe != null) Add(foe.gameObject, true);
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            foreach (HealthManager f in UnityEngine.Object.FindObjectsOfType<HealthManager>())
                if (f != null && f != foe && !f.isDead && f.hp > 0 && f.gameObject.activeInHierarchy && BladeEviscerate.Live(f.gameObject, scene))
                    Add(f.gameObject, true);
            return list;
        }

        /// <summary>
        /// One frame: the screen in one colour, every subject in the other; speed lines rushing in on
        /// the guardian behind them and the cut's line across the whole screen through it (0.9.190).
        /// Frames go white, black, red (BladeFinisherRed), black, white...
        /// </summary>
        private static List<GameObject> Draw(List<Renderer> subjects, HashSet<Renderer> guardianParts, int frame, Vector2 focus, bool right, int seed,
            List<UnityEngine.Object> mats, List<KeyValuePair<GameObject, Vector3>> halves)
        {
            var made = new List<GameObject>();
            GlobalSettings gs = BorrowedLightMod.GS;
            bool light = frame % 2 == 0;
            Color back = light ? Color.white : Color.black, front = light ? Color.black : Color.white;
            if (frame == 2 && gs.BladeFinisherRed) { back = new Color(0.78f, 0.04f, 0.06f); front = Color.black; }
            int top = SortingLayer.layers.Length > 0 ? SortingLayer.layers.OrderBy(l => l.value).Last().id : 0;
            Camera cam = GameCameras.instance != null && GameCameras.instance.mainCamera != null ? GameCameras.instance.mainCamera : Camera.main;
            if (cam == null) return made;

            // The screen: a square over the whole view, in front of the room.
            var bg = new GameObject("BorrowedLight Impact Frame");
            var bsr = bg.AddComponent<SpriteRenderer>();
            bsr.sprite = Square();
            Material bm = Mat(back);
            if (bm != null) { bm.renderQueue = 4500; bsr.sharedMaterial = bm; mats.Add(bm); }
            bsr.color = back;
            bsr.sortingLayerID = top; bsr.sortingOrder = 32000;
            float depth = Mathf.Abs(cam.transform.position.z);
            float high = cam.orthographic ? cam.orthographicSize * 2f : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            bg.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            bg.transform.localScale = new Vector3(high * cam.aspect * 1.4f, high * 1.4f, 1f);
            made.Add(bg);

            // Speed lines (0.9.191): very thin triangles, their bases past the screen's edge, their points
            // all meeting on the guardian (under its silhouette). One mesh for them all.
            int lines = Mathf.Clamp(gs.BladeFinisherLines, 0, 200);
            Material lm = lines > 0 ? Mat(front) : null;
            if (lm != null)
            {
                lm.renderQueue = 4501; lm.mainTexture = Texture2D.whiteTexture; mats.Add(lm);
                var rng = new System.Random(seed);
                float far = high * Mathf.Max(1f, cam.aspect) * 1.3f;
                var verts = new List<Vector3>();
                var tris = new List<int>();
                for (int i = 0; i < lines; i++)
                {
                    float angle = (i + (float)rng.NextDouble() * 0.9f) * 360f / lines * Mathf.Deg2Rad;
                    float half = high * (0.004f + 0.012f * (float)rng.NextDouble());
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 across = new Vector2(-dir.y, dir.x) * half;
                    Vector2 b = focus + dir * far;
                    tris.Add(verts.Count); tris.Add(verts.Count + 1); tris.Add(verts.Count + 2);
                    verts.Add(new Vector3(focus.x, focus.y, 0f));
                    verts.Add(new Vector3(b.x + across.x, b.y + across.y, 0f));
                    verts.Add(new Vector3(b.x - across.x, b.y - across.y, 0f));
                }
                made.Add(MeshObject("BorrowedLight Impact Lines", verts, null, tris, lm, top, 32001, mats));
            }

            Vector2 cutDir = new Vector2(Mathf.Cos((right ? -9f : 9f) * Mathf.Deg2Rad), Mathf.Sin((right ? -9f : 9f) * Mathf.Deg2Rad));
            foreach (Renderer r in subjects)
            {
                if (r == null) continue;
                if (guardianParts.Contains(r))
                {
                    // Two halves, the cut between them: the upper slides on the way the Knight went, the lower back.
                    Vector2 normal = new Vector2(-cutDir.y, cutDir.x);
                    Vector2 forward = right ? cutDir : -cutDir;
                    for (int side = 0; side < 2; side++)
                    {
                        GameObject hgo = Half(r, focus, normal, side == 0, front, top, mats);
                        if (hgo == null) continue;
                        made.Add(hgo);
                        Vector2 away = side == 0 ? forward + normal * 0.15f : -forward * 0.5f - normal * 0.1f;
                        halves.Add(new KeyValuePair<GameObject, Vector3>(hgo, away));
                    }
                    continue;
                }
                GameObject s = Silhouette(r, front, top, mats);
                if (s != null) made.Add(s);
            }

            // The cut: one line across the whole screen through the guardian, the way the Knight went, a
            // little tilted, over everything; in the background's colour, so it splits the silhouettes.
            if (gs.BladeFinisherSlash)
            {
                Material sm = Mat(back);
                if (sm != null)
                {
                    sm.renderQueue = 4503; mats.Add(sm);
                    float tilt = right ? -9f : 9f;
                    made.Add(Bar("BorrowedLight Impact Cut", focus, tilt, high * cam.aspect * 1.6f, high * 0.012f, sm, back, top, 32003));
                }
            }
            return made;
        }

        /// <summary>A flat bar of one colour, centred at a point, turned by an angle.</summary>
        private static GameObject Bar(string name, Vector2 at, float angle, float length, float thick, Material m, Color colour, int layer, int order)
        {
            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Square();
            sr.sharedMaterial = m;
            sr.color = colour;
            sr.sortingLayerID = layer; sr.sortingOrder = order;
            go.transform.position = new Vector3(at.x, at.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = new Vector3(length, thick, 1f);
            return go;
        }

        /// <summary>A mesh in world space, drawn in one material.</summary>
        private static GameObject MeshObject(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris, Material m, int layer, int order, List<UnityEngine.Object> trash)
        {
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            if (uvs != null) mesh.SetUVs(0, uvs);
            var white = new Color32[verts.Count];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = white;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            trash.Add(mesh);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.sortingLayerID = layer; mr.sortingOrder = order;
            return go;
        }

        /// <summary>
        /// One half of a picture's silhouette (0.9.191): its triangles, in world space, clipped to one side
        /// of the cut (through a point, across a normal), so the two halves together make the whole.
        /// </summary>
        private static GameObject Half(Renderer src, Vector2 at, Vector2 normal, bool upper, Color colour, int layer, List<UnityEngine.Object> trash)
        {
            Vector3[] local; Vector2[] uv; int[] tris; Texture tex;
            if (src is SpriteRenderer sr && sr.sprite != null)
            {
                Vector2[] v2 = sr.sprite.vertices;
                local = new Vector3[v2.Length];
                for (int i = 0; i < v2.Length; i++) local[i] = new Vector3(sr.flipX ? -v2[i].x : v2[i].x, sr.flipY ? -v2[i].y : v2[i].y, 0f);
                uv = sr.sprite.uv;
                tris = sr.sprite.triangles.Select(t => (int)t).ToArray();
                tex = sr.sprite.texture;
            }
            else
            {
                MeshFilter mf = src.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || src.sharedMaterial == null) return null;
                Mesh mesh = mf.sharedMesh;
                local = mesh.vertices; uv = mesh.uv; tris = mesh.triangles;
                tex = src.sharedMaterial.mainTexture;
            }
            if (uv == null || uv.Length != local.Length) return null;
            Matrix4x4 toWorld = src.transform.localToWorldMatrix;
            var world = local.Select(v => toWorld.MultiplyPoint3x4(v)).ToArray();
            float Side(Vector3 p) => ((p.x - at.x) * normal.x + (p.y - at.y) * normal.y) * (upper ? 1f : -1f);

            var outV = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outT = new List<int>();
            var polyV = new List<Vector3>(4);
            var polyU = new List<Vector2>(4);
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                polyV.Clear(); polyU.Clear();
                for (int e = 0; e < 3; e++)
                {
                    int a = tris[t + e], b = tris[t + (e + 1) % 3];
                    float sa = Side(world[a]), sb = Side(world[b]);
                    if (sa >= 0f) { polyV.Add(world[a]); polyU.Add(uv[a]); }
                    if ((sa >= 0f) != (sb >= 0f))
                    {
                        float k = sa / (sa - sb);
                        polyV.Add(Vector3.Lerp(world[a], world[b], k));
                        polyU.Add(Vector2.Lerp(uv[a], uv[b], k));
                    }
                }
                if (polyV.Count < 3) continue;
                int first = outV.Count;
                outV.AddRange(polyV); outUv.AddRange(polyU);
                for (int i = 1; i + 1 < polyV.Count; i++) { outT.Add(first); outT.Add(first + i); outT.Add(first + i + 1); }
            }
            if (outT.Count == 0) return null;
            Material m = Mat(colour);
            if (m == null) return null;
            m.renderQueue = 4502; m.mainTexture = tex; trash.Add(m);
            return MeshObject("BorrowedLight Impact Half", outV, outUv, outT, m, layer, 32002, trash);
        }

        private static GameObject Silhouette(Renderer src, Color colour, int layer, List<UnityEngine.Object> mats)
        {
            Material m = Mat(colour);
            if (m == null) return null;
            mats.Add(m);
            m.renderQueue = 4502;
            var go = new GameObject("BorrowedLight Impact Silhouette");
            go.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
            go.transform.localScale = src.transform.lossyScale;
            Renderer r;
            if (src is SpriteRenderer sr)
            {
                var c = go.AddComponent<SpriteRenderer>();
                c.sprite = sr.sprite; c.flipX = sr.flipX; c.flipY = sr.flipY;
                c.color = colour;
                r = c;
            }
            else
            {
                MeshFilter mf = src.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || src.sharedMaterial == null) { UnityEngine.Object.Destroy(go); return null; }
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                r = go.AddComponent<MeshRenderer>();
                m.mainTexture = src.sharedMaterial.mainTexture;
            }
            r.sharedMaterial = m;
            if (src is SpriteRenderer && m.HasProperty("_MainTex") && ((SpriteRenderer)src).sprite != null) m.mainTexture = ((SpriteRenderer)src).sprite.texture;
            r.sortingLayerID = layer; r.sortingOrder = 32002;
            return go;
        }

        /// <summary>
        /// A material that draws a picture's shape in one flat colour: Unity's GUI/Text Shader (the
        /// colour, with the picture's own alpha), else Sprites/Default tinted (which can only darken: black).
        /// </summary>
        private static Material Mat(Color colour)
        {
            if (shader == null)
            {
                shader = Shader.Find("GUI/Text Shader");
                matShader = "GUI/Text Shader";
                if (shader == null) { shader = Shader.Find("Sprites/Default"); matShader = "Sprites/Default (black only)"; }
            }
            if (shader == null) return null;
            var m = new Material(shader) { color = colour };
            return m;
        }

        private static Sprite Square()
        {
            if (square != null) return square;
            var tex = new Texture2D(4, 4);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return square;
        }

        // ---- Sound, and the verdict ----

        /// <summary>A sound that plays through the world's silence (it ignores the listener's pause), at the game's sound volume.</summary>
        private static void Loud(AudioClip clip, float volume, float pitch)
        {
            var go = new GameObject("BorrowedLight Finisher Sound");
            UnityEngine.Object.DontDestroyOnLoad(go);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            s.outputAudioMixerGroup = Sfx.Mixer;
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            s.Play();
            UnityEngine.Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }

        private static IEnumerator Verdict()
        {
            string words = BorrowedLightMod.GS.BladeFinisherWords;
            if (string.IsNullOrEmpty(words)) yield break;
            GameObject canvas = Hud.Canvas("BorrowedLight Finisher Verdict", 70, out CanvasGroup group);
            Text text = Hud.Label(canvas.transform, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), 52, TextAnchor.MiddleCenter);
            text.text = words;
            const float fadeIn = 0.5f, hold = 2.2f, fadeOut = 1.2f;
            for (float t = 0f; t < fadeIn + hold + fadeOut; t += Time.unscaledDeltaTime)
            {
                if (canvas == null) yield break;
                float a = t < fadeIn ? t / fadeIn : t < fadeIn + hold ? 1f : 1f - (t - fadeIn - hold) / fadeOut;
                group.alpha = Hud.Playing() ? Mathf.Clamp01(a) : 0f;
                yield return null;
            }
            if (canvas != null) UnityEngine.Object.Destroy(canvas);
        }
    }
}
