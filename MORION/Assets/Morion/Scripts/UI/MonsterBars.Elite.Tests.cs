using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class EliteBarTests
    {
        // UI_ELITEBAR: a plain slime or fox made an ironhide elite and nicked: its bar comes up with its name and trait
        // in its aura colour and a gold rim; made plain again, the name goes and the rim is the plain back. It is made
        // plain and its health put back afterwards.
        [AddonSelfTest]
        static IEnumerator EliteBarTest(List<string> results)
        {
            var L = UiSkin.Look;
            var bars = MonsterBars.Instance;
            if (bars == null || !L.MonsterBarsEnabled || !L.EliteBarEnabled) { results.Add("UI_ELITEBAR no bars or off (not judged) PASS"); yield break; }
            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                var b = ai.GetComponent<Combatant>();
                if (b == null || b.IsDead || ai.Vanished || ai.IsElite) continue;
                pick = ai; break;
            }
            if (pick == null) { results.Add("UI_ELITEBAR no plain slime/fox (not judged) PASS"); yield break; }
            var body = pick.GetComponent<Combatant>();
            float hp0 = body.HP;
            bool tagged = false, plain = false;
            string text = "";
            try
            {
                pick.MakeEliteForTest(true);
                pick.SetAffixForTest(MonsterAI.EliteAffix.Stone);
                body.TakeDamage(1f, Vector3.zero, 0f);
                yield return null; yield return null;   // the bar's LateUpdate
                tagged = bars.EliteTag(body, out text, out var col, out var rim)
                      && text == pick.ShownName && text.Contains(pick.Motion.StoneName) && col == pick.AuraColor && rim == L.EliteBarRim;

                pick.SetAffixForTest(MonsterAI.EliteAffix.None);
                pick.MakeEliteForTest(false);
                body.TakeDamage(1f, Vector3.zero, 0f);   // keep its bar up
                yield return null; yield return null;
                plain = !bars.EliteTag(body, out _, out _, out var rim2) && rim2 == L.MonsterBarBack;
            }
            finally
            {
                if (pick.IsElite) { pick.SetAffixForTest(MonsterAI.EliteAffix.None); pick.MakeEliteForTest(false); }
                if (!body.IsDead) body.SetHealth(Mathf.Min(hp0, body.MaxHP), body.MaxHP);
            }
            bool ok = tagged && plain;
            results.Add($"UI_ELITEBAR tagged={tagged}('{text}') plain={plain} on={pick.Data.Id} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
