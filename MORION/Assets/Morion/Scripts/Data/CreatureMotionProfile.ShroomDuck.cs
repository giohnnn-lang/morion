using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Mushroom duck (MonsterAI.ShroomDuck): a hurt mushroom ducks under its cap, then pops back up")]
        [Tooltip("A mushroom hit down to ShroomDuckHpShare or less may duck: it squashes down under its cap, stays put a moment taking less damage, then pops up with a puff of spores.")]
        public bool ShroomDuckEnabled = true;
        [Tooltip("Species (MonsterData.Id, comma separated) that duck.")]
        public string ShroomDuckSpecies = "shroom";
        [Tooltip("Health share at or below which a hit can make it duck, the chance it does, and seconds before it can duck again.")]
        [Range(0.05f, 0.9f)] public float ShroomDuckHpShare = 0.4f;
        [Range(0f, 1f)] public float ShroomDuckChance = 0.55f;
        public float ShroomDuckCooldown = 9f;
        [Tooltip("Seconds going down, staying down, and popping back up.")]
        public float ShroomDuckDown = 0.14f;
        public float ShroomDuckHold = 2.2f;
        public float ShroomDuckUp = 0.45f;
        [Tooltip("Height while down (share of its own height) and how much wider the cap spreads.")]
        [Range(0.2f, 0.9f)] public float ShroomDuckHeight = 0.45f;
        public float ShroomDuckWiden = 0.28f;
        [Tooltip("A small shiver while it hides (share of size), and its overshoot as it pops up.")]
        public float ShroomDuckShiver = 0.025f;
        public float ShroomDuckPop = 0.22f;
        [Tooltip("Share of a hit's damage it takes while down under its cap.")]
        [Range(0.1f, 1f)] public float ShroomDuckDamageMul = 0.5f;
        [Tooltip("Word shown as it ducks, and the spore puff as it pops up.")]
        public string ShroomDuckText = "웅크림!";
        public int ShroomDuckPopSparks = 10;
        public Color ShroomDuckPopColor = new Color(0.86f, 0.78f, 0.95f, 1f);
    }
}
