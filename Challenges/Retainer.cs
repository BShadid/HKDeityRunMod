using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// A Royal Retainer, as a figure only (0.11.29): the game's own, without its health, its machine or anything to run into. It can
    /// stand and bow, which is all the game drew for it, and comes and goes in the white flash the game has for its death. The
    /// Excess's dinner has a row of them, and one answers the bell of Midnight Snack.
    /// </summary>
    internal sealed class Retainer : MonoBehaviour
    {
        // The smallest of the palace's rooms with any in it. Two of the three kinds stand there, and one library has all three.
        private const string Home = "White_Palace_12";
        private static readonly string[] Paths = { "White_Servant_01", "White_Servant_03" };
        private static readonly string[] Kinds = { "Horn", "Fat", "Back" };
        private static readonly float[] Feet = { 1.56f, 1.80f, 1.53f };   // how far below the middle of each one's picture its feet are, as drawn

        private static readonly List<GameObject> templates = new List<GameObject>();
        private static readonly List<AudioClip> voices = new List<AudioClip>();

        public static bool Ready => templates.Count > 0;

        public static List<(string, string)> PreloadNames() => Paths.Select(p => (Home, p)).ToList();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            foreach (string path in Paths)
            {
                if (preloaded == null || !preloaded.TryGetValue(Home, out var objects) || !objects.TryGetValue(path, out GameObject go) || go == null) continue;
                DontDestroyOnLoad(go);
                go.SetActive(false);
                foreach (AudioClip c in Blessings.ShadeAllyBody.FsmValues(go).Select(v => v.value).OfType<AudioClip>())
                    if (c != null && c.name.StartsWith("White_Servant_Startle") && !voices.Contains(c)) voices.Add(c);
                Strip(go);
                templates.Add(go);
            }
            if (templates.Count == 0) BorrowedLightMod.Instance.LogWarn($"Retainers: none loaded from {Home}; the dinner goes unserved, and the bell brings nobody");
            else BorrowedLightMod.Instance.Log($"Retainers: {templates.Count} kept, with {voices.Count} voices");
        }

        /// <summary>Nothing left but the picture and its animation, and the flash.</summary>
        private static void Strip(GameObject go)
        {
            Transform body = go.transform.Find("Enemy");
            if (body == null) return;
            foreach (Transform child in body.Cast<Transform>().ToList()) DestroyImmediate(child.gameObject);
            // What leans on another part goes before it: scripts, then the solid shapes.
            foreach (MonoBehaviour m in body.GetComponents<MonoBehaviour>().Reverse().Where(m => m != null && !(m is tk2dSprite) && !(m is tk2dSpriteAnimator)).ToList()) DestroyImmediate(m);
            foreach (Collider2D c in body.GetComponents<Collider2D>()) DestroyImmediate(c);
            foreach (Rigidbody2D r in body.GetComponents<Rigidbody2D>()) DestroyImmediate(r);
            foreach (AudioSource a in body.GetComponents<AudioSource>()) DestroyImmediate(a);
        }

        private tk2dSpriteAnimator looks;
        private GameObject flash;
        private string kind;
        private Coroutine bowing;

        /// <param name="which">0, 1 or 2: horned, stout, or the one in a hood.</param>
        /// <param name="scene">Where it stands; null: with what outlives a room.</param>
        public static Retainer Make(Scene? scene, int which, float x, float floor, bool faceRight, float z, float size = 1f)
        {
            if (templates.Count == 0) return null;
            GameObject go = Instantiate(templates[which == 1 && templates.Count > 1 ? 1 : 0]);
            go.name = "BorrowedLight Retainer";
            if (scene.HasValue) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene.Value);
            else DontDestroyOnLoad(go);
            Transform body = go.transform.Find("Enemy");
            var r = go.AddComponent<Retainer>();
            r.kind = Kinds[Mathf.Clamp(which, 0, 2)];
            r.flash = go.transform.Find("death_effects")?.gameObject;
            if (r.flash != null) r.flash.SetActive(false);
            go.transform.localScale = Vector3.one * size;
            go.transform.position = new Vector3(x, floor + 1.5f * size, z);
            go.SetActive(true);
            if (body != null)
            {
                body.localPosition = Vector3.zero;
                body.localScale = new Vector3(faceRight ? -1f : 1f, 1f, 1f);   // drawn looking to the left
                r.looks = body.GetComponent<tk2dSpriteAnimator>();
                r.looks?.Play("Idle " + r.kind);
                // 0.11.31 (user: they hovered): by the drawing, not by what the picture says its bounds are as it's made.
                go.transform.position = new Vector3(x, floor - 0.03f + Feet[Mathf.Clamp(which, 0, 2)] * size, z);
            }
            return r;
        }

        /// <summary>Down, held a moment, and up again the way it went down.</summary>
        public void Bow(float held = 0.7f)
        {
            if (looks == null || !isActiveAndEnabled) return;
            if (bowing != null) StopCoroutine(bowing);
            bowing = StartCoroutine(Bowing(held));
        }

        private IEnumerator Bowing(float held)
        {
            looks.Play("Bow " + kind);
            tk2dSpriteAnimationClip clip = looks.CurrentClip;
            int n = clip?.frames?.Length ?? 0;
            float each = 1f / Mathf.Max(1f, clip?.fps ?? 12f);
            yield return new WaitForSeconds(n * each + held);
            for (int i = n - 1; i >= 0; i--)
            {
                looks.PlayFromFrame("Bow " + kind, i);
                looks.Stop();
                looks.SetFrame(i);
                yield return new WaitForSeconds(each);
            }
            looks.Play("Idle " + kind);
            bowing = null;
        }

        /// <summary>One of their little cries.</summary>
        public static void Speak() { if (voices.Count > 0) Sfx.Play(voices[Random.Range(0, voices.Count)], 0.9f); }

        // The six cries each begin at their own moment, and some are far louder than others (measured): where each starts, and how
        // loud it's played, for all of them to come as one.
        private static readonly Dictionary<string, (float from, float volume)> Parts = new Dictionary<string, (float, float)>
        {
            { "White_Servant_Startle_01", (0.23f, 0.45f) }, { "White_Servant_Startle_02", (0.12f, 1f) }, { "White_Servant_Startle_03", (0.12f, 1f) },
            { "White_Servant_Startle_04", (0.15f, 0.75f) }, { "White_Servant_Startle_05", (0.14f, 1f) }, { "White_Servant_Startle_06", (0.12f, 1f) },
        };

        /// <summary>Every one of them together (0.11.30, user: like a tightly run kitchen's "YES CHEF").</summary>
        public static void Chorus(float volume)
        {
            foreach (AudioClip c in voices)
            {
                (float from, float own) = Parts.TryGetValue(c.name, out var p) ? p : (0.13f, 0.9f);
                AudioSource s = new GameObject("BorrowedLight Retainer Voice").AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.outputAudioMixerGroup = Sfx.Mixer;
                s.clip = c;
                s.volume = Mathf.Clamp01(own * volume);
                s.time = Mathf.Min(from, c.length * 0.5f);
                s.Play();
                Destroy(s.gameObject, c.length + 0.2f);
            }
        }

        /// <summary>The white flash, here. It looks after itself.</summary>
        public void Flash()
        {
            if (flash == null) return;
            GameObject f = Instantiate(flash, flash.transform.position, flash.transform.rotation);
            f.name = "BorrowedLight Retainer Flash";
            f.transform.localScale = flash.transform.lossyScale;
            f.SetActive(true);
            Destroy(f, 3f);
        }

        public void Vanish()
        {
            Flash();
            Destroy(gameObject);
        }
    }
}
