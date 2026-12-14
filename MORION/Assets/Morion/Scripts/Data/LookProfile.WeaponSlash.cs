using UnityEngine;

namespace Morion.Data
{
    // One weapon's look for the sweep slash (Combat/WeaponSlash): its colour and how its arc is shaped.
    [System.Serializable]
    public class WeaponSlashStyle
    {
        [Tooltip("ItemData.Id of the weapon this look is for.")]
        public string WeaponId;
        public Color Color = new Color(0.65f, 0.85f, 1f);
        [Tooltip("Share of the finisher's own colour this weapon tints (0 = finisher unchanged, 1 = all this colour).")]
        [Range(0f, 1f)] public float FinisherTint = 0.35f;
        [Tooltip("Multipliers on the arc: band width, swept angle, reach (outer radius), brightness and how long it lingers.")]
        public float WidthMul = 1f, SweepMul = 1f, OuterMul = 1f, BrightMul = 1f, LifeMul = 1f;
        [Tooltip("Glints that twinkle along the arc after the swing, and their colour.")]
        public int Glints;
        public Color GlintColor = Color.white;
        [Tooltip("Its hits (HitImpact): spark count multiplier, extra points on the impact star, and star size multiplier.")]
        public float ImpactSprayMul = 1f;
        public int ImpactPointsAdd;
        public float ImpactStarMul = 1f;
        [Tooltip("Finisher echo (PlayerController.Echo): a share of the 3rd swing's damage that strikes again where it landed, a beat later (0 = none), and its size against LookProfile.EchoRadius.")]
        public float FinisherEcho;
        public float FinisherEchoSize = 1f;

        public WeaponSlashStyle() { }
        public WeaponSlashStyle(string id, Color c, float width, float sweep, float outer, float bright, float life, int glints, Color glint)
        {
            WeaponId = id; Color = c; WidthMul = width; SweepMul = sweep; OuterMul = outer; BrightMul = bright; LifeMul = life;
            Glints = glints; GlintColor = glint;
        }
    }

    public partial class LookProfile
    {
        [Header("Weapon slash looks (Combat/WeaponSlash): each weapon swings its own arc; rarity and enhancement add sparkle")]
        public bool WeaponSlashEnabled = true;
        public WeaponSlashStyle[] WeaponSlashes =
        {
            // a light wooden practice sword: a short, soft, warm arc
            new WeaponSlashStyle("novice_sword", new Color(1f, 0.76f, 0.48f), 0.8f, 0.9f, 0.92f, 0.9f, 1f, 0, Color.white) { ImpactSprayMul = 0.85f, ImpactStarMul = 0.92f },
            // a tempered steel longsword: a long, wide, cold-white arc that reaches further
            new WeaponSlashStyle("iron_longsword", new Color(0.52f, 0.76f, 1f), 1.12f, 1.05f, 1.15f, 1.15f, 1f, 0, Color.white) { ImpactSprayMul = 1.3f, ImpactStarMul = 1.1f, FinisherEcho = 0.3f, FinisherEchoSize = 0.9f },
            // the moonlit blade: a pale blue arc that lingers, with silver glints left behind it
            new WeaponSlashStyle("moonlit_blade", new Color(0.58f, 0.76f, 1f), 1f, 1.1f, 1.05f, 1.3f, 1.25f, 6, new Color(0.85f, 0.93f, 1f)) { ImpactSprayMul = 1.1f, ImpactPointsAdd = 2, ImpactStarMul = 1.05f, FinisherEcho = 0.35f, FinisherEchoSize = 1.05f },
            // the star staff: a broad golden sweep, shorter in angle, scattering little star sparks
            new WeaponSlashStyle("star_staff", new Color(1f, 0.88f, 0.45f), 1.3f, 0.85f, 0.95f, 1.2f, 1.1f, 8, new Color(1f, 0.95f, 0.6f)) { ImpactSprayMul = 0.8f, ImpactPointsAdd = 2, ImpactStarMul = 1.2f, FinisherEcho = 0.45f, FinisherEchoSize = 1.25f },
        };
        [Tooltip("Extra glints by rarity (Common, Fine, Rare, Epic, Legendary, Unique), added to the weapon's own.")]
        public int[] RarityGlints = { 0, 0, 1, 3, 5, 7 };
        [Tooltip("Each enhancement level (+1..+10) brightens the arc by this share; from EnhanceGlintFrom up it adds EnhanceGlints.")]
        public float EnhanceBrightPerLevel = 0.04f;
        public int EnhanceGlintFrom = 7;
        public int EnhanceGlints = 3;
        [Tooltip("Glint colour for a weapon that has no look of its own, and for the rarity/enhancement glints.")]
        public Color DefaultGlintColor = new Color(1f, 0.97f, 0.85f);
    }
}
