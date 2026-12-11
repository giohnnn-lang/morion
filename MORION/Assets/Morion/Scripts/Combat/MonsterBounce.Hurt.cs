using UnityEngine;

namespace Morion.Combat
{
    // Hurt gait: a badly hurt creature shows it. Below HurtGaitHpFraction every other hop is lower (a limp on
    // its weak side), it lists toward that side and its body sags a little, all growing as HP drops and fading
    // if it heals or respawns. The weak side is picked once per creature. Numbers: CreatureMotionProfile.HurtGait.
    public partial class MonsterBounce
    {
        float _hurt, _hurtSide;
        [System.NonSerialized] public float? HurtHpOverride;   // self-tests: pretend its HP is at this fraction

        public float HurtWeight => _hurt;
        public float HurtListNow { get; private set; }

        // 0 at or above the line, 1 at zero HP.
        public static float HurtWeightFor(float hpFraction, float line)
        {
            if (line <= 0f) return 0f;
            return Mathf.Clamp01(1f - Mathf.Clamp01(hpFraction) / line);
        }

        // Hop scale for the limp: hops alternate with each half-turn of the phase; the weak one is lower.
        public static float LimpScale(float phase, float limpShare, float hurt)
        {
            int hopIndex = Mathf.FloorToInt(phase / Mathf.PI);
            bool weak = (hopIndex & 1) == 1;
            return weak ? 1f - Mathf.Clamp01(limpShare) * Mathf.Clamp01(hurt) : 1f;
        }

        partial void StepHurt(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            float frac = HurtHpOverride ?? (_body != null && _body.MaxHP > 0f ? _body.HP / _body.MaxHP : 1f);
            float target = P.HurtGaitEnabled ? HurtWeightFor(frac, P.HurtGaitHpFraction) : 0f;
            _hurt = Mathf.MoveTowards(_hurt, target, dt * Mathf.Max(0.05f, P.HurtGaitFadeRate));
            HurtListNow = 0f;
            if (_hurt <= 1e-3f) return;
            if (_hurtSide == 0f) _hurtSide = Random.value < 0.5f ? -1f : 1f;

            pos.y *= LimpScale(_phase, P.HurtLimpShare, _hurt);
            HurtListNow = P.HurtListDeg * _hurt * _hurtSide;
            euler.z += HurtListNow;
            scale.y *= 1f - P.HurtSagY * _hurt;
        }
    }
}
