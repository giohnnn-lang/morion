using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_SUNBASK self-test: rules (no bask before it has stood still long enough, at night, in rain past the
    // limit or with the feature off; full on a dry bright day; half at dusk). Live on a creature (the one furthest
    // from her, told it is still, dry and full day): it settles nearly fully; told it is night it rouses back to 0.
    // No live creature or the feature off: reported, not judged.
    public static class SunBaskTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterSunBaskTest(List<string> results)
        {
            bool rule = MonsterBounce.SunBaskTarget(true, 0f, 0f, 0.3f, 5f, 4f) == 1f && MonsterBounce.SunBaskTarget(true, 0f, 0f, 0.3f, 3f, 4f) == 0f
                        && MonsterBounce.SunBaskTarget(true, 1f, 0f, 0.3f, 5f, 4f) == 0f && MonsterBounce.SunBaskTarget(true, 0f, 0.3f, 0.3f, 5f, 4f) == 0f
                        && MonsterBounce.SunBaskTarget(false, 0f, 0f, 0.3f, 5f, 4f) == 0f && Mathf.Abs(MonsterBounce.SunBaskTarget(true, 0.5f, 0f, 0.3f, 5f, 4f) - 0.5f) < 1e-4f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>(); var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.SunBaskEnabled || (c != null && c.IsDead) || (ai != null && (ai.Vanished || ai.FrozenNow))) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var P = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                float sunW = 0f, nightW = 1f;
                var night0 = pick.NightOverride; var wet0 = pick.RainWetOverride;
                try
                {
                    pick.SunBaskStillForTest = true; pick.NightOverride = 0f; pick.RainWetOverride = 0f;
                    float rate = Mathf.Max(0.05f, P.SunBaskRate), g = Time.time, r = Time.realtimeSinceStartup;
                    while (pick != null && Time.time - g < 1f / rate + 0.3f && Time.realtimeSinceStartup - r < 1f / rate + 5f) yield return null;
                    if (pick != null) sunW = pick.SunBaskWeight;
                    if (pick != null) pick.NightOverride = 1f;
                    g = Time.time; r = Time.realtimeSinceStartup;
                    while (pick != null && Time.time - g < 1f / (rate * 4f) + 0.3f && Time.realtimeSinceStartup - r < 5f) yield return null;
                    if (pick != null) nightW = pick.SunBaskWeight;
                }
                finally
                {
                    if (pick != null) { pick.SunBaskStillForTest = false; pick.NightOverride = night0; pick.RainWetOverride = wet0; }
                }
                if (pick == null || (body != null && body.IsDead)) live = "creature gone mid-test (not judged)";
                else
                {
                    liveOk = sunW > 0.85f && nightW < 0.05f;
                    live = $"sun={sunW:0.00} night={nightW:0.00}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_SUNBASK rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
