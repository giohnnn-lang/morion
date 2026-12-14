using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Heal glow (HudPanel.HealGlow): HP she gets back lights up as a soft green band on the HP bar, and the bar glows")]
        public bool HealGlowEnabled = true;
        [Tooltip("Only a rise of at least this share of her max HP in one step shows (0..1), so slow trickles stay quiet.")]
        [Range(0f, 1f)] public float HealGlowMinGain = 0.01f;
        [Tooltip("How long the band and glow last (s), the share of that time they hold at full before fading (0..1), and the time (s) within which a second heal joins the first band.")]
        public float HealGlowSeconds = 1f;
        [Range(0.05f, 0.95f)] public float HealGlowHold = 0.45f;
        public float HealGlowJoin = 0.5f;
        [Tooltip("The band over the healed part of the bar, the glow round the bar and how far it reaches past the bar's edge (px).")]
        public Color HealBandColor = new Color(0.66f, 1f, 0.62f, 0.85f);
        public Color HealGlowColor = new Color(0.62f, 1f, 0.58f, 0.5f);
        public float HealGlowPad = 3f;
        [Tooltip("How far the HP fill brightens toward white at the start of the glow (0..1).")]
        [Range(0f, 1f)] public float HealGlowBrighten = 0.3f;
    }
}
