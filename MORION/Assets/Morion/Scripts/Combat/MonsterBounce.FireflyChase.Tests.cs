using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_FIREFLYCHASE self-test: rules (only at night, standing about and free; a hop only for one close along the
    // ground and above its eyes, past the wait; the hop is 0 at both ends and full halfway). Live on a free creature
    // with a firefly pretended: one far off is not followed; one drifting just over its head beside it is followed
    // (its face turns that way) and it hops at it, then lands. No creature or fireflies / time paused: reported, not judged.
    public static class FireflyChaseTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterFireflyChaseTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = MonsterBounce.FireflyChaseOn(true, 0.8f, 0.5f, 0.05f, false)
                        && !MonsterBounce.FireflyChaseOn(true, 0.3f, 0.5f, 0.05f, false)
                        && !MonsterBounce.FireflyChaseOn(true, 0.8f, 0.5f, 0.5f, false)
                        && !MonsterBounce.FireflyChaseOn(true, 0.8f, 0.5f, 0.05f, true)
                        && !MonsterBounce.FireflyChaseOn(false, 0.8f, 0.5f, 0.05f, false)
                        && MonsterBounce.FireflyHopDue(0.6f, 1.1f, 0.3f, 10f, 5f)
                        && !MonsterBounce.FireflyHopDue(1.5f, 1.1f, 0.3f, 10f, 5f)
                        && !MonsterBounce.FireflyHopDue(0.6f, 1.1f, -0.1f, 10f, 5f)
                        && !MonsterBounce.FireflyHopDue(0.6f, 1.1f, 0.3f, 4f, 5f)
                        && Mathf.Abs(MonsterBounce.FireflyHopShare(0f)) < eps && Mathf.Abs(MonsterBounce.FireflyHopShare(1f)) < eps
                        && Mathf.Abs(MonsterBounce.FireflyHopShare(0.5f) - 1f) < eps;

            var motes = AmbientMotes.Instance;
            MonsterBounce mb = null;
            if (motes != null && Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.FireflyChaseEnabled) continue;
                    if (b.Profile.FireflyChaseRadius < 1.2f || b.Profile.FireflyChaseHopReach < 0.5f) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_FIREFLYCHASE rule={rule} live=(not judged: no free creature, no fireflies or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = mb.Profile;
            bool farNo = false, watched = false, turned = false, hopped = false, landed = false;
            float lift = 0f, turn = 0f;
            try
            {
                mb.FireflyChaseClearForTest();
                mb.FireflyChaseFreeForTest = true;
                int c0 = mb.FireflyChases, h0 = mb.FireflyHops;
                motes.FireflyForTest = mb.transform.position + Vector3.right * (P.FireflyChaseRadius + 3f) + Vector3.up * P.FlyPounceEyeHeight;
                float r = Time.realtimeSinceStartup, g = Time.time;
                while (mb != null && Time.time - g < 0.6f && Time.realtimeSinceStartup - r < 5f) yield return null;
                if (mb == null) { results.Add($"MMOTION_FIREFLYCHASE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                farNo = !mb.FireflyWatching && mb.FireflyChases == c0 && mb.FireflyHops == h0;

                Vector3 side = mb.transform.right; side.y = 0f; side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
                motes.FireflyForTest = mb.transform.position + side * (P.FireflyChaseHopReach * 0.5f) + Vector3.up * (P.FlyPounceEyeHeight + 0.35f);
                float hop = Mathf.Max(0.05f, P.FireflyChaseHopSeconds);
                r = Time.realtimeSinceStartup; g = Time.time;
                while (mb != null && Time.time - g < 1.5f + hop && Time.realtimeSinceStartup - r < 8f)
                {
                    yield return null;
                    if (mb == null) break;
                    if (mb.FireflyWatching) watched = true;
                    if (mb.FireflyHopping) hopped = true;
                    lift = Mathf.Max(lift, mb.FireflyHopLiftNow);
                    if (Mathf.Abs(mb.FireflyTurnNow) > Mathf.Abs(turn)) turn = mb.FireflyTurnNow;
                    if (hopped && !mb.FireflyHopping && Time.time - g > 0.6f) break;
                }
                if (mb == null) { results.Add($"MMOTION_FIREFLYCHASE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                landed = hopped && !mb.FireflyHopping;
                // the firefly sits on its right: the face turns that way (a positive turn), at least half the way allowed
                turned = P.FireflyChaseTurnDeg <= 1f || turn > Mathf.Min(P.FireflyChaseTurnDeg, 90f) * 0.5f;
                hopped = hopped && mb.FireflyHops > h0;
            }
            finally { if (mb != null) mb.FireflyChaseClearForTest(); motes.FireflyForTest = null; }
            bool ok = rule && farNo && watched && turned && hopped && landed && (P.FireflyChaseHopHeight <= 0.01f || lift > P.FireflyChaseHopHeight * 0.9f);
            results.Add($"MMOTION_FIREFLYCHASE rule={rule} farNo={farNo} watched={watched} turn={turn:F1} hopped={hopped} lift={lift:F3} landed={landed} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
