using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_HUDDLE self-test: rules (both must be drowsy enough and near; the lean follows the less drowsy one; the
    // sway's way across the pair is the same from either side). Live on two creatures made to doze as a pair: each
    // leans toward the other, close to fully; awake again, both let go. Fewer than two creatures / time paused:
    // reported, not judged.
    public static class HuddleTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterHuddleTest(List<string> results)
        {
            const float eps = 1e-3f;
            Vector3 pa = new Vector3(1f, 0f, 2f), pb = new Vector3(3f, 0f, 1f);
            bool rule = Mathf.Abs(MonsterBounce.HuddleTarget(true, 0.9f, 0.7f, 0.5f, 1f, 1.9f) - 0.7f) < eps
                        && Mathf.Abs(MonsterBounce.HuddleTarget(true, 0.9f, 0.4f, 0.5f, 1f, 1.9f)) < eps
                        && Mathf.Abs(MonsterBounce.HuddleTarget(true, 0.9f, 0.9f, 0.5f, 2.5f, 1.9f)) < eps
                        && Mathf.Abs(MonsterBounce.HuddleTarget(false, 0.9f, 0.9f, 0.5f, 1f, 1.9f)) < eps
                        && (MonsterBounce.HuddleAcross(pa, pb) - MonsterBounce.HuddleAcross(pb, pa)).sqrMagnitude < 1e-8f
                        && Mathf.Abs(Vector3.Dot(MonsterBounce.HuddleAcross(pa, pb), (pb - pa).normalized)) < eps
                        && Mathf.Abs(MonsterBounce.HuddleSway(0f, 0.2f)) < eps;

            MonsterBounce a = null, b = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var mb = ai.GetComponent<MonsterBounce>();
                    if (mb == null || !mb.isActiveAndEnabled || mb.Profile == null || !mb.Profile.HuddleEnabled || mb.GetComponent<BossPulse>() != null || mb.HuddleBarredForTest) continue;
                    if (mb.Profile.HuddleLeanDeg < 1f) continue;
                    if (a == null) a = mb; else if ((mb.transform.position - a.transform.position).sqrMagnitude > 0.04f) { b = mb; break; }
                }
            if (a == null || b == null)
            {
                results.Add($"MMOTION_HUDDLE rule={rule} live=(not judged: fewer than two creatures or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool leanA = false, leanB = false, letGo = false;
            float wA = 0f, wB = 0f;
            try
            {
                a.HuddleClearForTest(); b.HuddleClearForTest();
                a.HuddleDrowsyForTest = 1f; b.HuddleDrowsyForTest = 1f;
                a.HuddleWithForTest = b; b.HuddleWithForTest = a;
                float rate = Mathf.Max(0.05f, a.Profile.HuddleRate);
                float r = Time.realtimeSinceStartup, g = Time.time;
                while (a != null && b != null && Time.time - g < 1f / rate + 0.5f && Time.realtimeSinceStartup - r < 1f / rate + 6f) yield return null;
                if (a == null || b == null) { results.Add($"MMOTION_HUDDLE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                bool calm = !a.HuddleBarredForTest && !b.HuddleBarredForTest;
                wA = a.HuddleWeight; wB = b.HuddleWeight;
                Vector3 ab = b.transform.position - a.transform.position; ab.y = 0f;
                leanA = wA > 0.95f && Vector3.Dot(a.HuddleLeanWorld.normalized, ab.normalized) > 0.95f;
                leanB = wB > 0.95f && Vector3.Dot(b.HuddleLeanWorld.normalized, -ab.normalized) > 0.95f;
                if (!calm) { results.Add($"MMOTION_HUDDLE rule={rule} live=(not judged: a creature was disturbed mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }

                a.HuddleDrowsyForTest = 0f; b.HuddleDrowsyForTest = 0f;
                r = Time.realtimeSinceStartup; g = Time.time;
                while (a != null && b != null && Time.time - g < 1f / (rate * 3f) + 0.5f && Time.realtimeSinceStartup - r < 6f) yield return null;
                if (a != null && b != null) letGo = a.HuddleWeight < eps && b.HuddleWeight < eps;
            }
            finally { if (a != null) a.HuddleClearForTest(); if (b != null) b.HuddleClearForTest(); }
            bool ok = rule && leanA && leanB && letGo;
            results.Add($"MMOTION_HUDDLE rule={rule} wA={wA:F2} wB={wB:F2} leanA={leanA} leanB={leanB} letGo={letGo} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
