using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Spore cloud (MonsterAI.SporeCloud, SporeCloud): when she comes close, a mushroom may squat down and puff out a lingering cloud of spores around itself; while she stands in it she moves slower, and a moment after she steps out she is free again. It does no damage. Never in the automated runs")]
        public bool SporeCloudEnabled = true;
        [Tooltip("Species that do it (comma separated ids), how close she must be (m), chance per second while she is, seconds between puffs.")]
        public string SporeCloudSpecies = "shroom";
        public float SporeCloudRange = 3f;
        public float SporeCloudChance = 0.5f;
        public float SporeCloudCooldown = 7f;
        [Tooltip("Squat before the puff (s) and how deep (share of height); the pop of the cap as it puffs (s, share).")]
        public float SporeSquatSeconds = 0.45f;
        public float SporeSquat = 0.3f;
        public float SporePopSeconds = 0.25f;
        public float SporePop = 0.2f;
        [Tooltip("The cloud: radius (m), how long it hangs (s), how long it takes to fade at the end (s), its colour, puffs a second, puff size (m) and life (s).")]
        public float SporeCloudRadius = 2.4f;
        public float SporeCloudSeconds = 3.5f;
        public float SporeCloudFade = 0.8f;
        public Color SporeCloudColor = new Color(0.86f, 0.78f, 0.95f, 0.5f);
        public float SporeCloudRate = 40f;
        public float SporeCloudPuffSize = 0.55f;
        public float SporeCloudPuffLife = 1.4f;
        [Tooltip("Her speed while in it (share), how long the slow lingers after she leaves (s), the word shown when she is first caught.")]
        public float SporeSlowShare = 0.55f;
        public float SporeSlowLinger = 0.6f;
        public string SporeSlowText = "포자";
    }
}
