using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Knockback slide (Combatant)")]
        [Tooltip("How fast a knockback slide slows down (1/s). Frame-rate independent; 8 matches the old per-frame fade at 60 fps.")]
        public float KnockDecay = 8f;
        [Tooltip("Below this speed (m/s) the slide stops.")]
        public float KnockStopSpeed = 0.1f;

        [Header("Skid dust while a hit slides someone along the ground")]
        public bool KnockDustEnabled = true;
        [Tooltip("Dust only while the slide is faster than this (m/s), so small nudges stay clean.")]
        public float KnockDustMinSpeed = 2.5f;
        [Tooltip("Seconds between puffs during a slide, and puff size (particles) at the slide's top speed.")]
        public float KnockDustInterval = 0.06f;
        public int KnockDustCount = 3;
        public Color KnockDustColor = new Color(0.78f, 0.70f, 0.55f, 1f);
    }
}
