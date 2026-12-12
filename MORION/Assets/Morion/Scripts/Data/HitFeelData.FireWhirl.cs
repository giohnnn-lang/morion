using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Fire whirl (Combat/FireWhirl): the whirlwind catching a burning creature turns into a whirl of fire and sets every creature it caught alight")]
        public bool FireWhirlEnabled = true;
        [Tooltip("Each creature caught burns as if hit for this share of the hottest burning one's hit (at least 1).")]
        public float FireWhirlShare = 1f;
        [Tooltip("Colour of the whirl's ribbons when it catches fire.")]
        public Color FireWhirlColor = new Color(1.00f, 0.48f, 0.12f, 1f);
        public string FireWhirlText = "불꽃 회오리";
        [Tooltip("Look: flame sparks round her and on each one caught, light, camera shake.")]
        public int FireWhirlSparks = 30;
        public int FireWhirlCatchSparks = 8;
        public float FireWhirlLight = 5f;
        public float FireWhirlShake = 0.12f;
    }
}
