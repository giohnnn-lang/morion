using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_FLYPOUNCE self-test: rules (springs only when on, watching, the butterfly close along the ground and above
    // its eyes, standing about, alive and past the wait; the hop is 0 at both ends and 1 halfway; the snap only around
    // the top). Live on a creature told it watches a butterfly: one off to the side gets no hop; one right over it
    // gets a single hop (counted, close to its full height, its face snapping forward at the top) that is over in
    // time, and no second hop before the wait. No creature, time paused or it is on the move: reported, not judged.
    public static class FlyPounceTests
    {
        [AddonSelfTest]
        static IEnumerator FlyPounceTest(List<string> results)
        {
            bool rule = MonsterBounce.FlyPounceDue(true, true, 0.5f, 0.9f, 0.5f, 0.1f, 0.35f, false, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(false, true, 0.5f, 0.9f, 0.5f, 0.1f, 0.35f, false, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(true, false, 0.5f, 0.9f, 0.5f, 0.1f, 0.35f, false, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(true, true, 1.5f, 0.9f, 0.5f, 0.1f, 0.35f, false, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(true, true, 0.5f, 0.9f, -0.1f, 0.1f, 0.35f, false, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(true, true, 0.5f, 0.9f, 0.5f, 0.6f, 0.35f, false, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(true, true, 0.5f, 0.9f, 0.5f, 0.1f, 0.35f, true, 5f, 4f)
                        && !MonsterBounce.FlyPounceDue(true, true, 0.5f, 0.9f, 0.5f, 0.1f, 0.35f, false, 3f, 4f)
                        && MonsterBounce.FlyPounceHop(0f) == 0f && MonsterBounce.FlyPounceHop(1f) == 0f && Mathf.Abs(MonsterBounce.FlyPounceHop(0.5f) - 1f) < 1e-4f
                        && MonsterBounce.FlyPounceSnap(0.3f) == 0f && MonsterBounce.FlyPounceSnap(0.7f) == 0f && Mathf.Abs(MonsterBounce.FlyPounceSnap(0.5f) - 1f) < 1e-4f;

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.FlyPounceEnabled || b.Profile.FlyPounceHeight < 0.05f
                        || b.Profile.FlyPounceRange < 0.3f || b.Profile.FlyPounceCooldown < 1f || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null && mb.Energy > mb.Profile.FlyPounceMaxEnergy) live = "live=(creature on the move, not judged)";
            else if (pick != null)
            {
                var P = mb.Profile;
                bool aside = false, hopped = false, snapped = false, over = false, once = false, gone = false;
                float lift = 0f, snap = 0f;
                float len = Mathf.Max(0.05f, P.FlyPounceSeconds);
                try
                {
                    mb.FlyPounceClearForTest();
                    var t = pick.transform;
                    Vector3 p0 = t.position, high = Vector3.up * (P.FlyPounceEyeHeight + 0.6f);
                    int n0 = mb.FlyPounces;
                    mb.FlyPounceSpotForTest = p0 + Vector3.right * (P.FlyPounceRange + 1f) + high;
                    for (int i = 0; i < 5; i++) yield return null;
                    gone = mb == null;
                    aside = !gone && mb.FlyPounces == n0 && !mb.FlyPouncing;

                    if (!gone) mb.FlyPounceSpotForTest = p0 + Vector3.right * (P.FlyPounceRange * 0.3f) + high;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (!gone && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (mb == null) { gone = true; break; }
                        lift = Mathf.Max(lift, mb.FlyPounceLiftNow);
                        snap = Mathf.Max(snap, mb.FlyPounceSnapNow);
                        if (mb.FlyPounces > n0 && !mb.FlyPouncing) break;
                    }
                    if (!gone)
                    {
                        hopped = mb.FlyPounces == n0 + 1 && lift > P.FlyPounceHeight * 0.8f && lift <= P.FlyPounceHeight + 1e-3f;
                        snapped = P.FlyPounceSnapDeg <= 0.5f || (snap > P.FlyPounceSnapDeg * 0.8f && snap <= P.FlyPounceSnapDeg + 1e-3f);
                        over = !mb.FlyPouncing && Time.time - g <= len + 0.25f;
                    }
                    float watch = Mathf.Min(0.5f, P.FlyPounceCooldown * 0.5f);
                    g = Time.time; r = Time.realtimeSinceStartup;
                    while (!gone && Time.time - g < watch && Time.realtimeSinceStartup - r < watch + 5f) { yield return null; if (mb == null) gone = true; }
                    once = !gone && mb.FlyPounces == n0 + 1;
                }
                finally
                {
                    if (mb != null) mb.FlyPounceClearForTest();
                }
                liveOk = gone || (aside && hopped && snapped && over && once);
                live = gone ? "live=(creature gone mid-test, not judged)" : $"aside={aside} hopped={hopped}({lift:0.00}) snapped={snapped}({snap:0.0}) over={over} once={once}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_FLYPOUNCE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
