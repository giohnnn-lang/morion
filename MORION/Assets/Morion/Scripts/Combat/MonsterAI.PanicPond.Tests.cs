using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterPanicPondTests
    {
        // MMOTION_PANICPOND: rules (the nearest pond within reach is chosen, one beyond reach is not; the heading turns
        // toward the water by the share). On a real creature, with a test pond set a few metres to its side and a
        // panic started by the test: it heads for the pond and drifts toward that side; then everything is put back.
        [AddonSelfTest]
        static IEnumerator MonsterPanicPondTest(List<string> results)
        {
            var ponds = new List<PondSpec>
            {
                new PondSpec { Center = new Vector2(10f, 0f), Radius = 3f },
                new PondSpec { Center = new Vector2(0f, 6f), Radius = 2f },
                new PondSpec { Center = new Vector2(-40f, 0f), Radius = 3f },
            };
            bool near = MonsterAI.NearestPond(Vector3.zero, ponds, 14f, out var aim) && Mathf.Abs(aim.z - 6f) < 1e-3f && Mathf.Abs(aim.x) < 1e-3f;
            bool far = !MonsterAI.NearestPond(new Vector3(-80f, 0f, 60f), ponds, 14f, out _) && !MonsterAI.NearestPond(Vector3.zero, null, 14f, out _);
            Vector3 half = MonsterAI.PondSteer(Vector3.forward, Vector3.right, 0.5f);
            bool steer = Mathf.Abs(Vector3.Angle(half, Vector3.forward) - 45f) < 1f
                         && Vector3.Angle(MonsterAI.PondSteer(Vector3.forward, Vector3.right, 1f), Vector3.right) < 0.5f
                         && Vector3.Angle(MonsterAI.PondSteer(Vector3.forward, Vector3.right, 0f), Vector3.forward) < 0.5f;
            bool rules = near && far && steer;
            string ruleText = $"near={near} far={far} steer={steer}";

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            var her = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else if (her != null)
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.IsElite || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Dreading
                        || ai.Panicking || ai.Fleeing || ai.FallenFlinching || ai.Noticing || ai.GivingUp || ai.Lurking || ai.Charging || ai.Motion == null || ai.Data.MoveSpeed <= 0f || !ai.Motion.PanicPondEnabled) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    var M = pick.Motion;
                    Vector3 away = home - her.transform.position; away.y = 0f;
                    if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, away.normalized);
                    float reach = Mathf.Max(0f, M.PanicPondReach);
                    float off = Mathf.Clamp(reach * 0.5f + 2f, 3f, reach + 2f);
                    Vector3 c = home + side * off;
                    int runs0 = pick.PondRuns;
                    try
                    {
                        MonsterAI.PanicPondLiveForTest = true;
                        MonsterAI.PondsOverrideForTest = new List<PondSpec> { new PondSpec { Center = new Vector2(c.x, c.z), Radius = 2f } };
                        // Settle it first so no other state (a fresh notice, giving up, a bite under way) holds the
                        // panic back: aware of her if she is within its forget range, unaware (and so no notice) beyond it.
                        Vector3 toHer = her.transform.position - home; toHer.y = 0f;
                        float forget = pick.Data.SightRange * Mathf.Max(1f, M.NoticeForgetMul);
                        pick.ResetForTest(home, toHer.magnitude <= forget || pick.Provoked);
                        pick.ParryClearForTest();
                        pick.WaryClearForTest();
                        int steps0 = pick.PanicStepsForTest;
                        pick.PanicMeantForTest = Vector3.zero; pick.PanicCcOffForTest = false;
                        pick.ForcePanicForTest();
                        bool heading = false;
                        float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                        float span = Mathf.Min(0.8f, Mathf.Max(0.2f, M.PanicSeconds * 0.6f));
                        while (pick.Panicking && Time.time - g0 < span && Time.realtimeSinceStartup - r0 < span + 3f && pick.RunsForTest)
                        {
                            if (pick.HeadingToPond) heading = true;
                            yield return null;
                        }
                        int steps = pick.PanicStepsForTest - steps0;
                        float gt = Time.time - g0;
                        if (!pick.RunsForTest) live = "interrupted (not judged)";
                        else if (steps < 3) live = $"panic held by another state, steps={steps} lurk={pick.Lurking} stag={pick.Staggered} notice={pick.Noticing} giveup={pick.GivingUp} atk={pick.Attacking} (not judged)";
                        else
                        {
                            // The pond only steers the run; how far the body gets is the controller's and the ground's
                            // business (MMOTION_BURNPANIC checks the run itself). So the drift is judged on the move the
                            // panic asked for, and the body's own drift is shown beside it.
                            Vector3 moved = pick.transform.position - home; moved.y = 0f;
                            float lateral = Vector3.Dot(moved, side);
                            Vector3 meant = pick.PanicMeantForTest; meant.y = 0f;
                            float want = Vector3.Dot(meant, side);
                            bool counted = pick.PondRuns == runs0 + 1;
                            string info = $"heading={heading} counted={counted} want={want:0.##} lateral={lateral:0.##} steps={steps} gt={gt:0.##} ts={Time.timeScale:0.##} ccOff={pick.PanicCcOffForTest}";
                            if (gt < span * 0.5f) live = $"{info} time held (not judged)";
                            else
                            {
                                bool drifted = M.PanicPondShare < 0.2f || M.PanicSpeedMul <= 0f || want > 0.3f;
                                liveOk = heading && counted && drifted;
                                live = info;
                            }
                        }
                    }
                    finally
                    {
                        MonsterAI.PanicPondClearForTest();
                        pick.EndPanicForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_PANICPOND {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
