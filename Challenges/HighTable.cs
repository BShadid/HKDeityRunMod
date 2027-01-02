using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using BorrowedLight.Economy;
using BorrowedLight.Hub;
using BorrowedLight.Run;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The Excess's hard course (0.11.36, user), which awards Excess Pays: the throne room again, and this time the Knight is its
    /// host. They wake on the throne as in a dream, put the bell back on the stand it came from, and ring it for each of six rounds.
    /// Before a round the Retainers offer three charms; one must go on, and nothing comes off until it's over. Then the guests come
    /// in, and a Kingsmould with them every time: he falls apart at the end of each round, and pulls himself together for the next.
    /// Excess Pays is lent from the start, or the weight would only hurt. Masks don't come back between rounds, but the next one
    /// waits until the bell is rung (user).
    ///
    /// What the Knight brings is up to them, within a window (user): their notches filled, or every charm they have put on; and no
    /// more than one charm past that. The throne is a bench until the bell is on its stand, for putting it right.
    ///
    /// The room itself is the dinner's (<see cref="DinnerRoom"/>, which the second half of this file adds to).
    /// </summary>
    internal static class HighTable
    {
        public const string Id = "HighTable";
        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static LocalSettings LS => BorrowedLightMod.LS;
        internal static void Log(string s) => BorrowedLightMod.Instance.Log("High table: " + s);

        /// <summary>The bell is on its stand: no more changing charms, no way out, and every round is for real.</summary>
        public static bool Begun { get; private set; }
        /// <summary>Excess Pays, on loan.</summary>
        public static bool Lent => Begun && LS != null && LS.ChallengeSide == "Right";
        /// <summary>Asleep on the throne, or waking: no charm screen yet.</summary>
        public static bool Waking { get; internal set; }

        /// <summary>Why it can't be entered although the abilities are there: what goes back on the stand is Midnight Snack's bell.</summary>
        public static string NoBell() => MidnightSnack.Owned ? null : GS.HighTableNoBell;

        internal static void Begin() { Begun = true; Log($"begins: {Worn()}"); }

        internal static string Worn()
        {
            PlayerData pd = PlayerData.instance;
            return $"{pd.equippedCharms.Count} charms worn, {pd.charmSlotsFilled} of {pd.charmSlots} notches ({ExcessFavors.NotchesOver} over: +{ExcessFavors.Bonus * 100f:0}% damage, hits cost {ExcessFavors.Extra} more); {pd.health} masks and {pd.healthBlue} lifeblood";
        }

        public static void OnStart(GameManager.SceneLoadInfo info)
        {
            DinnerParty.Forget();
            Begun = false;
            Waking = false;
            Log($"{Rounds().Count} rounds, from round {First + 1}");
            // The view goes white as the Knight walks out, and it's white before the rooms change.
            info.Visualization = GameManager.SceneLoadVisualizations.Dream;
            info.PreventCameraFadeOut = true;
            info.WaitForSceneTransitionCameraFade = true;
            GameManager.instance.StartCoroutine(White());
        }

        /// <summary>However the attempt ends.</summary>
        public static void OnEnd()
        {
            if (Begun) ScreenNote.Hide();
            Begun = false;
            Waking = false;
            LentCharms.TakeBack("the attempt is over");
        }

        // ---- The white ----

        private static bool white;
        private static int whites;

        private static IEnumerator White()
        {
            white = true;
            int mine = ++whites;
            // The game's own takes a second, and the rooms change after half of one.
            var over = GameCameras.instance == null ? new List<FsmFloat>() : GameCameras.instance.GetComponentsInChildren<PlayMakerFSM>(true)
                .Where(f => f.gameObject.name == "Blanker White").Select(f => f.FsmVariables.FindFsmFloat("Fade Time")).Where(v => v != null).ToList();
            foreach (FsmFloat v in over) v.Value = 0.42f;
            Finale.Blank("FADE IN");
            yield return new WaitForSecondsRealtime(0.8f);
            foreach (FsmFloat v in over) v.Value = 1f;
            // Whatever goes wrong on the way, nobody is left looking at a white screen.
            yield return new WaitForSecondsRealtime(20f);
            if (white && mine == whites) { BorrowedLightMod.Instance.LogWarn("High table: the white was still up after 20 s; cleared"); Clear(); }
        }

        internal static void Clear()
        {
            if (!white) return;
            white = false;
            Finale.ClearWhite();
        }

        // ---- The rounds ----

        /// <summary>Who comes in each round besides the Kingsmould. "-" is nobody.</summary>
        public static List<List<string>> Rounds()
        {
            var all = (GS.HighTableGuests ?? "").Split(';').Select(r => r.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0 && n != "-").ToList()).ToList();
            return all;
        }

        public static int First => Mathf.Clamp(GS.HighTableStart - 1, 0, Mathf.Max(0, Rounds().Count - 1));

        public static int GuardHealth(int round)
        {
            int[] all = (GS.HighTableGuardHealth ?? "").Split(',').Select(s => int.TryParse(s.Trim(), out int n) ? Mathf.Max(1, n) : 0).Where(n => n > 0).ToArray();
            return all.Length == 0 ? 170 : all[Mathf.Min(round, all.Length - 1)];
        }

        // ---- What the Knight may bring (user) ----

        /// <summary>
        /// Null if what's worn is within the window; otherwise what to say. At the least: every notch filled, or every charm they
        /// have put on. At the most: overcharmed by one charm, so with the dearest one off, the rest would fit.
        /// </summary>
        public static string Window()
        {
            PlayerData pd = PlayerData.instance;
            int Cost(int n) => pd.GetInt($"charmCost_{n}");
            List<int> worn = pd.equippedCharms.Where(n => Cost(n) > 0).OrderByDescending(Cost).ToList();
            int filled = worn.Sum(Cost), slots = pd.charmSlots;
            if (filled < slots)
            {
                int spare = Enumerable.Range(1, 40).Count(n => pd.GetBool($"gotCharm_{n}") && !pd.equippedCharms.Contains(n) && Cost(n) > 0)
                            + LS.CharmCopies.Count(n => !LS.CharmCopiesWorn.Contains(n));
                if (spare == 0) return null;
                Log($"refused: {filled} of {slots} notches filled, and {spare} charms not worn");
                return GS.HighTableTooFew;
            }
            int off = 0, left = filled;
            foreach (int n in worn) { if (left <= slots) break; left -= Cost(n); off++; }
            if (off <= 1) return null;
            Log($"refused: {filled} of {slots} notches filled; {off} charms over");
            return GS.HighTableTooMany;
        }

        /// <summary>Home, as from the dinner; the lent charms go back behind the white.</summary>
        public static IEnumerator Home() => DinnerParty.Wake(() => LentCharms.TakeBack("the course is won"));
    }

    /// <summary>
    /// Charms put on the Knight for the length of the course, and taken back at its end: off, and out of their collection if they
    /// weren't in it. Written down in the save, in case it's made in the middle of one.
    /// </summary>
    internal static class LentCharms
    {
        private static LocalSettings LS => BorrowedLightMod.LS;

        /// <summary>A charm goes on, and the Knight's masks stay as they are (<see cref="MidnightSnack"/> keeps them).</summary>
        public static bool Keeping { get; private set; }

        private static readonly HashSet<int> offered = new HashSet<int>();

        // Nothing that gives masks or lifeblood, which would be a rest; nothing that does nothing here.
        private static readonly HashSet<int> never = new HashSet<int> { 1, 2, 8, 9, 23, 24, 27, 30, 36, 40 };

        private static bool Fits(int n)
        {
            PlayerData pd = PlayerData.instance;
            if (never.Contains(n) || pd.equippedCharms.Contains(n) || pd.GetBool($"equippedCharm_{n}") || pd.GetInt($"charmCost_{n}") <= 0) return false;
            bool spell = pd.fireballLevel > 0 || pd.quakeLevel > 0 || pd.screamLevel > 0;
            switch (n)
            {
                case 11: return pd.fireballLevel > 0;                                        // Flukenest
                case 16: return pd.hasShadowDash;                                            // Sharp Shadow
                case 19: case 33: return spell;                                              // Shaman Stone, Spell Twister
                case 25: return !pd.brokenCharm_25;                                          // Strength, if it isn't broken
                case 26: return pd.hasCyclone || pd.hasDashSlash || pd.hasUpwardSlash;       // Nailmaster's Glory
                case 31: return pd.hasDash;                                                  // Dashmaster
                default: return true;
            }
        }

        public static void Fresh() => offered.Clear();

        /// <summary>Three to choose from: a cheap one, a middling one and a dear one, where there are such, and none shown before while there are others.</summary>
        public static List<int> Offer(int count)
        {
            PlayerData pd = PlayerData.instance;
            int Cost(int n) => pd.GetInt($"charmCost_{n}");
            List<int> pool = Enumerable.Range(1, 40).Where(Fits).OrderBy(n => offered.Contains(n) ? 1 : 0).ThenBy(_ => Random.value).ToList();
            var picks = new List<int>();
            foreach (Func<int, bool> kind in new Func<int, bool>[] { n => Cost(n) <= 1, n => Cost(n) == 2, n => Cost(n) >= 3 })
            {
                if (picks.Count >= count) break;
                int n = pool.FirstOrDefault(x => kind(x) && !picks.Contains(x));
                if (n > 0) picks.Add(n);
            }
            foreach (int n in pool) { if (picks.Count >= count) break; if (!picks.Contains(n)) picks.Add(n); }
            foreach (int n in picks) offered.Add(n);
            return picks.OrderBy(Cost).ToList();
        }

        public static void Lend(int n)
        {
            PlayerData pd = PlayerData.instance;
            if (!LS.CharmsLent.Contains(n)) LS.CharmsLent.Add(n);
            if (!pd.GetBool($"gotCharm_{n}"))
            {
                if (!LS.CharmsLentNew.Contains(n)) LS.CharmsLentNew.Add(n);
                pd.SetBool($"gotCharm_{n}", true);
            }
            pd.SetBool($"equippedCharm_{n}", true);
            if (!pd.equippedCharms.Contains(n)) pd.equippedCharms.Add(n);
            if (n == 5) pd.blockerHits = 4;   // Baldur Shell, whole; it's mended with the masks otherwise
            Keeping = true;
            try { CharmExchange.RefreshCharms(); }
            finally { Keeping = false; }
            HighTable.Log($"{CharmExchange.Name(n)} ({n}, {pd.GetInt($"charmCost_{n}")} notches) goes on, on loan: {HighTable.Worn()}");
        }

        public static void TakeBack(string why)
        {
            if (LS == null || PlayerData.instance == null || LS.CharmsLent.Count == 0) return;
            PlayerData pd = PlayerData.instance;
            foreach (int n in LS.CharmsLent)
            {
                pd.SetBool($"equippedCharm_{n}", false);
                pd.equippedCharms.Remove(n);
                if (LS.CharmsLentNew.Contains(n)) pd.SetBool($"gotCharm_{n}", false);
            }
            string names = string.Join(", ", LS.CharmsLent.Select(CharmExchange.Name).ToArray());
            LS.CharmsLent.Clear();
            LS.CharmsLentNew.Clear();
            Keeping = true;
            try { if (HeroController.instance != null) CharmExchange.RefreshCharms(); else pd.CalculateNotchesUsed(); }
            finally { Keeping = false; }
            HighTable.Log($"the lent charms go back ({why}): {names}. {HighTable.Worn()}");
        }
    }

    /// <summary>The bell's cord: a blow rings it, while it's wanted.</summary>
    internal sealed class BellCord : MonoBehaviour
    {
        public bool Struck { get; private set; }
        private BoxCollider2D touch;

        public static BellCord On(GameObject cup)
        {
            cup.layer = 19;
            var c = cup.AddComponent<BellCord>();
            c.touch = cup.AddComponent<BoxCollider2D>();
            c.touch.isTrigger = true;
            c.touch.size = DinnerBell.Size;
            c.touch.enabled = false;
            return c;
        }

        public void Wanted(bool on) { Struck = false; touch.enabled = on; }

        /// <summary>Done with: the next to take hold of the bell brings its own.</summary>
        public void Cut() { DestroyImmediate(touch); DestroyImmediate(this); }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Struck || touch == null || !touch.enabled || !other.CompareTag("Nail Attack")) return;
            Struck = true;
            if (StormCourse.Tink != null) StormCourse.Tink.Spawn(Vector3.Lerp(other.bounds.center, transform.position, 0.5f));
        }
    }

    /// <summary>What the charm the Knight stands at is, and what it would cost them: across the top, in the middle.</summary>
    internal sealed class OfferCard : MonoBehaviour
    {
        private CanvasGroup group;
        private Text title, price, words;
        private bool shown;

        public static OfferCard Make()
        {
            GameObject go = Hud.Canvas("BorrowedLight Offer Card", 55, out CanvasGroup group);
            var c = go.AddComponent<OfferCard>();
            c.group = group;
            var back = new GameObject("Back", typeof(RectTransform), typeof(Image));
            back.transform.SetParent(go.transform, false);
            Image shade = back.GetComponent<Image>();
            shade.color = new Color(0f, 0f, 0f, 0.62f);
            shade.raycastTarget = false;
            shade.rectTransform.anchorMin = shade.rectTransform.anchorMax = shade.rectTransform.pivot = new Vector2(0.5f, 1f);
            shade.rectTransform.anchoredPosition = new Vector2(0f, -205f);   // under the masks, however many there are
            shade.rectTransform.sizeDelta = new Vector2(860f, 262f);
            var top = new Vector2(0.5f, 1f);
            c.title = Hud.Label(go.transform, "Name", top, top, new Vector2(0f, -221f), 40, TextAnchor.UpperCenter);
            c.price = Hud.Label(go.transform, "Price", top, top, new Vector2(0f, -277f), 28, TextAnchor.UpperCenter);
            c.price.color = new Color(1f, 0.55f, 0.62f);
            c.words = Hud.Label(go.transform, "Words", top, top, new Vector2(0f, -321f), 26, TextAnchor.UpperCenter);
            c.words.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.words.rectTransform.sizeDelta = new Vector2(800f, 140f);
            return c;
        }

        /// <param name="n">A charm; 0: none.</param>
        public void Say(int n)
        {
            shown = n > 0;
            if (!shown) return;
            PlayerData pd = PlayerData.instance;
            int cost = pd.GetInt($"charmCost_{n}"), over = Mathf.Max(0, pd.charmSlotsFilled + cost - pd.charmSlots), every = Mathf.Max(1, BorrowedLightMod.GS.ExcessHurtEvery);
            int extra = (over + every - 1) / every;
            float bonus = over * Mathf.Max(0f, BorrowedLightMod.GS.ExcessDamagePerNotch), max = BorrowedLightMod.GS.ExcessDamageMax;
            if (max > 0f) bonus = Mathf.Min(bonus, max);
            title.text = CharmExchange.Name(n);
            price.text = $"{cost} notch{(cost == 1 ? "" : "es")}" + (over == 0 ? "" : $", {over} over in all: +{bonus * 100f:0}% damage, hits cost {extra} more");
            words.text = Words(n);
        }

        private static string Words(int n)
        {
            try
            {
                string s = Language.Language.Get($"CHARM_DESC_{n}", "UI");
                if (string.IsNullOrEmpty(s) || s.StartsWith("#")) return "";
                int ours = s.IndexOf("\n<color=", StringComparison.Ordinal);   // the line CharmWorth adds: the price above says it
                if (ours >= 0) s = s.Substring(0, ours);
                s = System.Text.RegularExpressions.Regex.Replace(s.Replace("<br>", "\n").Replace("<page>", "\n"), "<[^>]*>", "");
                return System.Text.RegularExpressions.Regex.Replace(s, @"\s*\n\s*", "\n").Trim();
            }
            catch (Exception) { return ""; }
        }

        private void Update() => group.alpha = Mathf.MoveTowards(group.alpha, shown && Hud.Playing() ? 1f : 0f, Time.unscaledDeltaTime * 5f);
    }

    internal sealed partial class DinnerRoom
    {
        private BellCord cord;
        private OfferCard card;
        private PromptMarker sign;
        private readonly List<SpriteRenderer> plates = new List<SpriteRenderer>();

        private float StandX => bell != null ? bell.transform.position.x : DinnerParty.Middle + 2.4f;

        private void ClearTable()
        {
            PromptArrow.Hide(ref sign);
            if (card != null) Destroy(card.gameObject);
            if (hard) { ScreenNote.Hide(); HighTable.Waking = false; Safety.ControlRestore.Holding = false; }
        }

        private static void Note(string text, int round, int of)
        {
            if (string.IsNullOrEmpty(text)) { ScreenNote.Hide(); return; }
            ScreenNote.Show(text.Replace("{n}", round.ToString()).Replace("{of}", of.ToString()));
        }

        private IEnumerator Trial()
        {
            LentCharms.Fresh();
            while (Knight == null || Knight.cState.transitioning || !Knight.isHeroInPosition) yield return null;
            yield return null;   // the game has the last word on how they came in
            yield return null;
            yield return WakeUp();
            if (bell == null) { Warn("no bell, so no trial; the hole in the floor leads home"); yield break; }

            while (true)
            {
                yield return At(StandX, 1.2f, GS.HighTablePlace, null);
                string no = HighTable.Window();
                if (no == null) break;
                bool read = false;
                Talk.Say(no, afterwards: () => read = true);
                for (float t = 0f; !read && t < 60f; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.3f);
            }

            HighTable.Begin();
            if (seat != null)
            {
                PlayMakerFSM sit = seat.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Sit");
                GameObject word = sit?.FsmVariables.FindFsmGameObject("Prompt")?.Value;
                if (word != null) foreach (PlayMakerFSM f in word.GetComponents<PlayMakerFSM>()) f.SendEvent("DOWN");
                seat.SetActive(false);   // the charms stay as they are from here on
            }
            Walls(true);
            yield return Place();
            cord = BellCord.On(bell.gameObject);

            List<List<string>> rounds = HighTable.Rounds();
            int first = HighTable.First, of = rounds.Count;
            for (int i = 0; i < first; i++)   // begun part of the way in (dev): the charms of the rounds before
            {
                List<int> missed = LentCharms.Offer(Mathf.Max(1, GS.HighTableOffers));
                if (missed.Count > 0) LentCharms.Lend(missed[Random.Range(0, missed.Count)]);
            }
            for (int i = first; i < of; i++)
            {
                Note(GS.HighTableRingNote, i + 1, of);
                cord.Wanted(true);
                yield return At(StandX, 1.2f, GS.HighTableRing, () => cord.Struck);
                cord.Wanted(false);
                HighTable.Log($"the Knight rings for round {i + 1}");
                Ring();
                yield return new WaitForSeconds(0.15f);
                Bow();
                yield return new WaitForSeconds(0.6f);
                Note(GS.HighTableRoundNote, i + 1, of);
                yield return Offer();
                yield return new WaitForSeconds(0.7f);
                yield return Round(rounds[i], i);
            }

            Note(GS.HighTableBellNote, of, of);
            HighTable.Log("the last round is over");
            yield return new WaitForSeconds(0.4f);
            Bow(1.2f);
            cord.Cut();
            yield return null;
            prize = DinnerBell.Free(bell);
            // Off its stand as it is (0.11.37, user), or knocked off it first and picked up from the floor.
            yield return At(StandX, 1.2f, GS.DinnerPrompt, () => prize.Loose);
            bool stood = !prize.Loose;
            if (stood) prize.Close();   // a blow on its way doesn't knock it off now
            while (!stood && !prize.Taken) yield return null;
            HighTable.Log($"the bell is claimed {(stood ? "from its stand" : "from the floor")}");
            ScreenNote.Hide();
            Deity d = DeityTable.Get(BorrowedLightMod.LS.Deity);
            yield return prize.PickUp(() => Card(1.2f, d.RightName, d.RightFavor, RightIcon(d)));
            ChallengeRun.Finish("Right", true);
            yield return new WaitForSeconds(0.25f);
            Bow(3f);
            yield return new WaitForSeconds(0.5f);
            GameManager.instance.StartCoroutine(HighTable.Home());
        }

        private static Sprite RightIcon(Deity d) =>
            (ItemChanger.Finder.GetItem(BlessingPane.RightIcon(d.Id) ?? "")?.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value ?? ShieldAura.Soft();

        // ---- Waking on the throne (user: as if it were a dream) ----

        private IEnumerator WakeUp()
        {
            HeroController hero = Knight;
            PlayMakerFSM sit = seat != null ? seat.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Sit") : null;
            HighTable.Waking = true;
            Safety.ControlRestore.Holding = true;
            FsmState resting = null;
            FsmTransition[] waysUp = null;
            bool sat = false;
            try
            {
                hero.RelinquishControl();
                hero.StopAnimationControl();
                Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
                if (body != null) body.velocity = Vector2.zero;
                hero.transform.position = new Vector3(seat != null ? seat.transform.position.x : DinnerParty.Middle, DinnerParty.Floor + 1.5f, hero.transform.position.z);
                Ground(hero.gameObject, DinnerParty.Floor);
                FocusTakeover.Play(hero, "Idle");
                if (sit != null)
                {
                    seat.SetActive(true);
                    StartCoroutine(Seat());
                    for (float t = 0f; t < 3f && sit.ActiveStateName != "Idle" && sit.ActiveStateName != "In Range"; t += Time.deltaTime) yield return null;
                    resting = sit.FsmStates.FirstOrDefault(s => s.Name == "Resting");
                    if (resting != null) { waysUp = resting.Transitions; resting.Transitions = new FsmTransition[0]; }
                    // The seat's own way of sitting down, without the little jump's sound.
                    List<AudioPlayerOneShotSingle> sounds = sit.FsmStates.FirstOrDefault(s => s.Name == "Start Rest")?.Actions.OfType<AudioPlayerOneShotSingle>().Where(a => a.Enabled).ToList() ?? new List<AudioPlayerOneShotSingle>();
                    foreach (AudioPlayerOneShotSingle a in sounds) a.Enabled = false;
                    sit.SetState("Start Rest");
                    for (float t = 0f; t < 3f && !(sit.ActiveStateName == "Resting" && PlayerData.instance.atBench); t += Time.deltaTime) yield return null;
                    foreach (AudioPlayerOneShotSingle a in sounds) a.Enabled = true;
                    sat = sit.ActiveStateName == "Resting";
                }
                if (sat) FocusTakeover.Play(hero, "Sitting Asleep");
                hero.SetHazardRespawn(hero.transform.position, hero.cState.facingRight);
                yield return new WaitForSeconds(Mathf.Max(0.2f, GS.HighTableWhite));   // the view has the time to settle on the throne
                HighTable.Clear();
                HighTable.Log($"the Knight {(sat ? "sleeps on the throne" : "stands before the throne: they couldn't be seated")}");
                yield return new WaitForSeconds(1.3f);
                if (sat)
                {
                    yield return new WaitForSeconds(Mathf.Clamp(FocusTakeover.Play(hero, "Wake To Sit"), 0.1f, 2f));
                    FocusTakeover.Play(hero, "Sit Idle");
                }
            }
            finally
            {
                if (resting != null && waysUp != null) resting.Transitions = waysUp;
                HighTable.Waking = false;
                Safety.ControlRestore.Holding = false;
                HighTable.Clear();
                if (!sat && hero != null) { hero.StartAnimationControl(); hero.RegainControl(); }
            }
        }

        // ---- The bell ----

        /// <summary>Until the Knight stands at a place and presses Up there, or something else happens.</summary>
        private IEnumerator At(float x, float reach, string word, Func<bool> orElse)
        {
            if (string.IsNullOrEmpty(word)) word = "Inspect"; else PromptArrow.Words.Add(word);
            while (true)
            {
                if (orElse != null && orElse()) break;
                HeroController hero = Knight;
                bool can = hero != null && InputHandler.Instance != null && Mathf.Abs(hero.transform.position.x - x) < reach && hero.transform.position.y > DinnerParty.Floor
                           && hero.CanInput() && hero.cState.onGround && !PlayerData.instance.atBench && !Hud.InventoryShowing();
                if (can && sign == null) sign = PromptArrow.Show(gameObject, new Vector3(x, Over(bell), -2.5f), word);
                else if (!can) PromptArrow.Hide(ref sign);
                if (can && InputHandler.Instance.inputActions.up.WasPressed) break;
                yield return null;
            }
            PromptArrow.Hide(ref sign);
        }

        /// <summary>Just over the bell, or over where it hangs when it's there.</summary>
        private static float Over(tk2dSpriteAnimator cup)
        {
            Renderer r = cup != null ? cup.GetComponent<Renderer>() : null;
            return Mathf.Clamp(r != null ? r.bounds.max.y + 0.8f : 0f, DinnerParty.Floor + 3f, DinnerParty.Floor + 7.5f);
        }

        private static void Hold(HeroController hero, float facing)
        {
            hero.RelinquishControl();
            hero.StopAnimationControl();
            Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = Vector2.zero;
            if (facing > hero.transform.position.x) hero.FaceRight(); else hero.FaceLeft();
        }

        private static void Free(HeroController hero)
        {
            hero.StartAnimationControl();
            hero.RegainControl();
        }

        /// <summary>Back on the stand it came from (user).</summary>
        private IEnumerator Place()
        {
            HeroController hero = Knight;
            Hold(hero, StandX);
            yield return new WaitForSeconds(Mathf.Clamp(FocusTakeover.Play(hero, "Collect Normal 1"), 0.15f, 1f));
            FocusTakeover.Play(hero, "Collect Normal 2");
            Renderer cup = bell.GetComponent<Renderer>();
            if (cup != null) cup.enabled = true;
            bell.Play("Bell_idle");
            MidnightSnack.Ring(1.35f, 0.5f);
            HighTable.Log("the bell is back on its stand");
            yield return new WaitForSeconds(0.3f);
            yield return new WaitForSeconds(Mathf.Clamp(FocusTakeover.Play(hero, "Collect Normal 3"), 0.1f, 1f));
            Free(hero);
        }

        // ---- Three charms, one of which goes on ----

        private IEnumerator Offer()
        {
            List<int> charms = LentCharms.Offer(Mathf.Max(1, GS.HighTableOffers));
            if (charms.Count == 0) { Warn("no charms left to offer"); yield break; }
            if (card == null) card = OfferCard.Make();
            HighTable.Log($"offered: {string.Join(", ", charms.Select(n => $"{CharmExchange.Name(n)} ({PlayerData.instance.GetInt($"charmCost_{n}")})").ToArray())}");
            const float apart = 4.6f, high = 2.5f;
            float[] places = charms.Select((n, i) => DinnerParty.Middle + (i - (charms.Count - 1) / 2f) * apart).ToArray();
            foreach (SpriteRenderer old in plates) if (old != null) Destroy(old.gameObject);
            plates.Clear();
            for (int i = 0; i < charms.Count; i++)
            {
                var go = new GameObject($"BorrowedLight Offered Charm ({charms[i]})");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.position = new Vector3(places[i], DinnerParty.Floor + high, -0.03f);
                var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
                glow.transform.SetParent(go.transform, false);
                glow.sprite = ShieldAura.Soft();
                glow.color = new Color(1f, 1f, 1f, 0f);
                glow.transform.localPosition = new Vector3(0f, 0f, 0.01f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = CharmExchange.Icon(charms[i]) ?? ShieldAura.Soft();
                r.color = new Color(1f, 1f, 1f, 0f);
                float w = Mathf.Max(r.sprite.bounds.size.x, r.sprite.bounds.size.y), g = glow.sprite != null ? Mathf.Max(glow.sprite.bounds.size.x, glow.sprite.bounds.size.y) : 0f;
                float size = w > 0f ? 1.25f / w : 1f;
                go.transform.localScale = Vector3.one * size;
                if (g > 0f) glow.transform.localScale = Vector3.one * (3.2f / g / size);
                plates.Add(r);
            }

            string word = string.IsNullOrEmpty(GS.HighTableTake) ? "Inspect" : GS.HighTableTake;
            PromptArrow.Words.Add(word);
            int at = -1, taken = -1;
            float since = 0f;
            while (taken < 0)
            {
                since += Time.deltaTime;
                for (int i = 0; i < plates.Count; i++)
                {
                    float k = Mathf.Clamp01(since / 0.5f - i * 0.25f);
                    Shade(plates[i], k, i == at ? 0.5f : 0.22f);
                    plates[i].transform.position = new Vector3(places[i], DinnerParty.Floor + high + 0.12f * Mathf.Sin(Time.time * 1.7f + i * 2.1f), -0.03f);
                }
                HeroController hero = Knight;
                int near = -1;
                if (since > 0.9f && hero != null && InputHandler.Instance != null && hero.cState.onGround && hero.CanInput() && !Hud.InventoryShowing())
                    for (int i = 0; i < places.Length; i++)
                        if (Mathf.Abs(hero.transform.position.x - places[i]) < 1.5f) near = i;
                if (near != at)
                {
                    PromptArrow.Hide(ref sign);
                    at = near;
                    card.Say(at < 0 ? 0 : charms[at]);
                    if (at >= 0) sign = PromptArrow.Show(gameObject, new Vector3(places[at], DinnerParty.Floor + high + 1.7f, -2.5f), word);
                }
                if (at >= 0 && InputHandler.Instance.inputActions.up.WasPressed) taken = at;
                yield return null;
            }
            PromptArrow.Hide(ref sign);
            card.Say(0);

            HeroController knight = Knight;
            Hold(knight, places[taken]);
            float reachUp = Mathf.Clamp(FocusTakeover.Play(knight, "Collect Normal 1"), 0.15f, 1f);
            Vector3 from = plates[taken].transform.position;
            for (float t = 0f; t < reachUp; t += Time.deltaTime)
            {
                float k = t / reachUp;
                for (int i = 0; i < plates.Count; i++) if (i != taken) Shade(plates[i], 1f - k, 0.2f);
                plates[taken].transform.position = Vector3.Lerp(from, knight.transform.position + Vector3.back * 0.03f, k * k);
                yield return null;
            }
            foreach (SpriteRenderer p in plates) if (p != null) Destroy(p.gameObject);
            plates.Clear();
            FocusTakeover.Play(knight, "Collect Normal 2");
            LentCharms.Lend(charms[taken]);
            Retainer.Speak();
            yield return new WaitForSeconds(0.3f);
            yield return new WaitForSeconds(Mathf.Clamp(FocusTakeover.Play(knight, "Collect Normal 3"), 0.1f, 1f));
            Free(knight);
        }

        private static void Shade(SpriteRenderer charm, float k, float glow)
        {
            if (charm == null) return;
            charm.color = new Color(1f, 1f, 1f, k);
            foreach (SpriteRenderer g in charm.GetComponentsInChildren<SpriteRenderer>())
                if (g != charm) g.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(g.color.a, glow * k, Time.deltaTime * 2f));
        }

        // ---- A round ----

        private IEnumerator Round(List<string> names, int round)
        {
            var guests = new List<Guest>();
            for (int i = 0; i < names.Count; i++)
            {
                Guest g = Invite(names[i]);
                if (g == null) continue;
                StartCoroutine(WalkIn(g, guests.Count % 2 == 0, guests.Count / 2 * 0.9f));
                if (g.Name == "Gorgeous Husk") StartCoroutine(Heavy(g));
                guests.Add(g);
            }
            Guest mould = Invite("Kingsmould");
            if (mould != null)
            {
                if (mould.Health != null) mould.Health.hp = HighTable.GuardHealth(round);
                List<SpriteRenderer> armour = Armour();
                if (armour.Count > 0) StartCoroutine(Gather(mould, armour));
                else StartCoroutine(WalkIn(mould, guests.Count % 2 == 0, 0.5f, "Run", 8f, g => StartCoroutine(Rouse(g))));
                StartCoroutine(Remains(mould));
                guests.Add(mould);
            }
            int masks = PlayerData.instance.health + PlayerData.instance.healthBlue;
            HighTable.Log($"round {round + 1}: {string.Join(", ", guests.Select(g => $"{g.Name} ({g.Health?.hp ?? 0})").ToArray())}");
            float since = Time.time;
            yield return new WaitForSeconds(0.5f);
            while (guests.Any(g => !g.Gone)) yield return null;
            HighTable.Log($"round {round + 1} over in {Time.time - since:0.0} s; {masks} masks going in, {PlayerData.instance.health + PlayerData.instance.healthBlue} coming out");
            yield return new WaitForSeconds(1.4f);
        }

        /// <summary>A Gorgeous Husk comes down as heavily as he did when he was the host.</summary>
        private IEnumerator Heavy(Guest g)
        {
            while (!g.Arrived && g.Body != null) yield return null;
            PlayMakerFSM mind = g.Body != null ? g.Body.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Attack") : null;
            bool down = false;
            while (mind != null && !g.Gone)
            {
                bool landed = mind.ActiveStateName == "Attack Recover";
                if (landed && !down) Slam(g.Body.transform.position.x);
                down = landed;
                yield return null;
            }
        }

        /// <summary>What's left of a Kingsmould.</summary>
        private static List<SpriteRenderer> Armour() => FindObjectsOfType<SpriteRenderer>()
            .Where(r => r.sprite != null && (r.sprite.name.StartsWith("death_armour") || r.sprite.name == "death_sickle")).ToList();

        /// <summary>His armour, lying where it fell, pulls itself together, and he gets up out of it as he does in the palace.</summary>
        private IEnumerator Gather(Guest g, List<SpriteRenderer> armour)
        {
            foreach (SpriteRenderer r in armour)
            {
                foreach (MonoBehaviour m in r.GetComponents<MonoBehaviour>()) m.enabled = false;   // what makes it bounce and spin
                foreach (Collider2D c in r.GetComponents<Collider2D>()) c.enabled = false;
                Rigidbody2D body = r.GetComponent<Rigidbody2D>();
                if (body != null) { body.velocity = Vector2.zero; body.simulated = false; }
            }
            // Where most of it lies, but not on top of the Knight.
            float x = Mathf.Clamp(armour.Average(r => r.transform.position.x), 47.5f, 72.5f), knight = Knight.transform.position.x;
            if (Mathf.Abs(x - knight) < 4.5f) x = knight > DinnerParty.Middle ? knight - 6f : knight + 6f;
            Vector3[] from = armour.Select(r => r.transform.position).ToArray();
            float[] turned = armour.Select(r => r.transform.eulerAngles.z).ToArray();
            Vector3[] to = armour.Select((r, i) => new Vector3(x + Random.Range(-0.6f, 0.6f), DinnerParty.Floor + Random.Range(0.5f, 2.6f), from[i].z)).ToArray();
            float over = Mathf.Max(0.2f, GS.HighTableGather);
            HighTable.Log($"the armour pulls itself together at x {x:0.0} ({armour.Count} pieces)");
            for (float t = 0f; t < over; t += Time.deltaTime)
            {
                for (int i = 0; i < armour.Count; i++)
                {
                    if (armour[i] == null) continue;
                    float k = Mathf.Clamp01((t / over - 0.25f * i / armour.Count) / 0.75f);
                    // A shiver where it lies, then up and in.
                    Vector3 p = Vector3.Lerp(from[i], to[i], k * k * k);
                    if (k < 0.35f) p += (Vector3)Random.insideUnitCircle * 0.05f;
                    armour[i].transform.position = p;
                    armour[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(turned[i], 0f, k * k));
                }
                yield return null;
            }
            foreach (SpriteRenderer r in armour) if (r != null) { r.gameObject.SetActive(false); Destroy(r.gameObject); }
            Transform b = g.Body.transform;
            b.position = new Vector3(x, DinnerParty.Floor + 1.5f, b.position.z);
            Face(b, Knight.transform.position.x > x);
            g.Body.SetActive(true);
            g.Arrived = true;
            Ground(g.Body, DinnerParty.Floor);
            PlayMakerFSM mind = g.Body.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Guard");
            for (float t = 0f; t < 0.5f && !g.Gone && mind != null && mind.ActiveStateName != "Rest" && mind.ActiveStateName != "Wake"; t += Time.deltaTime) yield return null;
            if (!g.Gone && mind != null && mind.ActiveStateName == "Rest") mind.SetState("Wake");   // it opens him to blows too
        }
    }
}
