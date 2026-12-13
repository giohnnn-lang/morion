using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Shield parry (PlayerController.ShieldParry): with a shield on her arm the parry window opens a little wider")]
        public bool ShieldParryEnabled = true;
        [Tooltip("Extra parry window (s) for any shield.")]
        public float ShieldParryBase = 0.04f;
        [Tooltip("More per rarity step of the shield (Common 0, Fine 1, Rare 2, ...).")]
        public float ShieldParryPerRarity = 0.015f;
        [Tooltip("Never more than this much extra (s).")]
        public float ShieldParryMax = 0.1f;
        [Tooltip("Sparks from the shield's face when she raises it (0 = none).")]
        public int ShieldParrySparks = 6;
        public Color ShieldParryColor = new Color(1f, 0.9f, 0.62f, 1f);
    }
}
