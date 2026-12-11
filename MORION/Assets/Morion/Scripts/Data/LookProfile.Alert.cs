using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Monster alert: a '!' pops over a monster the moment it notices her, a '?' when it loses her")]
        public bool AlertEnabled = true;
        public string AlertGlyph = "!";
        public string LostGlyph = "?";
        public Color AlertColor = new Color(1f, 0.52f, 0.32f, 1f);
        public Color LostColor = new Color(0.62f, 0.8f, 1f, 1f);
        public Color AlertOutline = new Color(0.35f, 0.12f, 0.05f, 0.9f);
        [Tooltip("Glyph size (px at 1080p), how far above the head (m), how long it stays (s).")]
        public int AlertSize = 46;
        public float AlertHeadroom = 0.75f;
        public float AlertSeconds = 0.95f;
        public float LostSeconds = 1.2f;
        [Tooltip("The pop: grows from small to AlertPop and springs back to 1; it rises this many px while it shows.")]
        public float AlertPop = 1.45f;
        public float AlertRise = 22f;
        [Tooltip("She counts as lost once she is this much farther than the monster's sight range (x sight), for this long (s).")]
        public float AlertLoseFactor = 1.25f;
        public float AlertLoseSeconds = 1.6f;
        [Tooltip("The same monster does not pop '!' again within this many seconds.")]
        public float AlertCooldown = 6f;
        [Tooltip("Monsters farther than this from the camera are not watched (m).")]
        public float AlertMaxDistance = 38f;
    }
}
