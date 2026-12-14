using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class BossNotchTests
    {
        // UI_BOSSNOTCH: rules (far above the mark and past it nothing, closer is more, right at the edge of `near`
        // nearly nothing; the burst starts at its pop scale, shrinks, and is exactly 1 once its time is up). Live
        // with the bar up and a boss that can enrage: the mark stands at the enrage share; a bar just above it
        // pulses and is not crossed; a bar below it is crossed with one burst that settles to 1; a bar back high
        // (boss calm) is not crossed and does not pulse.
        [AddonSelfTest]
        static IEnumerator BossNotchTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool near = BossBarUI.NotchNear(0.9f, 0.5f, 0.12f) == 0f && BossBarUI.NotchNear(0.45f, 0.5f, 0.12f) == 0f
                        && BossBarUI.NotchNear(0.52f, 0.5f, 0.12f) > BossBarUI.NotchNear(0.58f, 0.5f, 0.12f)
                        && BossBarUI.NotchNear(0.58f, 0.5f, 0.12f) > 0f && BossBarUI.NotchNear(0.619f, 0.5f, 0.12f) < 0.05f;
            bool pop = Mathf.Abs(BossBarUI.NotchPopScaleAt(0f, 0.45f, 2.2f) - 2.2f) < 1e-4f
                       && BossBarUI.NotchPopScaleAt(0.2f, 0.45f, 2.2f) < 2.2f && BossBarUI.NotchPopScaleAt(0.2f, 0.45f, 2.2f) > 1f
                       && BossBarUI.NotchPopScaleAt(0.45f, 0.45f, 2.2f) == 1f;
            bool rules = near && pop;
            string ruleText = $"near={near} pop={pop}";

            var bar = BossBarUI.Instance;
            var boss = bar != null ? bar.BossForTest : null;
            var body = boss != null ? boss.GetComponent<Combatant>() : null;
            var M = boss != null ? boss.Motion : null;
            if (!L.BossNotchEnabled || bar == null || boss == null || body == null || body.IsDead || boss.Enraged
                || M == null || !M.EnrageEnabled || M.EnrageHpShare <= 0f || M.EnrageHpShare >= 1f)
            { results.Add($"UI_BOSSNOTCH {ruleText} no calm boss that can enrage, or off (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            bool force0 = bar.ForceShowForTest;
            string live; bool liveOk;
            float share = M.EnrageHpShare;
            try
            {
                bar.ForceShowForTest = true;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.6f) yield return null;
                bool placed = bar.NotchOn && Mathf.Abs(bar.NotchShare - share) < 1e-4f;

                bar.NotchFracForTest = share + Mathf.Max(0.01f, L.BossNotchNear * 0.25f);
                float pulse = 0f; bool everCrossed = false;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.5f) { yield return null; pulse = Mathf.Max(pulse, bar.NotchPulse); everCrossed |= bar.NotchCrossed; }
                bool nearing = (pulse > 0.2f || L.BossNotchNear <= 0f) && !everCrossed;

                int p0 = bar.NotchPops;
                bar.NotchFracForTest = Mathf.Max(0f, share - 0.05f);
                yield return null; yield return null;
                float big = bar.NotchScaleShown;
                bool burst = bar.NotchCrossed && bar.NotchPops == p0 + 1 && (big > 1.05f || L.BossNotchPopScale <= 1.05f);
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < L.BossNotchPopSeconds + 0.2f) yield return null;
                bool settled = Mathf.Abs(bar.NotchScaleShown - 1f) < 1e-4f && bar.NotchPops == p0 + 1;

                bar.NotchFracForTest = 0.98f;
                yield return null; yield return null;
                bool reset = boss.Enraged || (!bar.NotchCrossed && bar.NotchPulse == 0f);
                liveOk = placed && nearing && burst && settled && reset;
                live = $"placed={placed} nearing={nearing}({pulse:0.##}) burst={burst}({big:0.##}) settled={settled} reset={reset}";
            }
            finally { bar.NotchFracForTest = null; bar.ForceShowForTest = force0; }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"UI_BOSSNOTCH {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
