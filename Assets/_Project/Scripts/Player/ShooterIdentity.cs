using UnityEngine;

namespace AMI.Players
{
    /// <summary>Placeholder identity of the shooter. Attach to Shooter_Placeholder.</summary>
    public class ShooterIdentity : MonoBehaviour
    {
        [SerializeField] private string shooterId = "SHOOTER-001";
        [SerializeField] private string displayName = "Placeholder Shooter";

        public string ShooterId => string.IsNullOrWhiteSpace(shooterId) ? "SHOOTER-001" : shooterId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? "Placeholder Shooter" : displayName;
    }
}