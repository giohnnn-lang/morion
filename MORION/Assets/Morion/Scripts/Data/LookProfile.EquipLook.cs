using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Gear on the heroine: worn items add pieces to her (her own model stays as it is)")]
        public bool EquipLookEnabled = true;
        [Tooltip("Head gear: a circlet around the head. Height above the head bone, ring radius and leaf size are fractions of the head's height (head bone to the top of her hair).")]
        public float CircletHeight = 0.6f;
        public float CircletRadius = 0.72f;
        [Tooltip("Largest head size (m) the circlet is fitted to; the measured one includes the hair puff and ponytail.")]
        public float CircletMaxHeadSize = 0.3f;
        [Tooltip("SD proportions for the hand-held gear models: sword size (about the grip), shield size, and the shield's height on her back (share of its scene height).")]
        public float SwordScaleMul = 0.68f;
        public float ShieldScaleMul = 0.5f;
        public float ShieldHeightMul = 0.68f;
        public float CircletTube = 0.045f;
        [Tooltip("Forward tilt of the circlet (degrees) and how many leaves (leafy circlets) or gems (others) sit on it.")]
        public float CircletTilt = -14f;
        public int CircletLeaves = 9;
        public float CircletLeafSize = 0.3f;
        [Tooltip("Accessory: a charm hanging at her hip on a short cord. Offset (right, up, forward), size and cord length are fractions of her height; it swings with her moves.")]
        public Vector3 CharmOffset = new Vector3(0.1f, -0.02f, 0.05f);
        public float CharmSize = 0.045f;
        public float CharmCord = 0.05f;
        [Tooltip("Swing spring of the charm (1/s) and its damping.")]
        public float CharmSpring = 14f;
        public float CharmDamping = 3.5f;
        [Tooltip("Worn sword and shield take on the item colour by this much (0 = painted look only).")]
        [Range(0f, 1f)] public float GearTintAmount = 0.35f;
        [Tooltip("Weapons from this rarity up (0 Common .. 5 Unique) shed a few glowing motes; how many.")]
        public int WeaponAuraMinRarity = 2;
        public int WeaponAuraMotes = 5;
        [Tooltip("Putting gear on: a rarity-coloured ring at her feet and sparkles at the new piece.")]
        public bool EquipBurst = true;
        public int EquipBurstSparkles = 10;
    }
}
