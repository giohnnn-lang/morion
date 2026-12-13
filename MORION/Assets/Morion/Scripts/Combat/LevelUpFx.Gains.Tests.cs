using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    public static class LevelUpGainsTests
    {
        // UI_LEVELGAINS: the rules list only the stats that went up, in the fixed order, scaled by levels gained,
        // with critical chance as percent points and small values with one decimal; they come in one at a time.
        // Live: a level-up lists her job's growth under the banner, one stat at a time, and the line ends complete.
        [AddonSelfTest]
        static IEnumerator LevelGainsTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var g = new StatBlock { MaxHP = 15f, MaxMP = 0f, Attack = 3.2f, Defense = 0.4f, CritChance = 0.004f };
            var one = LevelUpFx.GainEntries(g, 1, "HP,MP,ATK,DEF,CRIT", 9, 1f);
            bool order = one.Length == 4 && one[0].Name == "HP" && one[1].Name == "ATK" && one[2].Name == "DEF" && one[3].Name == "CRIT";
            bool fmt = one.Length == 4 && one[0].Value == "+15" && one[1].Value == "+3" && one[2].Value == "+0.4" && one[3].Value == "+0.4%";
            var two = LevelUpFx.GainEntries(g, 2, "HP,MP,ATK,DEF,CRIT", 2, 1f);
            bool scaled = two.Length == 2 && two[0].Value == "+30" && two[1].Value == "+6";
            bool fallback = LevelUpFx.GainEntries(g, 1, "", 1, 1f) is var f && f.Length == 1 && f[0].Name == "HP";
            bool none = LevelUpFx.GainEntries(default, 3, "a,b,c,d,e", 4, 1f).Length == 0;
            bool timing = LevelUpFx.GainsShownAt(0.1f, 0.3f, 0.1f, 4) == 0 && LevelUpFx.GainsShownAt(0.3f, 0.3f, 0.1f, 4) == 1
                && LevelUpFx.GainsShownAt(0.45f, 0.3f, 0.1f, 4) == 2 && LevelUpFx.GainsShownAt(5f, 0.3f, 0.1f, 4) == 4
                && LevelUpFx.GainsShownAt(0.3f, 0.3f, 0f, 4) == 4;
            bool rules = order && fmt && scaled && fallback && none && timing;

            string live = "(not judged)";
            bool liveOk = true;
            var fx = LevelUpFx.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (L.LevelUpFxEnabled && L.LevelUpGainsEnabled && fx != null && ctl != null && ctl.State != null)
            {
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null;   // let it find the heroine
                int lv = ctl.State.Level, plays0 = fx.GainsPlays;
                bool stepped = false, firstAlone = false;
                try
                {
                    ctl.State.Level = lv + 1;
                    yield return null; yield return null;
                    ctl.State.Level = lv;
                    int total = fx.GainsTotal;
                    float wait = L.LevelUpGainsDelay + L.LevelUpGainsStagger * (total + 1) + L.LevelUpGainPopSeconds + 0.5f;
                    t0 = Time.realtimeSinceStartup;
                    int maxSeen = 0;
                    while (Time.realtimeSinceStartup - t0 < wait)
                    {
                        int n = fx.GainsShown;
                        if (n == 1 && maxSeen == 0) firstAlone = true;
                        if (n > maxSeen) maxSeen = n;
                        if (n >= total && total > 0) stepped = true;
                        yield return null;
                    }
                    bool started = fx.GainsPlays == plays0 + 1 && total > 0;
                    bool text = fx.GainsText.Contains("+");
                    liveOk = started && stepped && (firstAlone || L.LevelUpGainsStagger <= 0f || total == 1) && text;
                    live = $"started={started} total={total} stepped={stepped} firstAlone={firstAlone} text={text}";
                }
                finally
                {
                    ctl.State.Level = lv;
                    fx.GainsClearForTest();
                }
            }
            bool ok = rules && liveOk;
            results.Add($"UI_LEVELGAINS order={order} fmt={fmt} scaled={scaled} fallback={fallback} none={none} timing={timing} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
