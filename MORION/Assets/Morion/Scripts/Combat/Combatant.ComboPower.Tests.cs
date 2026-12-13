using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ComboPowerTests
    {
        // COMBO_POWER: rules (no chain, no bonus; each full step adds its share; capped at the max). Live: with a
        // chain of two steps a hit on a stand-in lands that much harder and the counter shows the bonus; with the
        // chain ended the same hit lands plain. The chain is cleared afterwards.
        [AddonSelfTest]
        static IEnumerator ComboPowerTest(List<string> results)
        {
            var F = ScriptableObject.CreateInstance<HitFeelData>();
            int ev = Mathf.Max(1, F.ComboPowerEvery);
            bool rules = Combatant.ComboPowerMul(F, 0) == 1f && Combatant.ComboPowerMul(F, ev - 1) == 1f
                      && Mathf.Abs(Combatant.ComboPowerMul(F, ev * 2) - (1f + 2f * F.ComboPowerStep)) < 1e-4f
                      && Mathf.Abs(Combatant.ComboPowerMul(F, ev * 1000) - (1f + F.ComboPowerMax)) < 1e-4f
                      && Combatant.ComboPowerMul(null, 50) == 1f;
            Object.Destroy(F);

            var hf = HitFeedback.Instance;
            var cc = Morion.ComboCounter.Instance;
            if (hf == null || hf.Data == null || cc == null || !hf.Data.ComboPowerEnabled || !Morion.UiSkin.Look.ComboEnabled)
            { results.Add($"COMBO_POWER rules={rules} no counter or off (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }
            var D = hf.Data;
            int steps = Mathf.Min(2, Mathf.FloorToInt(D.ComboPowerMax / Mathf.Max(0.0001f, D.ComboPowerStep)));
            float want = 1f + steps * D.ComboPowerStep;

            var go = new GameObject("ComboPowerStandIn");
            go.SetActive(false);   // inactive: nothing searching for creatures finds it
            go.transform.position = new Vector3(0f, 56f, 0f);
            var c = go.AddComponent<Combatant>();
            c.SetHealth(100000f, 100000f);
            bool harder = false, label = false, plain = false;
            float dChain = 0f, dPlain = 0f;
            try
            {
                Combatant.LiveForTest = true;
                cc.End();
                for (int i = 0; i < Mathf.Max(1, D.ComboPowerEvery) * steps; i++) cc.Hit(false);
                yield return null;   // let the counter show it
                label = steps <= 0 || cc.LabelText.Contains(Mathf.RoundToInt((want - 1f) * 100f).ToString());
                c.TakeDamage(100f, Vector3.zero, 0f, false);
                dChain = c.LastDamage;
                harder = Mathf.Abs(dChain - 100f * want) < 0.05f;

                cc.End();
                c.TakeDamage(100f, Vector3.zero, 0f, false);
                dPlain = c.LastDamage;
                plain = Mathf.Abs(dPlain - 100f) < 0.05f;
            }
            finally
            {
                Combatant.LiveForTest = false;
                cc.End();
                Object.Destroy(go);
            }
            bool ok = rules && harder && label && plain;
            results.Add($"COMBO_POWER rules={rules} harder={harder}({dChain:0.0}/{100f * want:0.0}) label={label} plain={plain}({dPlain:0.0}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
