using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterThunderFlinchTests
    {
        // MMOTION_THUNDERFLINCH: no flinch below the profile's nearness, full at the nearest strike, half way between;
        // live: a near clap tips a creature back (looking up) by about the profile's angle and pops it up, then it
        // settles; a far clap leaves it alone; a rumble from the thunder reaches the creatures near her.
        [AddonSelfTest]
        static IEnumerator ThunderFlinchTest(List<string> results)
        {
            bool rule = MonsterBounce.ThunderFlinchShare(0.2f, 0.4f) == 0f && Mathf.Approximately(MonsterBounce.ThunderFlinchShare(1f, 0.4f), 1f)
                && Mathf.Approximately(MonsterBounce.ThunderFlinchShare(0.7f, 0.4f), 0.5f) && Mathf.Approximately(MonsterBounce.ThunderFlinchShare(1f, 1f), 1f)
                && MonsterBounce.ThunderFlinchShare(-1f, 0f) == 0f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = float.MaxValue;
            var hero = GameObject.FindWithTag("Player");
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (!b.isActiveAndEnabled || b.Visual == null || b.Profile == null || !b.Profile.ThunderFlinchEnabled || !b.Profile.RecoilEnabled
                        || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > b.Profile.ThunderFlinchRange) continue;
                    if (gap < pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var Q = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (pick != null && pick.RecoilEuler.magnitude > 0.2f && Time.time - g0 < 2f && Time.realtimeSinceStartup - r0 < 5f) yield return null;
                if (pick == null) { results.Add($"MMOTION_THUNDERFLINCH rule={rule} creature gone (not judged) {(rule ? "PASS" : "FAIL")}"); yield break; }
                int n0 = pick.ThunderFlinches;
                float farShare = pick.ThunderFlinch(Mathf.Max(0f, Q.ThunderFlinchMinNear - 0.1f));
                LookDirector.RumbleForTest(1f);
                bool reached = pick.ThunderFlinches == n0 + 1;
                float want = Q.ThunderFlinchDeg;
                float peakBack = 0f, peakHop = 0f, rest = 99f; int gone = 0, frames = 0, hits = 0;
                System.Action<Combatant, float, bool> onHit = (self, dmg, crit) => hits++;
                if (body != null) body.OnDamaged += onHit;
                float g = Time.time, r = Time.realtimeSinceStartup;
                try
                {
                    while (Time.time - g < 1.2f && Time.realtimeSinceStartup - r < 6f)
                    {
                        yield return null;
                        if (Time.deltaTime <= 0f) continue;
                        if (pick == null || (body != null && body.IsDead)) { gone++; break; }
                        Vector3 e = pick.RecoilEuler;
                        peakBack = Mathf.Max(peakBack, -e.x);
                        peakHop = Mathf.Max(peakHop, pick.RecoilHopValue);
                        rest = e.magnitude;
                        frames++;
                    }
                }
                finally { if (body != null) body.OnDamaged -= onHit; }
                bool notJudged = gone > 0 || frames < 10 || hits > 0;
                liveOk = notJudged || (farShare == 0f && reached && peakBack > want * 0.8f && peakBack < want * 1.25f && peakHop > 0f && rest < 1f);
                live = (notJudged ? "hit, died or paused (not judged) " : "") + $"{(pick != null ? pick.SpeciesId : "gone")} far={farShare:0.00} reached={reached} back={peakBack:0.0}/{want:0.0}deg hop={peakHop * 100f:0.0}cm rest={rest:0.00}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_THUNDERFLINCH rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
