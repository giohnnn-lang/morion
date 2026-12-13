using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Knock bump (Combatant.Bump): a creature sent flying into another knocks it too")]
        [Tooltip("A creature sliding from a hard knockback that runs into another creature passes the blow on: the other is hit for a share of the damage and shoved along, and the slider loses most of its speed. It chains, but never straight back to the one that bumped it. Off in the automated runs (tests turn it on).")]
        public bool BumpEnabled = true;
        [Tooltip("Only sliding faster than this (m/s) bumps; how close (m) the other creature's centre must be.")]
        public float BumpMinSpeed = 4f;
        public float BumpRadius = 0.85f;
        [Tooltip("Share of the slider's last damage dealt to the one it hits (at least 1), share of the slider's speed passed on as knockback, and share of its own speed it keeps.")]
        [Range(0f, 2f)] public float BumpDamageShare = 0.35f;
        [Range(0f, 1.5f)] public float BumpKnockShare = 0.7f;
        [Range(0f, 1f)] public float BumpSelfKeep = 0.4f;
        [Tooltip("Look: sparks at the point of contact, their colour, and a small camera shake.")]
        public int BumpSparks = 8;
        public Color BumpColor = new Color(1f, 0.86f, 0.55f, 1f);
        public float BumpShake = 0.08f;
    }
}
