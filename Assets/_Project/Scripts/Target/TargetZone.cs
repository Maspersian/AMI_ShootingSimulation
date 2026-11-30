using System;

namespace AMI.Targets
{
    /// <summary>One scoring ring. Radius is measured from the target center in meters.</summary>
    [Serializable]
    public struct TargetZone
    {
        public string name;
        public float outerRadius;
        public int points;

        public TargetZone(string name, float outerRadius, int points)
        {
            this.name = name;
            this.outerRadius = outerRadius;
            this.points = points;
        }
    }
}