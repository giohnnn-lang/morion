using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // The attack's pounce comes down with a puff of the ground under it (soil, stone or wood dust from the
    // Touchdown colours), a small ripple through grass, or a splash with a ring in pond water.
    // Numbers: CreatureMotionProfile.PounceLand.
    public partial class MonsterAI
    {
        float _pounceTouchedFor = -2f;

        public int PounceLandings { get; private set; }
        public string LastPounceGround { get; private set; } = "";
        public int LastPouncePuffs { get; private set; }
        public bool LastPounceRipple { get; private set; }

        // True once per attack, on the first frame at or past the end of the pounce.
        public static bool PounceComesDown(float t, float windup, float pounce, float attackStart, float touchedFor)
            => attackStart >= 0f && touchedFor != attackStart && t >= windup + pounce;

        partial void StepPounceLand(float t)
        {
            if (!PounceComesDown(t, Windup, Pounce, _attackStart, _pounceTouchedFor)) return;
            _pounceTouchedFor = _attackStart;
            PounceLand();
        }

        internal void PounceLand()
        {
            var M = Motion;
            PounceLandings++;
            LastPounceRipple = false; LastPouncePuffs = 0;
            if (M == null || !M.PounceLandEnabled) { LastPounceGround = "off"; return; }
            Vector3 feet = transform.position;
            if (Wading.InWater(feet) && Wading.Instance != null)
            {
                LastPounceGround = "water";
                Wading.Instance.Splash(feet, Mathf.Max(0, M.PounceLandWaterDroplets), Mathf.Max(0.1f, M.PounceLandWaterScale));
                return;
            }
            var s = M.TouchdownSurfaceEnabled ? StepSurfaces.At(feet, transform) : StepSurface.Soil;
            LastPounceGround = s.ToString();
            LastPouncePuffs = MonsterBounce.PuffsFor(Mathf.Max(0, M.PounceLandPuffs), s, M.TouchdownHardPuffShare);
            var hf = HitFeedback.Instance;
            if (hf != null && LastPouncePuffs > 0) hf.Burst(feet + Vector3.up * 0.08f, LastPouncePuffs, MonsterBounce.DustColorFor(s, M));
            if (s == StepSurface.Soil) LastPounceRipple = GrassField.Stomp(feet, M.PounceLandGrassBend, transform);
        }
    }
}
