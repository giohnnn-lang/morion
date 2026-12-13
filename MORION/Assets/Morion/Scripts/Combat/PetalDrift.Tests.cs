using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class PetalDriftTests
    {
        // ULT_PETALDRIFT: rules (petals let out evenly over the emit time, all by its end, none before it starts;
        // its whole life covers the last petal). Live, far under the map: a drift lets its first petals out, has
        // petals in the air partway, has let all of them out once the emit time is over, and removes itself after.
        [AddonSelfTest]
        static IEnumerator PetalDriftTest(List<string> results)
        {
            bool rule = PetalDrift.DueBy(0f, 70, 1.4f) == 0 && PetalDrift.DueBy(0.75f, 70, 1.5f) == 35 && PetalDrift.DueBy(2f, 70, 1.4f) == 70
                        && PetalDrift.DueBy(0.1f, 70, 0f) == 70 && PetalDrift.DueBy(1f, 0, 1.4f) == 0
                        && PetalDrift.Lifetime(1.4f, 2.6f) > 1.4f + 2.6f;

            string live = "(not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.UltDriftEnabled || D.UltDriftCount <= 0) live = "(not judged: drift off)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                int s0 = PetalDrift.Spawned;
                var p = PetalDrift.Spawn(new Vector3(860f, -480f, -860f), 6f, Color.white, Color.yellow);
                try
                {
                    bool made = p != null && PetalDrift.Spawned == s0 + 1;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    bool airborne = false;
                    float emit = Mathf.Max(0f, D.UltDriftEmitSeconds);
                    while (p != null && Time.time - g0 < emit + 0.15f && Time.realtimeSinceStartup - r0 < emit + 4f) { if (p.Alive > 0) airborne = true; yield return null; }
                    bool all = p != null && p.Emitted == D.UltDriftCount;
                    float life = PetalDrift.Lifetime(D.UltDriftEmitSeconds, D.UltDriftLife) + 1.2f;
                    while (p != null && Time.time - g0 < life && Time.realtimeSinceStartup - r0 < life + 6f) yield return null;
                    bool gone = p == null;
                    liveOk = made && airborne && all && gone;
                    live = $"made={made} airborne={airborne} all={all} gone={gone}";
                }
                finally { if (p != null) Object.Destroy(p.gameObject); }
            }
            bool ok = rule && liveOk;
            results.Add($"ULT_PETALDRIFT rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
