using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_RAINSKID self-test: rules (due only wet, alive, from a run to all but stopped, past the wait; the
    // remembered pace fades; the strength is in by 0.12 and gone at 1; the wobble swings both ways). Live on a creature
    // standing still: with dry ground a remembered run does not make it skid; with wet ground it skids at once (counted),
    // leans back close to the full angle, flattens, wobbles both ways and is over in time; right after, a fresh run
    // memory does not skid again inside the wait. No creature / time paused / skid off: reported, not judged.
    public static class RainSkidTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterRainSkidTest(List<string> results)
        {
            bool rule = MonsterBounce.RainSkidDue(true, 1f, 0.5f, 0.8f, 0.6f, 0.1f, 0.15f, false, 5f, 4f)
                        && !MonsterBounce.RainSkidDue(false, 1f, 0.5f, 0.8f, 0.6f, 0.1f, 0.15f, false, 5f, 4f)
                        && !MonsterBounce.RainSkidDue(true, 0.2f, 0.5f, 0.8f, 0.6f, 0.1f, 0.15f, false, 5f, 4f)
                        && !MonsterBounce.RainSkidDue(true, 1f, 0.5f, 0.4f, 0.6f, 0.1f, 0.15f, false, 5f, 4f)
                        && !MonsterBounce.RainSkidDue(true, 1f, 0.5f, 0.8f, 0.6f, 0.5f, 0.15f, false, 5f, 4f)
                        && !MonsterBounce.RainSkidDue(true, 1f, 0.5f, 0.8f, 0.6f, 0.1f, 0.15f, true, 5f, 4f)
                        && !MonsterBounce.RainSkidDue(true, 1f, 0.5f, 0.8f, 0.6f, 0.1f, 0.15f, false, 3f, 4f)
                        && Mathf.Abs(MonsterBounce.RainSkidPeak(1f, 0.2f, 1f, 0.25f) - 0.75f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.RainSkidPeak(0.3f, 0.5f, 1f, 0.25f) - 0.5f) < 1e-4f
                        && MonsterBounce.RainSkidEnv(0f) == 0f && MonsterBounce.RainSkidEnv(1f) == 0f
                        && Mathf.Abs(MonsterBounce.RainSkidEnv(0.12f) - 1f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.RainSkidEnv(0.56f) - 0.25f) < 1e-4f
                        && MonsterBounce.RainSkidWobble(0f, 2f) == 0f && MonsterBounce.RainSkidWobble(1f, 2f) == 0f
                        && MonsterBounce.RainSkidWobble(0.125f, 2f) > 0.8f && MonsterBounce.RainSkidWobble(0.375f, 2f) < -0.6f;

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.RainSkidEnabled || b.Profile.RainSkidLeanDeg <= 1f
                        || a.Vanished || a.FrozenNow || b.Energy > b.Profile.RainSkidStopEnergy * 0.5f) continue;
                    mb = b; break;
                }
            if (mb != null)
            {
                bool dry = false, skid = false, again = false, over = false;
                float lean = 0f, wl = 0f, wr = 0f, flat = 0f;
                var P = mb.Profile;
                float len = Mathf.Max(0.05f, P.RainSkidSeconds);
                try
                {
                    mb.RainSkidClearForTest();
                    int n0 = mb.RainSkids;
                    mb.RainSkidWetOverride = 0f;
                    mb.RainSkidPeakForTest(1f);
                    yield return null; yield return null;
                    dry = mb != null && mb.RainSkids == n0 && !mb.RainSkidding;
                    if (mb != null)
                    {
                        mb.RainSkidClearForTest();
                        mb.RainSkidWetOverride = 1f;
                        mb.RainSkidPeakForTest(1f);
                        float g = Time.time, r = Time.realtimeSinceStartup;
                        yield return null; yield return null;
                        skid = mb != null && mb.RainSkids == n0 + 1 && mb.RainSkidding;
                        while (mb != null && mb.RainSkidding && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                        {
                            lean = Mathf.Max(lean, mb.RainSkidLeanNow); flat = Mathf.Max(flat, mb.RainSkidFlatNow);
                            wl = Mathf.Max(wl, mb.RainSkidWobbleNow); wr = Mathf.Min(wr, mb.RainSkidWobbleNow);
                            yield return null;
                        }
                        over = mb != null && !mb.RainSkidding && Time.time - g <= len + 0.25f;
                        if (mb != null && Time.time - g < P.RainSkidCooldown - 0.1f)
                        {
                            mb.RainSkidPeakForTest(1f);
                            yield return null; yield return null;
                            again = mb != null && mb.RainSkids == n0 + 1 && !mb.RainSkidding;
                        }
                        else again = true;   // the wait is shorter than the skid: nothing to check
                    }
                }
                finally { if (mb != null) mb.RainSkidClearForTest(); }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    bool leaned = lean > P.RainSkidLeanDeg * 0.85f && lean <= P.RainSkidLeanDeg + 1e-3f;
                    bool flattened = P.RainSkidFlatten <= 0.01f || flat > P.RainSkidFlatten * 0.85f;
                    bool wobbled = P.RainSkidWobbleDeg <= 0.5f || P.RainSkidWobbles < 1f || (wl > P.RainSkidWobbleDeg * 0.3f && wr < -P.RainSkidWobbleDeg * 0.3f);
                    liveOk = dry && skid && leaned && flattened && wobbled && over && again;
                    live = $"dry={dry} skid={skid} leaned={leaned}({lean:0.0}) flat={flattened}({flat:0.00}) wobbled={wobbled}({wr:0.0}..{wl:0.0}) over={over} wait={again}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_RAINSKID rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
