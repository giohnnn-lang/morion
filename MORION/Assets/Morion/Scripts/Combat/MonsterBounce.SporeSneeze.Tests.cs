using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_SPORESNEEZE self-test: the breath-in rule (0 at the start, 1 at its end, eased, clamped). Live on a
    // creature in the scene: spores loosed at its feet (test flag on) start its sneeze and hold its next bite; during
    // the breath in it leans back; then it sneezes (count up) and settles; a second start while sneezing is refused.
    // Its bite wait and sneeze are put back after. No creature, or the feature off: reported, not judged.
    public static class SporeSneezeTests
    {
        [AddonSelfTest]
        static IEnumerator SporeSneezeTest(List<string> results)
        {
            bool rule = MonsterBounce.SneezeInhale(0f, 0.4f) == 0f && Mathf.Abs(MonsterBounce.SneezeInhale(0.4f, 0.4f) - 1f) < 1e-5f
                        && Mathf.Abs(MonsterBounce.SneezeInhale(0.2f, 0.4f) - 0.5f) < 1e-5f && MonsterBounce.SneezeInhale(1f, 0.4f) == 1f
                        && MonsterBounce.SneezeInhale(0.1f, 0f) == 1f;

            MonsterBounce pick = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.SporeSneezeEnabled || b.Sneezing) continue;
                var ai0 = b.GetComponent<MonsterAI>(); var c0 = b.GetComponent<Combatant>();
                if (ai0 == null || ai0.Vanished || (c0 != null && c0.IsDead)) continue;
                pick = b; break;
            }
            string live; bool liveOk;
            if (pick == null) { live = "(not judged: no creature)"; liveOk = true; }
            else
            {
                var ai = pick.GetComponent<MonsterAI>();
                float cd0 = ai.AttackCdForTest;
                bool started = false, held = false, leaned = false, sneezed = false, settled = false, refused = false;
                float maxLean = 0f;
                string note = null;
                try
                {
                    MonsterBounce.SneezeLiveForTest = true;
                    int s0 = pick.Sneezes, h0 = ai.SneezeHolds;
                    int n = MonsterBounce.SneezeAround(pick.transform.position);
                    started = n >= 1 && pick.Sneezing;
                    held = ai.SneezeHolds == h0 + 1 && ai.AttackCdForTest >= pick.Profile.SporeSneezeBiteHold - 1e-4f;
                    refused = !pick.StartSneeze(0f);
                    float span = pick.Profile.SporeSneezeJitter + pick.Profile.SporeSneezeInhale + 1f;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (pick != null && pick.Sneezing && Time.time - g0 < span && Time.realtimeSinceStartup - r0 < span + 3f)
                    {
                        maxLean = Mathf.Max(maxLean, pick.SneezeLeanNow);
                        yield return null;
                    }
                    if (pick == null) note = "(not judged: creature gone)";
                    else
                    {
                        leaned = maxLean > 0.1f || pick.Profile.SporeSneezeInhaleDeg <= 0f;
                        sneezed = pick.Sneezes == s0 + 1;
                        settled = !pick.Sneezing;
                        if (Time.time - g0 < 0.1f && !sneezed) note = "(not judged: time held)";
                    }
                }
                finally
                {
                    MonsterBounce.SneezeLiveForTest = false;
                    if (pick != null) pick.SneezeClearForTest();
                    if (ai != null) ai.AttackCdSetForTest(cd0);
                }
                liveOk = note != null || (started && held && refused && leaned && sneezed && settled);
                live = note ?? $"started={started} held={held} refused={refused} leaned={leaned}({maxLean:0.#}) sneezed={sneezed} settled={settled}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_SPORESNEEZE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
