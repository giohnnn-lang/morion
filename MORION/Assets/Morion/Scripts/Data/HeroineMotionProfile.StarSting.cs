using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Star sting (PlayerController.StarSting): the star staff's dust lands hard enough to sting creatures close round her feet")]
        public bool StarStingEnabled = true;
        [Tooltip("Creatures within this distance (m) of her when the dust lands are stung, a gold ring this wide shows where.")]
        public float StarStingRadius = 2.2f;
        [Tooltip("Damage of the sting as a share of the skill's mana cost, and how hard it pushes them (knockback).")]
        public float StarStingPerMana = 0.6f;
        public float StarStingKnock = 1.5f;
        [Tooltip("Gold sparks on each creature stung.")]
        public int StarStingSparks = 6;
    }
}
