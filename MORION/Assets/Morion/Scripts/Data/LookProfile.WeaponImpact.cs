using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Weapon hit sparks (HitImpact.Weapon): hits right after her swing take her weapon's spark colour, count and star")]
        public bool ImpactWeaponEnabled = true;
        [Tooltip("Share of the weapon's colour mixed into the sparks (normal/crit hits, and killing blows).")]
        [Range(0f, 1f)] public float ImpactWeaponTint = 0.55f;
        [Range(0f, 1f)] public float ImpactWeaponKillTint = 0.3f;
        [Tooltip("A hit counts as her weapon's when it lands this soon after her swing (s).")]
        public float ImpactWeaponWindow = 0.35f;
    }
}
