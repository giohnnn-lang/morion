using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // GEAR_CHARGEEDGE (look): while she holds a fully charged slash ready (PlayerController.ChargeSlash), the whole
    // blade sheds warm sparks from hilt to tip, not just the tip, so a loaded blade reads as loaded from across the
    // screen. It stops the moment she lets go or the charge drops. Numbers: HeroineMotionProfile.ChargeEdge*.
    public partial class EquipLook
    {
        float _ceNext;
        public int ChargeEdgeSheds { get; private set; }

        // Rule: shed only while on, the charge is full and still held.
        public static bool ChargeEdgeOn(bool enabled, bool ready, bool charging) => enabled && ready && charging;

        partial void StepChargeEdge(float dt)
        {
            var pc = GetComponent<PlayerController>();
            var P = pc != null ? pc.ChargeProfileForTest : null;
            if (P == null || !ChargeEdgeOn(P.ChargeEdgeEnabled, pc.ChargeReady, pc.Charging)) { _ceNext = 0f; return; }
            _ceNext -= dt;
            if (_ceNext > 0f) return;
            _ceNext = Mathf.Max(0.02f, P.ChargeEdgeEvery);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || P.ChargeEdgeSparks <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            Color c = Color.Lerp(P.ChargeColor, Color.white, Mathf.Clamp01(P.ChargeEdgeWhiten));
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.1f, 1f)), P.ChargeEdgeSparks, c);
            ChargeEdgeSheds++;
        }
    }
}
