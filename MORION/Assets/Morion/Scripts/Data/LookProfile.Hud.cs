using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("HUD: a warm status card (level badge, HP/MP/XP bars, gold and potions) instead of the stats text box")]
        public bool HudSkinEnabled = true;
        [Tooltip("Card position from the top-left corner and its size (canvas pixels).")]
        public Vector2 HudOffset = new Vector2(14f, -14f);
        public Vector2 HudSize = new Vector2(372f, 128f);
        public Color HudHp = new Color(0.93f, 0.42f, 0.38f, 1f);
        [Tooltip("HP colour below HudLowHp; the bar also pulses gently there.")]
        public Color HudHpLow = new Color(0.98f, 0.30f, 0.30f, 1f);
        [Range(0f, 1f)] public float HudLowHp = 0.3f;
        public Color HudMp = new Color(0.38f, 0.66f, 0.95f, 1f);
        public Color HudXp = new Color(0.98f, 0.80f, 0.36f, 1f);
        [Tooltip("Pale bar left behind when HP drops; it waits HudTrailDelay s, then slides down at HudTrailSpeed (fraction of the bar per s).")]
        public Color HudTrail = new Color(1f, 0.90f, 0.74f, 0.95f);
        public float HudTrailDelay = 0.4f;
        public float HudTrailSpeed = 0.7f;
        [Tooltip("Bar back fill.")]
        public Color HudBarBack = new Color(0.24f, 0.15f, 0.13f, 0.9f);
        [Tooltip("How fast bars follow their value (higher = snappier).")]
        public float HudFillSharpness = 12f;
        [Tooltip("Level badge fill and the pop scale when the level goes up.")]
        public Color HudBadge = new Color(0.98f, 0.82f, 0.48f, 1f);
        public float HudLevelPop = 1.35f;
        [Tooltip("Gold counts up/down to its new value over about this many seconds.")]
        public float HudGoldCountSeconds = 0.45f;
    }
}
