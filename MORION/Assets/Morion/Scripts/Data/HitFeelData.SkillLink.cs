using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Skill link (SkillCaster.Link, SkillLinkFx): casting a different skill soon after the last one links them; each link adds a little to the skill's damage (up to a cap), and as it lands two rings in the two skills' colours spin open around her with the link count over her head. The same skill twice, or a pause longer than the window, starts over")]
        public bool SkillLinkEnabled = true;
        [Tooltip("Seconds after a cast within which the next (different) skill links, damage added per link (share), most links counted.")]
        public float SkillLinkWindow = 3.5f;
        public float SkillLinkStep = 0.1f;
        public int SkillLinkMax = 4;
        [Tooltip("Word shown with the count (\"연계 x2\"), ring height above her feet (m), widest ring (m), how long the rings last (s), spin (deg/s), sparks.")]
        public string SkillLinkText = "연계";
        public float SkillLinkHeight = 1.0f;
        public float SkillLinkRadius = 1.6f;
        public float SkillLinkSeconds = 0.5f;
        public float SkillLinkSpin = 540f;
        public int SkillLinkSparks = 10;
        [Tooltip("Ring width (m) and how much wider and brighter each further link makes them (share per link).")]
        public float SkillLinkWidth = 0.09f;
        public float SkillLinkGrow = 0.15f;
    }
}
