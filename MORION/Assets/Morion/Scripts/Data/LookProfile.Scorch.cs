using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Scorch marks (Systems/Footprints.Scorch): a fireball's burst leaves a sooty patch, a heavy slam a dusty dent")]
        public bool ScorchEnabled = true;
        [Tooltip("Patch size (m) for a fireball burst, and for a heavy creature's slam.")]
        public float ScorchFireSize = 1.5f;
        public float ScorchSlamSize = 2.3f;
        [Tooltip("Soot colour (alpha = darkness) of a fire scorch, and of a slam's dent.")]
        public Color ScorchFireColor = new Color(0.07f, 0.05f, 0.04f, 0.55f);
        public Color ScorchSlamColor = new Color(0.24f, 0.19f, 0.14f, 0.42f);
        [Tooltip("How long a mark stays, then fades out (s).")]
        public float ScorchStay = 6f;
        public float ScorchFade = 3f;
        [Tooltip("How far down (m) from the burst to look for the ground; a burst higher than this leaves no mark.")]
        public float ScorchReach = 3.5f;
        [Tooltip("Most marks at once (the oldest goes first).")]
        public int ScorchMax = 12;
    }
}
