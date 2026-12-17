using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// 0.9.220: a watch for the Knight held still with nothing to show for it. 0.9.219 froze as an
    /// offer's charm was picked up right of Dirtmouth's well, with nothing in the log: no prompt,
    /// no give, no error. So now, whenever control has been away for
    /// <see cref="GlobalSettings.StuckWatchSeconds"/> (8 s) outside a transition, a death, the bench,
    /// the pause menu and the mod's own cards, what's holding the Knight is written down: the
    /// Knight's state, the game's clock, and every state machine near them or on a pickup, a
    /// dialogue box or a Yes/No box. Again at twice that.
    ///
    /// Two holds are let go (and logged), as nothing in the game means them to last:
    /// the game's clock left at 0 with the game not paused, and an offer's pickup in Dirtmouth
    /// whose machine has sat in one state the whole time. Anything else is only logged.
    /// </summary>
    internal sealed class StuckWatch : MonoBehaviour
    {
        private float next, held, frozenFor;
        private int dumps;
        private readonly Dictionary<PlayMakerFSM, string> seen = new Dictionary<PlayMakerFSM, string>();
        private readonly HashSet<PlayMakerFSM> moved = new HashSet<PlayMakerFSM>();

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Stuck Watch");
            DontDestroyOnLoad(go);
            go.AddComponent<StuckWatch>();
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            const float step = 0.25f;
            next = Time.unscaledTime + step;

            GameManager gm = GameManager.instance;
            HeroController hero = HeroController.instance;
            LocalSettings ls = BorrowedLightMod.LS;
            if (gm == null || hero == null || ls == null || !ls.IsBorrowedLight || gm.isPaused || gm.gameState == GlobalEnums.GameState.PAUSED)
            {
                Reset();
                return;
            }

            // The clock left stopped with nothing paused: let it run (a hit-stop or a freeze cut off mid-way).
            if (Time.timeScale <= 0f && gm.gameState == GlobalEnums.GameState.PLAYING && !hero.cState.transitioning)
            {
                frozenFor += step;
                if (frozenFor >= 3f)
                {
                    Time.timeScale = 1f;
                    BorrowedLightMod.Instance.LogWarn($"Stuck watch: the game's clock sat at 0 for {frozenFor:0.0} s unpaused in {gm.sceneName}; set running again ({ControlRestore.StateLine(hero)})");
                    frozenFor = 0f;
                }
            }
            else frozenFor = 0f;

            bool free = hero.acceptingInput && !hero.controlReqlinquished;
            bool excused = hero.cState.transitioning || hero.cState.dead || hero.cState.hazardRespawning
                || (PlayerData.instance != null && PlayerData.instance.atBench)
                || Run.LoopReportScreen.Showing || Run.FinaleCard.Showing;
            if (free || excused) { Reset(); return; }

            held += step;
            float first = Mathf.Max(3f, BorrowedLightMod.GS.StuckWatchSeconds);
            Track(hero);
            if (dumps == 0 && held >= first) Dump(hero, gm);
            else if (dumps == 1 && held >= first * 2f)
            {
                Dump(hero, gm);
                LetGoOfferPickup(hero, gm);
            }
        }

        private void Reset()
        {
            held = 0f;
            dumps = 0;
            seen.Clear();
            moved.Clear();
        }

        /// <summary>Machines near the Knight, on pickups, or in a dialogue or Yes/No box.</summary>
        private static IEnumerable<PlayMakerFSM> Watched(HeroController hero)
        {
            Vector3 at = hero.transform.position;
            foreach (PlayMakerFSM f in FindObjectsOfType<PlayMakerFSM>())
            {
                if (f == null || !f.gameObject.activeInHierarchy) continue;
                string n = f.gameObject.name;
                bool near = Vector2.Distance(f.transform.position, at) < 6f && f.gameObject != hero.gameObject;
                bool box = n.Contains("Dialogue") || n.Contains("YN") || n.Contains("Text") && f.FsmName.Contains("Dialogue") || f.FsmName.Contains("YN");
                bool pickup = n.StartsWith("Shiny") || n.Contains("BorrowedLight_Choice_") || n.Contains("BorrowedLight_");
                if (near || box || pickup) yield return f;
            }
        }

        private void Track(HeroController hero)
        {
            foreach (PlayMakerFSM f in Watched(hero))
            {
                string s = f.ActiveStateName ?? "";
                if (seen.TryGetValue(f, out string was) && was != s) moved.Add(f);
                seen[f] = s;
            }
        }

        private void Dump(HeroController hero, GameManager gm)
        {
            dumps++;
            var lines = Watched(hero).Select(f => $"{Path(f.transform)} [{f.FsmName}] {f.ActiveStateName ?? "none"}{(moved.Contains(f) ? "" : " (unchanged)")}").Take(40).ToList();
            BorrowedLightMod.Instance.LogWarn($"Stuck watch: the Knight has been held {held:0.0} s in {gm.sceneName} at ({hero.transform.position.x:0.0}, {hero.transform.position.y:0.0}): " +
                $"{ControlRestore.StateLine(hero)}; game state {gm.gameState}, clock {Time.timeScale:0.00}; machines: {(lines.Count == 0 ? "none" : string.Join("; ", lines.ToArray()))}");
        }

        /// <summary>An offer's pickup in Dirtmouth sat in one state the whole hold: its box closed, the Knight let go.</summary>
        private void LetGoOfferPickup(HeroController hero, GameManager gm)
        {
            if (gm.sceneName != LoopChain.HubScene) return;
            PlayMakerFSM stuck = seen.Keys.FirstOrDefault(f => f != null && !moved.Contains(f) && f.gameObject.name.Contains("BorrowedLight_Choice_")
                && Vector2.Distance(f.transform.position, hero.transform.position) < 4f);
            if (stuck == null) return;
            PlayMakerFSM.BroadcastEvent("BOX DOWN YN");
            PlayMakerFSM.BroadcastEvent("BOX DOWN");
            hero.StartAnimationControl();
            hero.RegainControl();
            BorrowedLightMod.Instance.LogWarn($"Stuck watch: {stuck.gameObject.name} [{stuck.FsmName}] sat in {stuck.ActiveStateName} for {held:0.0} s; its box closed and the Knight let go (the offer stays to be taken)");
        }

        private static string Path(Transform t)
        {
            string p = t.name;
            for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
