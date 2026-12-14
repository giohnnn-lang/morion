using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Copy stretch (MonsterBounce.CopyStretch): when the heroine stretches, calm creatures near her stretch along")]
        public bool CopyStretchEnabled = true;
        [Tooltip("How near her (m) a creature must be, and the chance each one joins in.")]
        public float CopyStretchRadius = 8f;
        [Range(0f, 1f)] public float CopyStretchChance = 0.75f;
        [Tooltip("A beat after her (s), plus up to this much more (s) by the creature, so they join in one after another.")]
        public float CopyStretchDelay = 0.4f;
        public float CopyStretchLag = 0.9f;
        [Tooltip("How long its stretch lasts (s); it follows the same rise, hold, let-go and settle as hers.")]
        public float CopyStretchSeconds = 2.4f;
        [Tooltip("The stretch: taller by this share (thinner to keep its volume), lifted (m), top tipped back (deg); while it holds, a small trembling roll (deg) at this rate (per s). Letting go squashes it by the curve's dip.")]
        public float CopyStretchTall = 0.22f;
        public float CopyStretchLift = 0.05f;
        public float CopyStretchBackDeg = 12f;
        public float CopyStretchShakeDeg = 2.5f;
        public float CopyStretchShakeHz = 9f;
    }
}
