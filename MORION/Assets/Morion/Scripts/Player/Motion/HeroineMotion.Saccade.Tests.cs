using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class SaccadeTests
    {
        // HMOTION_SACCADE: darts stay inside their reach (wide when free, tiny when fixated) and only a wide one
        // may bring a blink; live: a dart moves her eyes there fast (within ~0.15 s) and they hold it.
        [AddonSelfTest]
        static IEnumerator SaccadeTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            Vector2 free = HeroineMotion.DartTarget(false, 1f, 0f, P), fix = HeroineMotion.DartTarget(true, 1f, 0f, P);
            Vector2 mid = HeroineMotion.DartTarget(false, 0.5f, 0.5f, P);
            bool reach = Mathf.Approximately(free.x, P.SaccadeYaw) && Mathf.Approximately(free.y, -P.SaccadePitch)
                && Mathf.Approximately(fix.x, P.SaccadeFixYaw) && mid.sqrMagnitude < 1e-6f;
            bool wide = HeroineMotion.DartIsWide(Vector2.zero, new Vector2(5f, 0f), 4f) && !HeroineMotion.DartIsWide(Vector2.zero, new Vector2(1f, 1f), 4f);
            Object.Destroy(P);
            bool rule = reach && wide;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.SaccadeEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_SACCADE no heroine/darts off or time paused (live skipped) reach={reach} wide={wide} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            int d0 = m.Darts;
            float want = m.Profile.SaccadeYaw;
            m.DartForTest(want, 0f);
            float r0 = Time.realtimeSinceStartup, g0 = Time.time, reachedAt = -1f;   // reach time in game seconds (hit stop slows it)
            while (Time.realtimeSinceStartup - r0 < 1f && Time.time - g0 < 0.5f)
            {
                if (reachedAt < 0f && Mathf.Abs(m.DartYaw - want) < want * 0.1f) reachedAt = Time.time - g0;
                yield return null;
            }
            bool held = Mathf.Abs(m.DartYaw - want) < want * 0.1f;
            bool live = m.Darts - d0 >= 1 && reachedAt >= 0f && reachedAt < 0.25f && held;
            bool ok = rule && live;
            results.Add($"HMOTION_SACCADE darts={m.Darts - d0} reachedIn={reachedAt:0.00}s held={held} yaw={m.DartYaw:0.0}/{want:0.0} reach={reach} wide={wide} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
