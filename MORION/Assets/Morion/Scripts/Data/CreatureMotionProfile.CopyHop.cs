using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Copy hop (MonsterBounce.CopyHop): when the heroine jumps, calm creatures near her hop along")]
        public bool CopyHopEnabled = true;
        [Tooltip("How near her (m) a creature must be, and the chance each one joins in.")]
        public float CopyHopRadius = 7f;
        [Range(0f, 1f)] public float CopyHopChance = 0.6f;
        [Tooltip("A beat after her (s), plus up to this much more (s) by the creature, so they go one after another.")]
        public float CopyHopDelay = 0.15f;
        public float CopyHopLag = 0.5f;
        [Tooltip("The hop: crouch first for this share of it, then up this high (m) and land; it lasts this long (s). Squashed by this share in the crouch and on landing, stretched by this share in the air.")]
        [Range(0.05f, 0.5f)] public float CopyHopCrouchShare = 0.2f;
        public float CopyHopHeight = 0.35f;
        public float CopyHopSeconds = 0.6f;
        public float CopyHopSquash = 0.2f;
        public float CopyHopStretch = 0.2f;
    }
}
