using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class BgmLayersTests
    {
        // SFX_BGMCOMBAT: the combat layer is a non-silent loop of exactly the calm loop's length; the fade climbs to
        // full in FadeIn seconds and falls to silent in FadeOut; live, the layer plays in step with the calm loop
        // (drift under 0.1 s) and a blow brings it up (heat > 0.9 after FadeIn plus a little, calm loop stepped back).
        [AddonSelfTest]
        static IEnumerator BgmCombatTest(List<string> results)
        {
            var why = new List<string>();
            var P = Sfx.Profile;
            var calm = Bgm.Ensure();
            var layers = BgmLayers.Instance;
            var bossClip = BgmLayers.BossClip;
            if (bossClip == null || Bgm.Clip == null || bossClip.samples != Bgm.Clip.samples) why.Add("boss clip length");
            var clip = BgmLayers.CombatClip;
            if (clip == null || Bgm.Clip == null || clip.samples != Bgm.Clip.samples) why.Add("clip length");
            else
            {
                var buf = new float[Mathf.Min(clip.samples, Bgm.Rate * 2)];
                clip.GetData(buf, 0);
                float pk = 0f; foreach (var v in buf) pk = Mathf.Max(pk, Mathf.Abs(v));
                if (pk < 0.1f) why.Add($"silent {pk:0.00}");
            }

            float up = 0f, down = 1f;
            for (int i = 0; i < 10; i++) up = BgmLayers.StepHeat(up, true, P.BgmCombatFadeIn / 10f, P.BgmCombatFadeIn, P.BgmCombatFadeOut);
            for (int i = 0; i < 10; i++) down = BgmLayers.StepHeat(down, false, P.BgmCombatFadeOut / 10f, P.BgmCombatFadeIn, P.BgmCombatFadeOut);
            float half = BgmLayers.StepHeat(0f, true, P.BgmCombatFadeIn * 0.5f, P.BgmCombatFadeIn, P.BgmCombatFadeOut);
            if (up < 0.999f || down > 0.001f || Mathf.Abs(half - 0.5f) > 0.01f) why.Add($"fade {up:0.00}/{down:0.00}/{half:0.00}");

            // all clear: only on the fight's wind-down, only with a kill, never after her fall
            if (!BgmLayers.ShouldClear(true, false, 1, false) || BgmLayers.ShouldClear(true, true, 3, false)
                || BgmLayers.ShouldClear(true, false, 0, false) || BgmLayers.ShouldClear(true, false, 2, true)
                || BgmLayers.ShouldClear(false, false, 2, false)) why.Add("clear rule");
            Sfx.EnsureClips();
            if (!(Sfx.Peak("clear") > 0.05f && Sfx.Length("clear") > 0.5f && Sfx.Length("clear") < 1.2f)) why.Add("clear clip");

            // night muffle: day = wide open, full night = the night cutoff, half way = the octave midpoint
            float cDay = BgmLayers.NightCutoff(0f, P.BgmDayCutoffHz, P.BgmNightCutoffHz);
            float cNight = BgmLayers.NightCutoff(1f, P.BgmDayCutoffHz, P.BgmNightCutoffHz);
            float cMid = BgmLayers.NightCutoff(0.5f, P.BgmDayCutoffHz, P.BgmNightCutoffHz);
            float geo = Mathf.Sqrt(cDay * cNight);
            if (Mathf.Abs(cDay - P.BgmDayCutoffHz) > 1f || Mathf.Abs(cNight - P.BgmNightCutoffHz) > 1f || Mathf.Abs(cMid - geo) > 1f) why.Add($"night cutoff {cDay:0}/{cMid:0}/{cNight:0}");

            string live = "no layer player (skipped)";
            if (layers != null && calm != null && P.BgmCombatEnabled)
            {
                yield return null;
                yield return null;
                float drift = layers.DriftSeconds;
                if (!layers.Combat.isPlaying && calm.isPlaying) why.Add("layer not playing");
                if (calm.isPlaying && drift > 0.1f) why.Add($"drift {drift:0.00}s");
                layers.MarkCombatForTest();
                float r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < P.BgmCombatFadeIn + 0.4f) { layers.MarkCombatForTest(); yield return null; }
                float heat = layers.Heat;
                if (heat < 0.9f) why.Add($"heat {heat:0.00}");
                if (layers.Combat.volume < P.BgmCombatVolume * 0.8f) why.Add("layer quiet");
                if (P.BgmCalmInCombat < 1f && calm.volume > P.BgmCalmVolume * (P.BgmCalmInCombat + 0.15f)) why.Add("calm not stepped back");
                float bossDrift = layers.BossDriftSeconds;
                if (calm.isPlaying && layers.Boss.isPlaying && bossDrift > 0.1f) why.Add($"boss drift {bossDrift:0.00}s");
                bool bossUp = Morion.BossBarUI.Instance != null && Morion.BossBarUI.Instance.BarVisible;
                if (P.BgmBossEnabled)
                {
                    layers.ForceBossForTest(true);
                    float b0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - b0 < P.BgmBossFadeIn + 0.3f) yield return null;
                    if (layers.BossHeat < 0.9f || layers.Boss.volume < P.BgmBossVolume * 0.8f) why.Add($"boss layer {layers.BossHeat:0.00}");
                    layers.ForceBossForTest(false);
                }
                live = $"night={layers.Night:0.00} cutoff={layers.CutoffHz:0}Hz bossHeat={layers.BossHeat:0.00} bossBar={bossUp} heat={heat:0.00} layerVol={layers.Combat.volume:0.00} calmVol={calm.volume:0.00} drift={drift:0.000}s resyncs={layers.Resyncs}";
            }
            bool ok = why.Count == 0;
            results.Add($"SFX_BGMCOMBAT {live} {(ok ? "PASS" : string.Join(",", why) + " FAIL")}");
        }
    }
}
