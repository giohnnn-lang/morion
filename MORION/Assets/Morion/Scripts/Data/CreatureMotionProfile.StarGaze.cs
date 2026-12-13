using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Star gaze (MonsterBounce.StarGaze): stardust from her star staff rises and falls, and creatures close by watch it go up and come down")]
        public bool StarGazeEnabled = true;
        [Tooltip("Creatures within this distance (m) of her when the stardust goes up watch it.")]
        public float StarGazeRadius = 6f;
        [Tooltip("How far it tips its face up as the dust rises (deg), and how far it stretches tall (share) to see.")]
        public float StarGazeUpDeg = 20f;
        public float StarGazeStretch = 0.06f;
        [Tooltip("After the dust lands it dips forward this far (deg) following it to the ground, over StarGazeSettle seconds.")]
        public float StarGazeDownDeg = 8f;
        public float StarGazeSettle = 0.4f;
    }
}
