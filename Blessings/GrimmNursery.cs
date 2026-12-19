using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Troupe Master Grimm and the Grimmchildren, in his tent once he's beaten (0.9.120). The stage is
    /// empty then (after his talk following the fight he teleports away until the next ritual), so
    /// as the Knight comes near it he teleports in (0.9.121), facing them, and once it's done he
    /// bows and teleports away again:
    ///
    /// - **Nursing** (Devouring Swarm, a Grimmchild starved): he holds out his hand ("Hand Out", on
    ///   his "Grimm Hand"); the starved child drifts onto his palm and falls asleep ("Sleep N"); a
    ///   line from him ("Hush, little ember. Even a flame must eat."; to a second, "And you as
    ///   well? Gluttons, the pair of you."); a snap of his fingers ("Hand Click") and a little flame
    ///   (his "Get Flash"); it wakes in its colours ("Wake N", then flying: "Idle N") with a happy
    ///   chirp, circles him and flies home to the Knight, back at its level. Free: no soul.
    /// - **Uppies** (healthy): he holds out his hand, the Grimmchild hops onto it, and he tosses
    ///   it straight up and catches it, twice, looking up after it (0.9.124; see Uppies).
    ///
    /// One child at a time (0.9.129): the starved ones first, then uppies for the healthy.
    ///
    /// Once a visit. The children get to his palm by their own way to Brumm's shoulder (their
    /// "Brumm Shoulder" state, flying to "Brumm Target"), each to a marker of its own.
    /// </summary>
    internal static class GrimmNursery
    {
        private const string Tent = "Grimm_Main_Tent";
        private const float Approach = 9f;

        public static void OnRoomEntered(string scene)
        {
            if (scene != Tent || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;
            GameManager.instance.StartCoroutine(Visit(scene));
        }

        private static IEnumerator Visit(string scene)
        {
            yield return new WaitForSeconds(1.5f);   // the tent's own setup (Grimm there or not) has run
            if (GameManager.instance.sceneName != scene) yield break;
            // The tent's scouting (0.9.115-0.9.121: its objects, machines and every animation written
            // out as pictures) is gone from 0.9.122: done with, and it stalled the first visit ~2 s.
            if (BorrowedLightMod.LS.TroupeMasterBeaten && PlayerData.instance.GetBool(nameof(PlayerData.equippedCharm_40)))
                yield return Scene(scene);
        }

        // ---- His scene ----

        private sealed class Child
        {
            public PlayMakerFSM Fsm;
            public int Slot;
            public bool Starved;
            public GameObject Marker;
            public FsmStateAction Search;
            public bool Asleep;   // curled up and out of sight before the scene (0.9.128)
            public int Look;      // the level it's shown at (0.9.130: a starved one, its highest from the curl on)
            public bool Curled;   // held curled up ("Sleep N", last frame) until it wakes
            public float Z;   // its depth before the scene: put in front of him while it's with him
            public tk2dSpriteAnimator Anim => Fsm != null ? Fsm.GetComponent<tk2dSpriteAnimator>() : null;
            public int Level => Fsm?.FsmVariables.GetFsmInt("Grimm Level")?.Value ?? 2;
        }

        private static IEnumerator Scene(string scene)
        {
            // After his talk following the fight he teleports away and the stage stays empty (the game
            // brings him back only for the next ritual), so he's called back for this: his post-fight
            // self, "Grimm Holder/Defeated NPC", its picture on "Sprite" and his hand on "Grimm Hand".
            GameObject holderRoot = UnityEngine.SceneManagement.SceneManager.GetSceneByName(Tent).GetRootGameObjects().FirstOrDefault(r => r.name == "Grimm Holder");
            Transform holder = holderRoot != null ? holderRoot.transform.Find("Defeated NPC") : null;
            Transform spriteT = holder != null ? holder.Find("Sprite") : null;
            Transform handT = holder != null ? holder.Find("Grimm Hand") : null;
            tk2dSpriteAnimator body = spriteT != null ? spriteT.GetComponent<tk2dSpriteAnimator>() : null;
            tk2dSpriteAnimator hand = handT != null ? handT.GetComponent<tk2dSpriteAnimator>() : null;
            if (body == null || hand == null) { BorrowedLightMod.Instance.LogWarn("Nursery: Troupe Master Grimm's figure or hand isn't in the tent"); yield break; }
            GameObject grimm = spriteT.gameObject;
            if (grimm.activeInHierarchy) { BorrowedLightMod.Instance.Log("Nursery: Troupe Master Grimm is busy on his stage"); yield break; }

            Preload();
            // Wait for the Knight to come near his stage.
            while (GameManager.instance.sceneName == scene && HeroController.instance != null
                && Mathf.Abs(HeroController.instance.transform.position.x - grimm.transform.position.x) > Approach)
                yield return null;
            if (GameManager.instance.sceneName != scene || grimm.activeInHierarchy) yield break;

            var children = new List<Child>();
            float t0 = 0f;
            while (t0 < 3f && GameManager.instance.sceneName == scene)
            {
                children = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>()
                    // Every Grimmchild, the Mitosis twin too (0.9.128: only those named "Grimmchild" were
                    // taken, and the twin is "BorrowedLight Mitosis Twin": Grimm had a favourite).
                    .Where(f => f.FsmName == "Control" && f.FsmVariables.IntVariables.Any(v => v.Name == "Grimm Level"))
                    .Select(f => new Child { Fsm = f, Slot = DevouringSwarm.GrimmSlot(f) })
                    .Where(c => c.Fsm.ActiveStateName == "Follow" || (DevouringSwarm.Active && DevouringSwarm.GrimmAsleep(c.Slot)))
                    .GroupBy(c => c.Slot).Select(g => g.First()).ToList();
                if (children.Count > 0) break;
                t0 += 0.25f;
                yield return new WaitForSeconds(0.25f);
            }
            if (children.Count == 0) { BorrowedLightMod.Instance.Log("Nursery: no Grimmchild about"); yield break; }
            foreach (Child c in children)
            {
                c.Starved = DevouringSwarm.Active && DevouringSwarm.GrimmStarved(c.Slot);
                c.Asleep = DevouringSwarm.Active && DevouringSwarm.GrimmAsleep(c.Slot);
            }
            // One at a time (0.9.129): the starved first (the Knight's before the twin), nursed in
            // turn; then uppies for each healthy one. Each flies home before the next comes.
            children = children.OrderBy(c => c.Starved ? 0 : 1).ThenBy(c => c.Slot).ToList();
            BorrowedLightMod.Instance.Log($"Nursery: {children.Count} Grimmchild{(children.Count == 1 ? "" : "ren")}, one at a time: " +
                string.Join(", ", children.Select(c => $"{(c.Slot == 0 ? "the Knight's" : "the twin")} ({(c.Starved ? "nursing" : "uppies")})").ToArray()));

            bool handWasOn = handT.gameObject.activeSelf;
            Renderer grimmPic = grimm.GetComponent<Renderer>();
            var nursedSlots = new List<int>();
            try
            {
                // He appears, facing the Knight (his figure faces left as drawn; his hand with him).
                float facing = HeroController.instance.transform.position.x > grimm.transform.position.x ? -1f : 1f;
                foreach (Transform t in new[] { spriteT, handT })
                {
                    Vector3 sc = t.localScale;
                    t.localScale = new Vector3(Mathf.Abs(sc.x) * facing, sc.y, sc.z);
                }
                grimm.SetActive(true);
                if (grimmPic != null) grimmPic.enabled = true;
                PlayMakerFSM smoke = holder.Find("Tele In Effects")?.GetComponent<PlayMakerFSM>();
                smoke?.SendEvent("PLAY");
                Play("grimm_teleport_in", grimm.transform.position, 0.8f);
                body.Play("Tele In");
                yield return Hold(scene, 0.35f);
                body.Play("Idle");
                yield return Hold(scene, 0.6f);
                if (GameManager.instance.sceneName != scene) yield break;

                handT.gameObject.SetActive(true);
                Renderer handPic = handT.GetComponent<Renderer>();
                if (handPic != null) handPic.enabled = true;
                int nursedSoFar = 0;
                int full = Mathf.Clamp(Guardians.GuardianRewards.FullLevel(), 1, 4);   // the highest it's reached
                bool handOut = false;   // still held out after uppies (their last catch)
                for (int n = 0; n < children.Count && GameManager.instance.sceneName == scene; n++)
                {
                    Child c = children[n];
                    if (c.Fsm == null) continue;
                    // His hand, held out (again, after a snap or between children).
                    if (!handOut)
                    {
                        hand.Play("Hand Out");
                        Play("grimm_cape_open_for_cast", grimm.transform.position, 0.6f);
                        yield return new WaitForSeconds(0.75f);
                    }
                    Vector3 palm = Palm(handPic, grimmPic, grimm.transform.position);
                    float toward = Mathf.Sign(palm.x - grimm.transform.position.x);   // his hand's side
                    c.Look = c.Level;
                    if (c.Starved) DevouringSwarm.HoldLooks = scene;   // no remaking here: it'd pop (0.9.130)
                    Perch(c, palm, grimm.transform.position.z, full);
                    if (c.Asleep) GameManager.instance.StartCoroutine(KeepLook(c));
                    if (c.Starved && !c.Asleep)
                    {
                        // It lands, and curls up in his palm, at its highest level from here on.
                        float land = 0f;
                        while (land < 1.3f && c.Fsm != null && c.Marker != null
                            && Vector2.Distance(c.Fsm.transform.position, c.Marker.transform.position) > 0.35f)
                        { land += Time.deltaTime; yield return null; }
                        c.Look = full;
                        c.Anim?.Play($"Sleep {full}");
                        c.Curled = true;
                        GameManager.instance.StartCoroutine(KeepLook(c));
                        yield return Hold(scene, Mathf.Max(0.5f, 1.3f - land));
                    }
                    else yield return Hold(scene, 1.3f);
                    if (GameManager.instance.sceneName != scene) yield break;

                    if (c.Starved)
                    {
                        yield return Nurse(scene, c, nursedSoFar++, hand, holder, grimm, grimmPic, palm);
                        if (!DevouringSwarm.GrimmStarved(c.Slot)) nursedSlots.Add(c.Slot);
                        handOut = false;   // his snap
                    }
                    else
                    {
                        // Uppies (0.9.124): tossed straight up and caught, twice.
                        yield return Uppies(scene, new List<Child> { c }, body, hand, toward);
                        handOut = true;
                    }

                    // Home to the Knight before the next one comes.
                    Release(c);
                    if (n < children.Count - 1) yield return Hold(scene, 0.9f);
                }
            }
            finally
            {
                if (body != null && GameManager.instance.sceneName == scene) GameManager.instance.StartCoroutine(Leave(body, grimm));
                // Home to the Knight, whatever happened.
                foreach (Child c in children) Release(c);
                if (hand != null && handT != null && GameManager.instance.sceneName == scene) GameManager.instance.StartCoroutine(PutHandAway(hand, handT.gameObject, handWasOn));
            }
            // Not made again here (0.9.130): a nursed child keeps its own body in the tent, dressed at its
            // level (KeepLook), and is made again at that level as the next room is entered.
            if (nursedSlots.Count > 0)
                BorrowedLightMod.Instance.Log($"Nursery: nursed slot{(nursedSlots.Count == 1 ? "" : "s")} {string.Join(", ", nursedSlots.Select(x => x.ToString()).ToArray())} shown at level {Mathf.Clamp(Guardians.GuardianRewards.FullLevel(), 1, 4)}; made again on leaving");
        }

        /// <summary>
        /// A child shown at a level not its own (0.9.130): every clip its machine plays ("Idle 2",
        /// "TurnToIdle 2", ...) is swapped for the same clip at the level shown, frame for frame, each
        /// frame after the machines have run, so it never shows its own; and while curled it's held
        /// on "Sleep N"'s last frame. It lasts until the child is made again (the old one gone) or
        /// is back to its own level, uncurled.
        /// </summary>
        private static IEnumerator KeepLook(Child c)
        {
            PlayMakerFSM f = c.Fsm;
            while (f != null)
            {
                int own = f.FsmVariables.GetFsmInt("Grimm Level")?.Value ?? c.Look;
                if (own == c.Look && !c.Curled) yield break;
                tk2dSpriteAnimator anim = f.GetComponent<tk2dSpriteAnimator>();
                if (anim != null) Dress(anim, c);
                yield return null;
            }
        }

        private static void Dress(tk2dSpriteAnimator anim, Child c)
        {
            tk2dSpriteAnimationClip clip = anim.CurrentClip;
            if (c.Curled)
            {
                tk2dSpriteAnimationClip sleep = anim.GetClipByName($"Sleep {c.Look}");
                if (sleep != null && clip != sleep) anim.PlayFromFrame(sleep.name, sleep.frames.Length - 1);
                return;
            }
            if (clip == null) return;
            int sp = clip.name.LastIndexOf(' ');
            if (sp < 0 || !int.TryParse(clip.name.Substring(sp + 1), out int lv) || lv < 1 || lv > 4 || lv == c.Look) return;
            tk2dSpriteAnimationClip swap = anim.GetClipByName(clip.name.Substring(0, sp + 1) + c.Look);
            if (swap == null) return;
            bool playing = anim.Playing;
            anim.PlayFromFrame(swap.name, Mathf.Clamp(anim.CurrentFrame, 0, swap.frames.Length - 1));
            if (!playing) anim.Stop();
        }

        /// <summary>An asleep child coming into view curled in his palm: pale, faded in.</summary>
        private static IEnumerator FadeIn(tk2dSprite sprite, float to)
        {
            float t = 0f;
            while (sprite != null && t < 0.4f)
            {
                t += Time.deltaTime;
                Color c = sprite.color;
                c.a = to * Mathf.Clamp01(t / 0.4f);
                sprite.color = c;
                yield return null;
            }
        }

        /// <summary>
        /// A child to his palm: by its own way to Brumm's shoulder, its search for Brumm switched off
        /// and its target set to a marker on his palm. An asleep one (0.9.128) appears there curled up.
        /// </summary>
        private static void Perch(Child c, Vector3 palm, float grimmZ, int full)
        {
            c.Marker = new GameObject($"BorrowedLight Grimm's palm {c.Slot}");
            c.Marker.transform.position = palm;
            // Its "Brumm Shoulder" looks for Brumm's shoulder by name and tag and found none
            // (0.9.121's errors: it flew at nothing). That search is switched off for the
            // scene and its target set to its marker before it goes.
            c.Search = PerchSearch(c.Fsm);
            if (c.Search != null) c.Search.Enabled = false;
            FsmGameObject target = c.Fsm.FsmVariables.GetFsmGameObject("Brumm Target");
            if (target != null) target.Value = c.Marker;
            if (c.Asleep)
            {
                // Already curled up, at its highest level, fading into view (0.9.130: it had shown
                // flying, at its starved level, then curled).
                DevouringSwarm.Shown.Add(c.Slot);
                DevouringSwarm.Unhide(c.Fsm);
                c.Look = full;
                c.Curled = true;
                tk2dSpriteAnimator anim = c.Anim;
                if (anim != null) Dress(anim, c);
                tk2dSprite sprite = c.Fsm.GetComponent<tk2dSprite>();
                if (sprite != null)
                {
                    Color pale = DevouringSwarm.PaleColour;
                    pale.a = 0f;
                    sprite.color = pale;
                    GameManager.instance.StartCoroutine(FadeIn(sprite, DevouringSwarm.PaleColour.a));
                }
                c.Fsm.transform.position = new Vector3(palm.x, palm.y, c.Fsm.transform.position.z);
                c.Fsm.SetState("Follow");
            }
            c.Fsm.SendEvent("BRUMM SHOULDER");
            // In front of him, not tucked behind his head (0.9.122 lost it there at the top of a lift).
            Vector3 p = c.Fsm.transform.position;
            c.Z = p.z;
            c.Fsm.transform.position = new Vector3(p.x, p.y, grimmZ - 0.3f);
        }

        /// <summary>Back to the Knight: its own flight again, its search and depth as they were. Once.</summary>
        private static void Release(Child c)
        {
            if (c.Marker == null) return;
            c.Curled = false;
            // Not nursed after all (the scene cut short): back to its own look.
            if (c.Fsm != null && DevouringSwarm.Active && DevouringSwarm.GrimmStarved(c.Slot)) c.Look = c.Level;
            if (c.Fsm != null)
            {
                if (c.Fsm.ActiveStateName == "Brumm Shoulder") c.Fsm.SendEvent("BRUMM END");
                if (c.Search != null) c.Search.Enabled = true;
                Vector3 p = c.Fsm.transform.position;
                c.Fsm.transform.position = new Vector3(p.x, p.y, c.Z);
                if (!DevouringSwarm.GrimmAsleep(c.Slot)) c.Anim?.Play($"Idle {Mathf.Clamp(c.Look, 1, 4)}");
            }
            UnityEngine.Object.Destroy(c.Marker);
            c.Marker = null;
            DevouringSwarm.Shown.Remove(c.Slot);   // not nursed: back out of sight
        }

        /// <summary>
        /// Nursing one starved child: it curls up in his palm, he speaks, snaps, a little flame, and it
        /// wakes in its colours, uncurls into flight (0.9.129: "Idle N" after "Wake N", whose last
        /// frame is curled) and circles him.
        /// </summary>
        private static IEnumerator Nurse(string scene, Child c, int nth, tk2dSpriteAnimator hand, Transform holder, GameObject grimm, Renderer grimmPic, Vector3 palm)
        {
            // Already curled up in his palm, at its highest level (0.9.130).
            int level = Mathf.Clamp(c.Look, 1, 4);
            yield return Hold(scene, 0.5f);
            bool said = false;
            Play("Grimm_talk_03", grimm.transform.position, 0.8f);
            Hub.Talk.Say(nth == 0 ? "Hush, little ember. Even a flame must eat." : "And you as well? Gluttons, the pair of you.", ItemChanger.TextType.LeftLore,
                faceTowards: grimm.transform.position, afterwards: () => said = true);
            float w = 0f;
            while (!said && w < 60f && GameManager.instance.sceneName == scene) { w += Time.unscaledDeltaTime; yield return null; }
            if (GameManager.instance.sceneName != scene || c.Fsm == null) yield break;

            // A snap, and a little flame.
            hand.Play("Hand Click");
            Play("Grimm_click", grimm.transform.position, 0.9f);
            yield return new WaitForSeconds(0.25f);
            Flame(holder, c.Fsm.transform.position);
            Play("nightmare_lantern_flame_burst", palm, 0.45f);
            yield return new WaitForSeconds(0.45f);
            if (c.Fsm == null) yield break;
            DevouringSwarm.Nursed(c.Slot);
            c.Asleep = false;
            c.Curled = false;
            c.Anim?.Play($"Wake {level}");
            Chirp(c.Fsm.transform.position, 1.55f + 0.1f * c.Slot);
            yield return Hold(scene, 0.2f);   // "Wake N": two frames at 12 fps
            c.Anim?.Play($"Idle {level}");
            yield return Hold(scene, 0.6f);

            // A happy lap around him, up and over (0.9.130: it went round his middle and its low side
            // ran along the floor). The loop is kept high: its lowest point well clear of the floor
            // under him, starting from his palm and rising first.
            Bounds body = grimmPic != null ? grimmPic.bounds : new Bounds(grimm.transform.position + Vector3.up * 2f, new Vector3(1.5f, 4f, 0f));
            RaycastHit2D under = Physics2D.Raycast(new Vector2(body.center.x, body.center.y), Vector2.down, 20f, 1 << 8);
            float floorY = under.collider != null ? under.point.y : body.min.y;
            const float rx = 2.4f, ry = 1.1f, clearance = 2.3f;
            Vector2 centre = new Vector2(body.center.x, Mathf.Max(body.center.y + 0.8f, floorY + clearance + ry));
            float a0 = Mathf.Atan2((palm.y - centre.y) / ry, (palm.x - centre.x) / rx);
            float turn = palm.x >= centre.x ? 1f : -1f;   // from the palm's side, upward first
            float lap = 2.2f, t = 0f;
            while (t < lap && GameManager.instance.sceneName == scene && c.Marker != null)
            {
                t += Time.deltaTime;
                float a = a0 + turn * Mathf.SmoothStep(0f, 1f, t / lap) * Mathf.PI * 2f;
                c.Marker.transform.position = new Vector3(centre.x + Mathf.Cos(a) * rx, centre.y + Mathf.Sin(a) * ry, c.Marker.transform.position.z);
                yield return null;
            }
        }

        // ---- Uppies ----

        private const float Gravity = 26f;
        private static readonly float[] TossHeights = { 3.0f, 3.8f };

        /// <summary>
        /// Uppies (0.9.124): each child is tossed straight up from his hand and falls back into it,
        /// twice, the second higher. Thrown, not flying: its own flight is stopped (the state's
        /// DistanceFlySmooth finished, its body still), its wings held still (its animation paused)
        /// and it turns a somersault on the way, its rise and fall worked out as a throw under
        /// gravity. His hand throws (its "Hand Out" frames backwards, arm0007 to arm0001) and comes up
        /// again in time to catch (arm0001 to arm0007); he looks up after it (teleport0003 mirrored,
        /// then teleport0004 held: head tipped up toward his raised hand's side) and back down as it lands.
        /// </summary>
        private static IEnumerator Uppies(string scene, List<Child> children, tk2dSpriteAnimator body, tk2dSpriteAnimator hand, float toward)
        {
            tk2dSpriteAnimationClip throwClip = Clip(hand.Library, "BorrowedLight Throw", "Hand Out", new[] { 7, 6, 5, 4, 3, 2, 1 }, 20f);
            tk2dSpriteAnimationClip catchClip = Clip(hand.Library, "BorrowedLight Catch", "Hand Out", new[] { 1, 2, 3, 4, 5, 6, 7 }, 20f);
            // His look up (0.9.125): teleport0003 mirrored (as drawn it looks left, away from the child),
            // then teleport0004 (already looking up to the right), held; down again the same way.
            tk2dSpriteAnimationClip turn = Clip(body.Library, "BorrowedLight Look Turn", "Tele Out", new[] { 2 }, 10f);
            tk2dSpriteAnimationClip lookUp = Clip(body.Library, "BorrowedLight Look Up", "Tele Out", new[] { 1 }, 10f);
            tk2dSprite bodySprite = body.GetComponent<tk2dSprite>();
            if (throwClip == null || catchClip == null)
            {
                BorrowedLightMod.Instance.LogWarn("Nursery: Grimm's hand has no \"Hand Out\" frames to throw with");
                yield break;
            }

            // Their own flight stopped: from here they're moved as thrown things.
            var bodies = new List<(Rigidbody2D rb, bool kinematic)>();
            foreach (Child c in children)
            {
                FsmState perch = c.Fsm.FsmStates.FirstOrDefault(st => st.Name == "Brumm Shoulder");
                foreach (FsmStateAction a in perch?.Actions ?? new FsmStateAction[0])
                    if (a != null && a.GetType().Name == "DistanceFlySmooth" && a.Active) a.Finish();
                Rigidbody2D rb = c.Fsm.GetComponent<Rigidbody2D>();
                if (rb != null) { bodies.Add((rb, rb.isKinematic)); rb.velocity = Vector2.zero; rb.isKinematic = true; }
                c.Fsm.transform.position = new Vector3(c.Marker.transform.position.x, c.Marker.transform.position.y, c.Fsm.transform.position.z);
            }
            try
            {
                for (int toss = 0; toss < TossHeights.Length && GameManager.instance.sceneName == scene; toss++)
                {
                    // Each child's flight: the twin a little lower, so they don't fall as one.
                    var flights = children.Select((c, i) =>
                    {
                        float h = TossHeights[toss] * (i == 0 ? 1f : 0.85f);
                        float v = Mathf.Sqrt(2f * Gravity * h);
                        return (c: c, v: v, time: 2f * v / Gravity);
                    }).ToList();
                    float longest = flights.Max(f => f.time);

                    hand.Play(throwClip);
                    Play("grimm_cape_open_for_cast", hand.transform.position, 0.45f, 1.25f);
                    yield return Hold(scene, 0.1f);   // the hand's swing, then they leave it
                    foreach (var f in flights) { f.c.Anim?.Pause(); Chirp(f.c.Fsm.transform.position, 1.5f + 0.15f * toss + 0.1f * f.c.Slot); }
                    if (turn != null && lookUp != null) GameManager.instance.StartCoroutine(Look(body, bodySprite, turn, lookUp));

                    float t = 0f;
                    bool catching = false, lookingDown = false;
                    while (t < longest && GameManager.instance.sceneName == scene)
                    {
                        t += Time.deltaTime;
                        foreach (var f in flights)
                        {
                            float tt = Mathf.Min(t, f.time);
                            float y = f.v * tt - 0.5f * Gravity * tt * tt;
                            Vector3 rest = f.c.Marker.transform.position;
                            Transform ct = f.c.Fsm.transform;
                            ct.position = new Vector3(rest.x, rest.y + Mathf.Max(0f, y), ct.position.z);
                            // A somersault, turning away from him.
                            ct.rotation = Quaternion.Euler(0f, 0f, -toward * 360f * Mathf.Clamp01(tt / f.time));
                        }
                        if (!catching && t >= longest - 0.35f) { catching = true; hand.Play(catchClip); }
                        if (!lookingDown && t >= longest - 0.2f) { lookingDown = true; if (turn != null) { body.Play(turn); if (bodySprite != null) bodySprite.FlipX = true; } }
                        yield return null;
                    }
                    // Caught.
                    foreach (var f in flights)
                    {
                        f.c.Fsm.transform.rotation = Quaternion.identity;
                        f.c.Anim?.Resume();
                        if (toss == TossHeights.Length - 1) continue;   // the last catch has its own cheer below
                        Chirp(f.c.Fsm.transform.position, 1.6f + 0.1f * f.c.Slot);
                    }
                    // (No click on the catch from 0.9.127: it read as his snap.)
                    if (bodySprite != null) bodySprite.FlipX = false;
                    body.Play("Idle");
                    yield return Hold(scene, 0.45f);
                }
                foreach (Child c in children) Chirp(c.Fsm.transform.position, 1.75f + 0.1f * c.Slot);
                yield return Hold(scene, 0.4f);
            }
            finally
            {
                foreach (Child c in children)
                {
                    if (c.Fsm == null) continue;
                    c.Fsm.transform.rotation = Quaternion.identity;
                    c.Anim?.Resume();
                }
                foreach (var (rb, kinematic) in bodies) if (rb != null) rb.isKinematic = kinematic;
                if (bodySprite != null) bodySprite.FlipX = false;
            }
        }

        /// <summary>His head turning up toward the child: teleport0003 mirrored a moment, then teleport0004.</summary>
        private static IEnumerator Look(tk2dSpriteAnimator body, tk2dSprite sprite, tk2dSpriteAnimationClip turn, tk2dSpriteAnimationClip up)
        {
            body.Play(turn);
            if (sprite != null) sprite.FlipX = true;
            yield return new WaitForSeconds(0.1f);
            if (body == null) yield break;
            if (sprite != null) sprite.FlipX = false;
            body.Play(up);
        }

        /// <summary>A clip of frames picked from one of a library's own clips, by index.</summary>
        private static tk2dSpriteAnimationClip Clip(tk2dSpriteAnimation library, string name, string from, int[] picks, float fps)
        {
            tk2dSpriteAnimationClip source = library?.GetClipByName(from);
            if (source?.frames == null || picks.Any(i => i < 0 || i >= source.frames.Length)) return null;
            return new tk2dSpriteAnimationClip
            {
                name = name,
                fps = fps,
                wrapMode = tk2dSpriteAnimationClip.WrapMode.Once,
                frames = picks.Select(i => new tk2dSpriteAnimationFrame
                {
                    spriteCollection = source.frames[i].spriteCollection,
                    spriteId = source.frames[i].spriteId,
                }).ToArray(),
            };
        }

        /// <summary>The search for Brumm's shoulder in a Grimmchild's "Brumm Shoulder".</summary>
        private static FsmStateAction PerchSearch(PlayMakerFSM fsm)
        {
            FsmState perch = fsm.FsmStates.FirstOrDefault(st => st.Name == "Brumm Shoulder");
            return perch?.Actions.FirstOrDefault(a => a is HutongGames.PlayMaker.Actions.FindGameObject);
        }

        private static IEnumerator Hold(string scene, float seconds)
        {
            float t = 0f;
            while (t < seconds && GameManager.instance.sceneName == scene) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>A bow, and he teleports away again.</summary>
        private static IEnumerator Leave(tk2dSpriteAnimator body, GameObject grimm)
        {
            yield return new WaitForSeconds(0.8f);
            if (body == null) yield break;
            body.Play("Bow");
            Play("hornet_jump", grimm.transform.position, 0.5f);
            yield return new WaitForSeconds(1.1f);
            if (body == null) yield break;
            body.Play("Bow Return");
            yield return new WaitForSeconds(0.4f);
            if (body == null) yield break;
            body.Play("Tele Out");
            Play("grimm_teleport_out", grimm.transform.position, 0.8f);
            yield return new WaitForSeconds(0.35f);
            if (grimm != null) grimm.SetActive(false);
        }

        private static IEnumerator PutHandAway(tk2dSpriteAnimator hand, GameObject handGo, bool wasOn)
        {
            hand.Play("Hand In");
            yield return new WaitForSeconds(0.55f);
            if (handGo != null && !wasOn) handGo.SetActive(false);
        }

        /// <summary>
        /// Where they sit: just past his raised fingertips, on the side away from his face. His hand
        /// comes up beside his face, so 0.9.122's spot (inside the hand's top) had the child against
        /// his cheek, half behind his head.
        /// </summary>
        private static Vector3 Palm(Renderer handPic, Renderer grimmPic, Vector3 grimmAt)
        {
            if (handPic == null) return grimmAt + new Vector3(-1.5f, 2.5f, -0.01f);
            Bounds h = handPic.bounds;
            float middle = grimmPic != null ? grimmPic.bounds.center.x : grimmAt.x;
            float x = h.center.x < middle ? h.min.x - PalmOut : h.max.x + PalmOut;
            return new Vector3(x, h.max.y + PalmUp, grimmAt.z - 0.01f);
        }

        // 0.9.124's spot (0.35 past the hand) left the child about 0.85 to the outside of his fingers
        // in the screenshot: from 0.9.125 it sits on them.
        private const float PalmOut = -0.5f, PalmUp = 0.25f;

        /// <summary>A little flame on a child: a copy of his flash when the Grimmchild is first given.</summary>
        private static void Flame(Transform holder, Vector3 at)
        {
            Transform flash = holder?.Find("Get Flash") ?? holder?.parent?.Find("Grimm Scene/Get Flash");
            if (flash == null) return;
            GameObject f = UnityEngine.Object.Instantiate(flash.gameObject, at + new Vector3(0f, 0f, -0.05f), flash.rotation);
            foreach (PlayMakerFSM m in f.GetComponents<PlayMakerFSM>()) m.enabled = false;
            f.transform.localScale = flash.lossyScale * 0.6f;
            f.SetActive(true);
            tk2dSpriteAnimator a = f.GetComponent<tk2dSpriteAnimator>();
            if (a?.Library != null && a.Library.clips.Length > 0) a.Play(a.Library.clips[0]);
            UnityEngine.Object.Destroy(f, 1.2f);
        }

        /// <summary>A Grimmchild's happy chirp: its own idle voice, higher.</summary>
        /// <summary>
        /// A Grimmchild's happy squeak (0.9.126): its own attack yelps, higher, taking turns.
        /// (0.9.120-0.9.125 used its idle voice, a 36-second loop whose first moments are just its
        /// usual murmur, so the chirp was lost among its ordinary sounds.)
        /// </summary>
        private static void Chirp(Vector3 at, float pitch)
        {
            chirps++;
            Play(chirps % 2 == 0 ? "Grimmbat_attack_yelp_05" : "Grimmbat_attack_yelp_04", at, 0.9f, pitch - 0.3f);
        }

        private static int chirps;

        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static readonly string[] Sounds = { "grimm_teleport_in", "grimm_teleport_out", "grimm_cape_open_for_cast", "Grimm_talk_03",
            "Grimm_click", "nightmare_lantern_flame_burst", "Grimmbat_attack_yelp_04", "Grimmbat_attack_yelp_05", "hornet_jump" };

        /// <summary>The scene's sounds, found in one look through the loaded sounds (one per sound stuttered).</summary>
        private static void Preload()
        {
            if (Sounds.All(n => clips.TryGetValue(n, out AudioClip c) && c != null)) return;
            var wanted = new HashSet<string>(Sounds);
            foreach (AudioClip c in Resources.FindObjectsOfTypeAll<AudioClip>())
                if (c != null && wanted.Contains(c.name)) clips[c.name] = c;
        }

        private static void Play(string clip, Vector3 at, float volume, float pitch = 1f, float cut = 0f)
        {
            clips.TryGetValue(clip, out AudioClip c);
            if (c == null) { BorrowedLightMod.Instance.Log($"Nursery: no sound {clip} loaded"); return; }
            Sfx.PlayPitched(c, volume, pitch, cut);   // through the game's sound volume (0.9.127)
        }

    }
}
