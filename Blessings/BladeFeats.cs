using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Blade's feats (0.9.145; reworked in 0.9.147), Blade runs only, kept for the rest of the run.
    /// Any damage taken breaks a feat: Lifeblood, hazards and the Shade's blows all count.
    ///
    /// - **Untouched**: a guardian beaten without a blow taken in its arena. Each one makes the
    ///   Knight's nail arts charge faster: <see cref="GlobalSettings.BladeChargePerFeat"/> (7%) of the
    ///   charge time each, up to <see cref="GlobalSettings.BladeChargeMax"/> (42%, six of them). With
    ///   <see cref="GlobalSettings.BladeIaiFeats"/> (6) or more and Nailmaster's Glory worn, the charge
    ///   takes only <see cref="GlobalSettings.BladeIaiCharge"/> (0.08 s): the arts come out almost
    ///   the moment the nail is drawn back.
    /// - **Flawless**: a whole descent cleared without a blow, the guardian included (so it's an
    ///   Untouched too). It also gives a training voucher: spent with a Nailmaster in their dojo, on
    ///   an art the Knight already knows, it trains that art further. A trained art is drawn by
    ///   holding past the charge into a second one (see BladeOvercharge, 0.9.160). (What training
    ///   does to each art is still to come.)
    ///
    /// The look: a card over each guardian beaten unhit; the nail's slashes take on more of a pale
    /// gold with each one, all gold at the Iai; the loop report names a voucher; the Blessing page
    /// keeps count.
    /// </summary>
    internal static class BladeFeats
    {
        private static LocalSettings LS => BorrowedLightMod.LS;
        private static bool IsBlade => LS != null && LS.IsBorrowedLight && BlessingRules.Current?.Id == "Blade";

        /// <summary>Guardians beaten without a blow taken this run.</summary>
        public static int Unhit => IsBlade ? LS.BladeUnhitGuardians : 0;

        /// <summary>How much of a nail art's charge is taken off now (0 to 0.42).</summary>
        public static float ChargeCut => Mathf.Clamp(Unhit * BorrowedLightMod.GS.BladeChargePerFeat, 0f, Mathf.Clamp01(BorrowedLightMod.GS.BladeChargeMax));

        /// <summary>Six guardians beaten unhit and Nailmaster's Glory worn: the arts draw at once.</summary>
        public static bool Iai => Unhit >= BorrowedLightMod.GS.BladeIaiFeats && GloryWorn;

        /// <summary>Nailmaster's Glory worn and not cracked by Brittle (0.9.221: the field is read straight, past Brittle's hook).</summary>
        public static bool GloryWorn => PlayerData.instance != null && PlayerData.instance.equippedCharm_26 && Run.TitheEffects.CrackedNow() != 26;

        public static void Hook()
        {
            FeatHud.Install();
            BladeOvercharge.Install();   // the second charge, for trained arts (0.9.160)
            ShadeStroke.Install();   // trained Great Slash (0.9.166)
            BladeIai.Install();          // trained Dash Slash: the delayed cut (0.9.170)
            BladeWard.Install();         // trained Cyclone Slash: the clash ward (0.9.178)
            Safety.GravityGuard.Install();   // a Knight left floating gets gravity back, and what left them is logged (0.9.185)
            ModHooks.LanguageGetHook += TrainedWords;   // the teaching's last message, for the trained art (0.9.182)
            ModHooks.HeroUpdateHook += () =>
            {
                HeroController hero = HeroController.instance;
                if (hero == null) return;
                ApplyCharge(hero);
                Tint(hero);
            };
        }

        // ---- The feats ----

        /// <summary>The Knight steps into a guardian's arena: the count of blows starts here.</summary>
        public static void OnArenaEntered()
        {
            if (!IsBlade) return;
            LS.BladeArenaHits = LS.LoopHits;
        }

        /// <summary>The guardian has fallen in a fight just fought: untouched since entering, Untouched.</summary>
        public static void OnGuardianDefeated(string name)
        {
            if (!IsBlade || LS.BladeArenaHits < 0) return;
            int taken = LS.LoopHits - LS.BladeArenaHits;
            LS.BladeArenaHits = -1;
            if (taken > 0)
            {
                BorrowedLightMod.Instance.Log($"Blade feats: {name} beaten, but the Knight was hit {taken} time(s) in the arena");
                return;
            }
            LS.BladeUnhitGuardians++;
            int n = LS.BladeUnhitGuardians, iai = BorrowedLightMod.GS.BladeIaiFeats;
            BorrowedLightMod.Instance.Log($"Blade feats: {name} beaten without a scratch (Untouched, {n} this run); nail arts charge {ChargeCut * 100:0}% faster" +
                (n >= iai ? $", and with Nailmaster's Glory in {BorrowedLightMod.GS.BladeIaiCharge:0.00} s" : ""));
            string sub = n == iai ? "Wear Nailmaster's Glory, and the arts are drawn before the eye can follow."
                : n > iai ? "The arts draw faster than thought."
                : $"Nail arts charge faster ({n} of {iai}).";
            Run.FinaleCard.Show("THE BLADE SEES ONE", "UNTOUCHED", sub);
        }

        /// <summary>
        /// 0.9.223: the Blade's first blow of a descent is saved there and then. The count of blows was
        /// only written when the game next saved, so closing the game (Alt+F4) rather than quitting left
        /// no trace of it and the replay could still be Flawless. Once a descent; what else the save
        /// holds is as a Save and Quit would leave it (AbandonLoop puts the Geo back).
        /// </summary>
        public static void OnHurtInDescent()
        {
            if (!IsBlade || LS.LoopHits != 1 || LS.HurtAbandonedLoop == LS.LoopsCompleted + 1) return;
            GameManager.instance.StartCoroutine(SaveHurt(LS.LoopsCompleted + 1));
        }

        private static System.Collections.IEnumerator SaveHurt(int loop)
        {
            // The next frame, while the blow's own freeze hides the write; later if a door or the like has the Knight.
            yield return null;
            while (true)
            {
                if (LS == null || !LS.LoopActive || LS.LoopsCompleted + 1 != loop) yield break;
                HeroController hero = HeroController.instance;
                GameManager gm = GameManager.instance;
                if (hero == null || gm == null || hero.cState.dead || PlayerData.instance.health + PlayerData.instance.healthBlue <= 0) yield break;   // a death is the game's own to save
                if (!hero.cState.transitioning && gm.gameState == GlobalEnums.GameState.PLAYING) break;
                yield return null;
            }
            Challenges.ChallengeRun.SaveNow($"Blade feats: first blow of loop {loop} saved; closing the game won't buy a Flawless replay");
        }

        /// <summary>A descent ends without a blow taken in all of it: Flawless, and a training voucher.</summary>
        public static string OnLoopComplete(int loop)
        {
            if (!IsBlade) return null;
            LS.BladeArenaHits = -1;
            if (LS.LoopHits > 0) return null;
            if (LS.HurtAbandonedLoop == loop)
            {
                BorrowedLightMod.Instance.Log($"Blade feats: loop {loop} cleared without a scratch, but it was quit out of once hurt: not Flawless, no voucher");
                return "Not one blow this time. But the descent was abandoned once already, wounded: no voucher.";
            }
            LS.BladeVouchers++;
            voucherPromptDue = true;   // shown once the loop report is closed (0.9.168)
            BorrowedLightMod.Instance.Log($"Blade feats: loop {loop} cleared without a scratch (Flawless): a training voucher ({LS.BladeVouchers} held)");
            return "Flawless: not one blow all descent. A training voucher, for a Nailmaster's dojo.";
        }

        /// <summary>For the Blessing page.</summary>
        public static string Summary()
        {
            if (!IsBlade) return null;
            var lines = new System.Collections.Generic.List<string>();
            if (Unhit > 0) lines.Add(Iai ? $"Untouched {Unhit}: nail arts draw at once (Nailmaster's Glory)"
                : $"Untouched {Unhit}: nail arts charge {ChargeCut * 100:0}% faster");
            return lines.Count == 0 ? null : string.Join("\n", lines.ToArray());
        }

        /// <summary>
        /// The Blessing page's voucher row (0.9.148), beside the map's shop picture: vouchers held and
        /// arts trained. Null (no row) until the first voucher.
        /// </summary>
        public static string VoucherLine()
        {
            if (!IsBlade || (LS.BladeVouchers <= 0 && LS.BladeArtsTrained.Count == 0)) return null;
            string held = LS.BladeVouchers > 0
                ? $"Training voucher{(LS.BladeVouchers == 1 ? "" : "s")} x{LS.BladeVouchers}: spend with a Nailmaster in their dojo"
                : "No training vouchers left";
            return LS.BladeArtsTrained.Count > 0 ? $"{held}\nTrained: {string.Join(", ", LS.BladeArtsTrained.Select(ArtName).ToArray())}" : held;
        }

        private static Sprite voucherSprite;
        private static bool voucherPromptDue;

        /// <summary>
        /// The voucher's picture (0.9.168): the game's unused treasure map, "inv_item__0007_treasure_map",
        /// if it's loaded, else the mod's copy of it, else (as before) the map as Iselda's shop shows it.
        /// </summary>
        public static Sprite VoucherSprite()
        {
            if (voucherSprite != null) return voucherSprite;
            voucherSprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(x => x != null && x.name == "inv_item__0007_treasure_map");
            string from = "the game";
            if (voucherSprite == null)
            {
                try { voucherSprite = new ItemChanger.Internal.SpriteManager(typeof(BorrowedLightMod).Assembly, "BorrowedLight.Resources.").GetSprite("voucher_map"); from = "the mod's copy"; }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade feats: no treasure map picture ({e.Message})"); }
            }
            if (voucherSprite != null) { BorrowedLightMod.Instance.Log($"Blade feats: the voucher's picture is the treasure map from {from}"); return voucherSprite; }
            try { voucherSprite = new ItemChanger.ItemChangerSprite("ShopIcons.Map").Value; }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade feats: no ShopIcons.Map ({e.Message})"); }
            if (voucherSprite == null)
            {
                try { voucherSprite = (ItemChanger.Finder.GetItem("Crossroads_Map")?.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value; }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade feats: no map picture for the vouchers ({e.Message})"); }
            }
            return voucherSprite;
        }

        private static Sprite mapPrompt;

        /// <summary>The picture the game shows when the first map is had, else the mod's copy of it.</summary>
        private static Sprite MapPromptSprite()
        {
            if (mapPrompt != null) return mapPrompt;
            mapPrompt = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(x => x != null && (x.name == "Map_prompt" || x.name == "map_prompt"));
            if (mapPrompt == null)
            {
                try { mapPrompt = new ItemChanger.Internal.SpriteManager(typeof(BorrowedLightMod).Assembly, "BorrowedLight.Resources.").GetSprite("map_prompt"); }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade feats: no map prompt picture ({e.Message})"); }
            }
            return mapPrompt;
        }

        private sealed class HeldSprite : ItemChanger.ISprite
        {
            public Sprite Held;
            public Sprite Value => Held;
            public ItemChanger.ISprite Clone() => (ItemChanger.ISprite)MemberwiseClone();
        }

        /// <summary>
        /// After a Flawless loop's report (0.9.168): the big pickup prompt, as for the first map, with the
        /// voucher's picture and the pickup sound, saying what it's for.
        /// </summary>
        /// <summary>
        /// The game's prompt draws in its own font, which may have no Japanese (0.9.192): every text on
        /// screen showing one of these words is given a font that has it. Plain UI text takes the Japanese
        /// font; the game's TextMeshPro text takes a TextMeshPro font asset whose name says Japanese, if
        /// it has one loaded. What was done is logged once.
        /// </summary>
        private static System.Collections.IEnumerator JapaneseFonts(string[] words)
        {
            var done = new List<string>();
            var fixedKeys = new HashSet<string>();   // 0.9.220: the key alone (done's lines carry a note, so it never matched: 626 repeats)
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                foreach (Component c in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
                {
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    Type type = c.GetType();
                    PropertyInfo text = type.GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                    if (text == null || text.PropertyType != typeof(string)) continue;
                    string value = text.GetValue(c, null) as string;
                    if (string.IsNullOrEmpty(value) || !words.Any(w => value.Contains(w))) continue;
                    string key = $"{c.gameObject.name}/{type.Name}";
                    if (!fixedKeys.Add(key)) continue;
                    if (c is UnityEngine.UI.Text ui)
                    {
                        if (Hud.JapaneseFont != null) ui.font = Hud.JapaneseFont;
                        done.Add(key + (Hud.JapaneseFont != null ? " (font set)" : " (no font)"));
                        continue;
                    }
                    PropertyInfo fontProp = type.GetProperty("font", BindingFlags.Instance | BindingFlags.Public);
                    UnityEngine.Object asset = fontProp == null ? null : Resources.FindObjectsOfTypeAll(fontProp.PropertyType)
                        .FirstOrDefault(a => a != null && new[] { "jp", "ja", "japan", "cjk", "noto" }.Any(h => a.name.ToLowerInvariant().Contains(h)));
                    if (asset != null) fontProp.SetValue(c, asset, null);
                    done.Add(key + (asset != null ? $" (font {asset.name})" : $" (no Japanese {fontProp?.PropertyType.Name ?? "font"} loaded: {string.Join(", ", (fontProp == null ? new UnityEngine.Object[0] : Resources.FindObjectsOfTypeAll(fontProp.PropertyType)).Where(a => a != null).Select(a => a.name).Distinct().Take(12).ToArray())})"));
                }
            }
            BorrowedLightMod.Instance.Log($"Blade feats: the voucher's Japanese text: {(done.Count > 0 ? string.Join("; ", done.GroupBy(d => d).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key).ToArray()) : "none of its words found on screen")}");   // 0.9.194: repeats counted, not listed
        }

        public static void ShowVoucherPrompt()
        {
            if (!voucherPromptDue) return;
            voucherPromptDue = false;
            // The first map's own prompt picture (0.9.169; the treasure map stays on the Blessing page).
            Sprite pic = MapPromptSprite() ?? VoucherSprite();
            if (pic == null) return;
            // 0.9.192: after a descent whose guardian fell to the finisher, in Japanese (just this once).
            bool ja = BorrowedLightMod.LS != null && BorrowedLightMod.LS.JapaneseReportLoop == BorrowedLightMod.LS.LoopsCompleted && BorrowedLightMod.LS.JapaneseReportLoop > 0;
            if (ja) BorrowedLightMod.LS.JapaneseReportLoop = 0;
            try
            {
                var ui = new ItemChanger.UIDefs.BigUIDef
                {
                    name = new ItemChanger.BoxedString(ja ? "修行券" : "Training Voucher"),
                    shopDesc = new ItemChanger.BoxedString(""),
                    sprite = new HeldSprite { Held = VoucherSprite() ?? pic },
                    bigSprite = new HeldSprite { Held = pic },
                    take = new ItemChanger.BoxedString(ja ? "刃の神より" : "The Blade grants"),
                    descOne = new ItemChanger.BoxedString(ja ? "一撃も受けぬ降下の証。ネイルマスターの道場へ持ち込めば" : "Its mark, for a descent without a blow. Bring it to a Nailmaster's dojo"),
                    descTwo = new ItemChanger.BoxedString(ja ? "釘の技を最初の溜めの先へと鍛えられる。" : "to train a nail art past its first charge."),
                };
                // Any other words it has (the button lines, whatever this ItemChanger calls them) left blank, not missing.
                foreach (FieldInfo f in ui.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                    if (f.FieldType == typeof(ItemChanger.IString) && f.GetValue(ui) == null) f.SetValue(ui, new ItemChanger.BoxedString(""));
                Safety.ControlRestore.Holding = true;   // the prompt holds the Knight; not to be handed back under it
                Action pause = Safety.ControlRestore.NoPause();
                ui.SendMessage(ItemChanger.MessageType.Big, () => { Safety.ControlRestore.Holding = false; pause(); });
                BorrowedLightMod.Instance.Log($"Blade feats: the training voucher's prompt shown{(ja ? " (in Japanese)" : "")}");
                if (ja) GameManager.instance.StartCoroutine(JapaneseFonts(new[] { "修行券", "刃の神より", "一撃も受けぬ" }));
            }
            catch (Exception e)
            {
                Safety.ControlRestore.Holding = false;
                BorrowedLightMod.Instance.LogWarn($"Blade feats: couldn't show the voucher's prompt: {e.Message}");
            }
        }

        // ---- Nail art charge ----

        private static HeroController chargeHero;
        private static FieldInfo chargeDefault, chargeCharm, chargeNow, chargeBegin;
        private static float baseDefault, baseCharm, baseBegin;
        private static float setDefault = -1f, setCharm = -1f, setBegin = -1f;
        private static bool chargeWarned;

        private static void ApplyCharge(HeroController hero)
        {
            if (hero != chargeHero)
            {
                chargeHero = hero;
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type t = typeof(HeroController);
                chargeDefault = t.GetField("NAIL_CHARGE_TIME_DEFAULT", any);
                chargeCharm = t.GetField("NAIL_CHARGE_TIME_CHARM", any);
                chargeNow = t.GetField("nailChargeTime", any);
                // The wait before the charge shows at all (0.9.150): most of the hold in play was this,
                // so it's cut by the same share.
                chargeBegin = t.GetField("NAIL_CHARGE_BEGIN_TIME", any);
                setDefault = setCharm = setBegin = -1f;
                if (chargeDefault == null || chargeCharm == null)
                {
                    if (!chargeWarned) BorrowedLightMod.Instance.LogWarn("Blade feats: the Knight's controller has no NAIL_CHARGE_TIME_DEFAULT/CHARM; nail arts keep their charge time");
                    chargeWarned = true;
                    chargeDefault = chargeCharm = null;
                    return;
                }
                baseDefault = (float)chargeDefault.GetValue(hero);
                baseCharm = (float)chargeCharm.GetValue(hero);
                baseBegin = chargeBegin != null && chargeBegin.FieldType == typeof(float) ? (float)chargeBegin.GetValue(hero) : -1f;
                BorrowedLightMod.Instance.Scout($"Blade feats: nail art charge {baseDefault:0.00} s, {baseCharm:0.00} s with Nailmaster's Glory" +
                    (baseBegin >= 0f ? $"; the charge shows after {baseBegin:0.00} s held" : $"; no NAIL_CHARGE_BEGIN_TIME field (the wait before the charge shows stays); the controller's charge fields: {ChargeFields(hero)}") +
                    (chargeNow == null ? " (no nailChargeTime field: the new time takes hold at the next charm change)" : ""));
            }
            if (chargeDefault == null) return;

            float cut = ChargeCut;
            float wantDefault = baseDefault * (1f - cut);
            float wantCharm = Iai ? Mathf.Min(baseCharm, Mathf.Max(0.01f, BorrowedLightMod.GS.BladeIaiCharge)) : baseCharm * (1f - cut);
            float wantBegin = baseBegin < 0f ? -1f
                : Iai ? Mathf.Min(baseBegin, Mathf.Max(0.01f, BorrowedLightMod.GS.BladeIaiCharge) * 0.5f)
                : baseBegin * (1f - cut);
            if (Mathf.Approximately(wantDefault, setDefault) && Mathf.Approximately(wantCharm, setCharm) && Mathf.Approximately(wantBegin, setBegin)) return;
            chargeDefault.SetValue(hero, wantDefault);
            chargeCharm.SetValue(hero, wantCharm);
            if (wantBegin >= 0f) chargeBegin.SetValue(hero, wantBegin);
            setBegin = wantBegin;
            bool glory = GloryWorn;
            if (chargeNow != null) chargeNow.SetValue(hero, glory ? wantCharm : wantDefault);
            if (setDefault >= 0f && (wantDefault < setDefault - 0.001f || wantCharm < setCharm - 0.001f))
                BorrowedLightMod.Instance.Log($"Blade feats: nail arts now charge in {(glory ? wantCharm : wantDefault):0.00} s{(wantBegin >= 0f ? $", showing after {wantBegin:0.00} s" : "")}{(Iai ? " (Iai)" : "")}");
            setDefault = wantDefault;
            setCharm = wantCharm;
        }

        /// <summary>Every field of the Knight's controller named for a charge, with its value (to find the wait before the charge shows).</summary>
        private static string ChargeFields(HeroController hero)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            return string.Join(", ", typeof(HeroController).GetFields(any)
                .Where(f => f.Name.IndexOf("charge", StringComparison.OrdinalIgnoreCase) >= 0 && (f.FieldType == typeof(float) || f.FieldType == typeof(bool) || f.FieldType == typeof(int)))
                .Select(f => $"{f.Name}={f.GetValue(hero)}").ToArray());
        }

        // ---- The look ----

        private static readonly string[] Slashes = { "Slash", "AltSlash", "UpSlash", "DownSlash" };
        private static readonly Color Gold = new Color(1f, 0.88f, 0.5f, 1f);
        private static float tinted = -1f;
        private static HeroController tintedHero;

        /// <summary>The nail's slashes: paler gold with each guardian beaten unhit, all gold at the Iai.</summary>
        private static float GoldShare
        {
            get
            {
                int iai = Mathf.Max(1, BorrowedLightMod.GS.BladeIaiFeats);
                return Iai ? 1f : Unhit > 0 ? 0.2f + 0.6f * Mathf.Min(Unhit, iai) / iai : 0f;
            }
        }

        /// <summary>The nail's colour now: white, or the slashes' gold (0.9.200: the inventory's nail matches it).</summary>
        internal static Color NailColour => Color.Lerp(Color.white, Gold, GoldShare);

        private static void Tint(HeroController hero)
        {
            float t = GoldShare;
            if (Mathf.Approximately(t, tinted) && hero == tintedHero) return;
            tinted = t;
            tintedHero = hero;
            Transform attacks = hero.transform.Find("Attacks");
            if (attacks == null) return;
            Color c = Color.Lerp(Color.white, Gold, t);
            foreach (string name in Slashes)
            {
                Transform s = attacks.Find(name);
                tk2dSprite sprite = s != null ? s.GetComponent<tk2dSprite>() : null;
                if (sprite != null) sprite.color = c;
            }
        }

        // ---- Training vouchers, spent in the dojos ----

        private static string ArtOf(string npc) => npc == "Mato" ? "Cyclone" : npc == "Sheo" ? "Great" : npc == "Oro" ? "Dash" : null;
        private static string ArtName(string art) => art == "Cyclone" ? "Cyclone Slash" : art == "Great" ? "Great Slash" : art == "Dash" ? "Dash Slash" : art;

        /// <summary>The trained arts' own names (0.9.183), for the teaching's closing message.</summary>
        internal static string TrainedName(string art) => art == "Cyclone" ? "Clash Ward" : art == "Great" ? "Shade Stroke" : art == "Dash" ? "Passing Cut" : ArtName(art);

        /// <summary>The save's flag for an art (the game's own names: Great Slash is hasDashSlash, Dash Slash hasUpwardSlash).</summary>
        private static bool Knows(string art) => PlayerData.instance != null && PlayerData.instance.GetBool(
            art == "Cyclone" ? nameof(PlayerData.hasCyclone) : art == "Great" ? nameof(PlayerData.hasDashSlash) : nameof(PlayerData.hasUpwardSlash));

        private static string Line(string npc, string art) =>
            LS.BladeArtsTrained.Contains(art) ? (npc == "Mato" ? "Go on, then. Spin." : npc == "Sheo" ? "Go. Let the stroke speak." : "You've had your lesson. Leave.")
            : npc == "Mato" ? "A training voucher, stamped by the Blade itself? Hah! Then we go again, from the top. Hold the charge past its first ring, and your Cyclone Slash will spin truer for it."
            : npc == "Sheo" ? "The Blade's own mark... Very well. Let us paint your Great Slash once more. Keep drawing past the first ring; the second is where the stroke lives."
            : npc == "Oro" ? "A voucher. Of course you'd skip the queue. Fine. Your Dash Slash, again. Hold it until it rings twice. Then go."
            : $"Your {ArtName(art)}, then.";

        /// <summary>In a Nailmaster's dojo: with a voucher and their art known (and not yet trained), talking to them spends it.</summary>
        public static void OnDojo(string npc, string scene)
        {
            if (!IsBlade || LS.BladeVouchers <= 0) return;
            string art = ArtOf(npc);
            if (art == null || LS.BladeArtsTrained.Contains(art)) return;
            if (!Knows(art))
            {
                // 0.9.182: in the same visit. Once they've taught it and the Knight is free again, the voucher's on offer.
                BorrowedLightMod.Instance.Log($"Blade feats: a training voucher held, but {npc}'s art isn't learned yet; {npc} teaches it first, then takes the voucher");
                GameManager.instance.StartCoroutine(AfterTeaching(npc, art, scene));
                return;
            }
            GameManager.instance.StartCoroutine(OfferTraining(npc, art, scene));
        }

        private static IEnumerator AfterTeaching(string npc, string art, string scene)
        {
            while (GameManager.instance != null && GameManager.instance.sceneName == scene)
            {
                HeroController h = HeroController.instance;
                if (Knows(art) && h != null && h.acceptingInput && !h.controlReqlinquished)
                {
                    yield return new WaitForSeconds(0.5f);   // their bow and words done
                    if (GameManager.instance.sceneName != scene || LS.BladeVouchers <= 0 || LS.BladeArtsTrained.Contains(art)) yield break;
                    BorrowedLightMod.Instance.Log($"Blade feats: {npc} has taught {ArtName(art)}; the voucher's on offer in the same visit");
                    GameManager.instance.StartCoroutine(OfferTraining(npc, art, scene));
                    yield break;
                }
                yield return new WaitForSeconds(0.25f);
            }
        }

        private static IEnumerator OfferTraining(string npc, string art, string scene)
        {
            yield return new WaitForSeconds(0.5f);   // the room's figures awake first
            GameObject master = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>()
                .Where(f => f.FsmName == "npc_control" && f.gameObject.scene.name == scene && f.gameObject.name.Contains(npc))
                .Select(f => f.gameObject).FirstOrDefault();
            if (master == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade feats: no {npc} found in {scene} to spend a voucher with");
                yield break;
            }
            bool Offered() => !LS.BladeArtsTrained.Contains(art) && LS.BladeVouchers > 0;
            Hub.Talk.Make(master, npc, () => Line(npc, art), () => { if (Offered()) Ask(npc, art, master); }, once: false, replace: true,
                first: () => Offered() ? TakeOut(HeroController.instance) : null);
            BorrowedLightMod.Instance.Log($"Blade feats: {npc} ({master.name}) will take a training voucher for {ArtName(art)}");
        }

        // ---- The voucher in the Knight's hands (0.10.15, user) ----
        //
        // Taken out (the quick map's own pose) before the Nailmaster says a word, held through their words, the Yes or No and
        // the fade, and put away as the room comes back, before the rest of the talk. Until 0.10.15 it came out with the
        // question and stayed out to the end.

        private static bool voucherOut;

        private static IEnumerator TakeOut(HeroController h)
        {
            if (h == null || voucherOut) yield break;
            voucherOut = true;
            yield return Hub.CorniferMap.HoldOut(h);
            GameManager.instance.StartCoroutine(KeepOut(h));
        }

        /// <summary>The pose held, whatever the talk's own machines play on the Knight as one hands over to the next.</summary>
        private static IEnumerator KeepOut(HeroController h)
        {
            string scene = GameManager.instance.sceneName, pose = Hub.CorniferMap.HeldClip(h);
            tk2dSpriteAnimator an = h.GetComponent<tk2dSpriteAnimator>();
            float free = 0f;   // a talk broken off somehow: the Knight isn't left walking about with it
            while (voucherOut && free < 2.5f && h != null && an != null && pose != null && GameManager.instance != null && GameManager.instance.sceneName == scene)
            {
                if (an.CurrentClip == null || an.CurrentClip.name != pose) an.Play(pose);
                free = h.acceptingInput && !h.controlReqlinquished ? free + Time.deltaTime : 0f;
                yield return null;
            }
            if (free >= 2.5f || GameManager.instance == null || GameManager.instance.sceneName != scene) voucherOut = false;
        }

        private static IEnumerator PutAway(float after = 0f)
        {
            if (!voucherOut) yield break;
            if (after > 0f) yield return new WaitForSeconds(after);
            voucherOut = false;
            yield return Hub.CorniferMap.PutAway(HeroController.instance);
        }

        /// <summary>
        /// The game's own Yes/No box (0.9.183) before a voucher is spent, answered through two states
        /// added to the Nailmaster's conversation machine. No answer, no voucher spent; talking again asks again.
        /// </summary>
        private static void Ask(string npc, string art, GameObject master) => GameManager.instance.StartCoroutine(AskWhenFree(npc, art, master));

        /// <summary>The talk's own ending hands control back first; the box opens once it has.</summary>
        private static IEnumerator AskWhenFree(string npc, string art, GameObject master)
        {
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.acceptingInput && !h.controlReqlinquished) break;
                yield return null;
            }
            AskNow(npc, art, master);
        }

        private static void AskNow(string npc, string art, GameObject master)
        {
            PlayMakerFSM convo = master != null ? master.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Conversation Control") : null;
            HeroController hero = HeroController.instance;
            if (convo == null || hero == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade feats: no conversation machine on {npc} to ask with; the voucher is spent without asking");
                Train(npc, art, master);
                return;
            }
            try
            {
                const string ask = "BorrowedLight Voucher Ask", yes = "BorrowedLight Voucher Yes", no = "BorrowedLight Voucher No";
                FsmState askState = convo.GetState(ask);
                if (askState == null)
                {
                    askState = convo.AddState(ask);
                    FsmState yesState = convo.AddState(yes);
                    FsmState noState = convo.AddState(no);
                    askState.AddTransition("YES", yes);
                    askState.AddTransition("NO", no);
                    // 0.9.218: the Yes/No box closed and the HUD slid away, as the master's own "Yes" does
                    // (BOX DOWN YN, OUT, BOX DOWN): left up, the empty box and the HUD stayed through the teaching.
                    // 0.9.221: straight on into the teaching, control kept (set back to Idle first, the
                    // Knight was handed back and the master's "Listen" showed until the fade).
                    yesState.AddLastAction(new Lambda(() => { CloseBoxesAndHud(); Train(npc, art, master, straightOn: true); }));
                    noState.AddLastAction(new Lambda(() =>
                    {
                        PlayMakerFSM.BroadcastEvent("BOX DOWN YN");
                        PlayMakerFSM.BroadcastEvent("BOX DOWN");
                        convo.SetState("Idle");
                        GameManager.instance.StartCoroutine(Declined(master));
                        BorrowedLightMod.Instance.Log($"Blade feats: {npc}'s offer declined; the voucher is kept");
                    }));
                }
                hero.RelinquishControl();
                hero.StopAnimationControl();
                // 0.9.221: the Knight faces the master, the voucher in hand (TakeOut), and the master's "Listen" is
                // put away until it's over.
                if (master != null)
                {
                    if (master.transform.position.x < hero.transform.position.x) hero.FaceLeft(); else hero.FaceRight();
                }
                GameManager.instance.StartCoroutine(TakeOut(hero));   // nothing, if it's out already
                ShowPrompt(master, false);
                convo.SetState(ask);
                ItemChanger.Util.YNUtil.OpenYNDialogue(master, $"Spend a training voucher on {ArtName(art)}?", true);
                BorrowedLightMod.Instance.Log($"Blade feats: {npc} asks before taking the voucher");
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade feats: the Yes/No box couldn't open ({e.Message}); the voucher is spent without asking");
                voucherOut = false;
                HeroController h = HeroController.instance;
                if (h != null) { h.StartAnimationControl(); h.RegainControl(); }
                Train(npc, art, master);
            }
        }

        /// <summary>No: the voucher put away first, then the Knight is the player's again.</summary>
        private static IEnumerator Declined(GameObject master)
        {
            yield return PutAway();
            ShowPrompt(master, true);
            HeroController h = HeroController.instance;
            if (h != null) { h.StartAnimationControl(); h.RegainControl(); }
        }

        private static void CloseBoxesAndHud()
        {
            PlayMakerFSM.BroadcastEvent("BOX DOWN YN");
            PlayMakerFSM.BroadcastEvent("BOX DOWN");
            SlideHud("OUT");
        }

        /// <summary>The game's HUD slid out or back in (its canvas's "Slide Out" machine).</summary>
        private static void SlideHud(string ev)
        {
            object cams = GameCameras.instance;
            GameObject canvas = cams?.GetType().GetField("hudCanvas")?.GetValue(cams) as GameObject;
            PlayMakerFSM slide = canvas != null ? canvas.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Slide Out") : null;
            if (slide != null) slide.SendEvent(ev);
            BorrowedLightMod.Instance.Log($"Blade feats: the HUD sent {ev} ({(slide != null ? "Slide Out" : "no Slide Out machine found")})");
        }

        /// <summary>The master's "Listen" prompt put away or let show again (its "Prompt" machine, on the Prompt Marker).</summary>
        private static void ShowPrompt(GameObject master, bool show)
        {
            if (master == null) return;
            foreach (PlayMakerFSM f in master.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                if (f.FsmName == "npc_control")
                {
                    // Inert while it's away: In Range would raise the prompt again.
                    if (!show && f.FsmStates.Any(x => x.Name == "Inert")) f.SetState("Inert");
                    else if (show && f.ActiveStateName == "Inert") f.SetState("Idle");
                }
                if (f.FsmName == "Prompt" && !show && (f.ActiveStateName == "Up" || f.ActiveStateName == "Go Up") && f.FsmStates.Any(x => x.Name == "Down"))
                    f.SetState("Down");
            }
        }

        private static void Train(string npc, string art, GameObject master, bool straightOn = false)
        {
            if (LS.BladeVouchers <= 0 || !LS.BladeArtsTrained.Add(art)) return;
            LS.BladeVouchers--;
            BorrowedLightMod.Instance.Log($"Blade feats: a training voucher spent with {npc}: {ArtName(art)} trained ({LS.BladeVouchers} vouchers left)");
            GameManager.instance.StartCoroutine(TrainingSequence(npc, art, master, straightOn));
        }

        /// <summary>
        /// The Nailmaster's own teaching, as when the art was first learned (0.9.169): their roar, the
        /// fade, the art's cinematic and the "learned" message, bow and all, by putting their
        /// conversation's machine in its "Roar" state once the voucher's words are done (past its
        /// asking and any price). If that can't be done, the card as before.
        /// </summary>
        private static IEnumerator TrainingSequence(string npc, string art, GameObject master, bool straightOn)
        {
            if (!straightOn) yield return new WaitForSeconds(0.35f);   // the voucher's words closed and handed back
            PlayMakerFSM convo = master != null ? master.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Conversation Control") : null;
            HeroController hero = HeroController.instance;
            if (convo == null || hero == null || !convo.FsmStates.Any(x => x.Name == "Roar"))
            {
                voucherOut = false;
                BorrowedLightMod.Instance.LogWarn($"Blade feats: no teaching to play for {npc} ({(convo == null ? "no conversation machine" : "no Roar state")})");
                Run.FinaleCard.Show($"{npc.ToUpperInvariant()}'S DOJO", ArtName(art).ToUpperInvariant(), "Trained, by the Blade's mark.");
                yield break;
            }
            hero.RelinquishControl();
            hero.StopAnimationControl();
            wordsFor = art;
            LogTeaching(convo, npc);
            // 0.9.221: no roar for a voucher (no yell was found, and Sheo's smock vanished in it):
            // straight into the fade the roar leads to.
            string first = convo.FsmStates.Any(x => x.Name == "Fade") ? "Fade" : "Roar";
            if (first == "Roar") Yell(convo, master, npc);
            convo.SetState(first);
            var path = new System.Collections.Generic.List<string> { first };
            string last = first;
            float began = Time.time, stateAt = Time.time;
            while (Time.time - began < 45f && convo != null)
            {
                string now = convo.ActiveStateName;
                if (now != last)
                {
                    path.Add(now);
                    last = now;
                    stateAt = Time.time;
                    // The cutscene and its message over: the room fades back in over a second, and the voucher goes as it's seen.
                    if (now == "Fade Back") StartCoroutineOn(PutAway(0.6f));
                }
                if (now == "Talk End" || now == "Talk Finish" || now == "End" || now == "Idle" || now == "Repeat") break;
                // The message read and gone, with the machine left waiting on it: on to the bow.
                if (now == "Get Msg" && Time.time - stateAt > 1f && !finishing)
                {
                    finishing = true;
                    StartCoroutineOn(FinishMessage(convo, npc));
                }
                yield return null;
            }
            float took = Time.time - began;
            finishing = false;
            yield return new WaitForSeconds(0.5f);
            yield return PutAway();   // if the room never faded back as it should
            wordsFor = null;
            SlideHud("IN");
            hero = HeroController.instance;
            if (hero != null && !hero.acceptingInput)
            {
                hero.StartAnimationControl();
                hero.RegainControl();
            }
            ShowPrompt(master, true);
            BorrowedLightMod.Instance.Log($"Blade feats: {npc}'s teaching for the trained {ArtName(art)}: {string.Join(" > ", path.ToArray())} ({took:0.0} s)");
        }

        private static bool finishing;
        private static void StartCoroutineOn(IEnumerator routine) => GameManager.instance.StartCoroutine(routine);

        /// <summary>The teaching's states and what they do, once (0.9.183), to see where the yell and the message's end live.</summary>
        private static bool teachingLogged;
        private static void LogTeaching(PlayMakerFSM convo, string npc)
        {
            if (teachingLogged) return;
            teachingLogged = true;
            var lines = new System.Collections.Generic.List<string>();
            foreach (FsmState st in convo.FsmStates)
            {
                bool intoRoar = st.Transitions.Any(t => t.ToState == "Roar");
                if (!(intoRoar || st.Name == "Roar" || st.Name == "Get Msg" || st.Name == "Taught Msg" || st.Name == "Box Up 3" || st.Name == "Bow" || st.Name == "Cinematic End")) continue;
                lines.Add($"  {st.Name}: " + string.Join(" | ", st.Actions.Select(CharmScreenScout.Describe).ToArray())
                    + " -> " + string.Join(", ", st.Transitions.Select(t => $"{t.EventName}:{t.ToState}").ToArray()));
            }
            BorrowedLightMod.Instance.Log($"Blade feats: {npc}'s teaching, the states around the roar and the message:\n{string.Join("\n", lines.ToArray())}");
        }

        /// <summary>
        /// The roar's yell (0.9.183): put straight into "Roar", the yell played by the states leading into it
        /// was skipped. The sounds those states (and Roar) hold are found and one is played with the roar.
        /// </summary>
        private static void Yell(PlayMakerFSM convo, GameObject master, string npc)
        {
            var clips = new System.Collections.Generic.List<AudioClip>();
            foreach (FsmState st in convo.FsmStates.Where(x => x.Transitions.Any(t => t.ToState == "Roar")))
                foreach (FsmStateAction a in st.Actions) Clips(a, clips);
            string where = "the states before the roar";
            if (clips.Count == 0)
            {
                FsmState roar = convo.GetState("Roar");
                if (roar != null) foreach (FsmStateAction a in roar.Actions) Clips(a, clips);
                where = "the roar itself";
            }
            if (clips.Count == 0) { BorrowedLightMod.Instance.Log($"Blade feats: no yell found for {npc}'s roar"); return; }
            AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Count)];
            Sfx.Play(clip);
            BorrowedLightMod.Instance.Log($"Blade feats: {npc}'s yell from {where}: {clip.name} (of {string.Join(", ", clips.Select(c => c.name).Distinct().ToArray())})");
        }

        internal static void Clips(FsmStateAction a, System.Collections.Generic.List<AudioClip> into)
        {
            foreach (FieldInfo f in a.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v;
                try { v = f.GetValue(a); } catch { continue; }
                if (v is AudioClip c) into.Add(c);
                else if (v is FsmObject fo && fo.Value is AudioClip c2) into.Add(c2);
                else if (v is FsmArray fa && fa.Values != null) into.AddRange(fa.Values.OfType<AudioClip>());
                else if (v is FsmObject[] fos) into.AddRange(fos.Where(x => x != null).Select(x => x.Value).OfType<AudioClip>());
                else if (v is AudioClip[] cs) into.AddRange(cs.Where(x => x != null));
            }
        }

        /// <summary>
        /// The message after the cinematic, closed (0.9.183): the machine was left waiting in "Get Msg" for
        /// the message's own end, so the Nailmaster stood in the roar until the 45 s limit. Its message objects
        /// (anything with "Msg" in its name that turned up) are watched; once they're gone, Get Msg's own
        /// way out is taken. None found: after 8 s.
        /// </summary>
        private static IEnumerator FinishMessage(PlayMakerFSM convo, string npc)
        {
            var msgs = UnityEngine.Object.FindObjectsOfType<GameObject>()
                .Where(g => g.activeInHierarchy && g.name.IndexOf("msg", StringComparison.OrdinalIgnoreCase) >= 0 && g.transform.parent == null).ToList();
            float start = Time.time;
            BorrowedLightMod.Instance.Log($"Blade feats: {npc}'s message: watching {(msgs.Count > 0 ? string.Join(", ", msgs.Select(g => g.name).ToArray()) : "nothing (8 s, then on)")}");
            while (convo != null && convo.ActiveStateName == "Get Msg")
            {
                bool gone = msgs.Count > 0 ? msgs.All(g => g == null || !g.activeInHierarchy) : Time.time - start > 8f;
                if (gone)
                {
                    FsmState st = convo.GetState("Get Msg");
                    string evt = st?.Transitions.FirstOrDefault()?.EventName;
                    if (evt != null) convo.SendEvent(evt);
                    BorrowedLightMod.Instance.Log($"Blade feats: {npc}'s message closed; on with {(evt ?? "nothing (no way out)")} after {Time.time - start:0.0} s");
                    yield break;
                }
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ---- The teaching's last message, in the trained art's words (0.9.182) ----

        private static string wordsFor;
        /// <summary>A Nailmaster's teaching under way (0.9.229: the stuck watch excuses it).</summary>
        internal static bool Teaching => wordsFor != null;
        private static readonly System.Collections.Generic.HashSet<string> wordsLogged = new System.Collections.Generic.HashSet<string>();

        /// <summary>
        /// While a voucher's teaching plays, the "mastered" message after the cinematic is the trained art's:
        /// its lines are matched by what they say (the hold line and the release line), the rest left as they are.
        /// Every line asked for in that time is logged once, by key, so they can be named exactly later.
        /// </summary>
        private static string TrainedWords(string key, string sheet, string orig)
        {
            string art = wordsFor;
            if (art == null || string.IsNullOrEmpty(orig)) return orig;
            string now = orig;
            string low = orig.ToLowerInvariant();
            if (low.StartsWith("mastered the")) now = art == "Great" ? "Perfected" : "Perfected the";
            else if (low == ArtName(art).ToLowerInvariant()) now = TrainedName(art);   // the art's name (0.9.183)
            else if (low.Contains("concentrate energy into the nail")) now = "past the first ring, until a second one forms.";
            else if (low.StartsWith("release the button"))
                now = art == "Dash" ? "Release while dashing to cut clean through the first foe in your path."
                    : art == "Great" ? "Release to paint a stroke across every foe within reach, one after another."
                    : "Release while holding up or down to spin a ward that turns blows aside.";
            if (wordsLogged.Add(sheet + "/" + key))
                BorrowedLightMod.Instance.Log($"Blade feats: the teaching asked for {sheet}/{key}: \"{orig}\"{(now != orig ? $" -> \"{now}\"" : "")}");
            return now;
        }
    }
}
