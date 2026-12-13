using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("King's mantle (MonsterAI.KingsMantle): slimes know their king's mantle when she wears it, and hesitate before each bite")]
        public bool KingsMantleEnabled = true;
        [Tooltip("ItemData.Id of the body gear that carries the slime king's colours.")]
        public string[] KingsMantleItems = { "kings_mantle" };
        [Tooltip("Comma-separated creature Ids that know the mantle (the king itself does not hesitate).")]
        public string KingsMantleSpecies = "slime";
        [Tooltip("How much longer such a creature waits between bites while she wears it (0.35 = 35% longer).")]
        public float KingsMantleHesitate = 0.35f;
        [Tooltip("Royal motes that rise over it when it hesitates, their colour, and the least time between two showings (s).")]
        public int KingsMantleMotes = 3;
        public Color KingsMantleColor = new Color(0.62f, 0.95f, 0.45f, 1f);
        public float KingsMantleGap = 2f;
    }
}
