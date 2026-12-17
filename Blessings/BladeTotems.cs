using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.222: for the Blade only, soul totems mend masks instead of giving soul. The Blade pays more
    /// to Focus (Hesitation), so totems are a way to heal that comes from looking around the descent.
    ///
    /// In a room with a soul totem, the soul its orbs bring is held back and counted; every
    /// <see cref="GlobalSettings.BladeTotemSoulPerMask"/> (33, one Focus's worth) mends a mask. Only
    /// the orbs' soul counts (0.9.223: told by the orb itself, not by the time since the strike, as an
    /// orb flies in only once it has slowed down; nail arts' strikes count too). Every other blessing
    /// keeps the totems as they are.
    ///
    /// 0.9.223: with every mask full, the nail passes through a totem and its charge is kept for later.
    /// Its collider is switched off, as the game does with a spent totem's own, and back on when a mask
    /// is lost.
    /// </summary>
    internal static class BladeTotems
    {
        private sealed class Totem
        {
            public PlayMakerFSM Fsm;
            public Collider2D Body;
        }

        private static readonly List<Totem> here = new List<Totem>();    // the room's totems
        private static readonly List<Totem> held = new List<Totem>();    // those switched off here, masks being full
        private static bool orbArrives;  // a soul orb is handing over its soul right now
        private static int stored;
        private static int loggedLoop = -1;
        private static float lookAt = -1f;
        private static int looksLeft;
        private static bool holdLogged;

        private static bool IsBlade => BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Blade";

        private static bool MasksFull(PlayerData pd) => pd.health >= pd.maxHealth;

        public static void Hook()
        {
            On.SoulOrb.Zoom += (orig, self, doZoom) => Watched(orig(self, doZoom));
            On.HeroController.AddMPCharge += (orig, self, amount) =>
            {
                if (!orbArrives || here.Count == 0 || amount <= 0 || !IsBlade) { orig(self, amount); return; }
                Mend(self, amount);
            };
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                here.Clear();
                held.Clear();
                stored = 0;
                holdLogged = false;
                looksLeft = 2;   // once as the room is set up, once more for a totem that comes late
                lookAt = Time.time + 0.1f;
            };
            Modding.ModHooks.HeroUpdateHook += OnHeroUpdate;
        }

        /// <summary>An orb's flight, with each step of it marked, so the soul it hands over is known as an orb's.</summary>
        private static IEnumerator Watched(IEnumerator flight)
        {
            while (true)
            {
                bool more;
                orbArrives = true;
                try { more = flight.MoveNext(); }
                finally { orbArrives = false; }
                if (!more) yield break;
                yield return flight.Current;
            }
        }

        private static void Mend(HeroController hero, int amount)
        {
            PlayerData pd = PlayerData.instance;
            int per = Mathf.Max(1, BorrowedLightMod.GS.BladeTotemSoulPerMask);
            stored += amount;
            while (stored >= per)
            {
                stored -= per;
                if (MasksFull(pd)) { stored = 0; break; }
                hero.AddHealth(1);
                int loop = BorrowedLightMod.LS.LoopsCompleted + 1;
                if (loggedLoop != loop)
                {
                    loggedLoop = loop;
                    BorrowedLightMod.Instance.Log($"Blade: a soul totem mended a mask ({pd.health}/{pd.maxHealth}); its soul isn't given (every {per} soul a mask)");
                }
            }
        }

        private static void OnHeroUpdate()
        {
            if (!IsBlade)
            {
                if (held.Count > 0) Release();
                return;
            }
            if (looksLeft > 0 && Time.time >= lookAt)
            {
                looksLeft--;
                lookAt = Time.time + 1.5f;
                Look();
            }
            if (here.Count == 0) return;
            PlayerData pd = PlayerData.instance;
            if (pd == null) return;
            if (!MasksFull(pd)) { if (held.Count > 0) Release(); return; }
            foreach (Totem t in here)
            {
                if (t.Body == null || !t.Body.enabled) continue;   // held already, or spent
                t.Body.enabled = false;
                if (!held.Contains(t)) held.Add(t);
                if (holdLogged) continue;
                holdLogged = true;
                BorrowedLightMod.Instance.Log($"Blade: masks full ({pd.health}/{pd.maxHealth}); {t.Body.gameObject.name} keeps its charge, out of the nail's reach until a mask is lost");
            }
        }

        /// <summary>A mask was lost: the totems can be struck again, but for any the game itself has spent.</summary>
        private static void Release()
        {
            foreach (Totem t in held)
            {
                if (t.Body == null || t.Fsm == null) continue;
                string state = t.Fsm.ActiveStateName;
                if (state == "Depleted" || state == "Mesh Renderer Off") continue;
                t.Body.enabled = true;
            }
            held.Clear();
        }

        private static void Look()
        {
            foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>())
            {
                if (!f.gameObject.name.Contains("Soul Totem") || here.Any(t => t.Fsm == f)) continue;
                if (!f.FsmStates.Any(s => s.Name == "Check if Nail")) continue;
                Collider2D body = f.GetComponent<Collider2D>();
                if (body != null) here.Add(new Totem { Fsm = f, Body = body });
            }
        }
    }
}
