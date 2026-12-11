using UnityEngine;

namespace Morion.Systems
{
    // Night music: after dark the calm loop softens and a low-pass rounds off its top, as if heard through the
    // night air; a fight opens the sound back up (the muffle fades with the combat or boss layer). Night weight
    // follows the day cycle's curve (AmbientMotes.NightWeight). Numbers: SfxProfile.BgmNight.
    public partial class BgmLayers
    {
        AudioLowPassFilter _lowPass;
        public float Night { get; private set; }
        public float CutoffHz => _lowPass != null ? _lowPass.cutoffFrequency : 22000f;

        // Cutoff between day and night, interpolated in octaves so the change sounds even.
        public static float NightCutoff(float n, float dayHz, float nightHz)
        {
            dayHz = Mathf.Max(20f, dayHz); nightHz = Mathf.Clamp(nightHz, 20f, dayHz);
            return dayHz * Mathf.Pow(nightHz / dayHz, Mathf.Clamp01(n));
        }

        float NightCalmShare(Morion.Data.SfxProfile P)
        {
            var d = DayNightCycle.Instance;
            Night = P.BgmNightEnabled && d != null ? AmbientMotes.NightWeight(d.Time01) : 0f;
            return Mathf.Lerp(1f, P.BgmNightVolume, Night);
        }

        void NightMuffle(Morion.Data.SfxProfile P, float fight)
        {
            if (_lowPass == null)
            {
                if (!P.BgmNightEnabled) return;
                _lowPass = gameObject.AddComponent<AudioLowPassFilter>();
                _lowPass.lowpassResonanceQ = 1f;
            }
            float n = Night * (1f - Mathf.Clamp01(fight));
            _lowPass.cutoffFrequency = NightCutoff(n, P.BgmDayCutoffHz, P.BgmNightCutoffHz);
        }
    }
}
