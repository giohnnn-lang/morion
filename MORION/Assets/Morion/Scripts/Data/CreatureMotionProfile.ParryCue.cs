using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Parry cue (MonsterAI.ParryCue): a glint on its head just before a bite lands on her, when her parry is ready")]
        public bool ParryCueEnabled = true;
        [Tooltip("How long before the bite lands the glint shows (s). Near her parry window feels right.")]
        public float ParryCueLead = 0.16f;
        [Tooltip("Look: colour, height above its feet (m), sparks, light.")]
        public Color ParryCueColor = new Color(1f, 1f, 0.94f, 1f);
        public float ParryCueHeight = 1.1f;
        public int ParryCueSparks = 6;
        public float ParryCueLight = 1.4f;
    }
}
