using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Dawn lance (DawnLance): as the ultimate's bloom reaches each foe, a lance of light strikes down onto it from the sky and a flower of light opens on the ground beneath it")]
        public bool LanceEnabled = true;
        [Tooltip("Lance height (m), outer width and bright core width (m).")]
        public float LanceHeight = 7f;
        public float LanceWidth = 0.42f;
        public float LanceCore = 0.14f;
        [Tooltip("Timing (game s): the lance falls in this time, then flashes and thins away over the linger; the flower opens over the bloom time, then fades.")]
        public float LanceStrike = 0.05f;
        public float LanceLinger = 0.3f;
        public float LanceBloom = 0.2f;
        public float LanceBloomFade = 0.35f;
        [Tooltip("Flash width on landing (x width), brightness, impact light intensity.")]
        public float LanceFlash = 1.4f;
        public float LanceBrightness = 1.8f;
        public float LanceLight = 3f;
        [Tooltip("Ground flower: petals, petal length and width (m), turn while it opens (degrees).")]
        public int LancePetals = 6;
        public float LancePetalLength = 1.1f;
        public float LancePetalWidth = 0.38f;
        public float LanceTurn = 25f;
    }
}
