using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Star staff (PlayerController.StarStaff): casting with the star staff throws up stardust that falls back as mana")]
        public bool StarStaffEnabled = true;
        [Tooltip("ItemData.Id of weapons set with star shards.")]
        public string[] StarStaffItems = { "star_staff" };
        [Tooltip("Share of each skill's mana cost the stardust gives back, and how long (s) it takes to fall back to her.")]
        [Range(0f, 1f)] public float StarStaffRefund = 0.25f;
        public float StarStaffDelay = 0.7f;
        [Tooltip("Stars thrown up over her head as she casts, stars that land round her feet, the ring they make, and their colour.")]
        public int StarStaffUp = 8;
        public int StarStaffDown = 10;
        public float StarStaffRing = 0.9f;
        public Color StarStaffColor = new Color(1f, 0.88f, 0.42f, 1f);
    }
}
