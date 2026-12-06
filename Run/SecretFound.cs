using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Generation;
using UnityEngine;
using UnityEngine.UI;

namespace DeityRun.Run
{
    /// <summary>
    /// The first time the Knight steps into a side branch's first room in a loop, the game's own
    /// secret sound plays (secret_discovered_temp, the one a hidden area makes when it's found) and
    /// "A secret is found" rises in the middle of the screen and fades. Once per branch per loop.
    ///
    /// The sound is one of the game's clips, found among the loaded ones the first time a room has
    /// it, and kept; if no room has loaded it yet, the notice shows without it and the log says so.
    /// </summary>
    internal static class SecretFound
    {
        private const string ClipName = "secret_discovered_temp";
        private static AudioClip clip;
        private static bool warnedNoClip;

        public static void Hook()
        {
            // Look for the clip as rooms load, until it's been found once.
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (clip == null) FindClip(); };
        }

        private static void FindClip()
        {
            clip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == ClipName);
            if (clip != null) DeityRunMod.Instance.Log($"Secrets: found the sound {ClipName}");
        }

        /// <summary>In a loop: the Knight has come into this room. A branch's first room, new this loop, is a secret found.</summary>
        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = DeityRunMod.LS;
            LoopLayout layout = ls?.Layout;
            if (layout == null) return;
            int loop = ls.LoopsCompleted + 1;
            for (int i = 0; i < layout.Branches.Count; i++)
            {
                Branch b = layout.Branches[i];
                if (b.Links.Count == 0 || SceneOf(b.Links[0].Entry) != scene) continue;
                if (!ls.SecretsFound.Add($"{loop}:{i}")) return;
                DeityRunMod.Instance.Log($"Secret found: loop {loop}'s branch {i + 1}, {b.Links[0].Exit} -> {b.Links[0].Entry}");
                GameManager.instance.StartCoroutine(Announce());
                return;
            }
        }

        private static string SceneOf(string named) => named.Substring(0, named.IndexOf('['));

        private static IEnumerator Announce()
        {
            // Once the room is in view and the Knight is in it.
            float waited = 0f;
            while (waited < 4f && (HeroController.instance == null || HeroController.instance.cState.transitioning))
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);

            if (clip == null) FindClip();
            if (clip != null)
            {
                AudioSource source = HeroController.instance != null ? HeroController.instance.GetComponent<AudioSource>() : null;
                if (source != null) source.PlayOneShot(clip);
                else AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            }
            else if (!warnedNoClip)
            {
                warnedNoClip = true;
                DeityRunMod.Instance.LogWarn($"Secrets: the sound {ClipName} isn't loaded yet; the notice shows without it");
            }

            GameObject canvas = Hud.Canvas("DeityRun Secret Found", 70, out CanvasGroup group);
            Text text = Hud.Label(canvas.transform, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), 46, TextAnchor.MiddleCenter);
            text.text = "A secret is found";
            RectTransform rect = text.rectTransform;
            Vector2 start = rect.anchoredPosition;
            const float fadeIn = 0.6f, hold = 1.8f, fadeOut = 1.2f;
            for (float t = 0f; t < fadeIn + hold + fadeOut; t += Time.unscaledDeltaTime)
            {
                if (canvas == null) yield break;
                float a = t < fadeIn ? t / fadeIn : t < fadeIn + hold ? 1f : 1f - (t - fadeIn - hold) / fadeOut;
                group.alpha = Hud.Playing() ? Mathf.Clamp01(a) : 0f;
                rect.anchoredPosition = start + Vector2.up * 18f * Mathf.Clamp01(t / (fadeIn + hold));
                yield return null;
            }
            if (canvas != null) Object.Destroy(canvas);
        }
    }
}
