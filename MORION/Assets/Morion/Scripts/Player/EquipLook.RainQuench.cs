using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // COMBAT_RAINQUENCH (look): while her iron blade is hot in the rain, the drops hiss off it in small puffs of
    // steam along the blade, more often the hotter the blade and the heavier the rain. Numbers: HeroineMotionProfile.RainQuench*.
    public partial class EquipLook
    {
        float _rqNext;
        public int QuenchPuffs { get; private set; }

        partial void StepQuench(float dt)
        {
            var pc = GetComponent<PlayerController>();
            var P = pc != null ? pc.MotionProfileForLook : null;
            float heat = pc != null ? pc.TemperShare : 0f, q = pc != null ? pc.QuenchNow : 0f;
            if (P == null || heat <= 0f || q <= 0f || P.RainQuenchPuff <= 0) { _rqNext = 0f; return; }
            _rqNext -= dt;
            if (_rqNext > 0f) return;
            _rqNext = Mathf.Max(0.05f, P.RainQuenchPuffEvery) / Mathf.Max(0.2f, heat * q);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.4f, 1f)) + Vector3.up * 0.05f, P.RainQuenchPuff, P.IronTemperSteamColor);
            QuenchPuffs++;
        }
    }
}
