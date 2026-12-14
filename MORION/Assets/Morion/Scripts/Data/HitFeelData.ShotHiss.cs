using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Shot hiss (SkillCaster.ShotHiss): in the rain a fireball or a burning arrow hisses little puffs of steam behind it as it flies")]
        public bool ShotHissEnabled = true;
        [Tooltip("Rain below this wetness (0..1) leaves the shot alone; from there it hisses, more often the wetter it is.")]
        [Range(0f, 1f)] public float ShotHissMinWet = 0.25f;
        [Tooltip("Time between puffs in the heaviest rain (s); in the lightest rain that still counts, twice as long.")]
        public float ShotHissEvery = 0.07f;
        [Tooltip("Steam bits in each puff, how wide it spreads, and how far behind the shot it is left (m).")]
        public int ShotHissPuffs = 2;
        public float ShotHissSpread = 0.3f;
        public float ShotHissBack = 0.3f;
    }
}
