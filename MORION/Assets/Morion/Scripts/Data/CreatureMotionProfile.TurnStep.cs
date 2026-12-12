using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Turn step (MonsterBounce.TurnStep): turning on the spot, it hops round instead of sliding")]
        public bool TurnStepEnabled = true;
        [Tooltip("Turning faster than this (deg/s) while nearly still counts as turning on the spot.")]
        public float TurnStepMinDegS = 30f;
        [Tooltip("Moving slower than this (m/s) counts as still.")]
        public float TurnStepMaxSpeed = 0.3f;
        [Tooltip("Degrees turned per hop.")]
        public float TurnStepDegPerHop = 45f;
        [Tooltip("Hop size while stepping round, as gait energy (0..1; a walk is about 0.75).")]
        [Range(0f, 1f)] public float TurnStepEnergy = 0.45f;
    }
}
