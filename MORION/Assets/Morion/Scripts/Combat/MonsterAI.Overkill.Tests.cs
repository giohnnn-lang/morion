using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class OverkillTests
    {
        // COMBAT_OVERKILL: rules (no weight below the threshold or when off, full at OverkillFull, rising in between;
        // full weight multiplies the flight and hop and adds the spin, none leaves them alone). A stand-in records how
        // far past zero its killing blow went. Live: a creature felled by a huge blow is blasted off at full weight and
        // flies further than a plain death would (unless a wall stops it), then is brought back.
        [AddonSelfTest]
        static IEnumerator OverkillTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            string ruleText; bool rules;
            {
                bool was = L.OverkillEnabled;
                float a = L.OverkillShare, b = L.OverkillFull;
                bool below = MonsterAI.OverkillWeight(L, 100f * a * 0.9f, 100f) == 0f && MonsterAI.OverkillWeight(L, 0f, 100f) == 0f;
                bool full = Mathf.Abs(MonsterAI.OverkillWeight(L, 100f * b, 100f) - 1f) < 1e-4f && Mathf.Abs(MonsterAI.OverkillWeight(L, 100f * b * 5f, 100f) - 1f) < 1e-4f;
                float mid = MonsterAI.OverkillWeight(L, 100f * (a + b) * 0.5f, 100f);
                bool between = mid > 0.3f && mid < 0.7f;
                L.OverkillEnabled = false;
                bool off = MonsterAI.OverkillWeight(L, 1000f, 100f) == 0f;
                L.OverkillEnabled = was;
                float t1 = 1f, h1 = 1f, s1 = 0f, t0 = 1f, h0 = 1f, s0 = 0f;
                MonsterAI.OverkillScale(L, 1f, ref t1, ref h1, ref s1);
                MonsterAI.OverkillScale(L, 0f, ref t0, ref h0, ref s0);
                bool scale = Mathf.Abs(t1 - L.OverkillTravelMul) < 1e-4f && Mathf.Abs(h1 - L.OverkillHopMul) < 1e-4f && Mathf.Abs(s1 - L.OverkillSpin) < 1e-3f
                             && t0 == 1f && h0 == 1f && s0 == 0f;
                rules = below && full && between && off && scale;
                ruleText = $"below={below} full={full} between={between} off={off} scale={scale}";
            }

            string standText; bool standOk;
            {
                var go = new GameObject("OverkillStandIn");
                go.transform.position = new Vector3(-352f, 64f, 352f);
                try
                {
                    var c = go.AddComponent<Combatant>();
                    c.Init(100f, 0f);
                    c.TakeDamage(40f, Vector3.forward, 0f);
                    float before = c.HP;
                    float dealt = c.TakeDamage(260f, Vector3.forward, 0f);
                    float want = dealt - before;
                    standOk = c.IsDead && Mathf.Abs(c.LastOverkill - want) < 0.5f;
                    standText = $"recorded={standOk}";
                }
                finally { Object.Destroy(go); }
            }

            string live = "no creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (L.OverkillEnabled && Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    var c = ai.GetComponent<Combatant>();
                    if (ai.isActiveAndEnabled && !ai.Vanished && c != null && !c.IsDead && ai.Data != null && !ai.Heavy) { pick = ai; break; }
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                int n0 = MonsterAI.Overkills;
                try
                {
                    Vector3 dir = pick.transform.forward; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                    body.TakeDamage(body.MaxHP * (L.OverkillFull + 1f) + body.HP + 50f, dir.normalized, 0f);
                    float r0 = Time.realtimeSinceStartup;
                    while (!pick.Vanished && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                    float plain = Mathf.Max(0f, L.DeathLaunch);
                    bool weight = pick.LastOverkillWeight > 0.99f && MonsterAI.Overkills == n0 + 1;
                    bool walled = pick.LastDeathTravel < plain * L.OverkillTravelMul - 0.05f;
                    bool further = walled || pick.LastDeathTravel > plain + 0.05f || plain <= 0f;
                    liveOk = weight && further && pick.Vanished;
                    live = $"weight={weight} travel={pick.LastDeathTravel:0.00}{(walled ? " (wall, distance not judged)" : "")} vanished={pick.Vanished}";
                }
                finally { pick.Respawn(); }
                yield return null;
            }
            bool ok = rules && standOk && liveOk;
            results.Add($"COMBAT_OVERKILL {ruleText} {standText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
