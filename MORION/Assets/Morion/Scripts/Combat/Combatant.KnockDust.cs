using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // A knockback skid kicks up what it slides over: soil, grey stone or brown wood dust (fewer puffs on hard
    // ground) and, through pond water, droplets with a ring. Numbers: HitFeelData.KnockSurface.
    public partial class Combatant
    {
        public string LastKnockGround { get; private set; } = "";
        public int LastKnockPuffs { get; private set; }
        public Color LastKnockColor { get; private set; }

        public static Color KnockDustColorFor(Morion.Data.HitFeelData F, StepSurface s)
            => s == StepSurface.Stone ? F.KnockDustStoneColor : s == StepSurface.Wood ? F.KnockDustWoodColor : F.KnockDustColor;

        public static int KnockPuffsFor(Morion.Data.HitFeelData F, StepSurface s, int count)
            => s == StepSurface.Soil ? count : Mathf.FloorToInt(count * Mathf.Clamp01(F.KnockDustHardShare) + 0.5f);

        // One skid puff of `count` particles at the feet.
        internal void KnockPuff(int count)
        {
            KnockDustPuffs++;
            if (count <= 0) return;
            var F = Feel;
            Vector3 feet = transform.position;
            if (F.KnockDustBySurface && Wading.InWater(feet) && Wading.Instance != null)
            {
                LastKnockGround = "water";
                LastKnockPuffs = 0;
                Wading.Instance.Splash(feet, count * Mathf.Max(0, F.KnockWaterDropletsPerPuff), Mathf.Max(0.1f, F.KnockWaterScale));
                return;
            }
            var s = F.KnockDustBySurface ? StepSurfaces.At(feet, transform) : StepSurface.Soil;
            LastKnockGround = s.ToString();
            LastKnockColor = KnockDustColorFor(F, s);
            LastKnockPuffs = KnockPuffsFor(F, s, count);
            if (Footprints.SkidOn(s)) Footprints.LeaveSkid(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this), feet, transform, feet.y);   // grooves (Footprints.Skids)
            var hf = HitFeedback.Instance;
            if (hf != null && LastKnockPuffs > 0) hf.Burst(feet + Vector3.up * 0.1f, LastKnockPuffs, LastKnockColor);
        }
    }
}
