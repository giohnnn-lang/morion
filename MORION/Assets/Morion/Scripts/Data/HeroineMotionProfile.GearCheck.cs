using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Gear check (HeroineMotion.GearCheck): putting on a new piece, she looks it over")]
        public bool GearCheckEnabled = true;
        [Tooltip("How fast she turns to look (s), when the look starts to let go (s from the start) and how long she takes to ease out (s).")]
        public float GearCheckIn = 0.2f;
        public float GearCheckHold = 0.8f;
        public float GearCheckOut = 0.4f;
        [Tooltip("A new weapon or shield: how far her head turns to that hand (deg), how far she looks down (deg) and how far her chest turns with her (deg).")]
        public float GearCheckTurnDeg = 24f;
        public float GearCheckDownDeg = 14f;
        public float GearCheckChestDeg = 7f;
        [Tooltip("Something for her head: how far her head tips side to side (deg) and how many times.")]
        public float GearCheckWaggleDeg = 7f;
        public int GearCheckWaggles = 2;
        [Tooltip("Anything else she wears: how far she turns one way and the other to see it (deg at the chest; her head turns half that).")]
        public float GearCheckSweepDeg = 12f;
        [Tooltip("Rarer pieces get a bigger look: this much more per rarity step, at most this much more in all.")]
        public float GearCheckRarityStep = 0.08f;
        public float GearCheckRarityMax = 0.4f;
    }
}
