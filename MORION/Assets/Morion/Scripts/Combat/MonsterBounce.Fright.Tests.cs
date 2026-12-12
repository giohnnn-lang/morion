using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterFrightTests
    {
        // MMOTION_FRIGHT: the flinch is full at the kill, half at half the range, none at or past it; live: a creature
        // told a kill happened 1 m behind it tips forward, away from it, by about the profile's angle at that share,
        // pops up, and settles; one 10 m away does not flinch.
        [AddonSelfTest]
        static IEnumerator FrightTest(List<string> results)
        {
            bool rule = Mathf.Approximately(MonsterBounce.FrightShare(0f, 4f), 1f) && Mathf.Approximately(MonsterBounce.FrightShare(2f, 4f), 0.5f)
                && MonsterBounce.FrightShare(4f, 4f) == 0f && MonsterBounce.FrightShare(9f, 4f) == 0f && MonsterBounce.FrightShare(1f, 0f) == 0f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (!b.isActiveAndEnabled || b.Visual == null || b.Profile == null || !b.Profile.FrightEnabled || !b.Profile.RecoilEnabled
                        || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var Q = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                // let any recoil already going settle first
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (pick != null && pick.RecoilEuler.magnitude > 0.2f && Time.time - g0 < 2f && Time.realtimeSinceStartup - r0 < 5f) yield return null;
                if (pick == null) { results.Add($"MMOTION_FRIGHT rule={rule} creature gone (not judged) {(rule ? "PASS" : "FAIL")}"); yield break; }
                Vector3 fwd = pick.transform.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
                float farShare = pick.FrightAt(pick.transform.position + fwd * 10f);
                float share = pick.FrightAt(pick.transform.position - fwd * 1f);
                float wantDeg = Q.FrightDeg * share;
                // the Visual's parent frame: tipping the top toward +z is +pitch; forward of the root maps to local +z
                Vector3 l = pick.transform.InverseTransformDirection(fwd);
                float peakAlong = 0f, peakHop = 0f, rest = 99f; int gone = 0, frames = 0, hits = 0;
                System.Action<Combatant, float, bool> onHit = (self, dmg, crit) => hits++;   // a real hit meanwhile spoils the reading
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
                    peakAlong = Mathf.Max(peakAlong, e.x * l.z - e.z * l.x);
                    peakHop = Mathf.Max(peakHop, pick.RecoilHopValue);
                    rest = e.magnitude;
                    frames++;
                }
                }
                finally { if (body != null) body.OnDamaged -= onHit; }
                bool notJudged = gone > 0 || frames < 10 || hits > 0;
                liveOk = notJudged || (farShare == 0f && share > 0.5f && peakAlong > wantDeg * 0.8f && peakAlong < wantDeg * 1.25f && peakHop > 0f && rest < 1f);
                live = (notJudged ? "hit, died or paused (not judged) " : "") + $"{(pick != null ? pick.SpeciesId : "gone")} share={share:0.00} far={farShare:0.00} peak={peakAlong:0.0}/{wantDeg:0.0}deg hop={peakHop * 100f:0.0}cm rest={rest:0.00}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_FRIGHT rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
