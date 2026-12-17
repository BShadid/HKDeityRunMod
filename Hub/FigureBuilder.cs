using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Copies of the preloaded NPC figures, for Dirtmouth's street and for the loop rooms they're lost in.
    /// A figure comes with its home-room props (Lemm's counter), keeps their offsets, turns around with
    /// them, and is stood on the floor under it.
    /// </summary>
    internal static class FigureBuilder
    {
        /// <summary>
        /// The figure first, then its props. Every state machine is off; the caller turns on what it needs.
        /// Base-game figures face left with a positive x scale.
        /// </summary>
        public static List<GameObject> Build(Npc n, GameObject template, Vector3 at, bool faceRight, string label, bool withProps = true)
        {
            GameObject fig = Object.Instantiate(template);
            fig.name = $"BorrowedLight {label}";
            foreach (PlayMakerFSM fsm in fig.GetComponentsInChildren<PlayMakerFSM>(true)) fsm.enabled = false;
            fig.transform.position = new Vector3(at.x, at.y, template.transform.position.z);
            Vector3 s = fig.transform.localScale;
            fig.transform.localScale = new Vector3(Mathf.Abs(s.x) * (faceRight ? -1f : 1f), s.y, s.z);
            fig.SetActive(true);

            var group = new List<GameObject> { fig };
            if (!withProps) return group;
            foreach (NpcRoster.Prop prop in NpcRoster.PropsOf(n.Id))
            {
                GameObject g = Object.Instantiate(prop.Template);
                g.name = $"BorrowedLight {label} prop";
                float dx = faceRight ? -prop.Offset.x : prop.Offset.x;
                Vector3 fp = fig.transform.position;
                // In front of the figure or behind it as in their home room (Lemm's counter hides what's
                // behind it; Leg Eater's seat is under him, 0.9.112), a little apart so it never flickers.
                float dz = prop.Offset.z > 0f ? Mathf.Max(prop.Offset.z, 0.05f) : Mathf.Min(prop.Offset.z, -0.05f);
                g.transform.position = new Vector3(fp.x + dx, fp.y + prop.Offset.y, fp.z + dz);
                Vector3 ps = g.transform.localScale;
                if (faceRight) g.transform.localScale = new Vector3(-ps.x, ps.y, ps.z);
                g.SetActive(true);
                group.Add(g);
            }
            return group;
        }

        /// <summary>
        /// Moves the group so its lowest sprite meets the floor under the figure. With onlyLift, only
        /// a group reaching well below the floor moves (a sprite's box can hold a little empty space
        /// under the feet). Returns how far the lowest sprite reached below the floor, or null if
        /// there's no floor within reach.
        /// </summary>
        public static float? Ground(List<GameObject> group, bool onlyLift, float searchFrom = 4f, float searchDepth = 12f)
        {
            var renderers = group.Select(g => g.GetComponent<Renderer>()).Where(r => r != null).ToList();
            if (renderers.Count == 0) return null;
            Vector3 p = group[0].transform.position;
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(p.x, p.y + searchFrom), Vector2.down, searchDepth, 1 << 8);
            if (hit.collider == null) return null;
            float below = hit.point.y - renderers.Min(r => r.bounds.min.y);
            float move = onlyLift ? (below > SinkTolerance ? below : 0f) : below;
            if (move != 0f)
                foreach (GameObject g in group) g.transform.position += new Vector3(0f, move, 0f);
            return below;
        }

        public const float SinkTolerance = 0.6f;

        /// <summary>Like Ground, against a floor height already known (Dirtmouth's street).</summary>
        public static float? GroundTo(List<GameObject> group, float floorY, bool onlyLift)
        {
            var renderers = group.Select(g => g.GetComponent<Renderer>()).Where(r => r != null).ToList();
            if (renderers.Count == 0) return null;
            float below = floorY - renderers.Min(r => r.bounds.min.y);
            float move = onlyLift ? (below > SinkTolerance ? below : 0f) : below;
            if (move != 0f)
                foreach (GameObject g in group) g.transform.position += new Vector3(0f, move, 0f);
            return below;
        }

        /// <summary>Floor height under a point, or null.</summary>
        public static float? FloorBelow(Vector2 from, float depth)
        {
            RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, depth, 1 << 8);
            return hit.collider == null ? (float?)null : hit.point.y;
        }
    }
}
