using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Walk / run switching")]
        public bool GaitEnabled = true;
        [Tooltip("Speed (x move speed) to start running / to drop back to walking. The gap stops flicker near the edge. Animator thresholds are 0.1 and 1.4.")]
        public float RunEnterSpeed01 = 1.48f;
        public float RunExitSpeed01 = 1.32f;
        [Tooltip("Speed (x move speed) to start / stop walking.")]
        public float MoveEnterSpeed01 = 0.14f;
        public float MoveExitSpeed01 = 0.07f;
        [Tooltip("Walk<->run cross-fade keeps the stride phase so the feet do not pop.")]
        public bool PhaseMatchEnabled = true;
        [Tooltip("Cross-fade time for a phase-matched walk<->run switch (s).")]
        public float GaitBlendTime = 0.18f;
        [Tooltip("Phase shift (0..1 of a cycle) added when going walk->run / run->walk, if the two clips start on different feet.")]
        public float RunPhaseOffset = 0f;
        public float WalkPhaseOffset = 0f;

        [Header("Upper body lean on speed changes and turns")]
        public bool GaitLeanEnabled = true;
        [Tooltip("Upper spine pitch per m/s^2 of forward acceleration (deg). Speeding up leans forward, stopping leans back, then settles.")]
        public float AccelLeanDegPerMS2 = 0.8f;
        public float AccelLeanMaxForward = 7f;
        public float AccelLeanMaxBack = 5f;
        public float AccelLeanHz = 2.2f;
        [Range(0f, 1f)] public float AccelLeanDamping = 0.5f;
        [Tooltip("Acceleration for the lean is measured from position samples this far apart (s), so tiny collider jitter at high frame rates does not read as big accelerations.")]
        public float AccelLeanSampleInterval = 1f / 30f;
        [Tooltip("Accelerations below this (m/s^2) count as none, so standing still or cruising does not wobble the spine.")]
        public float AccelLeanDeadZone = 0.6f;
        [Tooltip("Smoothing of the measured acceleration before it drives the lean (1/s).")]
        public float AccelLeanSmoothing = 12f;
        [Tooltip("Upper body twists into a turn: deg per deg/s of turn rate, and its limit.")]
        public float TurnTwistPerDegS = 0.035f;
        public float TurnTwistMax = 10f;
        public float TurnTwistSmoothing = 8f;
    }
}
