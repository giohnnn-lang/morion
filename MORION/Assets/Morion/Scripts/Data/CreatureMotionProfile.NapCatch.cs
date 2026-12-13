using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Nap catch (Combatant.NapCatch): a creature lazing in the sun (MonsterBounce.SunBask) that had not noticed her is caught off guard from any side")]
        public bool NapCatchEnabled = true;
        [Tooltip("How settled in the sun it must be (SunBask weight, 0..1) to count as lazing.")]
        public float NapCatchMinBask = 0.5f;
        [Tooltip("How much harder her blow lands on it (a blow from behind gets the back-stab bonus instead, not both).")]
        public float NapCatchMul = 1.25f;
        [Tooltip("The word that pops over it, the sparks and their colour.")]
        public string NapCatchText = "방심!";
        public int NapCatchSparks = 6;
        public Color NapCatchColor = new Color(1f, 0.92f, 0.55f, 1f);
    }
}
