using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_LUCKGLEAM (look): while her wooden sword's next landed swing will be the lucky one
    // (PlayerController.LuckReadyNow), little gold twinkles wink along its blade, so she can see the luck is ripe
    // before she swings. Stops the moment the lucky blow lands. Numbers: HeroineMotionProfile.NoviceLuckGleam*.
    public partial class EquipLook
    {
        float _lgNext;
        public int LuckGleams { get; private set; }

        partial void StepLuckGleam(float dt)
        {
            var pc = GetComponent<PlayerController>();
            var P = pc != null ? pc.MotionProfileForLook : null;
            bool ready = P != null && P.NoviceLuckGleamEnabled && WeaponSlash.LuckReadyOf(transform);
            if (!ready) { _lgNext = 0f; return; }
            _lgNext -= dt;
            if (_lgNext > 0f) return;
            _lgNext = Mathf.Max(0.05f, P.NoviceLuckGleamEvery);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || P.NoviceLuckGleamMotes <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.25f, 1f)), P.NoviceLuckGleamMotes, P.NoviceLuckColor);
            LuckGleams++;
        }
    }
}
