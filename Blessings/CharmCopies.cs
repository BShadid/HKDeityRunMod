using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ItemChanger;
using ItemChanger.UIDefs;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// (0.9.231) The Excess's charm copies. A Charm Token, spent at the market's exchange machine,
    /// copies one charm the Knight owns, from a short list; the copy is a charm of its own (an SFCore
    /// custom charm, with its own slot in the charm screen and the original's notch cost), and worn
    /// together with the original it doubles the original's effect:
    ///
    ///   Quick Slash (32)          the swing's cooldown and length shortened by Quick Slash's ratio again
    ///   Strength (25)             nail +100% (not +50%)
    ///   Heart (23)                +2 more masks
    ///   Greed (24)                Geo +40% (not +20%)
    ///   Longnail (18)             reach +15% more (additive with Mark of Pride: 1.4 becomes 1.55)
    ///   Mark of Pride (13)        reach +25% more
    ///   Soul Catcher (20)         +3 more soul a hit (+2 into the reserve)
    ///   Soul Eater (21)           +8 more (+6)
    ///   Shaman Stone (19)         spell damage times CopyShamanExtra (1.33) again
    ///   Heavy Blow (15)           nail knockback times CopyHeavyBlowExtra (1.5) again
    ///   Grubsong (3)              its soul when hit, again (15, or 25 with Grubberfly's Elegy)
    ///   Stalwart Shell (4)        Stalwart's invulnerability after a hit, doubled
    ///   Sprintmaster (37)         its run-speed bonus added again
    ///   Fury of the Fallen (6)    at one mask, nail +150% (not +75%)
    ///   Quick Focus (7)           the focus's drain time times CopyQuickFocusFactor (0.66) again
    ///   Deep Focus (34)           a focus heals 4 masks, at Deep Focus's pace and cost
    ///   Lifeblood Heart (8)       +2 more lifeblood
    ///   Lifeblood Core (9)        +4 more lifeblood
    ///
    /// A copy does nothing without its original worn (nor while a fragile original is broken). Each
    /// original can be copied once. An original with a copy can't be traded away. The copies' state
    /// lives in the save's LocalSettings (by the original's number) and is put back on each load.
    /// </summary>
    internal static class CharmCopies
    {
        public static readonly int[] Copyable = { 32, 25, 23, 24, 18, 13, 20, 21, 19, 15, 3, 4, 37, 6, 7, 34, 8, 9 };

        private static readonly Dictionary<int, CopyCharm> byOriginal = new Dictionary<int, CopyCharm>();
        private static readonly Dictionary<int, int> originalById = new Dictionary<int, int>();
        private static Sprite tokenSprite;

        public static Sprite TokenSprite => tokenSprite != null ? tokenSprite : (tokenSprite = LoadToken("charm_token"));

        /// <summary>0.9.294: the token's pictures (Godhome's charm binding icon), as wide on the pickup message as an 87.5-pixel picture (0.9.295, the user: 30% smaller; the Blessing page sizes its own).</summary>
        internal static Sprite LoadToken(string name) => LoadEmbedded(name, 87.5f);

        /// <summary>From the mod's constructor: SFCore must have every custom charm before the charm screen is built.</summary>
        public static void Register()
        {
            foreach (int n in Copyable)
            {
                try
                {
                    var c = new CopyCharm(n);
                    byOriginal[n] = c;
                    originalById[c.Id] = n;
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Charm copies: couldn't register a copy of charm {n}: {e.Message}"); }
            }
            BorrowedLightMod.Instance.Log($"Charm copies: {byOriginal.Count} copy charms registered (ids {(originalById.Count > 0 ? $"{originalById.Keys.Min()}-{originalById.Keys.Max()}" : "none")})");
        }

        /// <summary>The original a copy's charm number stands for, or 0 if it isn't a copy.</summary>
        public static int OriginalOf(int id) => originalById.TryGetValue(id, out int n) ? n : 0;

        private static LocalSettings LS => BorrowedLightMod.LS;
        public static bool Owns(int original) => LS != null && LS.CharmCopies.Contains(original);

        /// <summary>The copy worn with its original (unbroken): the original's effect doubled.</summary>
        public static bool Doubled(int original)
        {
            LocalSettings ls = LS;
            PlayerData pd = PlayerData.instance;
            if (ls == null || pd == null || !ls.IsBorrowedLight || !ls.CharmCopies.Contains(original) || !ls.CharmCopiesWorn.Contains(original)) return false;
            if (!pd.GetBool($"equippedCharm_{original}")) return false;
            if (original >= 23 && original <= 25 && pd.GetBool($"brokenCharm_{original}")) return false;
            return true;
        }

        // ---- tokens and the machine ----

        public static int Tokens => LS?.CharmTokens ?? 0;

        /// <summary>Charms that can be copied now: owned, on the list, not copied already.</summary>
        public static List<int> CanCopy()
        {
            PlayerData pd = PlayerData.instance;
            return Copyable.Where(n => pd.GetBool($"gotCharm_{n}") && !Owns(n)).ToList();
        }

        public static bool Redeem(int original, out string why)
        {
            why = null;
            if (Tokens <= 0) { why = "You have no Charm Token."; return false; }
            if (!Copyable.Contains(original)) { why = "That charm can't be copied."; return false; }
            if (Owns(original)) { why = "That charm has a copy already."; return false; }
            if (!PlayerData.instance.GetBool($"gotCharm_{original}")) { why = "You don't have that charm."; return false; }
            if (!byOriginal.TryGetValue(original, out CopyCharm c)) { why = "The copy couldn't be made (see the log)."; return false; }
            LS.CharmTokens--;
            LS.CharmCopies.Add(original);
            LS.CharmCopiesNew.Add(original);
            c.GiveCharm(true);
            try { RefreshSprites(); } catch (Exception) { }
            BorrowedLightMod.Instance.Log($"Charm copies: a Charm Token spent on {Name(original)} (copy charm {c.Id}); {LS.CharmTokens} token(s) left");
            return true;
        }

        /// <summary>The Blessing page's row: tokens held and the charms copied (null outside the Excess, before any token).</summary>
        public static string TokenLine()
        {
            LocalSettings ls = LS;
            if (ls == null || !ls.IsBorrowedLight || BlessingRules.Current?.Id != "Excess") return null;
            if (ls.CharmTokensEarned == 0 && ls.CharmTokens == 0 && ls.CharmCopies.Count == 0) return null;
            string held = $"{ls.CharmTokens} Charm Token{(ls.CharmTokens == 1 ? "" : "s")}";
            string made = ls.CharmCopies.Count == 0 ? "spend one at the exchange machine to copy a charm"
                : "copied: " + string.Join(", ", Copyable.Where(ls.CharmCopies.Contains).Select(Name).ToArray());
            return $"{held}: {made}";
        }

        public static string Name(int n) => Economy.CharmExchange.Name(n);

        /// <summary>What a copy does, worn with its original.</summary>
        public static string Effect(int n)
        {
            switch (n)
            {
                case 32: return "The nail swings faster again, by Quick Slash's measure.";
                case 25: return "The nail's bonus damage is doubled: +100%.";
                case 23: return "Two more masks.";
                case 24: return "Foes drop more Geo again: +40% in all.";
                case 18: return "The nail reaches further again: +15%.";
                case 13: return "The nail reaches further again: +25%.";
                case 20: return "Three more soul for each strike (two once the vessel is full).";
                case 21: return "Eight more soul for each strike (six once the vessel is full).";
                case 19: return "Spells strike harder again.";
                case 15: return "The nail knocks foes back further again.";
                case 3: return "Soul when struck, again.";
                case 4: return "Stalwart Shell's moment of safety after a blow lasts twice as long.";
                case 37: return "Its burst of speed added again.";
                case 6: return "At a single mask, the nail deals +150% damage, not +75%.";
                case 7: return "Focus gathers faster again.";
                case 34: return "Each focus heals four masks, at Deep Focus's pace and soul cost.";
                case 8: return "Two more masks of lifeblood.";
                case 9: return "Four more masks of lifeblood.";
                default: return "Its effect doubled.";
            }
        }

        // ---- the copies' state, from the save ----

        /// <summary>
        /// The save's copies put back on their charms (got, worn, new) and in the worn list, with the
        /// notches counted again. On loading a save, on a new game, and once more in the first room.
        /// </summary>
        public static void Sync(string why)
        {
            LocalSettings ls = LS;
            PlayerData pd = PlayerData.instance;
            foreach (var kv in byOriginal)
            {
                bool got = ls != null && ls.IsBorrowedLight && ls.CharmCopies.Contains(kv.Key);
                bool worn = got && ls.CharmCopiesWorn.Contains(kv.Key);
                kv.Value.RestoreCharmState(new SFCore.EasyCharmState { GotCharm = got, IsEquipped = worn, IsNew = got && ls.CharmCopiesNew.Contains(kv.Key) });
                if (pd == null) continue;
                int id = kv.Value.Id;
                if (worn && !pd.equippedCharms.Contains(id)) pd.equippedCharms.Add(id);
                if (!worn && pd.equippedCharms.Contains(id)) pd.equippedCharms.Remove(id);
            }
            if (pd != null)
            {
                try { pd.CalculateNotchesUsed(); } catch (Exception) { }
            }
            if (ls != null && ls.CharmCopies.Count > 0)
                BorrowedLightMod.Instance.Log($"Charm copies ({why}): {string.Join(", ", ls.CharmCopies.Select(n => Name(n) + (ls.CharmCopiesWorn.Contains(n) ? " (worn)" : "")).ToArray())}; {ls.CharmTokens} token(s)");
        }

        // ---- the pictures and the charm screen ----

        private static bool spritesLogged;
        private static GameCameras gridOf;
        private static readonly Dictionary<int, PlayMakerFSM> grid = new Dictionary<int, PlayMakerFSM>();
        private static readonly Dictionary<int, SpriteRenderer> originalsOnScreen = new Dictionary<int, SpriteRenderer>();
        private static readonly Dictionary<int, GameObject> backboards = new Dictionary<int, GameObject>();
        private static readonly HashSet<int> gridLogged = new HashSet<int>();

        /// <summary>
        /// Each copy's picture is its original's (Unbreakable ones too), in the game's charm icon list
        /// and on the charm screen's collection, a little tinted there. SFCore put the token's picture
        /// in at startup, before the game's charm pictures existed.
        ///
        /// 0.9.232: the copies' empty places (SFCore's backboards, "BB 41" on) show only for copies
        /// owned: they were two rows of empty notches on every save. An owned copy's picture is made to
        /// show (its "Sprite" switched on, its picture set), and logged once.
        /// </summary>
        public static void RefreshSprites()
        {
            CharmIconList icons = CharmIconList.Instance;
            if (icons == null || icons.spriteList == null) return;
            int set = 0;
            foreach (var kv in byOriginal)
            {
                int id = kv.Value.Id;
                if (id < 0 || id >= icons.spriteList.Length) continue;
                Sprite s = null;
                try { s = icons.GetSprite(kv.Key); } catch (Exception) { }
                if (s == null) continue;
                icons.spriteList[id] = s;
                kv.Value.Picture = s;
                set++;
            }
            FindGrid();
            int shown = 0;
            foreach (var kv in byOriginal)
            {
                int id = kv.Value.Id;
                bool owned = kv.Value.GotCharm;
                if (backboards.TryGetValue(id, out GameObject bb) && bb != null && bb.activeSelf != owned) bb.SetActive(owned);
                if (!grid.TryGetValue(id, out PlayMakerFSM f) || f == null) continue;
                Sprite pic = id < icons.spriteList.Length ? icons.spriteList[id] : null;
                var obj = f.FsmVariables.FindFsmObject("Charm Sprite");
                if (obj != null && pic != null) obj.Value = pic;
                Transform child = f.transform.Find("Sprite");
                SpriteRenderer sr = child != null ? child.GetComponent<SpriteRenderer>() : f.GetComponentInChildren<SpriteRenderer>(true);
                if (sr == null) continue;
                if (pic != null) sr.sprite = pic;
                if (!owned) continue;
                if (child != null && !child.gameObject.activeSelf) child.gameObject.SetActive(true);
                sr.enabled = true;
                // Faded in and out with the screen as its original is (a copy left at no alpha stayed unseen).
                float a = originalsOnScreen.TryGetValue(kv.Key, out SpriteRenderer osr2) && osr2 != null ? osr2.color.a : sr.color.a;
                sr.color = new Color(0.86f, 0.8f, 1f, a);
                shown++;
                if (gridLogged.Add(id))
                    BorrowedLightMod.Instance.Log($"Charm copies: {Name(kv.Key)}'s copy on the charm screen: {f.gameObject.name} at ({f.transform.position.x:0.00}, {f.transform.position.y:0.00}), " +
                        $"{(f.gameObject.activeInHierarchy ? "showing" : "switched off")}, picture {(sr.sprite != null ? sr.sprite.name : "none")}, state {f.ActiveStateName}; " +
                        $"backboard {(bb != null ? bb.name : "not found")}; new {kv.Value.IsNew}");
            }
            if (!spritesLogged)
            {
                spritesLogged = true;
                BorrowedLightMod.Instance.Log($"Charm copies: pictures set for {set} copies in the icon list; on the charm screen {grid.Count} copy places and {backboards.Count} backboards found, {shown} owned");
            }
        }

        private static void FindGrid()
        {
            GameCameras gc = GameCameras.instance;
            if (gc == null || gc.hudCamera == null) return;
            if (gridOf == gc && grid.Count > 0 && grid.Values.All(f => f != null)) return;
            gridOf = gc;
            grid.Clear();
            backboards.Clear();
            originalsOnScreen.Clear();
            foreach (PlayMakerFSM f in gc.hudCamera.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                if (f.FsmName != "charm_show_if_collected") continue;
                var idVar = f.FsmVariables.FindFsmInt("ID");
                if (idVar == null) continue;
                if (OriginalOf(idVar.Value) != 0) grid[idVar.Value] = f;
                else if (byOriginal.ContainsKey(idVar.Value))
                {
                    Transform pic = f.transform.Find("Sprite");
                    SpriteRenderer osr = pic != null ? pic.GetComponent<SpriteRenderer>() : f.GetComponentInChildren<SpriteRenderer>(true);
                    if (osr != null) originalsOnScreen[idVar.Value] = osr;
                }
            }
            foreach (Transform t in gc.hudCamera.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Backboards") continue;
                foreach (Transform b in t)
                    if (b.name.StartsWith("BB ") && int.TryParse(b.name.Substring(3), out int id) && OriginalOf(id) != 0) backboards[id] = b.gameObject;
            }
        }

        /// <summary>Each frame the inventory is open: an owned copy's picture as faded as its original's.</summary>
        private static void FollowFade()
        {
            foreach (var kv in byOriginal)
            {
                if (!kv.Value.GotCharm || !grid.TryGetValue(kv.Value.Id, out PlayMakerFSM f) || f == null) continue;
                if (!originalsOnScreen.TryGetValue(kv.Key, out SpriteRenderer o) || o == null) continue;
                Transform child = f.transform.Find("Sprite");
                SpriteRenderer sr = child != null ? child.GetComponent<SpriteRenderer>() : null;
                if (sr != null && !Mathf.Approximately(sr.color.a, o.color.a)) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, o.color.a);
            }
        }

        /// <summary>Puts the copies' places right each time the inventory opens, and a few times while it's open.</summary>
        private sealed class ScreenWatch : MonoBehaviour
        {
            private bool was;
            private float next;
            private void Update()
            {
                bool now = Hud.InventoryShowing();
                if (now && (!was || Time.unscaledTime >= next))
                {
                    next = Time.unscaledTime + 0.5f;
                    try { CharmScreenRows.Refresh(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Charm screen: its rows: {e.Message}"); }
                    try { RefreshSprites(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Charm copies: the charm screen: {e.Message}"); }
                }
                else if (now && grid.Count > 0)
                {
                    try { FollowFade(); } catch (Exception) { }
                }
                was = now;
            }
        }

        private static Sprite LoadEmbedded(string name, float asWide)
        {
            try
            {
                using (Stream s = typeof(CharmCopies).Assembly.GetManifestResourceStream($"BorrowedLight.Resources.{name}.png"))
                {
                    if (s == null) return null;
                    var bytes = new byte[s.Length];
                    s.Read(bytes, 0, bytes.Length);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.LoadImage(bytes, true);
                    tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f * tex.width / asWide);
                    sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    return sp;
                }
            }
            catch (Exception) { return null; }
        }

        // ---- the effects ----

        private static FieldInfo slashMantis, slashLongnail, geoSmall, geoMedium, geoLarge;
        private static float baseStalwart = -1f;
        private static bool stalwartSet;
        private static readonly System.Random rng = new System.Random();
        private static readonly HashSet<int> loggedEffects = new HashSet<int>();

        private static void Note(int n, string what)
        {
            if (loggedEffects.Add(n)) BorrowedLightMod.Instance.Log($"Charm copies: doubled {Name(n)}: {what}");
        }

        public static void Hook()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            slashMantis = typeof(NailSlash).GetField("mantis", any);
            slashLongnail = typeof(NailSlash).GetField("longnail", any);
            geoSmall = typeof(HealthManager).GetField("smallGeoDrops", any);
            geoMedium = typeof(HealthManager).GetField("mediumGeoDrops", any);
            geoLarge = typeof(HealthManager).GetField("largeGeoDrops", any);

            var watch = new GameObject("BorrowedLight Charm Copies Screen");
            UnityEngine.Object.DontDestroyOnLoad(watch);
            watch.AddComponent<ScreenWatch>();

            // The copies' worn state, as the charm screen changes it, kept in the save.
            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (LS == null) return value;
                if (name.StartsWith("equippedCharm_") && int.TryParse(name.Substring(14), out int id))
                {
                    int orig = OriginalOf(id);
                    if (orig != 0) { if (value) LS.CharmCopiesWorn.Add(orig); else LS.CharmCopiesWorn.Remove(orig); }
                }
                else if (name.StartsWith("newCharm_") && int.TryParse(name.Substring(9), out int nid))
                {
                    int orig = OriginalOf(nid);
                    if (orig != 0 && !value) LS.CharmCopiesNew.Remove(orig);
                }
                else if (name == nameof(PlayerData.atBench) && value) RefreshSprites();
                return value;
            };

            // Hits: Strength, Fury, Shaman Stone, Heavy Blow.
            On.HealthManager.Hit += (orig, self, hit) =>
            {
                try
                {
                    if (LS != null && LS.IsBorrowedLight && LS.CharmCopiesWorn.Count > 0) hit = Hit(hit);
                }
                catch (Exception) { }
                orig(self, hit);
            };

            // Greed: more Geo, before the game's own +20%.
            On.HealthManager.Die += (orig, self, dir, type, ignoreEvasion) =>
            {
                try { if (Doubled(24)) MoreGeo(self); } catch (Exception) { }
                orig(self, dir, type, ignoreEvasion);
            };

            // Heart: two more masks (with Joni's Blessing, its share of lifeblood instead).
            ModHooks.CharmUpdateHook += (pd, hero) =>
            {
                try
                {
                    if (Doubled(23))
                    {
                        if (pd.GetBool(nameof(PlayerData.equippedCharm_27)))
                            pd.SetInt(nameof(PlayerData.joniHealthBlue), (int)((pd.GetInt(nameof(PlayerData.maxHealthBase)) + 4) * 1.4f));
                        else
                        {
                            pd.SetInt(nameof(PlayerData.maxHealth), pd.GetInt(nameof(PlayerData.maxHealthBase)) + 4);
                            hero.MaxHealth();
                        }
                        Note(23, $"{pd.GetInt(nameof(PlayerData.maxHealth))} masks");
                    }
                    Stalwart(hero);
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Charm copies: the charm update: {e.Message}"); }
            };

            // Lifeblood Heart and Core: their lifeblood again.
            ModHooks.BlueHealthHook += () =>
            {
                int more = 0;
                if (Doubled(8)) more += 2;
                if (Doubled(9)) more += 4;
                if (more > 0) Note(more == 2 ? 8 : 9, $"+{more} lifeblood");
                return more;
            };

            // Soul Catcher and Soul Eater: their soul again.
            ModHooks.SoulGainHook += amount =>
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null || amount <= 0) return amount;
                bool full = pd.GetInt(nameof(PlayerData.MPCharge)) >= pd.GetInt(nameof(PlayerData.maxMP));
                int more = 0;
                if (Doubled(20)) { more += full ? 2 : 3; Note(20, "+3 soul a strike"); }
                if (Doubled(21)) { more += full ? 6 : 8; Note(21, "+8 soul a strike"); }
                return amount + more;
            };

            // Grubsong: soul when struck, again.
            On.HeroController.TakeDamage += (orig, self, go, side, amount, hazard) =>
            {
                PlayerData pd = PlayerData.instance;
                int before = pd != null ? pd.health + pd.healthBlue : 0;
                orig(self, go, side, amount, hazard);
                try
                {
                    if (pd != null && pd.health + pd.healthBlue < before && Doubled(3))
                    {
                        int soul = pd.GetBool(nameof(PlayerData.equippedCharm_35)) ? self.GRUB_SOUL_MP_COMBO : self.GRUB_SOUL_MP;
                        self.AddMPCharge(soul);
                        Note(3, $"+{soul} soul when struck");
                    }
                }
                catch (Exception) { }
            };

            // Quick Slash: its ratio again, for this swing only.
            On.HeroController.DoAttack += (orig, self) =>
            {
                if (!Doubled(32) || self.ATTACK_COOLDOWN_TIME <= 0f || self.ATTACK_DURATION <= 0f) { orig(self); return; }
                float cool = self.ATTACK_COOLDOWN_TIME_CH, dur = self.ATTACK_DURATION_CH;
                self.ATTACK_COOLDOWN_TIME_CH = cool * cool / self.ATTACK_COOLDOWN_TIME;
                self.ATTACK_DURATION_CH = dur * dur / self.ATTACK_DURATION;
                try { orig(self); }
                finally { self.ATTACK_COOLDOWN_TIME_CH = cool; self.ATTACK_DURATION_CH = dur; }
                Note(32, $"cooldown {cool * cool / self.ATTACK_COOLDOWN_TIME:0.###} (one Quick Slash: {cool:0.###})");
            };

            // Sprintmaster: its bonus again, for this step only.
            On.HeroController.Move += (orig, self, dir) =>
            {
                if (!Doubled(37)) { orig(self, dir); return; }
                float ch = self.RUN_SPEED_CH, combo = self.RUN_SPEED_CH_COMBO;
                float bonus = Mathf.Max(0f, ch - self.RUN_SPEED);
                self.RUN_SPEED_CH = ch + bonus;
                self.RUN_SPEED_CH_COMBO = combo + bonus;
                try { orig(self, dir); }
                finally { self.RUN_SPEED_CH = ch; self.RUN_SPEED_CH_COMBO = combo; }
                Note(37, $"run speed {ch + bonus:0.##} (one Sprintmaster: {ch:0.##})");
            };

            // Quick Focus: the drain quicker again.
            On.HeroController.StartMPDrain += (orig, self, time) =>
            {
                if (Doubled(7)) { time *= Mathf.Clamp(BorrowedLightMod.GS.CopyQuickFocusFactor, 0.2f, 1f); Note(7, $"focus drain {time:0.####} s a soul"); }
                orig(self, time);
            };

            // Deep Focus: a focus's heal doubled (four masks), pace and cost as they were.
            On.HeroController.AddHealth += (orig, self, amount) =>
            {
                if (amount > 0 && Doubled(34) && Focusing(self)) { amount *= 2; Note(34, $"a focus's heal doubled (+{amount} at once)"); }
                orig(self, amount);
            };

            // Longnail and Mark of Pride: their reach again.
            On.NailSlash.StartSlash += (orig, self) =>
            {
                orig(self);
                try { Reach(self); } catch (Exception) { }
            };
        }

        private static PlayMakerFSM spellControl;
        private static bool Focusing(HeroController hero)
        {
            if (spellControl == null || spellControl.gameObject != hero.gameObject)
                spellControl = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spell Control");
            string state = spellControl != null ? spellControl.ActiveStateName : null;
            return state != null && state.StartsWith("Focus Heal");
        }

        private static HitInstance Hit(HitInstance hit)
        {
            PlayerData pd = PlayerData.instance;
            if (hit.AttackType == AttackTypes.Nail)
            {
                if (Doubled(25)) { hit.Multiplier *= 2f / 1.5f; Note(25, "nail +100%"); }
                if (Doubled(6) && pd.health == 1) { hit.Multiplier *= 2.5f / 1.75f; Note(6, "nail +150% at one mask"); }
                if (Doubled(15)) { hit.MagnitudeMultiplier *= Mathf.Max(1f, BorrowedLightMod.GS.CopyHeavyBlowExtra); Note(15, "knockback further"); }
            }
            else if (hit.AttackType == AttackTypes.Spell && Doubled(19))
            {
                hit.Multiplier *= Mathf.Max(1f, BorrowedLightMod.GS.CopyShamanExtra);
                Note(19, $"spells x{BorrowedLightMod.GS.CopyShamanExtra:0.##}");
            }
            return hit;
        }

        private static void MoreGeo(HealthManager hm)
        {
            // +20% of the drops now: the game's own +20% then lands on the larger count (1.4 in all).
            foreach (FieldInfo f in new[] { geoSmall, geoMedium, geoLarge })
            {
                if (f == null) continue;
                int n = (int)f.GetValue(hm);
                if (n <= 0) continue;
                float extra = n * (0.2f / 1.2f);
                int add = (int)extra + (rng.NextDouble() < extra - (int)extra ? 1 : 0);
                f.SetValue(hm, n + add);
            }
            Note(24, "Geo +40%");
        }

        private static void Reach(NailSlash slash)
        {
            bool mantis = slashMantis != null && (bool)slashMantis.GetValue(slash);
            bool longnail = slashLongnail != null && (bool)slashLongnail.GetValue(slash);
            float extra = (longnail && Doubled(18) ? 0.15f : 0f) + (mantis && Doubled(13) ? 0.25f : 0f);
            if (extra <= 0f) return;
            float m = 1f + (longnail ? 0.15f : 0f) + (mantis ? 0.25f : 0f);
            slash.transform.localScale *= (m + extra) / m;
            if (longnail && Doubled(18)) Note(18, $"reach x{m + extra:0.##}");
            if (mantis && Doubled(13)) Note(13, $"reach x{m + extra:0.##}");
        }

        /// <summary>Stalwart Shell's invulnerability doubled while it's doubled; put back otherwise.</summary>
        public static void Stalwart(HeroController hero)
        {
            if (hero == null) return;
            if (baseStalwart < 0f) baseStalwart = hero.INVUL_TIME_STAL;
            bool want = Doubled(4);
            if (want == stalwartSet) return;
            stalwartSet = want;
            hero.INVUL_TIME_STAL = want ? baseStalwart * 2f : baseStalwart;
            if (want) Note(4, $"invulnerability {hero.INVUL_TIME_STAL:0.##} s (one Stalwart: {baseStalwart:0.##} s)");
        }
    }

    /// <summary>(0.9.231) A copy of a charm: an SFCore custom charm with the original's cost and picture.</summary>
    internal sealed class CopyCharm : SFCore.EasyCharm
    {
        public readonly int Original;
        public Sprite Picture;

        public CopyCharm(int original) { Original = original; }

        protected override Sprite GetSpriteInternal() => Picture != null ? Picture : CharmCopies.TokenSprite;
        protected override string GetName() => $"{CharmCopies.Name(Original)} (Copy)";
        protected override string GetDescription() =>
            $"A copy of {CharmCopies.Name(Original)}, made with a Charm Token. Worn with the original: {CharmCopies.Effect(Original)}\n\nIt does nothing on its own.";
        protected override int GetCharmCost()
        {
            try { return PlayerData.instance != null ? PlayerData.instance.GetInt($"charmCost_{Original}") : 1; }
            catch (Exception) { return 1; }
        }
    }

    /// <summary>(0.9.231) The Excess's Charm Token: spent at the exchange machine to copy a charm.</summary>
    public class CharmTokenItem : AbstractItem
    {
        public static CharmTokenItem Make() => new CharmTokenItem
        {
            name = "BorrowedLight_Charm_Token",
            UIDef = new MsgUIDef
            {
                name = new BoxedString("Charm Token"),
                shopDesc = new BoxedString("Spend it at the market's exchange machine to copy a charm you own."),
                sprite = new CharmTokenSprite(),
            },
        };

        public override void GiveImmediate(GiveInfo info)
        {
            BorrowedLightMod.LS.CharmTokens++;
            BorrowedLightMod.LS.CharmTokensEarned++;
            BorrowedLightMod.Instance.Log($"Charm copies: a Charm Token received ({BorrowedLightMod.LS.CharmTokens} held)");
            TokenShine.Arm();
        }
    }

    /// <summary>The token's picture, from the mod's own files.</summary>
    public class CharmTokenSprite : ISprite
    {
        [Newtonsoft.Json.JsonIgnore] public Sprite Value => CharmCopies.TokenSprite;
        public ISprite Clone() => (ISprite)MemberwiseClone();
    }
}
