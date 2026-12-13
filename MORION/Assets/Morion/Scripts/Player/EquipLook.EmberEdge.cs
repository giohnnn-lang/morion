using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // WEAPON_EMBEREDGE (look): while her blade keeps the fire after a fireball (PlayerController.EmberEdge), it sheds
    // embers at random points from the hilt to the tip, thinning out as the fire dies. Numbers: HitFeelData.EmberEdge.
    public partial class EquipLook
    {
        float _eeNext;
        public int EmberEdgeSparkles { get; private set; }

        partial void StepEmberEdge(float dt)
        {
            var pc = GetComponent<PlayerController>();
            if (pc == null || pc.EmberEdgeLeft <= 0f) { _eeNext = 0f; return; }
            var D = MonsterAI.Feel;
            float share = PlayerController.FrostEdgeShare(pc.EmberEdgeLeft, D.EmberEdgeFadeOut);   // same thinning rule as the frost
            _eeNext -= dt;
            if (_eeNext > 0f) return;
            _eeNext = Mathf.Max(0.02f, D.EmberEdgeEvery) / Mathf.Max(0.25f, share);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || D.EmberEdgeSparks <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.15f, 1f)), D.EmberEdgeSparks, D.EmberEdgeColor);
            EmberEdgeSparkles++;
        }
    }
}
