using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Charge wary (MonsterAI.ChargeWary): when she holds a full charged slash, a creature close by braces and gives ground, until its nerve breaks. Never the boss")]
        public bool WaryEnabled = true;
        [Tooltip("How close to her (m) a creature has to be to turn wary.")]
        public float WaryRadius = 4.5f;
        [Tooltip("Where it stops backing off (m from her): just past the charged slash's reach.")]
        public float WaryKeepDistance = 3.8f;
        [Tooltip("How fast it backs off, as a share of its move speed.")]
        public float WaryBackSpeedShare = 0.45f;
        [Tooltip("How long it holds its nerve (s) before it rushes in anyway.")]
        public float WaryMaxSeconds = 1.8f;
        [Tooltip("How quickly it settles into the brace (s).")]
        public float WaryOnsetSeconds = 0.2f;
        [Tooltip("Brace: crouch (share of height), sink (m), lean back (deg); bobbing on its feet: rate (Hz) and height (m).")]
        public float WaryCrouch = 0.12f;
        public float WarySink = 0.03f;
        public float WaryLeanDeg = 9f;
        public float WaryBobHz = 3.2f;
        public float WaryBobHeight = 0.04f;
    }
}
