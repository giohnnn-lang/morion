using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Damage tally (UI.DamageTally)")]
        [Tooltip("While she keeps hitting one creature (each hit within DmgTallyWindow of the last), a running total of the damage counts up beside it, pops on each hit, warms in colour as it grows, flashes when the creature falls, then fades.")]
        public bool DmgTallyEnabled = true;
        [Tooltip("Seconds between hits that still add to the same total; the total shows from this many hits on.")]
        public float DmgTallyWindow = 2f;
        public int DmgTallyMinHits = 2;
        [Tooltip("Seconds it holds after the last hit, then fades over this long (real time).")]
        public float DmgTallyHold = 1.1f;
        public float DmgTallyFade = 0.5f;
        [Tooltip("Text: format ({0} = the total), size, pop on each hit (scale), and how fast the number rolls up (share of the gap per second, at least this many points per second).")]
        public string DmgTallyFormat = "총 {0}";
        public int DmgTallyFontSize = 34;
        public float DmgTallyPop = 1.35f;
        public float DmgTallyRollRate = 12f;
        public float DmgTallyRollMin = 40f;
        [Tooltip("Placement: metres above the creature's top, then this offset on screen (reference pixels, right/up).")]
        public float DmgTallyHeight = 0.35f;
        public Vector2 DmgTallyOffset = new Vector2(80f, 6f);
        [Tooltip("Colour of a small total, of a total at DmgTallyHotAt and above, and of the flash when the creature falls.")]
        public Color DmgTallyColorLow = new Color(1f, 0.95f, 0.82f, 1f);
        public Color DmgTallyColorHigh = new Color(1f, 0.55f, 0.2f, 1f);
        public float DmgTallyHotAt = 300f;
        public Color DmgTallyKillColor = new Color(1f, 0.85f, 0.3f, 1f);
    }
}
