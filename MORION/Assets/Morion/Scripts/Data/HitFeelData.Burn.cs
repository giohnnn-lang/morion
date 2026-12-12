using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Burn (Combat/Burning): a creature the fireball hits keeps burning for a while, losing a little HP on each tick")]
        public bool BurnEnabled = true;
        [Tooltip("How long it burns (s); another fireball hit lights it again for the full time.")]
        public float BurnSeconds = 3f;
        [Tooltip("One tick every this many seconds (the first one tick after the hit).")]
        public float BurnEvery = 0.5f;
        [Tooltip("Each tick takes this share of the hit that lit it, and never less than BurnMin. A burn never takes the last HP.")]
        [Range(0f, 1f)] public float BurnShare = 0.12f;
        public float BurnMin = 1f;
        [Tooltip("Small numbers over it on each tick, their colour and size against an ordinary number.")]
        public bool BurnNumbers = true;
        public Color BurnNumberColor = new Color(1f, 0.55f, 0.18f, 1f);
        [Range(0.2f, 1.5f)] public float BurnNumberSize = 0.7f;
        [Tooltip("Flames licking up from its body: colour, flames per second, size (m), life (s) and rise speed (m/s).")]
        public Color BurnColor = new Color(1f, 0.5f, 0.12f, 1f);
        public float BurnRate = 22f;
        public float BurnSize = 0.32f;
        public float BurnLife = 0.55f;
        public float BurnRise = 1.5f;
        [Tooltip("Embers popping off on each tick.")]
        public int BurnTickEmbers = 4;
    }
}
