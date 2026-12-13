using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_WINDLEAN self-test: rules (no push at or below the threshold, full at a full gust, halfway between is
    // a half push). Live on a creature (the one furthest from her): told a full gust, within a second it leans by
    // nearly the full share, and its tilt points the top toward where the wind blows (world-space check); told a calm
    // day, it settles back to no lean. No live creature or the feature off: reported, not judged.
    public static class WindLeanTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterWindLeanTest(List<string> results)
        {
            bool rule = MonsterBounce.WindPush(0.5f, 0.6f) == 0f && MonsterBounce.WindPush(0.6f, 0.6f) == 0f
                        && Mathf.Abs(MonsterBounce.WindPush(1f, 0.6f) - 1f) < 1e-4f && Mathf.Abs(MonsterBounce.WindPush(0.8f, 0.6f) - 0.5f) < 1e-4f
                        && MonsterBounce.WindPush(2f, 0.6f) == 1f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>(); var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.WindLeanEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                bool leaned = false, toward = false, settled = false; float peak = 0f;
                var body = pick.GetComponent<Combatant>();
                try
                {
                    MonsterBounce.WindGustForTest = 1f;
                    float g = Time.time, r = Time.realtimeSinceStartup, wait = 1f / Mathf.Max(0.1f, pick.Profile.WindLeanFollow) + 0.4f;
                    while (Time.time - g < wait && Time.realtimeSinceStartup - r < wait + 5f) yield return null;
                    if (pick != null && (body == null || !body.IsDead))
                    {
                        peak = pick.WindLeanShare;
                        leaned = peak > 0.9f;
                        // the tilt, turned back to the world, tips the top over toward the wind's heading
                        Vector3 t = pick.WindLeanTilt;
                        Vector3 up = pick.transform.TransformDirection(Quaternion.Euler(t.x, 0f, t.z) * Vector3.up);
                        Vector3 flat = new Vector3(up.x, 0f, up.z);
                        toward = flat.sqrMagnitude > 1e-6f && Vector3.Dot(flat.normalized, MonsterBounce.WindWorld) > 0.9f;
                    }
                    MonsterBounce.WindGustForTest = 0f;
                    g = Time.time; r = Time.realtimeSinceStartup;
                    while (Time.time - g < wait && Time.realtimeSinceStartup - r < wait + 5f) yield return null;
                    settled = pick != null && pick.WindLeanShare < 1e-3f && pick.WindLeanTilt == Vector3.zero;
                }
                finally { MonsterBounce.WindGustForTest = null; }
                if (pick == null || (body != null && body.IsDead)) live = "creature gone mid-test (not judged)";
                else
                {
                    liveOk = leaned && toward && settled;
                    live = $"peak={peak:0.00} leaned={leaned} toward={toward} settled={settled}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_WINDLEAN rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
