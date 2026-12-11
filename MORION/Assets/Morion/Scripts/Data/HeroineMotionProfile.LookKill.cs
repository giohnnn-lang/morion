using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Look at the fallen (HeroineMotion.LookKill): her eyes stay on a monster she was watching as it falls")]
        public bool LookKillEnabled = true;
        [Tooltip("Seconds her gaze stays on it after it falls, before moving on to the next thing to look at.")]
        public float LookKillLinger = 0.9f;
    }
}
