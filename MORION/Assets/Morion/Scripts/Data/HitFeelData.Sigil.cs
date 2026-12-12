using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Skill sigil (SkillSigil): a glowing circle draws itself under her feet while a skill winds up, spins and tightens, then flares out as the skill goes off")]
        public bool SigilEnabled = true;
        [Tooltip("Sigil size (m): the skill's radius times this, kept between min and max.")]
        public float SigilRadiusMul = 0.45f;
        public float SigilRadiusMin = 0.9f;
        public float SigilRadiusMax = 1.9f;
        [Tooltip("While charging it tightens from start to end scale, spins this fast (deg/s) and brightens from this glow.")]
        public float SigilStartScale = 1.2f;
        public float SigilEndScale = 0.8f;
        public float SigilSpin = 160f;
        public float SigilGlowFrom = 0.3f;
        [Tooltip("On release it flares out to this scale and fades over this many real seconds, throwing a few sparks.")]
        public float SigilFlareScale = 1.4f;
        public float SigilFlareSeconds = 0.22f;
        public int SigilSparks = 8;
        [Tooltip("Rune marks around the ring, height above the ground (m), and HDR brightness of the skill colour.")]
        public int SigilTicks = 6;
        public float SigilHeight = 0.06f;
        public float SigilBrightness = 1.6f;
    }
}
