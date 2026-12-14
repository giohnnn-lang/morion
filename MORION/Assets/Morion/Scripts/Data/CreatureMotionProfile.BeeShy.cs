using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Bee shy (MonsterBounce.BeeShy): a bee startled off a flower right by a creature makes it shy away and shake")]
        public bool BeeShyEnabled = true;
        [Tooltip("How near the startled bee must be (m), and how long the whole shy lasts (s).")]
        public float BeeShyRadius = 3.5f;
        public float BeeShySeconds = 1.1f;
        [Tooltip("Shying away: a quick step back from the bee (m), leaning away (deg), ducked down by this share.")]
        public float BeeShyStep = 0.18f;
        public float BeeShyLeanDeg = 14f;
        public float BeeShyDuck = 0.12f;
        [Tooltip("Then a fast shake to be rid of the buzz: side to side (deg) at this rate (Hz).")]
        public float BeeShyShakeDeg = 9f;
        public float BeeShyShakeHz = 9f;
    }
}
