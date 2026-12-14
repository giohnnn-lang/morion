using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Burn-out (BurnOut): a creature that falls while still burning leaves embers and a thin curl of smoke where it lands")]
        public bool BurnOutEnabled = true;
        [Tooltip("How long smoke keeps rising from the spot (s); it thins out over this time.")]
        public float BurnOutSeconds = 2.6f;
        [Tooltip("Smoke wisps per second at first, how fast they rise (m/s), how long each lasts (s), its size (m), how much it wanders and its tint (alpha = strength).")]
        public float BurnOutSmokeRate = 8f;
        public float BurnOutSmokeRise = 0.55f;
        public float BurnOutSmokeLife = 1.6f;
        public float BurnOutSmokeSize = 0.26f;
        public float BurnOutSmokeWander = 0.25f;
        public Color BurnOutSmokeColor = new Color(0.55f, 0.52f, 0.5f, 0.3f);
        [Tooltip("Embers kicked up as it lands, then late embers as this share of the smoke's rate; how fast they rise (m/s), how long they glow (s), size (m), colour.")]
        public int BurnOutEmbers = 9;
        [Range(0f, 1f)] public float BurnOutLateEmberShare = 0.15f;
        public float BurnOutEmberRise = 1.1f;
        public float BurnOutEmberLife = 0.9f;
        public float BurnOutEmberSize = 0.045f;
        public Color BurnOutEmberColor = new Color(1f, 0.55f, 0.18f, 1f);
        [Tooltip("Falling into pond water instead, the fire dies in this many puffs of steam.")]
        public int BurnOutHissPuffs = 8;
    }
}
