using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ultimate gauge (UltimateGauge): a round gauge beside the skill hotbar that fills clockwise as she fights, pops and glows when full")]
        public bool UltHudEnabled = true;
        [Tooltip("Size (px) and where it sits from the hotbar's right end (px, x right / y up from the hotbar's middle).")]
        public float UltHudSize = 66f;
        public Vector2 UltHudOffset = new Vector2(48f, 4f);
        [Tooltip("How fast the shown fill catches up when the gauge rises (per s; a cast drains it at once).")]
        public float UltHudRise = 6f;
        [Tooltip("Colours: the fill while charging, the fill when full, the glow around it when full.")]
        public Color UltHudFill = new Color(0.98f, 0.72f, 0.38f, 1f);
        public Color UltHudFullFill = new Color(1f, 0.9f, 0.62f, 1f);
        public Color UltHudGlow = new Color(1f, 0.9f, 0.6f, 0.85f);
        [Tooltip("When full: pops to this scale, then breathes by this much at this rate (Hz).")]
        public float UltHudPop = 1.25f;
        public float UltHudPulse = 0.06f;
        public float UltHudPulseHz = 1.4f;
        [Tooltip("Key letter in the middle and the small caption under the gauge.")]
        public string UltHudKey = "V";
        public string UltHudCaption = "필살기";
    }
}
