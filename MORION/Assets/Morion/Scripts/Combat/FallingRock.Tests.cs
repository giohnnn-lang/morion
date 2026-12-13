using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RockfallTests
    {
        // BOSS_ROCKFALL: rules (warn, fall, lie, gone in order; the drop starts at RockHeight and ends on the ground;
        // inside means within RockRadius across the ground; a volley only from the boss, enraged unless set otherwise,
        // in range and off cooldown; the first rock on her spot, the rest between RockMinGap and RockSpread, no two
        // on one spot). Live, far above the map with stand-ins: a rock landing on one hurts it by its damage once;
        // a rock landing away from the other does not; the boss's volley makes RockCount rocks around the spot.
        [AddonSelfTest]
        static IEnumerator RockfallTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            M.RockShake = 0f; M.RockDust = 0;
            float w = M.RockWarn, f = M.RockFallTime, l = M.RockLinger;
            bool order = FallingRock.PhaseAt(M, -0.1f, out _) == FallingRock.Phase.Waiting
                      && FallingRock.PhaseAt(M, w * 0.5f, out _) == FallingRock.Phase.Warn
                      && FallingRock.PhaseAt(M, w + f * 0.5f, out _) == FallingRock.Phase.Fall
                      && FallingRock.PhaseAt(M, w + f + l * 0.5f, out _) == FallingRock.Phase.Lie
                      && FallingRock.PhaseAt(M, w + f + l + 0.1f, out _) == FallingRock.Phase.Gone;
            bool drop = Mathf.Abs(FallingRock.FallHeight(M, 0f) - M.RockHeight) < 1e-4f && FallingRock.FallHeight(M, 1f) == 0f
                     && FallingRock.FallHeight(M, 0.5f) > FallingRock.FallHeight(M, 0.8f);
            bool inside = FallingRock.Inside(Vector3.zero, new Vector3(M.RockRadius * 0.9f, 5f, 0f), M.RockRadius)
                       && !FallingRock.Inside(Vector3.zero, new Vector3(M.RockRadius * 1.1f, 0f, 0f), M.RockRadius);
            M.RockOnlyEnraged = true;
            bool due = MonsterAI.RockDue(M, true, true, 3f, 0f) && !MonsterAI.RockDue(M, false, true, 3f, 0f)
                    && !MonsterAI.RockDue(M, true, false, 3f, 0f) && !MonsterAI.RockDue(M, true, true, M.RockRange + 1f, 0f)
                    && !MonsterAI.RockDue(M, true, true, 3f, 0.5f);
            M.RockOnlyEnraged = false;
            due &= MonsterAI.RockDue(M, true, false, 3f, 0f);
            bool spots = MonsterAI.RockSpot(M, 0, 5) == Vector3.zero;
            var seen = new List<Vector3>();
            for (int i = 1; i < 8; i++)
            {
                var s = MonsterAI.RockSpot(M, i, 5);
                float d = new Vector2(s.x, s.z).magnitude;
                spots &= d >= M.RockMinGap - 1e-3f && d <= M.RockSpread + 1e-3f && Mathf.Abs(s.y) < 1e-5f;
                foreach (var o in seen) spots &= (o - s).sqrMagnitude > 1e-4f;
                seen.Add(s);
            }
            bool rules = order && drop && inside && due && spots;

            var center = new Vector3(-20f, 48f, 15f);
            var goA = new GameObject("RockTestStandInA"); goA.SetActive(false);
            goA.transform.position = center + Vector3.right * (M.RockRadius * 0.4f);
            var ca = goA.AddComponent<Combatant>(); ca.SetHealth(500f, 500f);
            var goB = new GameObject("RockTestStandInB"); goB.SetActive(false);
            goB.transform.position = center + Vector3.right * (M.RockRadius + 3f);
            var cb = goB.AddComponent<Combatant>(); cb.SetHealth(500f, 500f);
            var made = new List<FallingRock>();
            bool hurt = false, falling = false, missed = false, faceted = false;
            string volley = "not judged";
            bool volleyOk = true;
            try
            {
                var a = FallingRock.Spawn(center, M, 20f, ca, 0f, 11); made.Add(a);
                var b = FallingRock.Spawn(center, M, 20f, cb, 0f, 12); made.Add(b);
                faceted = a.RockVerts >= 240;
                a.StepForTest(w * 0.5f);
                bool warned = a.Now == FallingRock.Phase.Warn && !a.Landed;
                a.StepForTest(w * 0.5f + f * 0.5f);
                falling = warned && a.Now == FallingRock.Phase.Fall && a.RockHeightShown > 0.1f && a.RockHeightShown < M.RockHeight + 1f;
                a.StepForTest(f * 0.5f + 0.01f);
                float want20 = 20f * Combatant.LastComboMul;   // a live hit chain of hers makes any hit on a creature land harder
                hurt = a.Landed && a.Hit && Mathf.Abs((500f - ca.HP) - want20) < 0.05f;
                a.StepForTest(0.05f);
                hurt &= Mathf.Abs((500f - ca.HP) - want20) < 0.05f;   // once only
                b.StepForTest(w + f + 0.02f);
                missed = b.Landed && !b.Hit && Mathf.Abs(cb.HP - 500f) < 1e-4f;

                MonsterAI boss = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                    if (ai != null && ai.GetComponent<BossPulse>() != null && ai.Motion != null) { boss = ai; break; }
                if (boss != null)
                {
                    var spot = new Vector3(25f, 50f, -25f);
                    var vol = new List<FallingRock>();
                    int n = boss.RockfallForTest(spot, null, vol);
                    made.AddRange(vol);
                    int want = Mathf.Clamp(boss.Motion.RockCount, 0, 12);
                    bool first = vol.Count > 0 && new Vector2(vol[0].Ground.x - spot.x, vol[0].Ground.z - spot.z).magnitude < 1e-3f;
                    volleyOk = n == want && vol.Count == want && (want == 0 || first);
                    volley = $"{n}/{want}";
                }
            }
            finally
            {
                foreach (var r in made) if (r != null) Object.Destroy(r.gameObject);
                Object.Destroy(goA); Object.Destroy(goB); Object.Destroy(M);
            }
            yield return null;
            bool ok = rules && hurt && falling && missed && faceted && volleyOk;
            results.Add($"BOSS_ROCKFALL order={order} drop={drop} inside={inside} due={due} spots={spots} falling={falling} hurt={hurt} missed={missed} faceted={faceted} volley={volley} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
