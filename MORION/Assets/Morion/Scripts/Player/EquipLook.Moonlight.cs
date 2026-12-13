using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // WEAPON_MOONLIGHT (look): after dark a moon blade sheds small silver motes at random points from the hilt to
    // the tip, more often the darker it is; none by day. Numbers: LookProfile.Moonlight.
    public partial class EquipLook
    {
        float _mlNext;
        public int MoonlightMotesShed { get; private set; }

        partial void StepMoonlight(float dt)
        {
            var L = Morion.UiSkin.Look;
            var pc = GetComponent<PlayerController>();
            float share = pc != null ? WeaponSlash.MoonShare(L, WeaponSlash.WeaponOf(transform), WeaponSlash.NightNow) : 0f;
            if (share <= 0f || share < L.MoonlightMoteFrom) { _mlNext = 0f; return; }
            _mlNext -= dt;
            if (_mlNext > 0f) return;
            _mlNext = Mathf.Max(0.05f, L.MoonlightMoteEvery) / Mathf.Max(0.25f, share);
            var blade = Blade();
            var hf = HitFeedback.Instance;
            if (blade == null || _handR == null || hf == null || L.MoonlightMotes <= 0) return;
            if (!BladeEnds(blade, _handR.position, out var hilt, out var tip)) return;
            hf.Burst(Vector3.Lerp(hilt, tip, Random.Range(0.2f, 1f)), L.MoonlightMotes, L.MoonlightColor);
            MoonlightMotesShed++;
        }
    }
}
