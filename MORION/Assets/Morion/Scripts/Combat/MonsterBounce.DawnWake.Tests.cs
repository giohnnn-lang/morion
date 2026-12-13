using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_DAWNWAKE self-test: rule (only a creature that dozed off, now awake, with the night over and nothing
    // going on). Live on a calm creature (pretending it dozed off): with the night pretended still deep it does not
    // stretch; with the night pretended over it stretches once, rearing its face up close to the full angle, and is
    // over by its length. No calm creature / time paused / wake off: reported, not judged.
    public static class DawnWakeTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterDawnWakeTest(List<string> results)
        {
            bool rule = MonsterBounce.DawnWakeDue(true, 0.05f, 0.1f, 0.2f, 0.3f, false) && !MonsterBounce.DawnWakeDue(false, 0.05f, 0.1f, 0.2f, 0.3f, false)
                        && !MonsterBounce.DawnWakeDue(true, 0.4f, 0.1f, 0.2f, 0.3f, false) && !MonsterBounce.DawnWakeDue(true, 0.05f, 0.1f, 0.8f, 0.3f, false)
                        && !MonsterBounce.DawnWakeDue(true, 0.05f, 0.1f, 0.2f, 0.3f, true);

            string live = "live=(not judged: no calm creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.DawnWakeEnabled || b.Profile.DawnWakeRearDeg <= 1f
                        || b.Energy > 0.3f || a.Vanished || a.FrozenNow || a.Attacking || a.Noticing || a.Provoked) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool nightQuiet = false, woke = false, over = false; float up = 0f;
                var P = mb.Profile;
                float len = Mathf.Max(0.1f, P.DawnWakeSeconds);
                float? keepNight = mb.NightOverride;
                try
                {
                    mb.DawnWakeClearForTest();
                    int n0 = mb.DawnWakes;
                    mb.NightOverride = 1f;
                    mb.DawnWakeArmForTest();
                    for (int i = 0; i < 3; i++) yield return null;
                    nightQuiet = mb != null && mb.DawnWakes == n0;
                    if (mb != null)
                    {
                        mb.NightOverride = 0f;
                        mb.DawnWakeArmForTest();
                        float g = Time.time, r = Time.realtimeSinceStartup;
                        float settle = 3f;   // its drowsiness, if any, fades out first
                        while (mb != null && mb.DawnWakes == n0 && Time.time - g < settle && Time.realtimeSinceStartup - r < settle + 4f) yield return null;
                        woke = mb != null && mb.DawnWakes == n0 + 1;
                        g = Time.time; r = Time.realtimeSinceStartup;
                        while (mb != null && mb.DawnWaking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                        {
                            up = Mathf.Max(up, mb.DawnWakePitchNow);
                            yield return null;
                        }
                        over = woke && mb != null && !mb.DawnWaking && Time.time - g <= len + 0.2f;
                    }
                }
                finally { if (mb != null) { mb.NightOverride = keepNight; mb.DawnWakeClearForTest(); } }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    bool rose = up > P.DawnWakeRearDeg * 0.9f && up <= P.DawnWakeRearDeg + 1e-3f;
                    liveOk = nightQuiet && woke && rose && over;
                    live = $"nightQuiet={nightQuiet} woke={woke} rose={rose}({up:0.0}) over={over}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_DAWNWAKE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
