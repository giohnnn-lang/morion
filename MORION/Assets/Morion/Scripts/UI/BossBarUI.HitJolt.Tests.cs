using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class BossHitJoltTests
    {
        // UI_BOSSHITJOLT: rules (a drop below the minimum or a rise does not jolt; a small drop jolts at the minimum
        // strength or a little more, a drop of the full share or more at full strength; the shake is nothing at the
        // start of its wobble phase only by chance, dies away, and is exactly nothing once its time is up). Live with
        // the boss bar up: a shown drop shakes the bar and flashes the lost chunk, both gone after their time; fed bar
        // values, a drop is sensed as a jolt and a rise is not.
        [AddonSelfTest]
        static IEnumerator BossHitJoltTest(List<string> results)
        {
            var L = UiSkin.Look;
            float tiny = BossBarUI.HitJoltStrengthFor(0.5f, 0.499f, 0.003f, 0.08f, 0.25f);
            float rise = BossBarUI.HitJoltStrengthFor(0.5f, 0.6f, 0.003f, 0.08f, 0.25f);
            float small = BossBarUI.HitJoltStrengthFor(0.5f, 0.49f, 0.003f, 0.08f, 0.25f);
            float big = BossBarUI.HitJoltStrengthFor(0.5f, 0.3f, 0.003f, 0.08f, 0.25f);
            bool strength = tiny == 0f && rise == 0f && small >= 0.25f - 1e-4f && small < 0.5f && Mathf.Abs(big - 1f) < 1e-4f;
            float early = 0f, late = 0f;
            for (int i = 0; i < 8; i++)
            {
                early = Mathf.Max(early, BossBarUI.HitJoltShakeAt(0.01f + i * 0.006f, 0.35f, 1f, 7f, 22f).magnitude);
                late = Mathf.Max(late, BossBarUI.HitJoltShakeAt(0.27f + i * 0.006f, 0.35f, 1f, 7f, 22f).magnitude);
            }
            bool shake = early > late && early > 1f && early <= 7f * 1.07f + 1e-3f
                         && BossBarUI.HitJoltShakeAt(0.35f, 0.35f, 1f, 7f, 22f) == Vector2.zero
                         && BossBarUI.HitJoltShakeAt(0.1f, 0.35f, 0f, 7f, 22f) == Vector2.zero;
            bool rules = strength && shake;
            string ruleText = $"strength={strength}({small:0.##}/{big:0.##}) shake={shake}({early:0.#}>{late:0.#})";

            var bar = BossBarUI.Instance;
            var boss = bar != null ? bar.BossForTest : null;
            var body = boss != null ? boss.GetComponent<Combatant>() : null;
            if (!L.BossHitJoltEnabled || bar == null || boss == null || body == null || body.IsDead)
            { results.Add($"UI_BOSSHITJOLT {ruleText} no boss or off (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            bool force0 = bar.ForceShowForTest;
            string live; bool liveOk;
            try
            {
                bar.ForceShowForTest = true;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.6f) yield return null;
                int j0 = bar.HitJolts;
                bar.HitJoltForTest(0.8f, 0.6f);
                float peakShake = 0f, peakChunk = 0f;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.15f)
                {
                    yield return null;
                    peakShake = Mathf.Max(peakShake, bar.HitJoltOffset.magnitude);
                    peakChunk = Mathf.Max(peakChunk, bar.HitChunkAlpha);
                }
                bool shown = bar.HitJolts == j0 + 1 && Mathf.Abs(bar.HitJoltStrength - BossBarUI.HitJoltStrengthFor(0.8f, 0.6f, L.BossHitJoltMinShare, L.BossHitJoltFullShare, L.BossHitJoltMinStrength)) < 1e-4f && peakShake > 0.5f && peakChunk > 0.1f;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < Mathf.Max(L.BossHitJoltSeconds, L.BossHitJoltChunkSeconds) + 0.3f) yield return null;
                bool hit = bar.HitJolts > j0 + 1;   // a real blow on the boss meanwhile restarts it
                bool gone = (bar.HitJoltOffset == Vector2.zero && bar.HitChunkAlpha == 0f) || hit;

                int j1 = bar.HitJolts;
                bar.HitJoltSenseForTest(0.9f);
                bar.HitJoltSenseForTest(0.8f);
                bool sensed = bar.HitJolts == j1 + 1;
                bar.HitJoltSenseForTest(0.95f);
                bool riseQuiet = bar.HitJolts == j1 + 1;
                bar.HitJoltSenseForTest(body.MaxHP > 0f ? Mathf.Clamp01(body.HP / body.MaxHP) : 0f);   // back to the real bar
                liveOk = shown && gone && sensed && riseQuiet;
                live = $"shown={shown}(shake {peakShake:0.#} chunk {peakChunk:0.##}) gone={gone}{(hit ? " (real hit meanwhile)" : "")} sensed={sensed} riseQuiet={riseQuiet}";
            }
            finally { bar.ForceShowForTest = force0; }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"UI_BOSSHITJOLT {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
