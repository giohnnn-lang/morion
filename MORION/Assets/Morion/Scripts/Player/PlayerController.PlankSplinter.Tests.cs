using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_PLANKSPLINTER self-test: rules (the wooden shield splinters, the guardian shield and none do not; the damage is
    // the set share of her attack). Hook: a parry landed with the wooden shield pretended on her arm splinters once.
    // Live (damage switched on, two stand-in creatures far from everything): the splinters strike the one at the bite
    // for the set share and spare the one out of reach; with the guardian shield nothing splinters.
    // No heroine / splinters off: reported, not judged.
    public static class PlankSplinterTests
    {
        [AddonSelfTest]
        static IEnumerator PlankSplinterTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.MotionProfileForLook : null;
            bool rule = PlayerController.PlankDamage(20f, 0.35f) > 6.999f && PlayerController.PlankDamage(20f, 0.35f) < 7.001f && PlayerController.PlankDamage(-5f, 0.35f) == 0f;
            if (P != null) rule &= PlayerController.IsPlankGear(P, "novice_shield") && !PlayerController.IsPlankGear(P, "guardian_shield") && !PlayerController.IsPlankGear(P, null);

            string live = "(not judged: no heroine or splinters off)"; bool liveOk = true;
            if (ctl != null && P != null && ctl.PlankEnabledForTest && ctl.PlankRadiusForTest > 0.2f && ctl.PlankShareForTest > 0f)
            {
                var o = new Vector3(-920f, -480f, 920f);
                var nearGo = new GameObject("PlankNear"); nearGo.transform.position = o;
                var farGo = new GameObject("PlankFar"); farGo.transform.position = o + Vector3.right * (ctl.PlankRadiusForTest + 3f);
                var near = nearGo.AddComponent<Combatant>(); near.Init(1000f, 0f);
                var far = farGo.AddComponent<Combatant>(); far.Init(1000f, 0f);
                var ult = UltimateStrike.Instance;
                float g0 = ult != null ? ult.Gauge : 0f;
                bool hooked = false, hit = false, spared = false, counted = false, guardQuiet = false;
                try
                {
                    PlayerController.ShieldOverrideForTest = "novice_shield";
                    PlayerController.PlankOnlyForTest = new List<Combatant> { near, far };
                    ctl.PlankAttackForTest = 20f;
                    int s0 = ctl.PlankSplinters;
                    ctl.ParryLanded(ctl.transform.position + ctl.transform.forward * 1.5f);
                    hooked = ctl.PlankSplinters == s0 + 1;

                    PlayerController.PlankLiveForTest = true;
                    float hn = near.HP, hf = far.HP;
                    int h0 = ctl.PlankSplinterHits;
                    ctl.PlankSplinterForTest(o + Vector3.forward * 0.3f);
                    float want = PlayerController.PlankDamage(20f, ctl.PlankShareForTest);
                    hit = hn - near.HP >= Mathf.Max(1f, want) - 0.51f && hn - near.HP <= Mathf.Max(1f, want) * 3f + 1f;   // other boosts (combo, backstab) may add on top
                    spared = Mathf.Abs(far.HP - hf) < 1e-3f;
                    counted = ctl.PlankSplinterHits == h0 + 1;

                    PlayerController.ShieldOverrideForTest = "guardian_shield";
                    int s1 = ctl.PlankSplinters; float hn2 = near.HP;
                    ctl.PlankSplinterForTest(o);
                    guardQuiet = ctl.PlankSplinters == s1 && Mathf.Abs(near.HP - hn2) < 1e-3f;
                }
                finally
                {
                    PlayerController.ShieldOverrideForTest = null;
                    PlayerController.PlankOnlyForTest = null;
                    PlayerController.PlankLiveForTest = false;
                    ctl.PlankAttackForTest = null;
                    ctl.ParryChainResetForTest();
                    ctl.ParryResetForTest();
                    if (ult != null) ult.SetGaugeForTest(g0);
                    Object.Destroy(nearGo); Object.Destroy(farGo);
                }
                liveOk = hooked && hit && spared && counted && guardQuiet;
                live = $"hooked={hooked} hit={hit} spared={spared} counted={counted} guardQuiet={guardQuiet}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"GEAR_PLANKSPLINTER rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
