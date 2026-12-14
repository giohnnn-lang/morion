using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_NUZZLE self-test: rules (gaps spread 0.6..1.4 of the set time; the lean eases in and out and is 0 at
    // both ends; the face turns toward the neighbour but no further than the set angle; the rub goes both ways; only a
    // neighbour inside the radius and closer than the best so far counts). Live on two free creatures made to nuzzle:
    // midway the first leans toward the second, the second leans back toward the first (less), and both are done and
    // upright once the set time is over. Fewer than two creatures / time paused: reported, not judged.
    public static class NuzzleTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterNuzzleTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(MonsterBounce.NuzzleGap(10f, 0f) - 6f) < eps && Mathf.Abs(MonsterBounce.NuzzleGap(10f, 1f) - 14f) < eps
                        && Mathf.Abs(MonsterBounce.NuzzleEnvelope(0f)) < eps && Mathf.Abs(MonsterBounce.NuzzleEnvelope(1f)) < eps
                        && Mathf.Abs(MonsterBounce.NuzzleEnvelope(0.5f) - 1f) < eps && MonsterBounce.NuzzleEnvelope(0.1f) < 0.9f
                        && Mathf.Abs(MonsterBounce.NuzzleTurn(1f, 1f, 90f) - 45f) < 0.01f
                        && Mathf.Abs(MonsterBounce.NuzzleTurn(1f, 0f, 30f) - 30f) < eps
                        && Mathf.Abs(MonsterBounce.NuzzleTurn(-1f, 0f, 30f) + 30f) < eps
                        && Mathf.Abs(MonsterBounce.NuzzleTurn(0f, 0f, 30f)) < eps
                        && MonsterBounce.NuzzleRub(0.125f, 2f) > 0.99f && MonsterBounce.NuzzleRub(0.375f, 2f) < -0.99f
                        && MonsterBounce.NuzzleCloser(1f, 2f, 2.2f) && !MonsterBounce.NuzzleCloser(3f, 9f, 2.2f)
                        && !MonsterBounce.NuzzleCloser(1.5f, 1f, 2.2f) && !MonsterBounce.NuzzleCloser(0f, 9f, 2.2f);

            MonsterBounce a = null, b = null;
            if (Time.timeScale >= 0.05f)
                foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var mb = m.GetComponent<MonsterBounce>();
                    if (mb == null || !mb.isActiveAndEnabled || mb.Profile == null || !mb.Profile.NuzzleEnabled) continue;
                    if (mb.Profile.NuzzleLeanDeg < 2f || mb.Profile.NuzzleSeconds < 0.4f) continue;
                    if (a == null) a = mb;
                    else if ((mb.transform.position - a.transform.position).sqrMagnitude > 0.04f) { b = mb; break; }
                }
            if (a == null || b == null)
            {
                results.Add($"MMOTION_NUZZLE rule={rule} live=(not judged: fewer than two creatures or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var P = a.Profile;
            bool started = false, both = false, endedA = false, endedB = false;
            float towardA = 0f, towardB = 0f, leanA = 0f, leanB = 0f, afterLean = 1f;
            try
            {
                a.NuzzleClearForTest(); b.NuzzleClearForTest();
                a.NuzzleFreeForTest = true; b.NuzzleFreeForTest = true;
                started = a.NuzzleWithForTest(b);
                both = a.Nuzzling && b.Nuzzling && b.NuzzleAnswering && !a.NuzzleAnswering && a.NuzzlePartner == b && b.NuzzlePartner == a;
                float dur = Mathf.Max(0.2f, P.NuzzleSeconds);
                float r = Time.realtimeSinceStartup;
                while (a != null && b != null && a.Nuzzling && a.NuzzleAgeForTest < dur * 0.5f && Time.realtimeSinceStartup - r < dur + 5f) yield return null;
                if (a == null || b == null) { results.Add($"MMOTION_NUZZLE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                Vector3 ab = b.transform.position - a.transform.position; ab.y = 0f;
                leanA = a.NuzzleLeanWorld.magnitude; leanB = b.NuzzleLeanWorld.magnitude;
                if (ab.sqrMagnitude > 1e-6f)
                {
                    ab.Normalize();
                    towardA = leanA > 1e-4f ? Vector3.Dot(a.NuzzleLeanWorld / leanA, ab) : 0f;
                    towardB = leanB > 1e-4f ? Vector3.Dot(b.NuzzleLeanWorld / leanB, -ab) : 0f;
                }
                r = Time.realtimeSinceStartup;
                while (a != null && b != null && (a.Nuzzling || b.Nuzzling) && Time.realtimeSinceStartup - r < dur + 5f) yield return null;
                if (a == null || b == null) { results.Add($"MMOTION_NUZZLE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                endedA = !a.Nuzzling; endedB = !b.Nuzzling;
                yield return null;
                if (a == null || b == null) { results.Add($"MMOTION_NUZZLE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                afterLean = a.NuzzleLeanWorld.magnitude + b.NuzzleLeanWorld.magnitude;
            }
            finally
            {
                if (a != null) a.NuzzleClearForTest();
                if (b != null) b.NuzzleClearForTest();
            }
            bool live = started && both && endedA && endedB && afterLean < eps
                        && leanA > 0.5f && towardA > 0.7f
                        && (P.NuzzleAnswerShare <= 0f || (leanB > 0.2f && towardB > 0.7f && leanB < leanA + eps));
            bool ok = rule && live;
            results.Add($"MMOTION_NUZZLE rule={rule} started={started} both={both} leanA={leanA:F2} towardA={towardA:F2} leanB={leanB:F2} towardB={towardB:F2} ended={endedA}/{endedB} after={afterLean:F3} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
