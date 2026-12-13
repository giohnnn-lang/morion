using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Sniff catch (Combatant.SniffCatch): a creature sniffing her potion's smell (MonsterBounce.PotionSniff) that had not noticed her is caught off guard")]
        public bool SniffCatchEnabled = true;
        [Tooltip("How much harder her blow lands on it (a blow from behind gets the back-stab bonus instead, not both).")]
        public float SniffCatchMul = 1.25f;
        [Tooltip("The word that pops over it, the sparks and their colour.")]
        public string SniffCatchText = "킁킁… 방심!";
        public int SniffCatchSparks = 6;
        public Color SniffCatchColor = new Color(1f, 0.75f, 0.85f, 1f);
    }
}
