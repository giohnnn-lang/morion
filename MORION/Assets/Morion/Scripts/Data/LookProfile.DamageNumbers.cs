using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Damage numbers: warm outlined numbers that pop, arc and fade; crits bigger and gold; her own hurt in coral")]
        public bool DmgSkinEnabled = true;
        public Color DmgColor = new Color(1f, 0.96f, 0.86f, 1f);
        public Color DmgCritColor = new Color(1f, 0.8f, 0.26f, 1f);
        public Color DmgHurtColor = new Color(1f, 0.48f, 0.42f, 1f);
        public Color DmgGuardColor = new Color(0.62f, 0.84f, 1f, 1f);
        [Tooltip("Outline drawn as four dark copies around the number; width in metres at size 1.")]
        public Color DmgOutline = new Color(0.22f, 0.11f, 0.05f, 0.9f);
        public float DmgOutlineWidth = 0.028f;
        [Tooltip("Size multiplier for normal hits, crits and the heroine's own hurt numbers.")]
        public float DmgSize = 1f;
        public float DmgCritSize = 1.5f;
        public float DmgHurtSize = 1.05f;
        [Tooltip("Seconds a number lives (normal / crit).")]
        public float DmgLife = 0.85f;
        public float DmgCritLife = 1.1f;
        [Tooltip("Start speed up (m/s), sideways spread (m/s) and gravity (m/s^2) of the arc.")]
        public float DmgRise = 3.2f;
        public float DmgSpread = 0.9f;
        public float DmgGravity = 7f;
        [Tooltip("Pop-in: start scale and how long it takes to settle (s). Crits use the larger pop and a small wobble (deg).")]
        public float DmgPop = 1.9f;
        public float DmgCritPop = 2.5f;
        public float DmgPopTime = 0.12f;
        public float DmgCritWobble = 9f;
        [Tooltip("Text after a crit number (the CRIT word itself is dropped when the skin is on).")]
        public string DmgCritSuffix = "!";
        [Tooltip("Show numbers above the heroine when she is hit, and the word shown when her shield takes the whole hit.")]
        public bool DmgShowHurt = true;
        public string DmgGuardText = "GUARD";
        [Tooltip("Numbers that land within this many seconds near the same spot stack upward by DmgStackStep (m) instead of overlapping.")]
        public float DmgStackSeconds = 0.18f;
        public float DmgStackStep = 0.32f;
        [Tooltip("Height above the heroine's feet where her hurt numbers start (m).")]
        public float DmgHurtHeight = 1.7f;
        [Tooltip("How many number objects are kept for reuse.")]
        public int DmgPool = 24;
    }
}
