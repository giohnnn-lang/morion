using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // The ice nova on rain-wet ground or in a pond leaves a frozen patch that slows creatures on it (Combat.IcePatch).
    public partial class SkillCaster
    {
        public int IcePatches { get; private set; }

        void TryIcePatch(SkillData s)
        {
            var D = Combat.MonsterAI.Feel;
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            Vector3 at = transform.position;
            bool inWater = Wading.InWater(at);
            if (!Combat.IcePatch.Due(D, wet, inWater)) return;
            if (inWater) at.y = Wading.SurfaceY(at, at.y);
            if (Combat.IcePatch.Spawn(at, s.Radius * Mathf.Max(0.1f, D.IcePatchRadiusShare), s.EffectColor) != null) IcePatches++;
        }
    }
}
