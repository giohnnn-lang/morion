using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Volley pin (MonsterAI.VolleyPin): several arrows of one multi-shot in quick order pin a creature in place")]
        public bool VolleyPinEnabled = true;
        [Tooltip("Arrows it must take within VolleyPinWindow to be pinned.")]
        public int VolleyPinHits = 3;
        [Tooltip("Seconds from the first arrow in which the rest must land.")]
        public float VolleyPinWindow = 0.6f;
        [Tooltip("How long it stays pinned (s): no moving, no biting.")]
        public float VolleyPinSeconds = 0.9f;
        [Tooltip("It rears back (deg), pushed back along the arrows (m), squashes (share), and trembles side to side (m, Hz); all ease out over the pin.")]
        public float VolleyPinTilt = 14f;
        public float VolleyPinPush = 0.12f;
        public float VolleyPinSquash = 0.1f;
        public float VolleyPinShake = 0.05f;
        public float VolleyPinShakeHz = 18f;
        [Tooltip("Ring at its feet when pinned (radius m, 0 = none) and its colour.")]
        public float VolleyPinRing = 1f;
        public Color VolleyPinColor = new Color(0.7f, 0.95f, 1f, 1f);
        [Tooltip("The first blow on a pinned creature is a counter (CounterMul, crit, '반격!'), like on a dizzy one.")]
        public bool VolleyPinCounter = true;
    }
}
