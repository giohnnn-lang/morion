using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Stride proud (HeroineMotion.StrideProud): with the traveler's tunic's walking rhythm (PlayerController.Wayfarer) she walks tall, chest up and chin up")]
        public bool StrideProudEnabled = true;
        [Tooltip("How far her chest lifts back (deg) and her chin comes up (deg) at full rhythm.")]
        public float StrideProudChestDeg = 5f;
        public float StrideProudHeadDeg = 6f;
        [Tooltip("How fast the pose follows the rhythm (weight per second).")]
        public float StrideProudRate = 1.5f;
    }
}
