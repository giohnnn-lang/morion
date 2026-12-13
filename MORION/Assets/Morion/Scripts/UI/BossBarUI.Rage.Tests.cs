using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class BossRageBarTests
    {
        // UI_BOSSRAGE: rules (no pulse = the full rage colour, a full pulse eases back by BossRagePulse; the name line
        // fills in the boss's name and a broken format keeps the plain name). Live with the bar up: the boss made
        // enraged turns the bar toward the rage colour and the name line to the rage label; calmed, both go back.
        [AddonSelfTest]
        static IEnumerator BossRageBarTest(List<string> results)
        {
            var L = UiSkin.Look;
            Color plainC = new Color(0.2f, 0.8f, 0.3f, 1f), rageC = new Color(1f, 0.4f, 0.1f, 1f);
            bool rules = BossBarUI.RageColorAt(plainC, rageC, 0.35f, 0f) == rageC && BossBarUI.RageColorAt(plainC, rageC, 0f, 1f) == rageC
                      && BossBarUI.RageColorAt(plainC, rageC, 0.35f, 1f) == Color.Lerp(rageC, plainC, 0.35f)
                      && BossBarUI.RageName("{0} · 분노", "킹") == "킹 · 분노" && BossBarUI.RageName("{1}", "킹") == "킹" && BossBarUI.RageName("", "킹") == "킹";

            var bar = BossBarUI.Instance;
            var boss = bar != null ? bar.BossForTest : null;
            var body = boss != null ? boss.GetComponent<Combatant>() : null;
            if (!L.BossRageEnabled || bar == null || boss == null || body == null || body.IsDead || boss.Enraged)
            { results.Add($"UI_BOSSRAGE rules={rules} no calm boss or off (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            bool force0 = bar.ForceShowForTest;
            bool raged = false, calm = false;
            string nameRage = "", name0 = "";
            float hp0 = body.HP;
            try
            {
                bar.ForceShowForTest = true;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                name0 = bar.NameShown;
                Color plain = bar.PlainFillForTest;
                boss.ForceEnrageForTest();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.3f) yield return null;
                nameRage = bar.NameShown;
                var c = bar.FillColorShown;
                // somewhere between full rage and the eased-back pulse, never the plain colour
                float dRage = Mathf.Abs(c.r - L.BossRageColor.r) + Mathf.Abs(c.g - L.BossRageColor.g) + Mathf.Abs(c.b - L.BossRageColor.b);
                float span = (Mathf.Abs(plain.r - L.BossRageColor.r) + Mathf.Abs(plain.g - L.BossRageColor.g) + Mathf.Abs(plain.b - L.BossRageColor.b)) * Mathf.Clamp01(L.BossRagePulse);
                raged = bar.RageShown && nameRage == BossBarUI.RageName(L.BossRageLabel, name0) && dRage <= span + 0.02f;

                boss.CalmForTest();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.3f) yield return null;
                calm = !bar.RageShown && bar.NameShown == name0 && bar.FillColorShown == plain;
            }
            finally
            {
                if (boss.Enraged) boss.CalmForTest();
                bar.ForceShowForTest = force0;
                if (!body.IsDead) body.SetHealth(Mathf.Min(hp0, body.MaxHP), body.MaxHP);
            }
            bool ok = rules && raged && calm;
            results.Add($"UI_BOSSRAGE rules={rules} raged={raged}('{nameRage}') calm={calm} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
