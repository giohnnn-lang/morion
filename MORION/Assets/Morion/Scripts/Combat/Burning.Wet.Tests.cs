using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RainDouseTests
    {
        // COMBAT_RAINDOUSE: rules (dry or light rain leaves a burn as it is, full rain cuts it by RainBurnCut, a
        // hiss is due only when wet enough and the timer is up). Live, on stand-ins far under the map with the
        // wetness and water set by the test: a stand-in burning "in water" is put out within a few frames with no
        // tick, and a stand-in burning in full rain ticks only the shortened burn's number of times and hisses.
        // The pause menu or a frozen world is reported, not judged.
        [AddonSelfTest]
        static IEnumerator RainDouseTest(List<string> results)
        {
            bool dry = Mathf.Abs(Burning.RainSeconds(3f, 0f, 0.25f, 0.5f) - 3f) < 1e-4f && Mathf.Abs(Burning.RainSeconds(3f, 0.2f, 0.25f, 0.5f) - 3f) < 1e-4f;
            bool full = Mathf.Abs(Burning.RainSeconds(3f, 1f, 0.25f, 0.5f) - 1.5f) < 1e-4f && Burning.RainSeconds(3f, 0.6f, 0.25f, 0.5f) > 1.5f
                        && Burning.RainSeconds(3f, 1f, 0f, 2f) > 0f;
            bool hiss = Burning.HissDue(0.5f, 0.45f, 1f, 0.25f) && !Burning.HissDue(0.3f, 0.45f, 1f, 0.25f) && !Burning.HissDue(0.5f, 0.45f, 0.1f, 0.25f)
                        && !Burning.HissDue(0.5f, 0f, 1f, 0.25f);
            bool rules = dry && full && hiss;

            string live = "paused (not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null && hf.Data != null && hf.Data.RainDouseEnabled && hf.Data.BurnEnabled)
            {
                var F = hf.Data;
                var aGo = new GameObject("RainDouseTestA"); aGo.transform.position = new Vector3(-788f, -470f, 812f);
                var a = aGo.AddComponent<Combatant>(); a.Init(1000f, 0f);
                var bGo = new GameObject("RainDouseTestB"); bGo.transform.position = new Vector3(-812f, -470f, 812f);
                var b = bGo.AddComponent<Combatant>(); b.Init(1000f, 0f);
                try
                {
                    Burning.RainDouseLiveForTest = true;
                    // water: out at once
                    Burning.InWaterForTest = true;
                    int w0 = Burning.WaterDouses;
                    var burnB = Burning.Ignite(b, 50f);
                    for (int i = 0; i < 4; i++) yield return null;
                    bool doused = burnB != null && !burnB.Lit && Burning.WaterDouses > w0 && burnB.TicksDone == 0 && Mathf.Abs(b.HP - 1000f) < 1e-3f;
                    Burning.InWaterForTest = false;

                    // full rain: shorter burn, hisses
                    Burning.WetOverrideForTest = 1f;
                    float sec = Mathf.Max(0.05f, F.BurnSeconds);
                    float shortSec = Burning.RainSeconds(sec, 1f, F.RainDouseMinWet, F.RainBurnCut);
                    var burnA = Burning.Ignite(a, 50f);
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    // a finished burn removes itself a little later, so read it while it is still there
                    bool made = burnA != null;
                    int done = made ? burnA.TicksDone : -1, hisses = made ? burnA.HissesHere : 0;
                    while (Time.time - g0 < sec + 0.3f && Time.realtimeSinceStartup - r0 < sec * 3f + 2f)
                    {
                        if (burnA != null) { done = burnA.TicksDone; hisses = burnA.HissesHere; }
                        yield return null;
                    }
                    bool finished = Time.time - g0 >= sec + 0.3f;
                    int expect = Burning.TicksBy(sec + 1f, F.BurnEvery, shortSec);
                    bool hissExpected = F.RainHissEvery > 0f && F.RainHissEvery < shortSec - 0.05f;
                    bool shorter = done == expect && (expect < Burning.TicksBy(sec + 1f, F.BurnEvery, sec) || F.RainBurnCut <= 0f);
                    bool hissed = !hissExpected || hisses > 0;
                    bool out_ = made && (burnA == null || !burnA.Lit);   // gone counts as out
                    if (!finished) live = "world too slow (not judged)";
                    else
                    {
                        liveOk = doused && shorter && hissed && out_;
                        live = $"doused={doused} ticks={done}/{expect} hisses={hisses} out={out_}";
                    }
                }
                finally
                {
                    Burning.RainDouseClearForTest();
                    Object.Destroy(aGo); Object.Destroy(bGo);
                }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_RAINDOUSE dry={dry} full={full} hiss={hiss} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
