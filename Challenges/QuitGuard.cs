using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// Greys out the pause menu's Quit button on the right course, except on a safe spot. While the
    /// game is paused it checks every frame and sets the button: not interactable, and faded. When
    /// the course ends, or the Knight steps onto a safe spot and pauses again, the button is restored.
    /// The button is found by what it does (its click event calls a UIManager method about returning
    /// to the menu), since its label is translated; the pause menu's buttons are logged once, so a
    /// miss can be fixed. If it isn't found, ChallengeRun's Quit hook still refuses the quit.
    /// </summary>
    internal sealed class QuitGuard : MonoBehaviour
    {
        private static QuitGuard instance;
        private Selectable quit;
        private CanvasGroup fade;
        private bool greyed;
        private bool logged;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Quit Guard");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<QuitGuard>();
        }

        private void Update()
        {
            GameManager gm = GameManager.instance;
            bool paused = gm != null && gm.isPaused;
            bool shouldGrey = paused && !ChallengeRun.QuitAllowed();
            if (shouldGrey == greyed) return;

            if (quit == null) quit = FindQuitButton();
            if (quit == null) { greyed = shouldGrey; return; }

            if (fade == null) fade = quit.GetComponent<CanvasGroup>() ?? quit.gameObject.AddComponent<CanvasGroup>();
            quit.interactable = !shouldGrey;
            fade.alpha = shouldGrey ? 0.3f : 1f;
            greyed = shouldGrey;
            BorrowedLightMod.Instance.Log(shouldGrey ? $"Challenge: Quit greyed out ({quit.gameObject.name})" : "Challenge: Quit restored");
        }

        private Selectable FindQuitButton()
        {
            UIManager ui = UIManager.instance;
            if (ui == null) return null;
            var pauseButtons = ui.GetComponentsInChildren<Selectable>(true)
                .Where(s => Path(s.transform).ToLower().Contains("pause"))
                .ToList();

            if (!logged)
            {
                logged = true;
                foreach (Selectable s in pauseButtons)
                    BorrowedLightMod.Instance.Log($"Challenge: pause menu button {Path(s.transform)} [{string.Join(", ", Calls(s))}]");
            }

            return pauseButtons.FirstOrDefault(s => Calls(s).Any(m => m.Contains("ReturnMenu") || m.Contains("ReturnToMainMenu") || m.Contains("Quit")))
                ?? pauseButtons.FirstOrDefault(s => s.gameObject.name.ToLower().Contains("exit") || s.gameObject.name.ToLower().Contains("quit"));
        }

        /// <summary>The methods a button's events call, set up in the editor (for finding it by what it does).</summary>
        private static IEnumerable<string> Calls(Selectable s)
        {
            for (System.Type t = s.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!typeof(UnityEventBase).IsAssignableFrom(f.FieldType)) continue;
                    if (!(f.GetValue(s) is UnityEventBase e)) continue;
                    for (int i = 0; i < e.GetPersistentEventCount(); i++)
                        yield return e.GetPersistentMethodName(i);
                }
        }

        private static string Path(Transform t) => t.parent == null ? t.name : $"{Path(t.parent)}/{t.name}";
    }
}
