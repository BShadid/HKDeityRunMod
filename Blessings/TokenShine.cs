using System;
using System.Collections;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.294: the Charm Token's glimmer. The token is Godhome's charm binding icon
    /// (GG_UI_pieces_charm); its three shine pictures are one sweep of light from left to right.
    /// When a token is picked up, the light crosses it and comes back in the pickup message's icon,
    /// like a coin tilted one way and then the other. The Blessing page keeps the plain picture.
    /// Godhome's file isn't loaded during a run, so the mod carries its own copies
    /// (Resources/charm_token*.png).
    /// </summary>
    internal sealed class TokenShine : MonoBehaviour
    {
        private const float LookFor = 30f;    // the message can wait behind others in the queue
        private const float LookEvery = 0.1f;
        private const float Before = 0.35f;   // the message slides in first
        private const float Between = 0.3f;   // the coin held flat, between the two tilts

        private static TokenShine instance;
        private static Sprite[] frames;
        private Coroutine running;

        /// <summary>A token was given: glimmer on its pickup message, once it shows.</summary>
        public static void Arm()
        {
            if (BorrowedLightMod.GS.TokenShineFps <= 0f || CharmCopies.TokenSprite == null) return;
            if (instance == null)
            {
                var go = new GameObject("BorrowedLight Token Shine");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<TokenShine>();
            }
            if (instance.running != null) instance.StopCoroutine(instance.running);
            instance.running = instance.StartCoroutine(instance.Run());
        }

        /// <summary>Dev menu: the pickup message on its own, once the game is unpaused.</summary>
        public static void ShowMessage()
        {
            GameManager gm = GameManager.instance;
            if (gm != null) gm.StartCoroutine(Later());
        }

        private static IEnumerator Later()
        {
            while (HeroController.instance == null || Time.timeScale <= 0f || GameManager.instance == null || GameManager.instance.isPaused) yield return null;
            yield return new WaitForSeconds(0.5f);
            Arm();
            CharmTokenItem.Make().UIDef.SendMessage(ItemChanger.MessageType.Corner, null);
        }

        private IEnumerator Run()
        {
            if (frames == null)
                frames = new[] { CharmCopies.LoadToken("charm_token_shine0"), CharmCopies.LoadToken("charm_token_shine1"), CharmCopies.LoadToken("charm_token_shine2") };
            if (Array.Exists(frames, f => f == null))
            {
                BorrowedLightMod.Instance.LogWarn("Charm Token: a shine picture is missing from the mod; no glimmer");
                yield break;
            }

            SpriteRenderer icon = null;
            for (float waited = 0f; icon == null && waited < LookFor; waited += LookEvery)
            {
                icon = FindIcon();
                if (icon == null) yield return new WaitForSecondsRealtime(LookEvery);
            }
            if (icon == null) { BorrowedLightMod.Instance.Log("Charm Token: its pickup message wasn't seen; no glimmer"); yield break; }

            BorrowedLightMod.Instance.Log("Charm Token: glimmer on the pickup message");
            float step = 1f / BorrowedLightMod.GS.TokenShineFps;
            yield return new WaitForSeconds(Before);
            for (int i = 0; i < frames.Length; i++) { if (!Show(icon, frames[i])) yield break; yield return new WaitForSeconds(step); }
            if (!Show(icon, CharmCopies.TokenSprite)) yield break;
            yield return new WaitForSeconds(Between);
            for (int i = frames.Length - 1; i >= 0; i--) { if (!Show(icon, frames[i])) yield break; yield return new WaitForSeconds(step); }
            Show(icon, CharmCopies.TokenSprite);
        }

        /// <summary>False when the message has gone, or shows something else by now.</summary>
        private static bool Show(SpriteRenderer icon, Sprite s)
        {
            if (icon == null || (icon.sprite != CharmCopies.TokenSprite && Array.IndexOf(frames, icon.sprite) < 0)) return false;
            icon.sprite = s;
            return true;
        }

        /// <summary>
        /// The pickup message's icon: ItemChanger's message is an object with "Icon" and "Text"
        /// children. (The Blessing page's token row has an "Icon" too, but no "Text" beside it.)
        /// </summary>
        private static SpriteRenderer FindIcon()
        {
            Sprite token = CharmCopies.TokenSprite;
            foreach (SpriteRenderer r in FindObjectsOfType<SpriteRenderer>())
                if (r.sprite == token && r.name == "Icon" && r.transform.parent != null && r.transform.parent.Find("Text") != null) return r;
            return null;
        }
    }
}
