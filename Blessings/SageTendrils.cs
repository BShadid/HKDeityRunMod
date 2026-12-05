using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// The Sage at full soul: void tendrils writhe out behind the Knight, after the ascended form at
    /// the end of the Radiance fight. Looks only; no effect on play (0.8.6). Drawn here, not taken
    /// from the game: the ascended Knight exists only in the ending's animation, with nothing for
    /// running or jumping.
    ///
    /// Each tendril is a tapering black line fixed to the Knight (so it turns when they turn),
    /// swaying along its length. They grow out when the soul vessel fills and draw back when soul
    /// is spent.
    /// </summary>
    internal sealed class SageTendrils : MonoBehaviour
    {
        private static SageTendrils instance;

        private const int Count = 9, Points = 14;
        private GameObject root;
        private LineRenderer[] lines;
        private float[] angle, length, phase, speed;
        private float grow;   // 0 hidden, 1 fully out
        private bool loggedOut;

        private static bool IsSage =>
            DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun && BlessingRules.Current?.Id == "Sage";

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("DeityRun Sage tendrils holder");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SageTendrils>();
        }

        private void Build(HeroController hero)
        {
            root = new GameObject("DeityRun Void Tendrils");
            root.transform.SetParent(hero.transform, false);
            // Just behind the Knight in depth. 0.8.6 drew them one sorting step below the Knight,
            // which put them below the whole room too (the scenery shares the Knight's sorting
            // layer and order, and is ordered by depth): they were hidden behind the background.
            // Same layer and order as the Knight now, a hair further back.
            root.transform.localPosition = new Vector3(0f, -0.1f, 0.003f);

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                DeityRunMod.Instance.LogWarn("Sage: no Sprites/Default shader; the tendrils are off");
                DeityRunMod.GS.SageTendrils = false;
                return;
            }
            var material = new Material(shader);
            Renderer knight = hero.GetComponent<MeshRenderer>();
            var rng = new System.Random(7);
            lines = new LineRenderer[Count];
            angle = new float[Count]; length = new float[Count]; phase = new float[Count]; speed = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                // Fanned out over the top and both sides; none straight down.
                angle[i] = Mathf.Lerp(-35f, 215f, (i + 0.5f) / Count) + (float)(rng.NextDouble() * 14 - 7);
                length[i] = 1.3f + (float)rng.NextDouble() * 1.0f;
                phase[i] = (float)rng.NextDouble() * 6.28f;
                speed[i] = 1.6f + (float)rng.NextDouble() * 1.4f;

                var go = new GameObject("Tendril");
                go.transform.SetParent(root.transform, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.positionCount = Points;
                lr.material = material;
                lr.numCapVertices = 2;
                lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.22f), new Keyframe(0.6f, 0.1f), new Keyframe(1f, 0f));
                lr.startColor = new Color(0f, 0f, 0f, 1f);
                lr.endColor = new Color(0.05f, 0.03f, 0.08f, 1f);
                if (knight != null)
                {
                    lr.sortingLayerID = knight.sortingLayerID;
                    lr.sortingOrder = knight.sortingOrder;
                }
                lines[i] = lr;
            }
            DeityRunMod.Instance.Log($"Sage: void tendrils made ({Count}), drawn behind the Knight" +
                (knight != null ? $" (sorting layer {knight.sortingLayerName}, order {knight.sortingOrder}, Knight at depth {hero.transform.position.z:0.000})" : ""));
        }

        private void Update()
        {
            HeroController hero = HeroController.SilentInstance;
            if (hero == null || !IsSage || !DeityRunMod.GS.SageTendrils)
            {
                if (root != null) root.SetActive(false);
                grow = 0f;
                return;
            }
            if (root == null) Build(hero);
            if (root == null) return;

            PlayerData pd = PlayerData.instance;
            bool full = pd != null && pd.MPCharge >= pd.maxMP && pd.maxMP > 0 && !hero.cState.dead;
            grow = Mathf.MoveTowards(grow, full ? 1f : 0f, Time.deltaTime / (full ? 0.45f : 0.2f));
            root.SetActive(grow > 0.001f);
            if (grow <= 0.001f) return;
            if (grow >= 1f && !loggedOut)
            {
                loggedOut = true;
                LineRenderer first = lines[0];
                DeityRunMod.Instance.Log($"Sage: tendrils out at full soul ({pd.MPCharge}/{pd.maxMP}); root at {root.transform.position}, " +
                    $"drawn: {first.enabled && first.gameObject.activeInHierarchy}, material {(first.sharedMaterial != null ? first.sharedMaterial.shader.name : "none")}");
            }

            float ease = 1f - (1f - grow) * (1f - grow);
            float time = Time.time;
            for (int i = 0; i < Count; i++)
            {
                LineRenderer lr = lines[i];
                float len = length[i] * ease;
                float step = len / (Points - 1);
                Vector3 p = Vector3.zero;
                float dir = angle[i] * Mathf.Deg2Rad;
                for (int k = 0; k < Points; k++)
                {
                    lr.SetPosition(k, p);
                    float along = (float)k / (Points - 1);
                    // The sway grows toward the tip, like a tentacle in water.
                    float sway = Mathf.Sin(time * speed[i] + phase[i] - along * 3.2f) * 0.55f * along;
                    float a = dir + sway;
                    p += new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * step;
                }
                lr.widthMultiplier = Mathf.Lerp(0.4f, 1f, ease);
            }
        }
    }
}
