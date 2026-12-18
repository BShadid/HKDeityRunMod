using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// (0.9.229) What's on screen holding the Knight that isn't a fault: the post-loop pop-ups (the loop
    /// report, the training voucher's prompt, a finale card), an open dialogue box, and a
    /// Nailmaster's teaching. The challenges' call waits for the first; the stuck watch excuses all three.
    /// </summary>
    internal static class Popups
    {
        /// <summary>The loop report, the voucher's prompt (it holds the Knight until it's closed), or a card.</summary>
        public static bool PostLoop =>
            Run.LoopReportScreen.Showing || Run.FinaleCard.Showing || ControlRestore.Holding;

        private static readonly FieldInfo hidden = typeof(DialogueBox).GetField("hidden", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo mesh = typeof(DialogueBox).GetField("textMesh", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static DialogueBox[] boxes = new DialogueBox[0];
        private static float boxesAt = -10f;

        /// <summary>
        /// A dialogue box showing words: a DialogueBox not hidden (HideText sets that) with characters
        /// visible. The boxes are looked for again every two seconds.
        /// </summary>
        public static bool DialogueOpen()
        {
            if (Time.unscaledTime - boxesAt > 2f || boxes.Any(b => b == null))
            {
                boxesAt = Time.unscaledTime;
                boxes = Object.FindObjectsOfType<DialogueBox>();
            }
            foreach (DialogueBox b in boxes)
            {
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                try
                {
                    if (hidden != null && (bool)hidden.GetValue(b)) continue;
                    if (mesh?.GetValue(b) is TMPro.TMP_Text t && t.maxVisibleCharacters > 0 && !string.IsNullOrEmpty(t.text)) return true;
                }
                catch { }
            }
            return false;
        }

        /// <summary>A Nailmaster's teaching under way (a voucher spent at a dojo).</summary>
        public static bool Teaching => Blessings.BladeFeats.Teaching;
    }
}
