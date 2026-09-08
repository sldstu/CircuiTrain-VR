using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// One conductor as it actually runs through the house: a right-angled polyline from its source
    /// (panel busbar, breaker or lamp) up the wall, along the ceiling and down to where the learner
    /// works, ending in a free tip that either hangs loose or lands on a terminal.
    ///
    /// <para>
    /// Every segment carries a <see cref="MissionWireSegment"/> collider, so looking anywhere along
    /// the run makes the whole run pulse — following a conductor across a house is the graph
    /// traversal made visible, and it is the only way to tell three parallel wires apart at a
    /// distance.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionWire : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Fixed waypoints from the source to just short of the work end. Right-angle bends only.")]
        private Transform[] route;

        [SerializeField] private Transform freeEnd;
        [SerializeField] private Transform tip;
        [SerializeField] private BoxCollider tipCollider;

        [SerializeField]
        [Tooltip("Where the free end hangs when it is not landed on anything.")]
        private Transform restPoint;

        [SerializeField] private LineRenderer line;
        [SerializeField] private LineRenderer barePart;
        [SerializeField] private Color insulationColor = Color.red;
        [SerializeField] private string displayName = "wire";
        [SerializeField] private float segmentThickness = 0.055f;

        private readonly List<Transform> segments = new List<Transform>();
        private readonly List<Vector3> points = new List<Vector3>();

        private Transform landedOn;
        private bool stripped;
        private bool traced;
        private bool dirty = true;

        /// <summary>What the learner is told this conductor is, e.g. "the black wire".</summary>
        public string DisplayName => displayName;

        /// <summary>The colour this conductor is drawn in.</summary>
        public Color InsulationColor => insulationColor;

        /// <summary>True once the learner has stripped the insulation off the end.</summary>
        public bool IsStripped => stripped;

        private void OnEnable()
        {
            dirty = true;
        }

        private void LateUpdate()
        {
            if (dirty)
            {
                Redraw();
                dirty = false;

                // Colliders with no rigidbody only reach the physics scene on the next physics
                // step, which is too late for a look-at test in the same frame.
                Physics.SyncTransforms();
            }

            if (traced)
            {
                // Pulse the whole run so the learner can follow this conductor across the house.
                float t = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                ApplyColor(Color.Lerp(insulationColor, Color.Lerp(insulationColor, Color.white, 0.75f), t));
                line.widthMultiplier = Mathf.Lerp(segmentThickness, segmentThickness * 1.6f, t);
            }
        }

        /// <summary>Highlights the entire run, source to destination.</summary>
        public void SetTraced(bool value)
        {
            if (traced == value)
            {
                return;
            }

            traced = value;
            if (!traced)
            {
                ApplyColor(insulationColor);
                if (line != null)
                {
                    line.widthMultiplier = segmentThickness;
                }
            }
        }

        /// <summary>Shows the bare copper at the end of the run.</summary>
        public void SetStripped(bool value)
        {
            stripped = value;
            dirty = true;
            if (barePart != null)
            {
                barePart.gameObject.SetActive(value);
            }
        }

        /// <summary>Lands the free end on a target, or releases it back to its rest position.</summary>
        public void LandOn(Transform target)
        {
            landedOn = target;
            dirty = true;
        }

        /// <summary>Rebuilds the polyline, the bare tip, and every segment collider.</summary>
        public void Redraw()
        {
            if (line == null || route == null || route.Length == 0)
            {
                return;
            }

            points.Clear();
            foreach (var waypoint in route)
            {
                if (waypoint != null)
                {
                    points.Add(waypoint.position);
                }
            }

            Vector3 end = landedOn != null
                ? landedOn.position
                : (restPoint != null ? restPoint.position : points[points.Count - 1] + Vector3.down * 0.25f);
            points.Add(end);

            line.useWorldSpace = true;
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++)
            {
                line.SetPosition(i, points[i]);
            }

            if (barePart != null && barePart.gameObject.activeSelf)
            {
                Vector3 last = points[points.Count - 2];
                barePart.useWorldSpace = true;
                barePart.positionCount = 2;
                barePart.SetPosition(0, Vector3.Lerp(last, end, 0.78f));
                barePart.SetPosition(1, end);
            }

            BuildSegmentColliders();

            if (tip != null)
            {
                tip.position = end;
            }

            if (freeEnd != null)
            {
                freeEnd.position = end;
            }
        }

        /// <summary>
        /// One box collider per straight run, so any part of the conductor can be looked at. They
        /// are pooled, not rebuilt, because the route only changes when the tip is landed.
        /// </summary>
        private void BuildSegmentColliders()
        {
            int needed = points.Count - 1;
            while (segments.Count < needed)
            {
                var go = new GameObject($"Segment_{segments.Count}");
                go.transform.SetParent(transform, false);
                var collider = go.AddComponent<BoxCollider>();
                collider.isTrigger = false;
                go.AddComponent<MissionWireSegment>().Configure(this);
                segments.Add(go.transform);
            }

            for (int i = 0; i < segments.Count; i++)
            {
                bool used = i < needed;
                segments[i].gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }

                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                Vector3 delta = b - a;
                float length = delta.magnitude;

                segments[i].position = (a + b) * 0.5f;
                segments[i].rotation = length > 1e-5f ? Quaternion.LookRotation(delta, Vector3.up) : Quaternion.identity;

                var collider = segments[i].GetComponent<BoxCollider>();
                float pick = Mathf.Max(segmentThickness * 2.6f, 0.12f);
                collider.size = new Vector3(pick, pick, Mathf.Max(length, 0.05f));
            }
        }

        private void ApplyColor(Color color)
        {
            if (line != null)
            {
                line.startColor = color;
                line.endColor = color;
            }
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(
            Transform[] waypoints,
            Transform rest,
            Transform end,
            Transform tipTransform,
            BoxCollider tipBox,
            LineRenderer body,
            LineRenderer bare,
            Color color,
            string label,
            float thickness)
        {
            route = waypoints;
            restPoint = rest;
            freeEnd = end;
            tip = tipTransform;
            tipCollider = tipBox;
            line = body;
            barePart = bare;
            insulationColor = color;
            displayName = label;
            segmentThickness = thickness;
            dirty = true;
        }
    }
}
