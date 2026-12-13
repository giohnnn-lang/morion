using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_DAWNDREAD self-test: rules (no cower without a gather, outside the reach or with the feature off; it
    // grows with the gather, full at its end). Live on a creature (the one furthest from her, told a gather is at its
    // end with it inside): it cowers nearly fully and shivers both ways; told the gather is over it lets go back to 0.
    // No live creature, the feature off, or her real ultimate running: reported, not judged.
    public static class DawnDreadTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterDawnDreadTest(List<string> results)
        {
            bool rule = MonsterBounce.DawnDreadTarget(true, true, true, 1f) == 1f && MonsterBounce.DawnDreadTarget(true, false, true, 1f) == 0f
                        && MonsterBounce.DawnDreadTarget(true, true, false, 1f) == 0f && MonsterBounce.DawnDreadTarget(false, true, true, 1f) == 0f
                        && MonsterBounce.DawnDreadTarget(true, true, true, 0f) == 0f && MonsterBounce.DawnDreadTarget(true, true, true, 0.5f) > 0.4f
                        && MonsterBounce.DawnDreadTarget(true, true, true, 0.5f) < 0.6f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            var u = UltimateStrike.Instance;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<PlayerController>();
            if (u != null && u.Now != UltimateStrike.Phase.Ready) live = "her ultimate is running (not judged)";
            else
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>(); var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.DawnDreadEnabled || (c != null && c.IsDead) || (ai != null && (ai.Vanished || ai.FrozenNow))) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var P = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                float fullW = 0f, endW = 1f, sLo = 0f, sHi = 0f;
                try
                {
                    pick.DawnGatherOverride = 1f;
                    float wait = 1f / Mathf.Max(0.1f, P.DawnDreadRate) + 0.3f, r = Time.realtimeSinceStartup;
                    while (pick != null && Time.realtimeSinceStartup - r < wait)
                    {
                        yield return null;
                        if (pick == null) break;
                        sLo = Mathf.Min(sLo, pick.DawnDreadShiverNow); sHi = Mathf.Max(sHi, pick.DawnDreadShiverNow);
                    }
                    if (pick != null) fullW = pick.DawnDreadWeight;
                    if (pick != null) pick.DawnGatherOverride = null;
                    r = Time.realtimeSinceStartup;
                    while (pick != null && Time.realtimeSinceStartup - r < wait) yield return null;
                    if (pick != null) endW = pick.DawnDreadWeight;
                }
                finally { if (pick != null) pick.DawnGatherOverride = null; }
                if (pick == null || (body != null && body.IsDead)) live = "creature gone mid-test (not judged)";
                else if (u != null && u.Now != UltimateStrike.Phase.Ready) live = "her ultimate started mid-test (not judged)";
                else
                {
                    bool shook = P.DawnDreadShiverDeg <= 0f || (sLo < -0.2f && sHi > 0.2f);
                    liveOk = fullW > 0.85f && endW < 0.05f && shook;
                    live = $"cower={fullW:0.00} after={endW:0.00} shiver={sLo:0.0}..{sHi:0.0}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_DAWNDREAD rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
