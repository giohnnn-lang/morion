using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Holy pillar (LightPillar): a healing skill drops a column of light onto her from above; it lands bright and narrow, swells, then thins and fades, while motes of light spiral up inside it")]
        public bool PillarEnabled = true;
        [Tooltip("Column height (m), outer and inner-core radius (m), sides of the column.")]
        public float PillarHeight = 6f;
        public float PillarRadius = 0.8f;
        public float PillarCore = 0.28f;
        public int PillarSides = 20;
        [Tooltip("Timing (game s): it drops from the sky, holds, then fades. While dropping it is narrow (this share of the radius).")]
        public float PillarDrop = 0.14f;
        public float PillarHold = 0.3f;
        public float PillarFade = 0.5f;
        public float PillarDropShare = 0.35f;
        [Tooltip("Brightness; motes of light spiral up (count, seconds between).")]
        public float PillarBrightness = 1.2f;
        public int PillarMotes = 14;
        public float PillarMoteEvery = 0.04f;
    }
}
