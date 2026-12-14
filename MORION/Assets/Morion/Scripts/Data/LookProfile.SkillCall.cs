using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Skill call (UI SkillCall): the name of the skill she casts sweeps in beside her on a brush-stroke band")]
        public bool SkillCallEnabled = true;
        [Tooltip("Also call the ultimate's name the moment its gather starts (bigger, gold), and the name to call.")]
        public bool SkillCallUltimate = true;
        public string SkillCallUltName = "새벽의 개화";
        [Tooltip("Where it sits: px from her head on screen (1080p), right and up.")]
        public Vector2 SkillCallOffset = new Vector2(70f, 60f);
        [Tooltip("Text size for a skill and for the ultimate, and how much the band reaches past the text on each side (px).")]
        public int SkillCallFontSize = 34;
        public int SkillCallUltFontSize = 46;
        public float SkillCallPadX = 26f;
        public float SkillCallPadY = 8f;
        [Tooltip("How far the band leans (px of slant over its height) and how ragged its ends are (px), like a brush stroke.")]
        public float SkillCallSlant = 18f;
        public float SkillCallRagged = 7f;
        [Tooltip("Timing (real s): the band wipes in, the call holds, then slides off and fades; how far the text slides in and out (px).")]
        public float SkillCallIn = 0.14f;
        public float SkillCallHold = 0.7f;
        public float SkillCallOut = 0.3f;
        public float SkillCallSlide = 40f;
        [Tooltip("The band takes the skill's own colour darkened by this share; the ultimate's band colour; the text and its outline.")]
        [Range(0f, 1f)] public float SkillCallDarken = 0.45f;
        public Color SkillCallUltBand = new Color(0.78f, 0.52f, 0.12f, 0.92f);
        [Range(0f, 1f)] public float SkillCallBandAlpha = 0.88f;
        public Color SkillCallText = new Color(1f, 0.99f, 0.95f, 1f);
        public Color SkillCallUltText = new Color(1f, 0.95f, 0.7f, 1f);
        public Color SkillCallOutline = new Color(0.12f, 0.08f, 0.06f, 0.85f);
    }
}
