using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Ember sting (MonsterBounce.EmberSting): struck by her heated iron blade, a creature yelps up off its feet and shakes the sting off")]
        public bool EmberStingEnabled = true;
        [Tooltip("How long the sting lasts (s), how high it yelps up (m) and how far it rolls side to side as it shakes (deg).")]
        public float EmberStingSeconds = 0.45f;
        public float EmberStingHop = 0.1f;
        public float EmberStingShakeDeg = 14f;
        [Tooltip("How many times it shakes side to side, and how much it scrunches down (share) as it does.")]
        public float EmberStingShakes = 4f;
        public float EmberStingScrunch = 0.12f;
        [Tooltip("At the lowest heat the sting is this share of its full size; at full heat it is full size.")]
        public float EmberStingLowShare = 0.45f;
    }
}
