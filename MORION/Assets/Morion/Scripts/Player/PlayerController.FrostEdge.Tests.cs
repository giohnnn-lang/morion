using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class FrostEdgeTests
    {
        // WEAPON_FROSTEDGE: rules (a frosted hit leaves the stronger of the running slow and its own; the frost thins out
        // over its last seconds); live on her: an ice nova's frost lasts FrostEdgeSeconds, the blade sheds sparkles while
        // it lasts (when a blade is in hand), a blade hit then slows a live creature, and nothing is shed once it is over.
        [AddonSelfTest]
        static IEnumerator FrostEdgeTest(List<string> results)
        {
            bool rule = Mathf.Approximately(PlayerController.FrostEdgeFactor(1f, 0f, 5f, 0.75f), 0.75f)
                        && Mathf.Approximately(PlayerController.FrostEdgeFactor(0.5f, 9f, 5f, 0.75f), 0.5f)
                        && Mathf.Approximately(PlayerController.FrostEdgeFactor(0.5f, 4f, 5f, 0.75f), 0.75f)
                        && PlayerController.FrostEdgeShare(0f, 1f) == 0f && Mathf.Approximately(PlayerController.FrostEdgeShare(3f, 1f), 1f)
                        && Mathf.Approximately(PlayerController.FrostEdgeShare(0.5f, 1f), 0.5f);

            var D = MonsterAI.Feel;
            string live = "no heroine or off (not judged)"; bool liveOk = true;
            var pc = Object.FindFirstObjectByType<PlayerController>();
            var look = pc != null ? pc.GetComponent<EquipLook>() : null;
            if (pc != null && D.FrostEdgeEnabled && Time.timeScale >= 0.05f)
            {
                MonsterAI pick = null;
                foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = m.GetComponent<Combatant>();
                    if (m.isActiveAndEnabled && !m.Vanished && c != null && !c.IsDead) { pick = m; break; }
                }
                float f0 = pick != null ? pick.SlowFactor : 1f, u0 = pick != null ? pick.SlowUntil : 0f;
                bool was = PlayerController.FrostEdgeLiveForTest;
                try
                {
                    pc.FrostEdgeClearForTest();
                    pc.BeginFrostEdge();
                    bool lasts = Mathf.Abs(pc.FrostEdgeLeft - D.FrostEdgeSeconds) < 0.05f;
                    int s0 = look != null ? look.FrostEdgeSparkles : 0;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (Time.time - g < 0.4f && Time.realtimeSinceStartup - r < 4f) yield return null;
                    bool blade = look != null && look.HasBladeForTest;
                    bool sheds = !blade || D.FrostEdgeSparks <= 0 || look.FrostEdgeSparkles > s0;

                    bool slows = true; string slowText = "no creature";
                    if (pick != null)
                    {
                        PlayerController.FrostEdgeLiveForTest = true;
                        int k0 = pc.FrostEdgeChills;
                        pc.BladeHitForTest(pick.GetComponent<Combatant>());
                        slows = pc.FrostEdgeChills == k0 + 1 && pick.SlowFactor <= Mathf.Clamp(D.FrostEdgeSlow, 0.1f, 1f) + 1e-4f && pick.SlowUntil > Time.time;
                        slowText = $"slow={pick.SlowFactor:F2}";
                    }

                    pc.FrostEdgeClearForTest();
                    yield return null;
                    int s1 = look != null ? look.FrostEdgeSparkles : 0;
                    g = Time.time; r = Time.realtimeSinceStartup;
                    while (Time.time - g < 0.3f && Time.realtimeSinceStartup - r < 4f) yield return null;
                    bool stops = look == null || look.FrostEdgeSparkles == s1;
                    liveOk = lasts && sheds && slows && stops;
                    live = $"lasts={lasts} blade={blade} sheds={sheds} {slowText} stops={stops}";
                }
                finally
                {
                    PlayerController.FrostEdgeLiveForTest = was;
                    pc.FrostEdgeClearForTest();
                    if (pick != null) { pick.SlowFactor = f0; pick.SlowUntil = u0; }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"WEAPON_FROSTEDGE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
