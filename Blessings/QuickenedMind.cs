using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using ItemChanger;
using ItemChanger.UIDefs;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Sage's left favor, Resonance (Quickened Mind until 0.11.9, and still that in the code and the settings; 0.10.22, the user's design; it replaced Quickened, which cast spells 30%
    /// faster): casting different spells gives soul back. A spell gives back a third of its cost for each other kind cast
    /// since it was last cast itself, so the first is full price, a different second gives a third and the third kind two
    /// thirds, and a repeat gives nothing.
    ///
    /// 0.10.23 (user: the words promised it, and it respects the player more): the chain doesn't end at the third. Going
    /// round all three keeps giving two thirds, and going back and forth between two a third. Each cast still has to be
    /// paid for up front, so without the nail a full vessel is four casts either way; with it, one strike a spell keeps the
    /// round going, where the chain that ended took two. <see cref="GlobalSettings.QuickenedMindGoesOn"/> off is the old rule.
    ///
    /// 0.10.26 (user: it's extremely powerful, so they must earn it): the chain is forgotten, all of it, after
    /// <see cref="GlobalSettings.QuickenedMindHold"/> seconds without a spell doing harm (most fights are further apart than
    /// that), and when the Knight loses any health. A blow turned back (Storm Cloak, a shell) loses none. What a spell
    /// already cast was promised is still paid if it hits.
    ///
    /// Always a share of what the spell cost, never a flat amount, or Spell Twister would make it too strong. The soul comes
    /// back only if the spell hits a foe, once per cast; a miss still moves the chain along. It flies home from the foe as the
    /// game's own soul orbs, each worth a third of the cost, so their number is the share.
    ///
    /// A cast is counted where the Knight's "Spell Control" machine takes the soul (<see cref="Casts"/>), and a hit is known
    /// for a spell's by the name of what struck, or of what that hangs from (<see cref="KindOf"/>).
    /// </summary>
    internal static class QuickenedMind
    {
        internal enum Spell { Fireball, Dive, Scream }

        internal sealed class Cast
        {
            public int Cost, Orbs;
            public bool Paid, Hit;          // Hit: it has done harm, whatever it was owed
            public int Soul;                // what it gives back if it hits
            public float At, HitAt = -1f;   // when it was cast, and when it hit
        }

        /// <summary>The states that take a spell's soul.</summary>
        private static readonly Dictionary<string, Spell> Casts = new Dictionary<string, Spell>
        {
            ["Fireball 1"] = Spell.Fireball, ["Fireball 2"] = Spell.Fireball,
            ["Level Check 2"] = Spell.Dive,
            ["Scream Burst 1"] = Spell.Scream, ["Scream Burst 2"] = Spell.Scream,
        };

        private static readonly List<Spell> order = new List<Spell>();   // the spells cast, each once, the latest last
        private static readonly Dictionary<Spell, Cast> last = new Dictionary<Spell, Cast>();   // each spell's last cast
        private static PlayMakerFSM spells;
        private static bool warned;

        /// <summary>The soul this spell would give back if it were cast now, and hit.</summary>
        public static int Worth(Spell kind) => Lent ? (Challenges.MindRoom.Here.PaysSpell(kind) ? NextCost : 0) : SoulFor(NextCost, OrbsNow(kind));

        /// <summary>What one orb is worth at the next cast's price.</summary>
        public static int Share => SoulFor(NextCost, 1);

        /// <summary>Its last cast in this room, or null.</summary>
        public static Cast LastCast(Spell kind) => Lent ? Challenges.MindCourse.LastCast(kind) : last.TryGetValue(kind, out Cast c) ? c : null;

        internal static int NextCost => PlayerData.instance != null && PlayerData.instance.GetBool(nameof(PlayerData.equippedCharm_33)) ? 24 : 33;

        /// <summary>In the Sage's medium course the marks, the orbs and the chime are the course's (0.11.0), by its own rule; the favor itself rests.</summary>
        internal static bool Lent => Challenges.MindCourse.Running;

        private static bool Listening => Active || Lent;

        public static bool Active =>
            !Lent && BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Sage" && BlessingRules.LeftFavor;

        public static void Hook()
        {
            On.HeroController.TakeMP += (orig, self, amount) =>
            {
                orig(self, amount);
                try { Took(self, amount); }
                catch (Exception e) { Warn("a cast", e); }
            };
            On.HealthManager.Hit += (orig, self, hit) =>
            {
                Spell? kind = Listening && hit.Source != null ? KindOf(hit.Source.transform) : null;
                if (kind == null || !Watching(kind.Value) || self == null || self.isDead) { orig(self, hit); return; }
                int before = self.hp;
                Vector3 at = Middle(self.gameObject);   // before the blow: it may not outlive it
                int id = self.gameObject.GetInstanceID();
                string name = self.name;
                orig(self, hit);
                try { if (self == null || self.isDead || self.hp < before) Harmed(kind.Value, id, name, at); }
                catch (Exception e) { Warn("a hit", e); }
            };
            // Flukenest's flukes take the health themselves, without a Hit.
            On.SpellFluke.DoDamage += (orig, self, obj, recursion, burst) =>
            {
                HealthManager foe = Listening && obj != null && Watching(Spell.Fireball) ? obj.GetComponent<HealthManager>() ?? obj.GetComponentInParent<HealthManager>() : null;
                if (foe == null || foe.isDead) { orig(self, obj, recursion, burst); return; }
                int before = foe.hp;
                Vector3 at = Middle(foe.gameObject);
                int id = foe.gameObject.GetInstanceID();
                string name = foe.name;
                orig(self, obj, recursion, burst);
                try { if (foe == null || foe.isDead || foe.hp < before) Harmed(Spell.Fireball, id, name, at); }
                catch (Exception e) { Warn("a fluke's hit", e); }
            };
            // With Defender's Crest, the one great fluke bursts into a cloud that wears foes down: reaching one is the hit.
            On.DamageEffectTicker.OnTriggerEnter2D += (orig, self, other) =>
            {
                orig(self, other);
                try
                {
                    if (!Listening || other == null || !Watching(Spell.Fireball) || KindOf(self.transform) != Spell.Fireball) return;
                    HealthManager foe = other.GetComponent<HealthManager>() ?? other.GetComponentInParent<HealthManager>();
                    if (foe != null && !foe.isDead && !foe.IsInvincible) Harmed(Spell.Fireball, foe.gameObject.GetInstanceID(), foe.name, Middle(foe.gameObject));
                }
                catch (Exception e) { Warn("a cloud's hit", e); }
            };
            On.HeroController.TakeDamage += (orig, self, go, side, amount, hazard) =>
            {
                PlayerData pd = PlayerData.instance;
                int before = (order.Count > 0 || Lent) && pd != null ? pd.health + pd.healthBlue : 0;
                orig(self, go, side, amount, hazard);
                try
                {
                    if (before <= 0 || pd.health + pd.healthBlue >= before) return;
                    if (Lent) Challenges.MindRoom.Here.Hurt();
                    else if (BorrowedLightMod.GS.QuickenedMindHurtBreaks) Break("the Knight was hurt", true);
                }
                catch (Exception e) { Warn("a blow", e); }
            };
            On.SoulOrb.Zoom += (orig, self, doZoom) => self.GetComponent<MindOrb>() is MindOrb orb ? Landing(orig(self, doZoom), orb) : orig(self, doZoom);
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                last.Clear();   // what's still flying has been handed over by now, and nothing here was hit by a spell cast there
                if (to.name.StartsWith("Menu_") || to.name == "Quit_To_Menu") { Forget(); Charges = 0; }
            };
            QuickenedMindHud.Install();
        }

        private static void Warn(string what, Exception e)
        {
            if (warned) return;
            warned = true;
            BorrowedLightMod.Instance.LogWarn($"Resonance: {what} went wrong: {e}");
        }

        // ---------------------------------------------------------------- the chain

        private static float heldAt, castAt;      // when a spell last did harm (or the chain began), and the last cast
        private const float InFlight = 1.2f;      // a cast this fresh may yet hit: the chain waits for it

        /// <summary>When a blow last broke the chain, for the marks to show it.</summary>
        public static float BrokenAt { get => Lent ? Challenges.MindCourse.BrokenAt : brokenAt; private set => brokenAt = value; }
        private static float brokenAt = -100f;

        /// <summary>How much of the chain's time is left, 1 to 0.</summary>
        public static float Left
        {
            get
            {
                if (Lent) return Challenges.MindCourse.Left;
                float hold = BorrowedLightMod.GS.QuickenedMindHold;
                return order.Count == 0 ? 0f : hold <= 0f ? 1f : Mathf.Clamp01(1f - (Time.time - heldAt) / hold);
            }
        }

        /// <summary>Every frame: the chain's time.</summary>
        public static void Tick()
        {
            if (order.Count == 0) return;
            if (!Active) { Forget(); return; }
            if (BorrowedLightMod.GS.QuickenedMindHold > 0f && Left <= 0f && Time.time - castAt > InFlight)
                Break($"{BorrowedLightMod.GS.QuickenedMindHold:0.#} s without a spell doing harm", false);
        }

        private static void Forget()
        {
            order.Clear();
            landed.Clear();
        }

        /// <summary>Something else holds the chain: a nail art's hit, its lightning's, or a blow that the Cloak turned back (0.11.11, user).</summary>
        internal static void Sustain()
        {
            if (order.Count > 0) heldAt = Time.time;
        }

        // ---------------------------------------------------------------- charges, for the lightning (0.11.11, the user's rules)

        private static readonly HashSet<Spell> landed = new HashSet<Spell>();   // the kinds that have done harm in this chain

        /// <summary>
        /// What the chain stores for the lightning, each worth a spell's soul. Once all three spells have landed in one chain,
        /// every one after that which gives soul back stores a charge too: nothing before, so that it can't snowball early. A
        /// nail art takes one in place of its soul and the Cloak takes three.
        /// </summary>
        internal static int Charges { get; private set; }
        internal static float ChargedAt { get; private set; } = -100f;
        /// <summary>All three have landed: the next one stores a charge.</summary>
        internal static bool Charging => order.Count > 0 && landed.Count >= 3;
        internal static bool Stores => Active && SageLightningArts.Active;

        private static void Store()
        {
            if (!Stores) return;
            int most = Mathf.Max(0, BorrowedLightMod.GS.SageChargesMost);
            if (Charges >= most) return;
            Charges++;
            ChargedAt = Time.time;
            BorrowedLightMod.Instance.Log($"Resonance: a charge stored ({Charges} of {most})");
        }

        /// <summary>All the charges there can be, at once: as each of the climb's powers is given, to try it with (0.11.25, user).</summary>
        internal static void Fill()
        {
            int most = Mathf.Max(0, BorrowedLightMod.GS.SageChargesMost);
            if (Charges >= most) return;
            Charges = most;
            ChargedAt = Time.time;
            BorrowedLightMod.Instance.Log($"Resonance: all {most} charges given");
        }

        /// <summary>One charge, from something other than the chain: the training ground's stump (0.11.26).</summary>
        internal static void Give()
        {
            int most = Mathf.Max(0, BorrowedLightMod.GS.SageChargesMost);
            if (Charges >= most) return;
            Charges++;
            ChargedAt = Time.time;
            BorrowedLightMod.Instance.Log($"Resonance: a charge given ({Charges} of {most})");
        }

        /// <summary>No chain and no charges, as at the start of a run (the training ground's switch, 0.11.28).</summary>
        internal static void Fresh()
        {
            Forget();
            last.Clear();
            Charges = 0;
        }

        /// <summary>Takes so many charges, or none if there aren't that many.</summary>
        internal static bool Spend(int count)
        {
            if (count <= 0 || Charges < count) return false;
            Charges -= count;
            return true;
        }

        /// <summary>A blow that costs no health and still breaks the chain: the practice dummy's (0.11.27).</summary>
        internal static void Hurt(string why) { if (!Lent && BorrowedLightMod.GS.QuickenedMindHurtBreaks) Break(why, true); }

        private static void Break(string why, bool hurt)
        {
            if (order.Count == 0) return;
            if (BorrowedLightMod.GS.SageChargesBreak && Charges > 0) { BorrowedLightMod.Instance.Log($"Resonance: {Charges} charge(s) lost with the chain"); Charges = 0; }
            Forget();
            if (hurt) BrokenAt = Time.time;
            BorrowedLightMod.Instance.Log($"Resonance: the chain is broken: {why}");
        }

        private static void Took(HeroController hero, int amount)
        {
            if (!Active) Forget();
            if (!Listening || amount <= 0) return;
            if (spells == null || spells.gameObject != hero.gameObject)
                spells = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spell Control");
            if (spells == null || !Casts.TryGetValue(spells.ActiveStateName ?? "", out Spell kind)) return;   // Focus, a nail art, the Cloak

            if (Lent) { Challenges.MindRoom.Here.Cast(kind, amount); return; }
            int orbs = OrbsNow(kind), soul = SoulFor(amount, orbs);
            last[kind] = new Cast { Cost = amount, Orbs = orbs, Soul = soul, Paid = orbs <= 0, At = Time.time };
            castAt = Time.time;
            if (order.Count == 0) heldAt = Time.time;
            if (!BorrowedLightMod.GS.QuickenedMindGoesOn && order.Contains(kind)) Forget();
            order.Remove(kind);
            order.Add(kind);
            if (!BorrowedLightMod.GS.QuickenedMindGoesOn && order.Count >= 3) Forget();
            BorrowedLightMod.Instance.Log($"Resonance: {Name(kind)} for {amount} soul{(orbs > 0 ? $"; {soul} back in {orbs} orb(s) if it hits" : "; nothing back")}. Next: " +
                string.Join(", ", new[] { Spell.Fireball, Spell.Dive, Spell.Scream }.Where(s => Level(s) > 0).Select(s => $"{Name(s)} +{Worth(s)}").ToArray()));
        }

        /// <summary>The orbs a cast of this now would be owed: by how many other kinds have been cast since its own last.</summary>
        private static int OrbsNow(Spell kind)
        {
            int at = order.IndexOf(kind);
            int others = at < 0 ? order.Count : BorrowedLightMod.GS.QuickenedMindGoesOn ? order.Count - 1 - at : 0;
            // GS.QuickenedMindOrbs, "0 1 2": for none, one and two.
            string[] all = (BorrowedLightMod.GS.QuickenedMindOrbs ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            return others < all.Length && int.TryParse(all[others], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? Mathf.Clamp(n, 0, 9) : 0;
        }

        private static int SoulFor(int cost, int orbs) => Mathf.RoundToInt(cost * orbs / (float)Mathf.Max(1, BorrowedLightMod.GS.QuickenedMindOrbsPerCast));

        private static string Name(Spell s)
        {
            bool grown = Level(s) > 1;
            switch (s)
            {
                case Spell.Fireball: return grown ? "Shade Soul" : "Vengeful Spirit";
                case Spell.Dive: return grown ? "Descending Dark" : "Desolate Dive";
                default: return grown ? "Abyss Shriek" : "Howling Wraiths";
            }
        }

        internal static int Level(Spell s)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null) return 0;
            return pd.GetInt(s == Spell.Fireball ? nameof(PlayerData.fireballLevel) : s == Spell.Dive ? nameof(PlayerData.quakeLevel) : nameof(PlayerData.screamLevel));
        }

        // ---------------------------------------------------------------- the hit

        /// <summary>Whether a hit of this spell's matters now: it's owed for, or there's a chain to hold.</summary>
        private static bool Watching(Spell kind) => Lent || order.Count > 0 || Owed(kind);

        private static bool Owed(Spell kind) => last.TryGetValue(kind, out Cast c) && !c.Paid;

        /// <summary>Which spell this is part of: a dive's "Hit L" hangs from "Q Slam 2", a shriek's from "Scr Heads 2".</summary>
        internal static Spell? KindOf(Transform t)
        {
            for (int up = 0; t != null && up < 5; up++, t = t.parent)
            {
                string n = t.name;
                if (n.StartsWith("Fireball") || n.StartsWith("Spell Fluke")) return Spell.Fireball;
                if (n.StartsWith("Q Slam") || n.StartsWith("Q Mega") || n.StartsWith("Q Fall Damage")) return Spell.Dive;
                if (n.StartsWith("Scr Heads")) return Spell.Scream;
            }
            return null;
        }

        private static Vector3 Middle(GameObject foe)
        {
            Collider2D body = foe.GetComponent<Collider2D>();
            return body != null && body.enabled ? body.bounds.center : foe.transform.position;
        }

        /// <summary>A spell did harm: the course's business while it runs, else the favor's.</summary>
        private static void Harmed(Spell kind, int foe, string name, Vector3 at)
        {
            if (Lent) Challenges.MindRoom.Here.Strike(kind, foe, name, at);
            else Landed(kind, at);
        }

        private static void Landed(Spell kind, Vector3 at)
        {
            heldAt = Time.time;
            if (order.Contains(kind) && last.TryGetValue(kind, out Cast now) && !now.Hit)
            {
                now.Hit = true;
                bool all = landed.Count >= 3;   // before this one
                landed.Add(kind);
                if (now.Orbs > 0)
                {
                    if (all) Store();
                    SageLightningArts.Quicken();
                }
            }
            if (!Owed(kind)) return;
            Cast cast = last[kind];
            cast.Paid = true;
            cast.HitAt = Time.time;
            int soul = cast.Soul;
            BorrowedLightMod.Instance.Log($"Resonance: {Name(kind)} hit; {soul} of its {cast.Cost} soul comes back in {cast.Orbs} orb(s)");
            Pay(at, soul, cast.Orbs);
        }

        /// <summary>
        /// In the Sage's course, and only there (user, 0.11.2), the chime climbs a half step with every cast that pays, an
        /// octave at most, from the note that three orbs have always had.
        /// </summary>
        private static float Climbing(int step) => Challenges.MindRoom.ChimePitch(step) ?? 1.12f * Mathf.Pow(2f, Mathf.Clamp(step, 0, 12) / 12f);

        /// <summary>Soul flies home from here, in so many orbs.</summary>
        internal static void Pay(Vector3 at, int soul, int orbs, int? step = null)
        {
            Glow(at, 3.2f, 0.35f);
            for (int i = 0; i < orbs; i++)
            {
                int share = soul * (i + 1) / orbs - soul * i / orbs;   // the shares add up to the whole, whatever they round to
                if (!Send(at, share, i, orbs, step)) Give(share);
            }
        }

        /// <summary>Soul is being handed over right now, by an orb of ours (the Sage's course lets in no other).</summary>
        internal static bool Giving { get; private set; }

        private static void Give(int soul)
        {
            HeroController hero = HeroController.instance;
            if (soul <= 0 || hero == null || PlayerData.instance == null) return;
            Giving = true;
            try { hero.AddMPCharge(soul); }
            finally { Giving = false; }
            if (Lent) Challenges.MindRoom.Here.Arrived(soul);
        }

        // ---------------------------------------------------------------- the orbs

        private static GameObject template;
        private static bool looked;
        private static readonly FieldInfo awards = typeof(SoulOrb).GetField("awardSoul", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>A soul orb of ours: made for this and gone after, so the totems' own (kept in the game's pool) stay as they are.</summary>
        private sealed class MindOrb : MonoBehaviour
        {
            public int Soul;
            public bool First;      // of its cast's: the one that's heard
            public int Orbs = 1;    // how many came with it
            public int? Step;       // the course's: how far along its chain it was, or -1 for a totem's own soul

            public void Land()
            {
                int soul = Soul;
                Soul = 0;
                Give(soul);
                HeroController hero = HeroController.instance;
                if (hero != null) Glow(hero.transform.position, 2.6f, 0.3f);
                if (!First || Step < 0) return;   // a totem's own soul is given in silence: only a chain is heard
                AudioClip chime = Chime();
                if (chime != null) Sfx.PlayLoud(chime, Step != null ? BorrowedLightMod.GS.MindCourseChimeVolume : BorrowedLightMod.GS.QuickenedMindChimeVolume,
                    Step != null ? Climbing(Step.Value) : Orbs > 1 ? 1.12f : 1f);   // two thirds rings higher
            }

            /// <summary>Gone before it landed (the room was left): its soul isn't lost.</summary>
            private void OnDisable()
            {
                try { if (Soul > 0) Land(); }
                catch (Exception) { }
            }
        }

        /// <summary>One orb off the foe: up and away from the Knight, then home, as the game's orbs fly.</summary>
        private static bool Send(Vector3 at, int soul, int index, int count, int? step)
        {
            if (template == null && !looked)
            {
                looked = true;
                // The game's pool holds the prefab, so it's always loaded.
                SoulOrb found = Resources.FindObjectsOfTypeAll<SoulOrb>().OrderBy(o => o.gameObject.scene.IsValid() ? 1 : 0).FirstOrDefault(o => o.name.StartsWith("Soul Orb R"));
                template = found != null ? found.gameObject : null;
                if (template == null || awards == null) BorrowedLightMod.Instance.LogWarn("Resonance: no soul orb to send; the soul is given at once");
            }
            HeroController hero = HeroController.instance;
            if (template == null || awards == null || hero == null) return false;
            GameObject go = UnityEngine.Object.Instantiate(template, at, Quaternion.identity);
            go.name = "BorrowedLight Mind Orb";
            go.SetActive(true);
            SoulOrb orb = go.GetComponent<SoulOrb>();
            awards.SetValue(orb, false);   // its own flat 2
            MindOrb mind = go.AddComponent<MindOrb>();
            mind.Soul = soul;
            mind.First = index == 0;
            mind.Orbs = count;
            mind.Step = step;
            Dress(go, orb);
            float away = at.x >= hero.transform.position.x ? 1f : -1f;
            float angle = (90f - away * (25f + 50f * (count > 1 ? index / (count - 1f) - 0.5f : 0f))) * Mathf.Deg2Rad;
            Rigidbody2D body = go.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Max(3f, BorrowedLightMod.GS.QuickenedMindOrbSpeed) * UnityEngine.Random.Range(0.9f, 1.1f);
            UnityEngine.Object.Destroy(go, 8f);   // it lands in about a second; this one never did
            return true;
        }

        /// <summary>
        /// The Sage's one light, their lightning's: a white barely blue (0.10.25; the orbs and marks were violet). The game's soul
        /// is white and its Sanctum a cold blue-grey, with no violet in either; its purple is for overcharming, and ours for rare
        /// charms. Keep it paler than lifeblood's blue.
        /// </summary>
        internal static Color Light => SageLightningArts.Bolt;

        private static readonly FieldInfo scale = typeof(SoulOrb).GetField("scaleModifier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>
        /// 0.10.23 (user: the orbs aren't pronounced). The game's orb is a small white dot against white spells.
        /// Ours is larger, with a pale glow round it. (No trail, 0.10.24, user: the chime says more.)
        /// </summary>
        private static void Dress(GameObject go, SoulOrb orb)
        {
            float size = Mathf.Clamp(BorrowedLightMod.GS.QuickenedMindOrbSize, 0.5f, 4f);
            scale?.SetValue(orb, size);
            SpriteRenderer own = go.GetComponent<SpriteRenderer>();
            var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            glow.transform.SetParent(go.transform, false);
            glow.transform.localScale = Vector3.one * 2.2f;
            glow.sprite = ShieldAura.Soft();
            glow.color = new Color(Light.r, Light.g, Light.b, 0.75f);
            if (own == null) return;
            glow.sortingLayerID = own.sortingLayerID;
            glow.sortingOrder = own.sortingOrder - 1;
        }

        private static AudioClip chime;
        private static string chimeName;

        private static AudioClip Chime()
        {
            string name = BorrowedLightMod.GS.QuickenedMindSound ?? "";
            if (chime == null && chimeName != name)
            {
                chimeName = name;
                chime = name.Length > 0 ? Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c.name == name) : null;
                if (chime == null && name.Length > 0) BorrowedLightMod.Instance.LogWarn($"Resonance: the sound \"{name}\" isn't loaded");
            }
            return chime;
        }

        /// <summary>A soft light that swells and fades: where an orb leaves the foe, and where it reaches the Knight.</summary>
        internal static void Glow(Vector3 at, float size, float seconds)
        {
            var go = new GameObject("BorrowedLight Mind Glow");
            go.transform.position = new Vector3(at.x, at.y, at.z - 0.01f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShieldAura.Soft();
            Renderer hero = HeroController.instance != null ? HeroController.instance.GetComponent<Renderer>() : null;
            if (hero != null) { sr.sortingLayerID = hero.sortingLayerID; sr.sortingOrder = hero.sortingOrder + 1; }
            go.AddComponent<MindGlow>().Begin(sr, size, seconds);
        }

        private sealed class MindGlow : MonoBehaviour
        {
            private SpriteRenderer sr;
            private float size, seconds, t;

            public void Begin(SpriteRenderer r, float full, float time)
            {
                sr = r; size = full; seconds = time;
                Update();
            }

            private void Update()
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / seconds);
                transform.localScale = Vector3.one * size * Mathf.Lerp(0.45f, 1f, Mathf.Sqrt(k));
                sr.color = new Color(Light.r, Light.g, Light.b, 0.85f * (1f - k));
                if (k >= 1f) Destroy(gameObject);
            }
        }

        /// <summary>The orb's own flight, with our soul handed over as it lands: the first thing it waits a set time for is its fade.</summary>
        private static IEnumerator Landing(IEnumerator flight, MindOrb orb)
        {
            while (flight.MoveNext())
            {
                if (flight.Current is WaitForSeconds && orb != null && orb.Soul > 0)
                {
                    orb.Land();
                    Transform glow = orb.transform.Find("Glow");   // the game puts out only its own sprite
                    if (glow != null) glow.gameObject.SetActive(false);
                }
                yield return flight.Current;
            }
        }
    }

    /// <summary>
    /// What each spell would give back, under the soul vessel (0.10.23, user: a clearer way to say what to do and what for). A
    /// mark for each spell the Knight has: an outline while it would give nothing, filled in white with "+11" or "+22" under it
    /// while it would, and in a pale glow at its best. As a spell is cast its number waits; if it hits, it swells and goes as
    /// the orbs do, and if it misses it only fades. The
    /// white drains out of the marks as the chain's time runs, and they shake when a blow breaks it (0.10.26). Nothing shows until there are two spells to vary.
    /// </summary>
    internal sealed class QuickenedMindHud : MonoBehaviour
    {
        private sealed class Mark
        {
            public RectTransform Rect;
            public Image Dark, Lit, Halo;
            public Text Words;
            public float Fill, Best, Say, Pop;
            public int Was;
        }

        // Where each white shape starts and ends in its picture, from the foot up: it drains over that.
        private static readonly Vector2[] spans = { new Vector2(0.2f, 0.79f), new Vector2(0.05f, 0.96f), new Vector2(0f, 1f) };

        // The game's own pictures: each spell's first form is pale, and its grown one the same shape in outline.
        private static readonly string[] pale = { "Vengeful_Spirit", "Desolate_Dive", "Howling_Wraiths" };
        private static readonly string[] outline = { "Shade_Soul", "Descending_Dark", "Abyss_Shriek" };
        private const float Gap = 8f, Wait = 1.5f, Paid = 0.9f;   // Wait: how long a cast's number waits for its hit

        private static QuickenedMindHud instance;
        private CanvasGroup group;
        private Image dim;
        private float shownAt = -100f;
        private const float In = 0.3f, Stay = 1.9f, Fly = 0.7f;

        /// <summary>
        /// The Sage's course, at the first strike (0.11.1, user): the marks come up large in the middle of the screen, as a new
        /// ability would, and then go to their place by the soul vessel. No words, and the Knight isn't held.
        /// </summary>
        internal static void Present()
        {
            if (instance != null) instance.shownAt = Time.time;
            BorrowedLightMod.Instance.Log("Resonance: the marks are shown");
        }

        private readonly List<Mark> marks = new List<Mark>();

        /// <summary>How far down the marks reach, from the top of the screen, or 0 while they're away (the charges and Storm Cloak's icon go below them).</summary>
        internal static float Foot { get; private set; }

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Resonance HUD holder");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<QuickenedMindHud>();
        }

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Resonance HUD", 50, out group);
            var missing = new List<string>();
            dim = Picture(canvas.transform, null, null);
            dim.preserveAspect = false;
            dim.color = Color.clear;
            for (int i = 0; i < 3; i++)
            {
                var m = new Mark();
                var go = new GameObject(pale[i], typeof(RectTransform));
                go.transform.SetParent(canvas.transform, false);
                m.Rect = go.GetComponent<RectTransform>();
                m.Rect.anchorMin = m.Rect.anchorMax = new Vector2(0f, 1f);
                m.Rect.pivot = new Vector2(0.5f, 0.5f);
                m.Halo = Picture(m.Rect, null, missing);
                m.Halo.sprite = ShieldAura.Soft();
                m.Halo.rectTransform.anchorMin = Vector2.one * -0.5f;
                m.Halo.rectTransform.anchorMax = Vector2.one * 1.5f;
                m.Dark = Picture(m.Rect, outline[i], missing);
                m.Lit = Picture(m.Rect, pale[i], missing);
                m.Lit.type = Image.Type.Filled;
                m.Lit.fillMethod = Image.FillMethod.Vertical;
                m.Lit.fillOrigin = (int)Image.OriginVertical.Bottom;
                m.Words = Hud.Label(m.Rect, "Soul", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 2f), 22, TextAnchor.UpperCenter);
                marks.Add(m);
            }
            BorrowedLightMod.Instance.Log($"Resonance: the marks are up{(missing.Count > 0 ? $"; no picture for {string.Join(", ", missing.ToArray())}" : "")}");
        }

        private static Image Picture(Transform parent, string item, List<string> missing)
        {
            var go = new GameObject(item ?? "Halo", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (item == null) return img;
            try { img.sprite = (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value; }
            catch (Exception) { }
            if (img.sprite == null) { img.enabled = false; missing.Add(item); }
            return img;
        }

        private void Update()
        {
            QuickenedMind.Tick();
            GlobalSettings gs = BorrowedLightMod.GS;
            bool lent = QuickenedMind.Lent;   // the Sage's course: one spell is enough
            int known = QuickenedMind.Active || lent ? Enumerable.Range(0, 3).Count(i => QuickenedMind.Level((QuickenedMind.Spell)i) > 0) : 0;
            bool show = known > (lent ? 0 : 1) && (!lent || Challenges.MindCourse.Shown);   // the course keeps them for its first strike
            float size = Mathf.Max(16f, gs.QuickenedMindHudSize);
            Foot = show ? -gs.QuickenedMindHudTop + size + 28f : 0f;
            if (group == null)
            {
                if (!show || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, show);
            if (group.alpha <= 0f) return;
            // Shown large at first: 0 in the middle of the screen, 1 at home by the soul vessel.
            float since = Time.time - shownAt, home = Mathf.SmoothStep(0f, 1f, (since - In - Stay) / Fly);
            Vector2 screen = ((RectTransform)group.transform).rect.size;
            float big = Mathf.Lerp(170f * Mathf.SmoothStep(0.6f, 1f, since / In), size, home), wide = Mathf.Lerp(46f, Gap, home);
            float middle = Mathf.Lerp(screen.x / 2f, gs.QuickenedMindHudMiddle, home), high = Mathf.Lerp(-screen.y * 0.36f, gs.QuickenedMindHudTop, home);
            dim.color = new Color(0f, 0f, 0f, home >= 1f ? 0f : 0.62f * Mathf.Clamp01(since / In) * (1f - home));
            dim.enabled = home < 1f;

            float x = middle - (known * big + (known - 1) * wide) / 2f + big / 2f;
            int best = Enumerable.Range(0, 3).Where(i => QuickenedMind.Level((QuickenedMind.Spell)i) > 0).Select(i => QuickenedMind.Worth((QuickenedMind.Spell)i)).DefaultIfEmpty(0).Max();
            float left = QuickenedMind.Left, broken = (Time.time - QuickenedMind.BrokenAt) / 0.4f;
            float shake = broken < 1f ? Mathf.Sin(broken * 40f) * 7f * (1f - broken) : 0f;   // a blow broke it
            for (int i = 0; i < marks.Count; i++)
            {
                Mark m = marks[i];
                var kind = (QuickenedMind.Spell)i;
                bool have = QuickenedMind.Level(kind) > 0;
                if (m.Rect.gameObject.activeSelf != have) m.Rect.gameObject.SetActive(have);
                if (!have) continue;
                int worth = QuickenedMind.Worth(kind);
                QuickenedMind.Cast cast = QuickenedMind.LastCast(kind);
                bool top = worth > 0 && worth == best && worth > QuickenedMind.Share && (!lent || left > 0f);
                float hit = cast != null && cast.HitAt >= 0f ? (Time.time - cast.HitAt) / Paid : 2f;
                bool paid = hit < 1f, waiting = worth == 0 && cast != null && !cast.Paid && Time.time - cast.At < Wait;

                if (worth > m.Was) m.Pop = Mathf.Max(m.Pop, 0.6f);   // worth more than it was: look here
                m.Was = worth;
                float dt = Time.unscaledDeltaTime;
                m.Fill = Mathf.MoveTowards(m.Fill, worth > 0 || paid ? 1f : 0f, dt * 6f);
                m.Best = Mathf.MoveTowards(m.Best, top || paid ? 1f : 0f, dt * 5f);
                m.Pop = Mathf.MoveTowards(m.Pop, 0f, dt * 2.5f);
                float say = worth > 0 || paid ? 1f : waiting ? 0.6f : 0f;
                m.Say = Mathf.MoveTowards(m.Say, say, dt * (say > m.Say ? 8f : 3f));

                m.Rect.sizeDelta = new Vector2(big, big);
                m.Rect.anchoredPosition = new Vector2(x + shake, high - big / 2f);
                m.Rect.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(m.Pop * Mathf.PI) + (paid ? 0.3f * Mathf.Sin(Mathf.Clamp01(hit * 1.6f) * Mathf.PI) : 0f));
                m.Dark.color = new Color(1f, 1f, 1f, 0.6f);   // under the white, which drains off it as the time runs
                m.Lit.fillAmount = worth > 0 && !paid ? Mathf.Lerp(spans[i].x, spans[i].y, left) : 1f;
                m.Lit.color = new Color(1f, 1f, 1f, m.Fill);
                Color v = QuickenedMind.Light;
                m.Halo.color = new Color(v.r, v.g, v.b, m.Best * (0.6f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f)));
                // A cast's own number until it's been answered, then what the next would give.
                int soul = paid || waiting ? cast.Soul : worth;
                if (soul > 0) m.Words.text = $"+{soul}";
                m.Words.fontSize = Mathf.RoundToInt(big * (soul > QuickenedMind.Share ? 0.56f : 0.5f));
                Color c = Color.Lerp(new Color(0.78f, 0.82f, 0.88f), new Color(0.9f, 0.97f, 1f), m.Best);
                c.a = m.Say;
                m.Words.color = c;
                x += big + wide;
            }
        }
    }
}
