using UnityEngine;

namespace Morion.Data
{
    // Tunables for MonsterBounce (procedural motion of the unrigged monsters), one asset per species:
    // Resources/MorionMotion/Creature_<monster id>.asset. Without an asset the old built-in numbers are used,
    // so behaviour only changes once a species asset exists. Species features (slime jelly, fox bank, ...)
    // add their own fields in CreatureMotionProfile.<Species>.cs partial files; they default to off.
    [CreateAssetMenu(menuName = "Morion/Creature Motion", fileName = "Creature_slime")]
    public partial class CreatureMotionProfile : ScriptableObject
    {
        [Tooltip("Monster data Id this profile is for (slime, fox, shroom, slime_king).")]
        public string SpeciesId = "slime";

        [Header("Gait: one hop per stride, phase driven by distance travelled")]
        [Tooltip("Metres travelled per hop cycle.")]
        public float CycleDist = 0.85f;
        [Tooltip("Hop height at full energy (m).")]
        public float HopHeight = 0.16f;
        [Tooltip("Body pitch rock (deg), peaks mid-hop (gallop).")]
        public float PitchAmp = 2f;
        [Tooltip("Body roll rock (deg), peaks at touchdown (waddle).")]
        public float RollAmp = 2f;
        [Tooltip("Landing squash (fraction of height).")]
        public float SquashAmp = 0.18f;
        [Tooltip("Ground speed (m/s) that counts as full hop energy, and how fast energy follows it (1/s).")]
        public float EnergySpeed = 1.2f;
        public float EnergySmoothing = 6f;
        [Tooltip("Stretch tall in the air (share of hop height) and slim sideways (share).")]
        public float HopStretchY = 0.35f;
        public float HopThinXZ = 0.15f;
        [Tooltip("Sideways spread on landing (share of squash).")]
        public float LandingSpreadXZ = 0.8f;

        [Header("Idle breathing")]
        [Tooltip("Breathing speed (rad/s) and size (fraction of height) when standing.")]
        public float BreathRate = 2.2f;
        public float BreathAmp = 0.035f;
        public float BreathThinXZ = 0.6f;

        [Header("Touchdown dust")]
        public float TouchdownWave = 0.25f;
        public float TouchdownMinEnergy = 0.4f;
        public int TouchdownPuffs = 2;

        public static CreatureMotionProfile Load(string id)
        {
            var p = string.IsNullOrEmpty(id) ? null : Resources.Load<CreatureMotionProfile>("MorionMotion/Creature_" + id);
            return p != null ? p : Fallback(id);
        }

        // The numbers MonsterBounce used before profiles existed (GOAL 14).
        public static CreatureMotionProfile Fallback(string id)
        {
            var p = CreateInstance<CreatureMotionProfile>();
            p.SpeciesId = id;
            switch (id)
            {
                case "fox": p.Set(1.15f, 0.10f, 11f, 2f, 0.06f); break;
                case "shroom": p.Set(0.75f, 0.07f, 3f, 13f, 0.10f); break;
                case "slime_king": p.Set(1.5f, 0.13f, 2f, 1f, 0.17f); break;
                case "slime": default: p.Set(0.85f, 0.16f, 2f, 2f, 0.18f); break;
            }
            return p;
        }

        void Set(float cycle, float hop, float pitch, float roll, float squash)
        {
            CycleDist = cycle; HopHeight = hop; PitchAmp = pitch; RollAmp = roll; SquashAmp = squash;
        }
    }
}
