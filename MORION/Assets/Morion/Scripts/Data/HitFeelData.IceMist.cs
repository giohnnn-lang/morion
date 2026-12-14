using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Ice mist (IcePatch.IceMist): pale cold wisps rise off a frozen patch and creep out low along the ground")]
        public bool IceMistEnabled = true;
        [Tooltip("Wisps per second off a 2.5 m patch at full strength (a bigger patch breathes more, up to twice; a small one at least 0.3x).")]
        public float IceMistRate = 9f;
        [Tooltip("Wisps rise from anywhere out to this share of the patch's radius.")]
        [Range(0f, 1f)] public float IceMistReach = 0.9f;
        [Tooltip("How fast a wisp creeps outward (m/s) and lifts (m/s), how long it lasts (s) and how big it is (m).")]
        public float IceMistSpeed = 0.28f;
        public float IceMistRise = 0.06f;
        public float IceMistLife = 1.8f;
        public float IceMistSize = 0.32f;
        [Tooltip("The mist's tint and strength (alpha); a fifth of the patch's own tint is mixed in.")]
        public Color IceMistColor = new Color(0.82f, 0.93f, 1f, 0.16f);
    }
}
