using System;
using System.Collections;
using System.Linq;
using BorrowedLight.Blessings;
using BorrowedLight.Hub;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The host's bell, once it's anybody's (0.11.30, user): a blow knocks it off its stand. It rings, falls, rings again as it
    /// bounces, and lies there to be picked up. Sitting on the throne claims it too, wherever it is.
    /// </summary>
    internal sealed class DinnerBell : MonoBehaviour
    {
        private const float Nearest = 64.4f, Furthest = 74.5f;   // clear of the throne, whose prompt answers to the same button; and short of the dais's edge
        private const float Pull = 42f, Rounded = 0.33f;

        public static readonly Vector2 Size = new Vector2(1.1f, 1.3f);

        private tk2dSpriteAnimator looks;
        private Renderer seen;
        private BoxCollider2D touch;
        private PromptMarker arrow;
        private bool open, lying, loose;

        /// <summary>Off its stand.</summary>
        public bool Loose => loose;
        /// <summary>The Knight has reached down for it. What follows is up to whoever's watching.</summary>
        public bool Taken { get; private set; }

        private static void Log(string s) => BorrowedLightMod.Instance.Log("Dinner party: " + s);

        /// <summary>From here on it can be struck.</summary>
        public static DinnerBell Free(tk2dSpriteAnimator cup)
        {
            var b = cup.gameObject.AddComponent<DinnerBell>();
            b.looks = cup;
            b.seen = cup.GetComponent<Renderer>();
            cup.gameObject.layer = 19;   // as the stag stations' has it: the nail feels it, and the Knight walks past
            b.touch = cup.gameObject.AddComponent<BoxCollider2D>();
            b.touch.isTrigger = true;
            b.touch.size = Size;
            b.open = true;
            string word = BorrowedLightMod.GS.DinnerPrompt;
            if (!string.IsNullOrEmpty(word)) PromptArrow.Words.Add(word);
            return b;
        }

        /// <summary>Claimed some other way: no more striking it or picking it up.</summary>
        public void Close()
        {
            open = false;
            PromptArrow.Hide(ref arrow);
            if (touch != null) touch.enabled = false;
        }

        private void OnDisable() => PromptArrow.Hide(ref arrow);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!open || loose || !other.CompareTag("Nail Attack")) return;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            loose = true;
            touch.enabled = false;
            if (StormCourse.Tink != null) StormCourse.Tink.Spawn(Vector3.Lerp(other.bounds.center, transform.position, 0.5f));
            MidnightSnack.Ring(1f);
            StartCoroutine(Fall(hero.transform.position.x <= transform.position.x ? 1f : -1f));
            Log("the bell is knocked off its stand");
        }

        private IEnumerator Fall(float way)
        {
            transform.SetParent(null, true);
            looks.Play("Bell_idle");
            looks.Stop();
            Vector3 at = transform.position;
            at.z = -0.02f;   // before the tables and the staff
            var v = new Vector2(3.4f * way, 9f);
            float turn = 0f, spin = -420f * way, floor = DinnerParty.Floor + Rounded;
            int bounces = 0;
            while (true)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.04f);
                v.y -= Pull * dt;
                at += (Vector3)(v * dt);
                if (at.x < Nearest && v.x < 0f || at.x > Furthest && v.x > 0f) v.x = -v.x * 0.5f;
                turn += spin * dt;
                if (at.y <= floor && v.y < 0f)
                {
                    at.y = floor;
                    bounces++;
                    if (bounces > 3) break;
                    MidnightSnack.Ring(1.15f + 0.12f * bounces, 0.5f / bounces);
                    v = new Vector2(v.x * 0.6f, -v.y * 0.42f);
                    spin *= 0.5f;
                }
                transform.position = at;
                transform.rotation = Quaternion.Euler(0f, 0f, turn);
                yield return null;
            }
            // It ends up on its side, whichever side is nearer.
            float side = Mathf.Round((turn - 90f) / 180f) * 180f + 90f - 12f * way;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                transform.position = at;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(turn, side, t / 0.18f));
                yield return null;
            }
            transform.rotation = Quaternion.Euler(0f, 0f, side);
            if (seen != null) at.y += DinnerParty.Floor - 0.03f - seen.bounds.min.y;
            transform.position = at;
            lying = true;
            Log($"the bell lies at ({at.x:0.0}, {at.y:0.0})");
        }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (!open || !lying || Taken || hero == null || InputHandler.Instance == null) return;
            Vector3 d = hero.transform.position - transform.position;
            bool can = Mathf.Abs(d.x) < 1.3f && Mathf.Abs(d.y) < 2.5f && hero.CanInput() && hero.cState.onGround && !PlayerData.instance.atBench;
            if (can && arrow == null)
            {
                string word = BorrowedLightMod.GS.DinnerPrompt;
                arrow = PromptArrow.Show(gameObject, new Vector3(transform.position.x, DinnerParty.Floor + 2.6f, -2.5f), string.IsNullOrEmpty(word) ? "Inspect" : word);
            }
            else if (!can) PromptArrow.Hide(ref arrow);
            if (!can || !InputHandler.Instance.inputActions.up.WasPressed) return;
            Close();
            Taken = true;
        }

        /// <summary>The Knight bends for it, as for anything that lies about, and has it. The card goes in between.</summary>
        public IEnumerator PickUp(Func<IEnumerator> between)
        {
            HeroController hero = HeroController.instance;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = Vector2.zero;
            if (transform.position.x > hero.transform.position.x) hero.FaceRight(); else hero.FaceLeft();
            yield return new WaitForSeconds(Mathf.Clamp(FocusTakeover.Play(hero, "Collect Normal 1"), 0.15f, 1f));
            FocusTakeover.Play(hero, "Collect Normal 2");
            MidnightSnack.Ring(1.35f, 0.5f);
            Gone();
            yield return new WaitForSeconds(0.45f);
            yield return between();
            yield return new WaitForSeconds(Mathf.Clamp(FocusTakeover.Play(hero, "Collect Normal 3"), 0.1f, 1f));
            hero.StartAnimationControl();
            hero.RegainControl();
        }

        public void Gone()
        {
            Close();
            StopAllCoroutines();
            if (seen != null) seen.enabled = false;
        }
    }
}
