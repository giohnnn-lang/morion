using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterRainShakeTests
    {
        // MMOTION_RAINSHAKE: rules (only listed species; only after a real soaking; only once the rain has stopped;
        // the fox is on the default list, the slime is not); live: a creature soaked long enough shakes itself (the
        // shake-off twist) within the delay after the rain stops, once; one that was only in a passing drizzle does not.
        [AddonSelfTest]
        static IEnumerator RainShakeTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool rule = MonsterBounce.RainShakeSpeciesOf(D, "fox") && !MonsterBounce.RainShakeSpeciesOf(D, "slime") && !MonsterBounce.RainShakeSpeciesOf(D, "")
                        && MonsterBounce.RainShakeDue(true, true, 7f, 6f, 0.1f, 0.15f)
                        && !MonsterBounce.RainShakeDue(true, true, 3f, 6f, 0.1f, 0.15f)
                        && !MonsterBounce.RainShakeDue(true, true, 7f, 6f, 0.5f, 0.15f)
                        && !MonsterBounce.RainShakeDue(true, false, 7f, 6f, 0.1f, 0.15f)
                        && !MonsterBounce.RainShakeDue(false, true, 7f, 6f, 0.1f, 0.15f);
            Object.Destroy(D);

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (!b.isActiveAndEnabled || b.Profile == null || !b.Profile.RainShakeEnabled || !b.Profile.ShakeOffEnabled
                        || (c != null && c.IsDead) || (ai != null && ai.Vanished) || b.ShakingOff) continue;
                    pick = b;
                    if (MonsterBounce.RainShakeSpeciesOf(b.Profile, b.SpeciesId)) break;   // a real furry one if there is one
                }
            if (pick != null)
            {
                var P = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                bool? water = pick.InWaterOverride;
                try
                {
                    pick.InWaterOverride = false;
                    pick.RainShakeAnySpeciesForTest = true;
                    // a drizzle that never soaked it: no shake
                    pick.RainSoakForTest(Mathf.Max(0f, P.RainShakeMinSeconds * 0.3f));
                    pick.RainWetOverride = 0f;
                    yield return null; yield return null;
                    bool drizzleCalm = !pick.RainShakePending;

                    int r0 = pick.RainShakes;
                    pick.RainSoakForTest(P.RainShakeMinSeconds + 0.5f);
                    pick.RainWetOverride = 1f;
                    yield return null;
                    pick.RainWetOverride = 0f;   // the rain stops
                    float peakYaw = 0f, shookAt = -1f;
                    float g0 = Time.time, r00 = Time.realtimeSinceStartup;
                    float total = Mathf.Max(P.RainShakeDelay.x, P.RainShakeDelay.y) + P.ShakeOffSeconds + 0.6f;
                    while (Time.time - g0 < total && Time.realtimeSinceStartup - r00 < total + 5f)
                    {
                        yield return null;
                        if (pick == null || (body != null && body.IsDead)) break;
                        if (shookAt < 0f && pick.RainShakes > r0) shookAt = Time.time - g0;
                        peakYaw = Mathf.Max(peakYaw, Mathf.Abs(pick.ShakeYawNow));
                    }
                    if (pick == null || (body != null && body.IsDead)) live = "creature gone (not judged)";
                    else
                    {
                        bool once = pick.RainShakes == r0 + 1 && !pick.RainShakePending;
                        bool timed = shookAt >= 0f && shookAt <= Mathf.Max(P.RainShakeDelay.x, P.RainShakeDelay.y) + 0.2f;
                        liveOk = drizzleCalm && once && timed && peakYaw > P.ShakeOffYawDeg * 0.5f;
                        live = $"{pick.SpeciesId} drizzleCalm={drizzleCalm} once={once} at={shookAt:F2}s yaw={peakYaw:F1}/{P.ShakeOffYawDeg:F0}";
                    }
                }
                finally
                {
                    if (pick != null) { pick.RainShakeClearForTest(); pick.InWaterOverride = water; }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_RAINSHAKE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
