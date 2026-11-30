using System.Globalization;
using System.Text;
using AMI.Targets;
using UnityEngine;

namespace AMI.Core
{
    /// <summary>Describes the shooting scenario and target for the history, database and report.</summary>
    public class ScenarioInfo : MonoBehaviour
    {
        [SerializeField] private string scenarioName = "Standard Precision Shoot";
        [SerializeField, TextArea(2, 4)]
        private string description =
            "One shooter fires at one circular target. Maximum 10 shots within 60 seconds.";
        [SerializeField] private CircleTarget target;
        [SerializeField] private Transform muzzle;

        public string ScenarioName => string.IsNullOrWhiteSpace(scenarioName) ? "Unnamed scenario" : scenarioName;
        public string Description => description ?? string.Empty;

        public float TargetDistanceMeters =>
            (target != null && muzzle != null) ? Vector3.Distance(muzzle.position, target.Center) : 0f;

        /// <summary>Example: "Circular target, radius 1.00 m; zones: Bullseye &lt;= 0.20 m = 10 pts; ...; outside = 0 pts".</summary>
        public string BuildTargetDescription()
        {
            if (target == null) return "Circular target (not configured)";

            StringBuilder sb = new StringBuilder();
            sb.Append("Circular target, radius ").Append(Format(target.Radius)).Append(" m; zones: ");
            var zones = target.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                sb.Append(zones[i].name).Append(" <= ").Append(Format(zones[i].outerRadius))
                  .Append(" m = ").Append(zones[i].points).Append(" pts");
            }
            sb.Append("; outside = 0 pts");
            return sb.ToString();
        }

        private static string Format(float value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}