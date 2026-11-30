using System.Collections.Generic;
using AMI.Scoring;
using UnityEngine;

namespace AMI.Targets
{
    /// <summary>
    /// Attach to the Target object. Holds the scoring zones and turns a mouse ray
    /// into an impact point, a distance from center, and a score.
    /// </summary>
    public class CircleTarget : MonoBehaviour
    {
        [SerializeField]
        private List<TargetZone> zones = new List<TargetZone>
        {
            new TargetZone("Bullseye", 0.2f, 10),
            new TargetZone("Inner",    0.4f, 8),
            new TargetZone("Middle",   0.6f, 6),
            new TargetZone("Outer",    0.8f, 4),
            new TargetZone("Edge",     1.0f, 2)
        };

        public IReadOnlyList<TargetZone> Zones => zones;
        public Vector3 Center => transform.position;
        public Vector3 Normal => transform.forward;

        public float Radius
        {
            get
            {
                float max = 0f;
                for (int i = 0; i < zones.Count; i++)
                {
                    if (zones[i].outerRadius > max) max = zones[i].outerRadius;
                }
                return max;
            }
        }

        private void Awake()
        {
            zones.Sort((a, b) => a.outerRadius.CompareTo(b.outerRadius));
        }

        /// <summary>Finds where a ray crosses the target plane. False if it never does.</summary>
        public bool TryGetImpactPoint(Ray ray, out Vector3 impactPoint)
        {
            Plane plane = new Plane(Normal, Center);
            if (plane.Raycast(ray, out float enter))
            {
                impactPoint = ray.GetPoint(enter);
                return true;
            }

            impactPoint = default;
            return false;
        }

        public float GetDistanceFromCenter(Vector3 worldPoint)
        {
            return Vector3.ProjectOnPlane(worldPoint - Center, Normal).magnitude;
        }

        public ScoreResult Evaluate(Vector3 worldPoint)
        {
            return ScoreCalculator.Evaluate(GetDistanceFromCenter(worldPoint), zones);
        }

        // Green rings in the Scene view when the Target is selected: they should overlap the colored rings.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < zones.Count; i++)
            {
                DrawCircle(zones[i].outerRadius);
            }
        }

        private void DrawCircle(float radius)
        {
            const int segments = 48;
            Vector3 previous = transform.TransformPoint(new Vector3(radius, 0f, 0f));
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 next = transform.TransformPoint(
                    new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}