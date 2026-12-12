using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatBurnTests
    {
        // COMBAT_BURN: rules (no tick before BurnEvery, one per BurnEvery up to BurnSeconds; a tick takes BurnShare of
        // the hit, at least BurnMin; a burn never takes the last HP; the flames fade out at the end). Live, on
        // stand-ins under the map: a lit stand-in ticks the expected number of times, loses that many tick damages,
        // shows flames and goes out; a stand-in with 3 HP lit by a big hit keeps 1 HP; lighting it twice keeps one
        // burn. The pause menu or a frozen world is reported, not judged.
        [AddonSelfTest]
        static IEnumerator CombatBurnTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float ev = D.BurnEvery, sec = D.BurnSeconds;
            int most = Mathf.FloorToInt(sec / ev + 1e-4f);
            bool ticks = Burning.TicksBy(ev * 0.9f, ev, sec) == 0 && Burning.TicksBy(ev * 1.01f, ev, sec) == 1
                         && Burning.TicksBy(ev * 2.5f, ev, sec) == 2 && Burning.TicksBy(sec + 5f, ev, sec) == most && most >= 2;
            bool dmg = Mathf.Abs(Burning.TickDamageFor(100f, D.BurnShare, D.BurnMin) - 100f * D.BurnShare) < 1e-3f
                       && Mathf.Abs(Burning.TickDamageFor(0.5f, D.BurnShare, D.BurnMin) - D.BurnMin) < 1e-4f;
            bool last = Mathf.Abs(Combatant.BurnLeft(5f, 3f) - 2f) < 1e-4f && Combatant.BurnLeft(5f, 1f) == 0f
                        && Mathf.Abs(Combatant.BurnLeft(2f, 50f) - 2f) < 1e-4f;
            bool fade = Burning.FlameAt(0.1f, sec) == 1f && Burning.FlameAt(sec - 0.1f, sec) < 0.5f && Burning.FlameAt(sec + 0.1f, sec) == 0f;
            bool rules = ticks && dmg && last && fade && D.BurnEnabled;
            string ruleText = $"ticks={ticks} dmg={dmg} last={last} fade={fade}";
            Object.Destroy(D);

            string live = "paused (not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null)
            {
                var F = hf.Data;
                var aGo = new GameObject("BurnTestA"); aGo.transform.position = new Vector3(742f, -470f, 742f);
                var a = aGo.AddComponent<Combatant>(); a.Init(1000f, 0f);
                var bGo = new GameObject("BurnTestB"); bGo.transform.position = new Vector3(758f, -470f, 742f);
                var b = bGo.AddComponent<Combatant>(); b.Init(3f, 0f);
                try
                {
                    int i0 = Burning.Ignites;
                    var burnA = Burning.Ignite(a, 50f);
                    var again = Burning.Ignite(a, 50f);   // lit twice: still one burn
                    var burnB = Burning.Ignite(b, 500f);
                    bool one = burnA != null && again == burnA && a.GetComponents<Burning>().Length == 1 && Burning.Ignites == i0 + 3;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    float sec2 = Mathf.Max(0.05f, F.BurnSeconds);
                    bool sawLit = false;
                    while (Time.time - g0 < sec2 + 0.3f && Time.realtimeSinceStartup - r0 < sec2 * 3f + 2f)
                    {
                        if (burnA != null && burnA.Lit) sawLit = true;
                        yield return null;
                    }
                    bool finished = Time.time - g0 >= sec2 + 0.3f;
                    int expect = Burning.TicksBy(sec2 + 1f, F.BurnEvery, sec2);
                    float tick = Burning.TickDamageFor(50f, F.BurnShare, F.BurnMin);
                    int done = burnA != null ? burnA.TicksDone : -1;
                    float lost = 1000f - a.HP;
                    bool ticked = done == expect && Mathf.Abs(lost - expect * tick) < 0.05f;
                    bool flames = burnA != null && burnA.Flames > 0 && sawLit && !burnA.Lit;
                    bool kept = !b.IsDead && Mathf.Abs(b.HP - 1f) < 1e-4f;
                    if (!finished) live = "world too slow (not judged)";
                    else
                    {
                        liveOk = one && ticked && flames && kept;
                        live = $"one={one} ticks={done}/{expect} lost={lost:0.#}/{expect * tick:0.#} flames={flames} kept={b.HP:0.#}";
                    }
                }
                finally { Object.Destroy(aGo); Object.Destroy(bGo); }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_BURN {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
