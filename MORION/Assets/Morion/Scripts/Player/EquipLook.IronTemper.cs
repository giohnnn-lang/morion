using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_IRONTEMPER (look): while her iron blade holds heat it sheds embers from the hilt to the tip, more often
    // the hotter it is. The steam as it cools is puffed by PlayerController.IronTemper. Numbers: HeroineMotionProfile.IronTemper*.
    public partial class EquipLook
    {
        float _itNext;
        public int TemperMotesShed { get; private set; }

        partial void StepTemper(float dt)
        {
            var pc = GetComponent<PlayerController>();
            float share = pc != null ? pc.TemperShare : 0f;
            var P = pc != null ? pc.MotionProfileForLook : null;
            if (P == null || share <= 0f) { _itNext = 0f; return; }
            _itNext -= dt;
            if (_itNext > 0f) return;
            _itNext = Mathf.Max(0.04f, P.IronTemperMoteEvery) / Mathf.Max(0.2f, share);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || P.IronTemperMotes <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.3f, 1f)), P.IronTemperMotes, P.IronTemperColor);
            TemperMotesShed++;
        }
    }
}
