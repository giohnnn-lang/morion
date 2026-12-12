using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatFireWhirlTests
    {
        // COMBAT_FIREWHIRL: on stand-ins under the map: the hottest burning one among those caught sets the heat; a
        // whirl that caught a burning one kindles and lights the others at that share; one that caught none kindles
        // nothing. On her caster: a kindled whirl is tinted the fire colour once, then plain again.
        [AddonSelfTest]
        static IEnumerator CombatFireWhirlTest(List<string> results)
        {
            string live = "paused (not judged)"; bool liveOk = true;
            string tint = "no caster (not judged)"; bool tintOk = true;
            var hf = HitFeedback.Instance;
            var made = new List<GameObject>();
            Combatant Make(string n, Vector3 p) { var mgo = new GameObject(n); mgo.transform.position = p; made.Add(mgo); var mc = mgo.AddComponent<Combatant>(); mc.Init(1000f, 0f); return mc; }
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null)
            {
                var F = hf.Data;
                try
                {
                    var a = Make("WhirlTestA", new Vector3(744f, -470f, 744f));
                    var b = Make("WhirlTestB", new Vector3(746f, -470f, 744f));
                    var c = Make("WhirlTestC", new Vector3(744f, -470f, 746f));
                    var d = Make("WhirlTestD", new Vector3(746f, -470f, 746f));
                    var cold = new List<Combatant> { b, c };
                    int k0 = FireWhirl.Kindles;
                    bool none = FireWhirl.HottestHeat(cold) == 0f && FireWhirl.Kindle(cold, a.transform.position, F) < 0
                                && FireWhirl.Kindles == k0 && b.GetComponent<Burning>() == null;
                    Burning.Ignite(a, 50f);
                    Burning.Ignite(d, 30f);
                    var hits = new List<Combatant> { a, b, c, d };
                    bool hottest = Mathf.Abs(FireWhirl.HottestHeat(hits) - 50f) < 1e-3f;
                    int caught = FireWhirl.Kindle(hits, a.transform.position, F);
                    float h = FireSpread.SpreadHeat(50f, F.FireWhirlShare);
                    var bb = b.GetComponent<Burning>(); var cb = c.GetComponent<Burning>(); var db = d.GetComponent<Burning>();
                    bool lit = FireWhirl.Kindles == k0 + 1 && bb != null && bb.Lit && cb != null && cb.Lit
                               && Mathf.Abs(bb.Heat - h) < 1e-3f && db != null && db.Heat >= Mathf.Min(h, 50f) - 1e-3f
                               && caught >= 2;
                    yield return null;
                    liveOk = none && hottest && lit;
                    live = $"none={none} hottest={hottest} lit={lit}({caught})";
                }
                finally { foreach (var go in made) Object.Destroy(go); }

                var caster = Object.FindAnyObjectByType<Morion.SkillCaster>();
                if (caster != null)
                {
                    Color plain = new Color(0.6f, 0.9f, 0.7f, 1f);
                    Color first = caster.WhirlTintForTest(true, plain);
                    bool cleared = !caster.WhirlKindledForTest;
                    Color second = caster.WhirlTintForTest(false, plain);
                    tintOk = first == F.FireWhirlColor && cleared && second == plain;
                    tint = $"tint fire={first == F.FireWhirlColor} cleared={cleared} plain={second == plain}";
                }
            }
            bool ok = liveOk && tintOk;
            results.Add($"COMBAT_FIREWHIRL {live} {tint} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
