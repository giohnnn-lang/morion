using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class SlashWaveTests
    {
        // COMBAT_SLASHWAVE: rules (the flight eases out from 0 to 1 over its time; it stays bright while flying,
        // then fades to nothing). Live under the map: a wave flies along its direction about its distance, leaves
        // a scar, and is gone after the scar fades. On her: the power slash's impact makes one, the ice nova's does not.
        [AddonSelfTest]
        static IEnumerator SlashWaveTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float f = D.WaveFly;
            bool travel = SlashWave.TravelAt(0f, D) == 0f && SlashWave.TravelAt(f * 0.3f, D) > 0.3f
                          && SlashWave.TravelAt(f * 0.6f, D) > SlashWave.TravelAt(f * 0.3f, D) && Mathf.Abs(SlashWave.TravelAt(f, D) - 1f) < 1e-4f;
            bool fade = SlashWave.FadeAt(f * 0.5f, D) == 1f && SlashWave.FadeAt(f + D.WaveFade * 0.5f, D) < 1f
                        && SlashWave.FadeAt(f + D.WaveFade + 0.01f, D) == 0f;
            Object.Destroy(D);
            bool rules = travel && fade;
            string ruleText = $"travel={travel} fade={fade}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.WaveEnabled)
            {
                results.Add($"COMBAT_SLASHWAVE {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var W = hf.Data;
            Vector3 feet = new Vector3(758f, -470f, 742f), dir = new Vector3(1f, 0f, 1f).normalized;
            SlashWave sw = null;
            bool made = false, flew = false, scar = false, gone = false;
            float along = 0f, side = 0f;
            try
            {
                int spawned = SlashWave.Spawned;
                sw = SlashWave.Spawn(feet, dir, new Color(1f, 0.85f, 0.4f));
                made = sw != null && SlashWave.Spawned == spawned + 1;
                float t0 = Time.time;
                while (sw != null && sw.Age < W.WaveFly && Time.time - t0 < 2f) { scar |= sw.ScarShown; yield return null; }
                if (sw != null)
                {
                    Vector3 d = sw.WavePosition - feet; d.y = 0f;
                    along = Vector3.Dot(d, dir);
                    side = (d - dir * along).magnitude;
                    flew = along > W.WaveStart + W.WaveDistance * 0.8f && side < 0.05f;
                }
                while (sw != null && Time.time - t0 < 3f) yield return null;
                gone = sw == null;
            }
            finally
            {
                if (sw != null) Object.Destroy(sw.gameObject);
            }
            bool live = made && flew && scar && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var slash = Resources.Load<SkillData>("MorionSkills/power_slash");
            var nova = Resources.Load<SkillData>("MorionSkills/ice_nova");
            if (caster != null && slash != null && nova != null)
            {
                int n0 = caster.Waves;
                caster.ImpactForTest(nova);
                bool none = caster.Waves == n0;
                caster.ImpactForTest(slash);
                bool one = caster.Waves == n0 + 1 && SlashWave.Last != null;
                herOk = none && one;
                onHer = $"novaNone={none} slashOne={one}";
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_SLASHWAVE {ruleText} made={made} flew={flew}({along:0.0}m, side {side:0.00}) scar={scar} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
