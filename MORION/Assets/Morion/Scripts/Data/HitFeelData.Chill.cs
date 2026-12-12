using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Chill (MonsterAI.Chill, MonsterBounce.Chill): a creature slowed by the ice nova looks frozen through while it lasts")]
        public bool ChillEnabled = true;
        [Tooltip("The look fades out over the last this many seconds of the slow.")]
        public float ChillFadeOut = 0.5f;
        [Tooltip("Its rim light turns this icy colour, at this strength (MonsterRim).")]
        public Color ChillRimColor = new Color(0.55f, 0.85f, 1.00f, 1f);
        public float ChillRimStrength = 1.1f;
        [Tooltip("It shivers: speed (Hz), side shake (local units) and roll (deg).")]
        public float ChillShiverHz = 13f;
        public float ChillShiverAmp = 0.025f;
        public float ChillShiverDeg = 3f;
        [Tooltip("It hunches against the cold: this share lower and a little wider.")]
        [Range(0f, 0.3f)] public float ChillHunch = 0.07f;
        [Tooltip("Frost glints drifting down around it: per second, size (m), life (s) and colour.")]
        public float ChillFrostRate = 10f;
        public float ChillFrostSize = 0.11f;
        public float ChillFrostLife = 0.9f;
        public Color ChillFrostColor = new Color(0.80f, 0.95f, 1.00f, 1f);
    }
}
