using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterThawShakeTests
    {
        // MMOTION_THAWSHAKE: rules (the chips come half at the first mark and the rest at the second, none before; the
        // boss shakes by its share). Live on a real creature: frozen and then let thaw on its own, it starts one shake
        // as the ice finishes melting, twists side to side, flings all its chips, stands where it is while it shakes
        // and is free again after. A creature that was shattered or force-thawed does not shake (the freeze test's
        // force thaw goes through the same path). It is put back where it was. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterThawShakeTest(List<string> results)
        {
            int c0 = MonsterBounce.ThawChipsBetween(0f, 0.29f, 14, 0.3f, 0.6f);
            int c1 = MonsterBounce.ThawChipsBetween(0.29f, 0.31f, 14, 0.3f, 0.6f);
            int c2 = MonsterBounce.ThawChipsBetween(0.31f, 0.7f, 14, 0.3f, 0.6f);
            int both = MonsterBounce.ThawChipsBetween(0f, 1f, 15, 0.3f, 0.6f);
            bool chips = c0 == 0 && c1 == 7 && c2 == 7 && both == 15 && MonsterBounce.ThawChipsBetween(0.5f, 0.4f, 14, 0.3f, 0.6f) == 0;
            bool share = Mathf.Abs(MonsterBounce.ThawShare(true, 0.5f) - 0.5f) < 1e-4f && MonsterBounce.ThawShare(false, 0.5f) == 1f;
            bool rules = chips && share;
            string ruleText = $"chips={chips} share={share}";

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen || HitFeedback.Instance == null) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null; MonsterBounce mb = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    var b = ai.GetComponent<MonsterBounce>();
                    if (!ai.RunsForTest || b == null || b.Visual == null || b.Profile == null || !b.Profile.ThawShakeEnabled
                        || ai.FreezeBusy || ai.FrozenNow || b.ThawShaking || ai.Launching || ai.Panicking || ai.Dreading) continue;
                    pick = ai; mb = b; break;
                }
                if (pick != null)
                {
                    var body = pick.GetComponent<Combatant>();
                    var P = mb.Profile;
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    Frozen fz = null;
                    try
                    {
                        var old = pick.GetComponent<Frozen>();
                        if (old != null) old.ClearCooldownForTest();
                        int n0 = mb.ThawShakes;
                        fz = Frozen.TryFreeze(body, true);
                        if (fz == null) live = "busy (not judged)";
                        else
                        {
                            yield return null;
                            fz.ThawNowForTest();
                            float r0 = Time.realtimeSinceStartup;
                            while ((fz.Holding || fz.Thawing) && Time.realtimeSinceStartup - r0 < 3f && pick.RunsForTest) yield return null;
                            bool started = mb.ThawShakes == n0 + 1 && mb.ThawShaking;
                            bool heldNow = pick.FrozenNow == false && mb.ThawHolds == P.ThawShakeHold;
                            Vector3 at = pick.transform.position; at.y = 0f;
                            float maxYaw = 0f, moved = 0f;
                            r0 = Time.realtimeSinceStartup;
                            while (mb.ThawShaking && Time.realtimeSinceStartup - r0 < P.ThawShakeSeconds + 3f && pick.RunsForTest)
                            {
                                maxYaw = Mathf.Max(maxYaw, Mathf.Abs(mb.ThawYawNow));
                                Vector3 p = pick.transform.position; p.y = 0f;
                                moved = Mathf.Max(moved, (p - at).magnitude);
                                yield return null;
                            }
                            if (!pick.RunsForTest || body.IsDead) live = "interrupted (not judged)";
                            else
                            {
                                float want = P.ThawShakeYawDeg * MonsterBounce.ThawShare(pick.Heavy, P.ThawShakeBossShare) * 0.5f;
                                bool twisted = maxYaw > want;
                                bool flung = mb.ThawChipsShown == Mathf.Max(0, P.ThawChips);
                                bool stood = !P.ThawShakeHold || moved < 0.05f;
                                bool ended = !mb.ThawShaking && !mb.ThawHolds;
                                liveOk = started && heldNow && twisted && flung && stood && ended;
                                live = $"on={pick.Data.Id} started={started} held={heldNow} twisted={twisted}({maxYaw:0.#}) chips={flung}({mb.ThawChipsShown}) stood={stood}({moved:0.###}) ended={ended}";
                            }
                        }
                    }
                    finally
                    {
                        if (fz != null) { fz.ForceThawForTest(); fz.ClearCooldownForTest(); }
                        mb.StopThawShakeForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_THAWSHAKE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
