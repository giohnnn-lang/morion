using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Firefly chase (MonsterBounce.FireflyChase): at night a calm creature follows a firefly with its face and hops at it")]
        public bool FireflyChaseEnabled = true;
        [Tooltip("Only this far into the night (0..1), and for a firefly within this far (m); it looks again every so often (s).")]
        [Range(0f, 1f)] public float FireflyChaseMinNight = 0.5f;
        public float FireflyChaseRadius = 2.6f;
        public float FireflyChaseLookEvery = 0.3f;
        [Tooltip("Following it: face turned toward it at most (deg), top tipped back to look up at it at most (deg), eased in at this rate (per s).")]
        public float FireflyChaseTurnDeg = 40f;
        public float FireflyChaseUpDeg = 10f;
        public float FireflyChaseEase = 3f;
        [Tooltip("The hop: when it drifts within this far (m, along the ground) and above its eyes (FlyPounceEyeHeight), it hops this high (m) over this long (s), stretching by this share, then waits (s, from-to).")]
        public float FireflyChaseHopReach = 1.1f;
        public float FireflyChaseHopHeight = 0.28f;
        public float FireflyChaseHopSeconds = 0.45f;
        public float FireflyChaseHopStretch = 0.18f;
        public Vector2 FireflyChaseHopWait = new Vector2(2f, 4.5f);
    }
}
