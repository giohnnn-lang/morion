using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_BEESHY self-test: rules (the shy-away is 0 at both ends and full mid-way, over by 0.8; the shake comes
    // after the shy-away starts and is 0 at both ends, never past 1). Heard: a bee startled right by a free creature
    // starts a shy; one beyond its radius, or a self-test bee, does not. Live: a bee on its right makes it lean away
    // (to its left) near the set amount and step back near the set distance, then shake; a bee on its left leans it
    // the other way; each is over by its length. No free creature / time paused: that part is reported, not judged.
    public static class BeeShyTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterBeeShyTest(List<string> results)
        {
            const float eps = 1e-3f;
            float shakeMax = 0f;
            for (int i = 0; i <= 200; i++) shakeMax = Mathf.Max(shakeMax, MonsterBounce.BeeShyShakeEnv(i / 200f));
            bool rule = MonsterBounce.BeeShyAway(0f) < eps && MonsterBounce.BeeShyAway(0.8f) < eps && MonsterBounce.BeeShyAway(0.95f) < eps
                        && Mathf.Abs(MonsterBounce.BeeShyAway(0.25f) - 1f) < eps
                        && MonsterBounce.BeeShyAway(0.07f) > 0f && MonsterBounce.BeeShyAway(0.07f) < 1f
                        && MonsterBounce.BeeShyShakeEnv(0.2f) < eps && MonsterBounce.BeeShyShakeEnv(0.95f) < eps && MonsterBounce.BeeShyShakeEnv(1f) < eps
                        && Mathf.Abs(MonsterBounce.BeeShyShakeEnv(0.65f) - 1f) < eps && shakeMax <= 1f + eps;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.BeeShyEnabled) continue;
                    if (b.Profile.BeeShyRadius < 1.5f || b.Profile.BeeShySeconds < 0.4f) continue;
                    if (b.BeeShyBarredForTest) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_BEESHY rule={rule} heard/live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var P = mb.Profile;
            bool heard = false, far = false, testBee = false, gone = false;
            float[] leanAway = new float[2], leanWrong = new float[2], stepMax = new float[2], shake = new float[2];
            bool[] over = new bool[2];
            try
            {
                mb.BeeShyClearForTest();
                mb.BeeShyFreeForTest = true;
                Vector3 c = mb.transform.position, r = mb.transform.right; r.y = 0f;
                if (r.sqrMagnitude < 0.01f) r = Vector3.right;
                r.Normalize();
                int s0 = mb.BeeShies;
                MonsterBounce.BeeStartledForTest(c + Vector3.up * 0.5f + r * 1f, false);
                heard = mb.BeeShies == s0 + 1 && mb.BeeShying;
                mb.BeeShyClearForTest();
                mb.BeeShyFreeForTest = true;
                int s1 = mb.BeeShies;
                MonsterBounce.BeeStartledForTest(c + r * 1f, true);
                testBee = mb.BeeShies == s1 && !mb.BeeShying;
                far = !mb.BeeShy(c + r * (P.BeeShyRadius + 2f)) && !mb.BeeShying;

                for (int k = 0; k < 2 && mb != null; k++)
                {
                    mb.BeeShyClearForTest();
                    mb.BeeShyFreeForTest = true;
                    float side = k == 0 ? 1f : -1f;
                    mb.BeeShy(mb.transform.position + r * (1f * side));
                    float len = Mathf.Max(0.2f, P.BeeShySeconds);
                    float g = Time.time, rt = Time.realtimeSinceStartup;
                    while (mb != null && mb.BeeShying && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - rt < len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        float along = Vector3.Dot(mb.BeeShyLeanWorld, r) * -side;   // + = away from the bee
                        leanAway[k] = Mathf.Max(leanAway[k], along); leanWrong[k] = Mathf.Max(leanWrong[k], -along);
                        stepMax[k] = Mathf.Max(stepMax[k], mb.BeeShyStepNow);
                        shake[k] = Mathf.Max(shake[k], Mathf.Abs(mb.BeeShyShakeNow));
                    }
                    over[k] = mb != null && !mb.BeeShying && Time.time - g <= len + 0.2f;
                }
                gone = mb == null;
            }
            finally { if (mb != null) mb.BeeShyClearForTest(); }
            if (gone) { results.Add($"MMOTION_BEESHY rule={rule} heard={heard} far={far} testBee={testBee} live=(creature gone mid-test, not judged) {(rule && heard && far && testBee ? "PASS" : "FAIL")}"); yield break; }

            float ld = P.BeeShyLeanDeg, st = P.BeeShyStep;
            // each side: leans away from the bee near the set amount, never toward it
            bool lean = ld <= 0.5f || (leanAway[0] > ld * 0.8f && leanAway[0] <= ld + eps && leanAway[1] > ld * 0.8f && leanAway[1] <= ld + eps
                                      && leanWrong[0] < eps && leanWrong[1] < eps);
            bool step = st <= 0.01f || (stepMax[0] > st * 0.8f && stepMax[0] <= st + eps && stepMax[1] > st * 0.8f && stepMax[1] <= st + eps);
            bool shook = P.BeeShyShakeDeg <= 0.5f || (shake[0] > P.BeeShyShakeDeg * 0.3f && shake[1] > P.BeeShyShakeDeg * 0.3f);
            bool ok = rule && heard && far && testBee && lean && step && shook && over[0] && over[1];
            results.Add($"MMOTION_BEESHY rule={rule} heard={heard} far={far} testBee={testBee} lean={lean}({leanAway[0]:0.0},{leanAway[1]:0.0}) "
                        + $"step={step}({stepMax[0]:0.00},{stepMax[1]:0.00}) shake={shook}({shake[0]:0.0},{shake[1]:0.0}) over={over[0]}/{over[1]} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
