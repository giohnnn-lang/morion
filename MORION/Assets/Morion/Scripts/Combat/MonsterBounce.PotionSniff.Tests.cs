using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_POTIONSNIFF self-test: rules (the nose lift rises by 0.15, holds and is gone at 1; the sniffs come only
    // inside 0.15..0.8 and peak where expected; the smell's delay grows with distance and is capped). Broadcast: a
    // potion drunk beside a creature is smelled and counted; one far outside its radius is not. Live: it waits for the
    // smell, then lifts its nose close to the full angle, sniffs, tilts toward her side, and is over in time.
    // No creature / time paused / sniff off: that part is reported, not judged.
    public static class PotionSniffTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterPotionSniffTest(List<string> results)
        {
            bool rule = MonsterBounce.PotionSniffLift(0f) == 0f && MonsterBounce.PotionSniffLift(1f) == 0f && MonsterBounce.PotionSniffLift(0.5f) == 1f
                        && MonsterBounce.PotionSniffLift(0.07f) > 0f && MonsterBounce.PotionSniffLift(0.07f) < 1f
                        && MonsterBounce.PotionSniffPulse(0.1f, 4f) == 0f && MonsterBounce.PotionSniffPulse(0.9f, 4f) == 0f
                        && Mathf.Abs(MonsterBounce.PotionSniffPulse(0.23125f, 4f) - 0.38268f) < 2e-3f
                        && Mathf.Abs(MonsterBounce.PotionSniffPulse(0.475f, 4f)) < 2e-3f
                        && Mathf.Abs(MonsterBounce.PotionSniffDelay(2f, 4f, 1.2f) - 0.5f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.PotionSniffDelay(20f, 4f, 1.2f) - 1.2f) < 1e-4f;

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.PotionSniffEnabled || b.Profile.PotionSniffLiftDeg <= 1f
                        || b.Profile.PotionSniffRadius < 2f || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool far = false, told = false, waited = false, over = false;
                float up = 0f, pulse = 0f, tilt = 0f, firstAt = -1f;
                var P = mb.Profile;
                float len = Mathf.Max(0.1f, P.PotionSniffSeconds);
                float wait = MonsterBounce.PotionSniffDelay(1.5f, P.PotionSniffScentSpeed, P.PotionSniffMaxWait);
                try
                {
                    var t = pick.transform;
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.PotionSniffClearForTest();
                    int n0 = mb.PotionSniffs;
                    MonsterAI.PotionWhiff(t.position + Vector3.right * (P.PotionSniffRadius + 5f) + Vector3.forward * 0.01f);
                    far = mb.PotionSniffs == n0;
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.PotionSniffClearForTest();
                    Vector3 right = Vector3.Cross(Vector3.up, mb.PotionSniffHeadingForTest);
                    int w0 = MonsterAI.PotionWhiffs;
                    told = MonsterAI.PotionWhiff(t.position + right * 1.5f) >= 1 && MonsterAI.PotionWhiffs == w0 + 1 && mb.PotionSniffs == n0 + 1;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.PotionSniffNow && Time.time - g < wait + len + 0.5f && Time.realtimeSinceStartup - r < wait + len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        if (firstAt < 0f && Mathf.Abs(mb.PotionSniffPitchNow) > 0.01f) firstAt = Time.time - g;
                        up = Mathf.Max(up, mb.PotionSniffPitchNow);
                        pulse = Mathf.Max(pulse, mb.PotionSniffPulseNow);
                        if (Mathf.Abs(mb.PotionSniffTiltNow) > Mathf.Abs(tilt)) tilt = mb.PotionSniffTiltNow;
                    }
                    waited = firstAt >= wait - 0.02f;
                    over = mb != null && !mb.PotionSniffNow && Time.time - g <= wait + len + 0.25f;
                }
                finally
                {
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.PotionSniffClearForTest();
                }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    bool rose = up > P.PotionSniffLiftDeg * 0.9f && up <= P.PotionSniffLiftDeg + 1e-3f;
                    bool sniffed = P.PotionSniffSniffs < 1f || pulse > 0.5f;
                    bool tilted = P.PotionSniffTiltDeg <= 0.5f || (tilt < -P.PotionSniffTiltDeg * 0.9f && tilt >= -P.PotionSniffTiltDeg - 1e-3f);
                    liveOk = far && told && waited && rose && sniffed && tilted && over;
                    live = $"far={far} told={told} waited={waited}({firstAt:0.00}>={wait:0.00}) rose={rose}({up:0.0}) sniffed={sniffed}({pulse:0.00}) tilted={tilted}({tilt:0.0}) over={over}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_POTIONSNIFF rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
