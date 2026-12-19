using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Elderbug is 1% smaller after every finished descent (0.9.241, the user's request; it makes no
    /// sense and that's the point), and 5% larger with every Nightmare (0.9.261, also the user's: the
    /// game closed off a safe spot on the hard course; he knows). In Dirtmouth his size is
    /// 0.99^descents × 1.05^nightmares, from his own size, with his feet kept where they were.
    /// Nobody mentions it.
    /// </summary>
    internal static class ElderbugShrink
    {
        private static string logged;

        public static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                if (to.name != LoopChain.HubScene || GameManager.instance == null) return;
                LocalSettings ls = BorrowedLightMod.LS;
                if (ls == null || !ls.IsBorrowedLight || (ls.LoopsCompleted <= 0 && ls.Nightmares <= 0)) return;
                GameManager.instance.StartCoroutine(Shrink(to));
            };
        }

        /// <summary>Sized again now (a Nightmare counted after Dirtmouth loaded).</summary>
        public static void Refresh()
        {
            if (GameManager.instance == null) return;
            Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.name == LoopChain.HubScene) GameManager.instance.StartCoroutine(Shrink(scene));
        }

        private sealed class OwnSize : MonoBehaviour { public Vector3 Scale; }

        private static IEnumerator Shrink(Scene scene)
        {
            yield return null;   // after the room's own setup
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !scene.IsValid() || !scene.isLoaded) yield break;
            int loops = Mathf.Max(0, ls.LoopsCompleted), nightmares = Mathf.Max(0, ls.Nightmares);
            GameObject elder = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == "Elderbug").Select(t => t.gameObject).FirstOrDefault();
            if (elder == null)
            {
                if (logged != "none") { logged = "none"; BorrowedLightMod.Instance.LogWarn("Elderbug: not found in Dirtmouth; he stays his size"); }
                yield break;
            }
            float factor = Mathf.Pow(0.99f, loops) * Mathf.Pow(Mathf.Max(0.01f, BorrowedLightMod.GS.ElderbugNightmareGrowth), nightmares);
            OwnSize own = elder.GetComponent<OwnSize>();
            if (own == null) { own = elder.AddComponent<OwnSize>(); own.Scale = elder.transform.localScale; }
            float feet = Feet(elder);
            Vector3 s = own.Scale;
            elder.transform.localScale = new Vector3(s.x * factor, s.y * factor, s.z);
            float drop = Feet(elder) - feet;
            if (!float.IsNaN(drop)) elder.transform.position -= new Vector3(0f, drop, 0f);   // feet where they were
            string key = $"{loops}/{nightmares}";
            if (logged != key)
            {
                logged = key;
                BorrowedLightMod.Instance.Log($"Elderbug: {factor * 100f:0.#}% of his size after {loops} descent(s) and {nightmares} nightmare(s)");
            }
        }

        private static float Feet(GameObject g)
        {
            var pics = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r is MeshRenderer || r is SpriteRenderer)).ToList();
            return pics.Count == 0 ? float.NaN : pics.Min(r => r.bounds.min.y);
        }
    }
}
