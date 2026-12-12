using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatFireSpreadTests
    {
        // COMBAT_FIRESPREAD: rules (reach, the heat passed on is a share, at least 1). Live on stand-ins under the map:
        // a hit that does not kill spreads nothing; a burning one killed sets the near one alight with that share and leaves the far one alone; one killed while
        // not burning spreads nothing; with room for one only the nearer of two catches.
        [AddonSelfTest]
        static IEnumerator CombatFireSpreadTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool reach = FireSpread.InReach(Vector3.zero, new Vector3(3f, 0f, 0f), 3.5f) && !FireSpread.InReach(Vector3.zero, new Vector3(4f, 0f, 0f), 3.5f)
                         && !FireSpread.InReach(Vector3.zero, Vector3.zero, 0f);
            bool heat = Mathf.Abs(FireSpread.SpreadHeat(50f, 0.8f) - 40f) < 1e-3f && FireSpread.SpreadHeat(0.5f, 0.8f) == 1f;
            bool rules = reach && heat && D.FireSpreadEnabled;
            string ruleText = $"reach={reach} heat={heat}";

            string live = "paused (not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            var made = new List<GameObject>();
            Combatant Make(string n, Vector3 p) { var mgo = new GameObject(n); mgo.transform.position = p; made.Add(mgo); var mc = mgo.AddComponent<Combatant>(); mc.Init(1000f, 0f); return mc; }
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null)
            {
                var F = hf.Data;
                var ult = Morion.Player.UltimateStrike.Instance;
                float keepGauge = ult != null ? ult.Gauge : 0f;
                try
                {
                    var a = Make("SpreadTestA", new Vector3(744f, -470f, 744f));
                    var b = Make("SpreadTestB", new Vector3(744f + F.FireSpreadRadius * 0.5f, -470f, 744f));
                    var c = Make("SpreadTestC", new Vector3(744f + F.FireSpreadRadius * 3f, -470f, 744f));
                    int s0 = FireSpread.Spreads;
                    var burn = Burning.Ignite(a, 50f);
                    FireSpread.OnAnyDamaged(a, 40f, false, false);   // a hit that does not kill spreads nothing
                    bool alive = FireSpread.Spreads == s0 && b.GetComponent<Burning>() == null;
                    FireSpread.OnAnyDamaged(a, 40f, false, true);    // the killing hit (handler called directly: no real kill, so no orbs or kill counts)
                    var bb = b.GetComponent<Burning>();
                    bool spread = alive && burn != null && FireSpread.Spreads == s0 + 1 && bb != null && bb.Lit
                                  && Mathf.Abs(bb.Heat - FireSpread.SpreadHeat(50f, F.FireSpreadShare)) < 1e-3f;
                    bool farOk = c.GetComponent<Burning>() == null;

                    var e = Make("SpreadTestE", new Vector3(760f, -470f, 760f));
                    var e2 = Make("SpreadTestE2", new Vector3(760f + F.FireSpreadRadius * 0.4f, -470f, 760f));
                    FireSpread.OnAnyDamaged(e, 40f, false, true);
                    bool cold = FireSpread.Spreads == s0 + 1 && e2.GetComponent<Burning>() == null;

                    var g = Make("SpreadTestG", new Vector3(740f, -470f, 760f));
                    var g1 = Make("SpreadTestG1", new Vector3(740f + F.FireSpreadRadius * 0.3f, -470f, 760f));
                    var g2 = Make("SpreadTestG2", new Vector3(740f - F.FireSpreadRadius * 0.7f, -470f, 760f));
                    var keep = D; keep.FireSpreadMax = 1; keep.FireSpreadRadius = F.FireSpreadRadius; keep.FireSpreadShare = F.FireSpreadShare;
                    int caught = FireSpread.Spread(g, 50f, keep);
                    bool nearest = caught == 1 && g1.GetComponent<Burning>() != null && g2.GetComponent<Burning>() == null;
                    yield return null;

                    liveOk = spread && farOk && cold && nearest;
                    live = $"spread={spread} far={farOk} cold={cold} nearest={nearest}";
                }
                finally
                {
                    foreach (var go in made) Object.Destroy(go);
                    if (ult != null) ult.SetGaugeForTest(keepGauge);
                }
            }
            Object.Destroy(D);
            bool ok = rules && liveOk;
            results.Add($"COMBAT_FIRESPREAD {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
