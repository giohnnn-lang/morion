using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Guardian ward (PlayerController.GuardianWard): a parry with the guardian shield lights its crest and wards her for a moment")]
        public bool GuardianWardEnabled = true;
        [Tooltip("ItemData.Id of shields that bear the village guard's crest.")]
        public string[] GuardianWardItems = { "guardian_shield" };
        [Tooltip("How long the ward lasts (s) after a parry, and how much longer after a just parry (x).")]
        public float GuardianWardSeconds = 2.5f;
        public float GuardianWardJustMul = 1.5f;
        [Tooltip("Share of each blow the ward takes off while it lasts.")]
        [Range(0f, 1f)] public float GuardianWardShare = 0.35f;
        [Tooltip("The ring and burst as the crest lights, the shimmer round her while it lasts (every s, sparks), sparks when it softens a blow, and their colour.")]
        public float GuardianWardRing = 1.1f;
        public int GuardianWardBurst = 12;
        public float GuardianWardShimmerEvery = 0.18f;
        public int GuardianWardShimmer = 2;
        public int GuardianWardHitSparks = 8;
        public Color GuardianWardColor = new Color(0.45f, 0.75f, 0.98f, 1f);
    }
}
