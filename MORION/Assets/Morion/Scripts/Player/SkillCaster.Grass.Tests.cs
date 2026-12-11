using System.Collections;
using System.Collections.Generic;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class SkillGrassTests
    {
        // LOOK_SKILLGRASS: the bursts around her (AoE, Nova) ring the grass with GrassWaveSkillBend and spray skill
        // clippings, the single strike sprays finisher clippings, the rest (projectiles, heal, shield, dash) leave
        // the grass alone.
        [AddonSelfTest]
        static IEnumerator SkillGrassTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool ok = true; var sb = new System.Text.StringBuilder();
            foreach (SkillKind k in System.Enum.GetValues(typeof(SkillKind)))
            {
                SkillCaster.GrassFor(k, L, out float bend, out int swing);
                bool burst = k == SkillKind.AoE || k == SkillKind.Nova;
                bool want = burst ? bend == L.GrassWaveSkillBend && swing == -1
                    : k == SkillKind.Single ? bend == 0f && swing == 2
                    : bend == 0f && swing == int.MinValue;
                if (!want) { ok = false; sb.Append($" {k}:bend={bend:F2},swing={swing}"); }
            }
            results.Add($"LOOK_SKILLGRASS kinds={System.Enum.GetValues(typeof(SkillKind)).Length}{(ok ? "" : " wrong:" + sb)} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
