using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_HUMSWAY self-test: rules (the beat is her toe lift over its most, clamped; taps alternate the side; it
    // joins in only near her with her tapping under way; its weight eases in and out). Live on a free creature with
    // the beat driven by hand next to it: it falls into the beat, rocks one way on an even tap and the other way on
    // an odd one near the set roll with a bob near the set height, rests between taps, and eases out once she is
    // driven far away. No free creature / time paused: that part is reported, not judged.
    public static class HumSwayTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterHumSwayTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(MonsterBounce.HumSwayBeat(9f, 18f) - 0.5f) < eps
                        && Mathf.Abs(MonsterBounce.HumSwayBeat(30f, 18f) - 1f) < eps
                        && MonsterBounce.HumSwayBeat(5f, 0f) < eps && MonsterBounce.HumSwayBeat(-3f, 18f) < eps
                        && MonsterBounce.HumSwaySide(4) > 0f && MonsterBounce.HumSwaySide(5) < 0f
                        && MonsterBounce.HumSwayIn(3f, 6f, 0.8f, 0.3f) && !MonsterBounce.HumSwayIn(8f, 6f, 0.8f, 0.3f)
                        && !MonsterBounce.HumSwayIn(3f, 6f, 0.2f, 0.3f) && !MonsterBounce.HumSwayIn(3f, 6f, 0f, 0f)
                        && Mathf.Abs(MonsterBounce.HumSwayFade(0f, true, 2.5f, 0.2f) - 0.5f) < eps
                        && MonsterBounce.HumSwayFade(0.3f, false, 2.5f, 1f) < eps;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.HumSwayEnabled) continue;
                    if (b.Profile.HumSwayRadius < 2f || b.Profile.HumSwayRollDeg < 2f) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_HUMSWAY rule={rule} live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var P = mb.Profile;
            float inW = 0f, rollEven = 0f, rollOdd = 0f, bob = 0f, rest = 1f, outW = 1f;
            try
            {
                mb.HumSwayClearForTest();
                mb.HumSwayFreeForTest = true;
                MonsterBounce.HumSwayDriveForTest = true;
                MonsterBounce.HumSwayHerWeightForTest = 1f;
                MonsterBounce.HumSwayAtForTest = mb.transform.position + Vector3.right * 1.5f;
                MonsterBounce.HumSwayLiftForTest = 0f;
                float fall = 1f / Mathf.Max(0.1f, P.HumSwayFadeRate) + 0.3f;
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (mb != null && mb.HumSwayWeight < 0.999f && Time.time - g < fall + 0.5f && Time.realtimeSinceStartup - r < fall + 5f) yield return null;
                if (mb == null) { results.Add($"MMOTION_HUMSWAY rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                inW = mb.HumSwayWeight;
                // between taps: no lift, no rock
                yield return null; yield return null;
                if (mb == null) { results.Add($"MMOTION_HUMSWAY rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                rest = Mathf.Abs(mb.HumSwayRollNow) + mb.HumSwayBobNow;
                // an even tap at full lift
                MonsterBounce.HumSwayAtForTest = mb.transform.position + Vector3.right * 1.5f;
                MonsterBounce.HumSwayTapsForTest = 2; MonsterBounce.HumSwayLiftForTest = 1f;
                yield return null; yield return null;
                if (mb == null) { results.Add($"MMOTION_HUMSWAY rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                rollEven = mb.HumSwayRollNow; bob = mb.HumSwayBobNow;
                // an odd tap
                MonsterBounce.HumSwayTapsForTest = 3;
                yield return null; yield return null;
                if (mb == null) { results.Add($"MMOTION_HUMSWAY rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                rollOdd = mb.HumSwayRollNow;
                // she walks far off: it eases out
                MonsterBounce.HumSwayAtForTest = mb.transform.position + Vector3.right * (P.HumSwayRadius + 5f);
                g = Time.time; r = Time.realtimeSinceStartup;
                while (mb != null && mb.HumSwayWeight > 0f && Time.time - g < fall + 0.5f && Time.realtimeSinceStartup - r < fall + 5f) yield return null;
                outW = mb != null ? mb.HumSwayWeight : 1f;
            }
            finally
            {
                MonsterBounce.HumSwayDriveOffForTest();
                if (mb != null) mb.HumSwayClearForTest();
            }

            bool live = inW > 0.99f && rest < eps
                        && rollEven > P.HumSwayRollDeg * 0.9f && rollEven < P.HumSwayRollDeg * 1.1f
                        && rollOdd < -P.HumSwayRollDeg * 0.9f && rollOdd > -P.HumSwayRollDeg * 1.1f
                        && (P.HumSwayBob <= 0f || (bob > P.HumSwayBob * 0.9f && bob < P.HumSwayBob * 1.1f))
                        && outW < eps;
            bool ok = rule && live;
            results.Add($"MMOTION_HUMSWAY rule={rule} in={inW:F2} rest={rest:F3} even={rollEven:F1} odd={rollOdd:F1} bob={bob:F3} out={outW:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
