using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // WEAPON_FROSTEDGE (look): while her blade is frosted after an ice nova (PlayerController.FrostEdge), it sheds
    // small frost sparkles at random points from the hilt to the tip, thinning out as the frost wears off.
    // Numbers: HitFeelData.FrostEdge.
    public partial class EquipLook
    {
        float _feNext;
        public int FrostEdgeSparkles { get; private set; }

        partial void StepFrostEdge(float dt)
        {
            var pc = GetComponent<PlayerController>();
            if (pc == null || pc.FrostEdgeLeft <= 0f) { _feNext = 0f; return; }
            var D = MonsterAI.Feel;
            float share = PlayerController.FrostEdgeShare(pc.FrostEdgeLeft, D.FrostEdgeFadeOut);
            _feNext -= dt;
            if (_feNext > 0f) return;
            _feNext = Mathf.Max(0.02f, D.FrostEdgeEvery) / Mathf.Max(0.25f, share);   // sparser as it wears off
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || D.FrostEdgeSparks <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.15f, 1f)), D.FrostEdgeSparks, D.FrostEdgeColor);
            FrostEdgeSparkles++;
        }
    }
}
