using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Combat;

namespace Morion.Systems
{
    public static class SkidMarksTests
    {
        // LOOK_SKIDMARKS: only soil takes a scrape; one slider's points join into a streak of pieces that meet end
        // to end, SkidWidth wide, along the slide; a point too close waits, a late point or a long jump starts a new
        // streak, another slider has its own; marks hold then fade out; they draw in the shared mesh; live: a
        // monster's skid puff on soil starts a streak.
        [AddonSelfTest]
        static IEnumerator SkidMarksTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool rule = Footprints.SkidOn(StepSurface.Soil) && !Footprints.SkidOn(StepSurface.Stone) && !Footprints.SkidOn(StepSurface.Wood);
            float stay = Mathf.Max(0f, L.SkidStay), fade = Mathf.Max(0.05f, L.SkidFade);
            rule &= Mathf.Approximately(Footprints.SkidFadeAt(0.4f, stay, L), 0.4f)
                && Mathf.Abs(Footprints.SkidFadeAt(0.4f, stay + fade * 0.5f, L) - 0.1f) < 0.001f
                && Footprints.SkidFadeAt(0.4f, stay + fade + 0.01f, L) == 0f;

            var fp = Footprints.Instance;
            if (!L.SkidMarksEnabled || !L.PrintsEnabled || fp == null)
            {
                results.Add($"LOOK_SKIDMARKS off or no prints (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (!fp.HasMaterial) { results.Add("LOOK_SKIDMARKS no Morion/Print material FAIL"); yield break; }

            // a slide far under the map, where no ground is found and the given height is used
            Vector3 at = new Vector3(8f, -560f, -3f);
            const int key = -424242, key2 = -424243;
            float t = Time.time, step = Mathf.Max(0.1f, L.SkidMinStep * 4f);
            int n0 = fp.SkidCount, made0 = fp.SkidsMade, streaks0 = fp.SkidStreaks;
            bool first = fp.AddSkidPoint(key, at, at.y, t);
            bool p1 = fp.AddSkidPoint(key, at + Vector3.right * step, at.y, t + 0.06f);
            bool p2 = fp.AddSkidPoint(key, at + Vector3.right * step * 2f, at.y, t + 0.12f);
            bool tiny = fp.AddSkidPoint(key, at + Vector3.right * (step * 2f + L.SkidMinStep * 0.5f), at.y, t + 0.14f);
            bool p3 = fp.AddSkidPoint(key, at + Vector3.right * step * 3f, at.y, t + 0.18f);
            int laid = fp.SkidCount - n0;
            bool joined = !first && p1 && p2 && !tiny && p3 && laid == 3 && fp.SkidsMade == made0 + 3 && fp.SkidStreaks == streaks0 + 1;
            int i0 = fp.SkidCount - 3;
            bool meet = joined && Vector3.Distance(fp.SkidEndOf(i0), fp.SkidStartOf(i0 + 1)) < 1e-4f
                && Vector3.Distance(fp.SkidEndOf(i0 + 1), fp.SkidStartOf(i0 + 2)) < 1e-4f;
            Vector3 dir = joined ? fp.SkidEndOf(i0 + 2) - fp.SkidStartOf(i0 + 2) : Vector3.zero;
            bool along = joined && Mathf.Abs(dir.magnitude - step) < 0.005f && Vector3.Angle(dir, Vector3.right) < 1f;
            float w = joined ? fp.SkidWidthOf(i0) : 0f;
            bool sized = Mathf.Abs(w - L.SkidWidth) < 0.005f;
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            float a = joined ? fp.SkidAlphaOf(i0) : 0f, want = Mathf.Clamp01(L.SkidAlpha + L.PrintWetAlpha * wet);
            bool strength = Mathf.Abs(a - want) < 0.02f;

            int n1 = fp.SkidCount, s1 = fp.SkidStreaks;
            bool late = fp.AddSkidPoint(key, at + Vector3.right * step * 4f, at.y, t + 0.18f + Mathf.Max(0.01f, L.SkidJoin) + 0.1f);
            float t2 = t + 0.18f + Mathf.Max(0.01f, L.SkidJoin) + 0.15f;
            bool jump = fp.AddSkidPoint(key, at + Vector3.right * (step * 4f + Mathf.Max(0.05f, L.SkidMaxStep) + 1f), at.y, t2);
            bool other0 = fp.AddSkidPoint(key2, at + Vector3.forward, at.y, t);
            bool other1 = fp.AddSkidPoint(key2, at + Vector3.forward + Vector3.right * step, at.y, t + 0.06f);
            bool split = !late && !jump && !other0 && other1 && fp.SkidCount == n1 + 1 && fp.SkidStreaks == s1 + 3;

            yield return null;
            bool drawn = fp.SkidsDrawn >= 4;

            // live: a monster's skid puff on soil starts a streak
            string live = "no monster (not judged)"; bool liveOk = true;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
            {
                if (c.IsPlayer || c.IsDead || !c.isActiveAndEnabled) continue;
                int st = fp.SkidStreaks;
                c.KnockPuff(1);
                if (c.LastKnockGround != StepSurface.Soil.ToString()) { live = $"monster on {c.LastKnockGround} (not judged)"; break; }
                liveOk = fp.SkidStreaks > st;
                live = $"live streak={liveOk}";
                break;
            }

            bool all = rule && joined && meet && along && sized && strength && split && drawn && liveOk;
            results.Add($"LOOK_SKIDMARKS rule={rule} joined={joined} meet={meet} along={along} width={w:0.000} a={a:0.00}/{want:0.00} split={split} drawn={drawn} {live} {(all ? "PASS" : "FAIL")}");
        }
    }
}
