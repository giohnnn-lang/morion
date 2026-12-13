using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // ULT_AFTERGLOW (look): while the dawn light lingers after her ultimate, her blade sheds golden motes from the
    // hilt to the tip, thinning out as the light fades. Numbers: HitFeelData.UltAfterglow*.
    public partial class EquipLook
    {
        float _agNext;
        public int AfterglowMotesShed { get; private set; }
        internal bool AfterglowBladeForTest => _handR != null && Blade() != null;

        partial void StepAfterglow(float dt)
        {
            var u = UltimateStrike.Instance;
            var D = UltimateStrike.Feel;
            float share = u != null ? u.AfterglowShare : 0f;
            if (D == null || !D.UltAfterglowEnabled || share <= 0f) { _agNext = 0f; return; }
            _agNext -= dt;
            if (_agNext > 0f) return;
            _agNext = Mathf.Max(0.03f, D.UltAfterglowMoteEvery) / Mathf.Max(0.25f, share);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || D.UltAfterglowMotes <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.15f, 1f)), D.UltAfterglowMotes, D.UltAfterglowColor);
            AfterglowMotesShed++;
        }
    }
}
