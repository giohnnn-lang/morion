using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_SCRATCH self-test: rules (the seed stays in 0..1 and differs between creatures; gaps stay in 0.6-1.4x;
    // the first bout comes no sooner than the set wait; the envelope is 0 at both ends and full mid-bout; the jiggle
    // swings both ways). Due: a creature made to stand idle right at its next bout starts one within a moment.
    // Live: two bouts lean to opposite sides near the set tilt, jiggle both ways, and each is over by its length.
    // No idle creature (all busy, hunting her or the boss) / time paused: that part is reported, not judged.
    public static class ScratchTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterScratchTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = true;
            for (int i = 0; i < 20; i++)
            {
                float s = MonsterBounce.ScratchSeed(1234 + i * 77, i);
                rule &= s >= 0f && s < 1f;
            }
            rule &= Mathf.Abs(MonsterBounce.ScratchSeed(101, 0) - MonsterBounce.ScratchSeed(-5530, 0)) > eps;
            rule &= Mathf.Abs(MonsterBounce.ScratchGap(8f, 0f) - 4.8f) < eps && Mathf.Abs(MonsterBounce.ScratchGap(8f, 1f) - 11.2f) < eps;
            rule &= MonsterBounce.ScratchFirstAt(3.5f, 8f, 0f) >= 3.5f - eps && MonsterBounce.ScratchFirstAt(3.5f, 8f, 1f) <= 3.5f + 3.2f + eps;
            rule &= Mathf.Abs(MonsterBounce.ScratchEnvelope(0f)) < eps && Mathf.Abs(MonsterBounce.ScratchEnvelope(1f)) < eps
                    && Mathf.Abs(MonsterBounce.ScratchEnvelope(0.5f) - 1f) < eps
                    && MonsterBounce.ScratchEnvelope(0.05f) > 0f && MonsterBounce.ScratchEnvelope(0.05f) < 1f
                    && MonsterBounce.ScratchEnvelope(0.95f) > 0f && MonsterBounce.ScratchEnvelope(0.95f) < 1f;
            float jHi = 0f, jLo = 0f;
            for (int i = 0; i < 40; i++) { float j = MonsterBounce.ScratchJiggle(i * 0.01f, 11f); jHi = Mathf.Max(jHi, j); jLo = Mathf.Min(jLo, j); }
            rule &= jHi > 0.8f && jLo < -0.8f && jHi <= 1f + eps && jLo >= -1f - eps;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || b.Profile == null || !b.Profile.ScratchEnabled || b.Profile.ScratchTiltDeg <= 2f || b.Profile.ScratchSeconds < 0.3f) continue;
                    if (b.ScratchBarredForTest) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_SCRATCH rule={rule} due/live=(not judged: no idle creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var P = mb.Profile;
            float dur = Mathf.Max(0.1f, P.ScratchSeconds);
            bool due = false;
            float[] rollHi = new float[2], rollLo = new float[2];
            float jigHi = 0f, jigLo = 0f;
            bool[] over = new bool[2];
            bool gone = false;
            try
            {
                mb.ScratchClearForTest();
                int s0 = mb.Scratches;
                mb.ScratchDueSoonForTest();
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (mb != null && mb.Scratches == s0 && Time.time - g0 < 0.6f && Time.realtimeSinceStartup - r0 < 5f) yield return null;
                due = mb != null && mb.Scratches == s0 + 1;
                if (mb != null) mb.ScratchClearForTest();

                for (int k = 0; k < 2 && mb != null; k++)
                {
                    mb.ScratchStillForTest = true;
                    mb.ScratchForTest();
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.Scratching && Time.time - g < dur + 0.5f && Time.realtimeSinceStartup - r < dur + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        rollHi[k] = Mathf.Max(rollHi[k], mb.ScratchRollNow); rollLo[k] = Mathf.Min(rollLo[k], mb.ScratchRollNow);
                        jigHi = Mathf.Max(jigHi, mb.ScratchJiggleNow); jigLo = Mathf.Min(jigLo, mb.ScratchJiggleNow);
                    }
                    over[k] = mb != null && !mb.Scratching && Time.time - g <= dur + 0.2f;
                }
                gone = mb == null;
            }
            finally { if (mb != null) mb.ScratchClearForTest(); }
            if (gone) { results.Add($"MMOTION_SCRATCH rule={rule} due={due} live=(creature gone mid-test, not judged) {(rule ? "PASS" : "FAIL")}"); yield break; }

            float tilt = P.ScratchTiltDeg, jd = P.ScratchJiggleDeg;
            // each bout leans one way only, and the two lean opposite ways
            float lean0 = Mathf.Abs(rollHi[0]) > Mathf.Abs(rollLo[0]) ? rollHi[0] : rollLo[0];
            float lean1 = Mathf.Abs(rollHi[1]) > Mathf.Abs(rollLo[1]) ? rollHi[1] : rollLo[1];
            bool lean = Mathf.Abs(lean0) > tilt * 0.8f && Mathf.Abs(lean0) <= tilt + eps
                        && Mathf.Abs(lean1) > tilt * 0.8f && Mathf.Abs(lean1) <= tilt + eps
                        && Mathf.Sign(lean0) != Mathf.Sign(lean1)
                        && Mathf.Min(Mathf.Abs(rollHi[0]), Mathf.Abs(rollLo[0])) < eps && Mathf.Min(Mathf.Abs(rollHi[1]), Mathf.Abs(rollLo[1])) < eps;
            bool jig = jd <= 0.5f || (jigHi > jd * 0.3f && jigLo < -jd * 0.3f && jigHi <= jd + eps && jigLo >= -jd - eps);
            bool ok = rule && due && lean && jig && over[0] && over[1];
            results.Add($"MMOTION_SCRATCH rule={rule} due={due} lean={lean}({lean0:0.0},{lean1:0.0}) jiggle={jig}({jigLo:0.0}..{jigHi:0.0}) over={over[0]}/{over[1]} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
