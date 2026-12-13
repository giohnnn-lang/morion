using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_LEAFCIRCLET self-test: rules (the leaf circlet is leaf gear; no mana before she has stood still long
    // enough, perSecond x dt after, never negative). Live on her, pretending the head gear and stepping by hand:
    // standing still past the wait she starts gathering and (test flag on) her mana rises by the rule, capped at her
    // max; a move breaks it at once; without the circlet nothing happens. Her mana goes back after. With no
    // heroine (or no game state) or the feature off it is reported, not judged.
    public static class LeafCircletTests
    {
        [AddonSelfTest]
        static IEnumerator GearLeafCircletTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsLeafGear(P, "leaf_circlet") && !PlayerController.IsLeafGear(P, "traveler_tunic");
            Object.Destroy(P);
            bool rule = PlayerController.LeafMp(0.5f, 0.5f, 1f, 3f) == 0f && Mathf.Abs(PlayerController.LeafMp(0.5f, 1.2f, 1f, 3f) - 1.5f) < 1e-4f
                        && PlayerController.LeafMp(0.5f, 2f, 1f, -3f) == 0f && PlayerController.LeafMp(-1f, 2f, 1f, 3f) == 0f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.LeafEnabledForTest || ctl.State == null)) live = "(not judged: leaf circlet off or no game state)";
            else if (ctl != null && ctl.LeafBusyForTest) live = "(not judged: she is mid-roll, mid-swing or down)";
            else if (ctl != null)
            {
                float mp0 = ctl.State.CurrentMP;
                try
                {
                    float max = ctl.State.ComputeStats().MaxMP;
                    ctl.State.CurrentMP = Mathf.Max(0f, max - 50f);
                    PlayerController.LeafLiveForTest = true;
                    PlayerController.HeadOverrideForTest = "leaf_circlet";
                    ctl.LeafClearForTest();
                    float still = ctl.LeafStillForTest;
                    ctl.LeafStepForTest(Mathf.Max(0.01f, still * 0.5f), false);
                    bool waits = !ctl.LeafGathering;
                    float before = ctl.State.CurrentMP;
                    ctl.LeafStepForTest(still, false);   // now past the wait
                    float rose = ctl.State.CurrentMP - before;
                    float want = Mathf.Min(PlayerController.LeafMp(still, still * 1.5f, still, ctl.LeafPerSecondForTest), Mathf.Max(0f, max - before));
                    bool gathers = ctl.LeafGathering && Mathf.Abs(rose - want) < 1e-3f;
                    ctl.LeafStepForTest(0.1f, true);
                    bool broke = !ctl.LeafGathering;
                    PlayerController.HeadOverrideForTest = "traveler_tunic";
                    ctl.LeafClearForTest();
                    float b2 = ctl.State.CurrentMP;
                    ctl.LeafStepForTest(still + 1f, false); ctl.LeafStepForTest(1f, false);
                    bool bare = !ctl.LeafGathering && ctl.State.CurrentMP == b2;
                    liveOk = waits && gathers && broke && bare;
                    live = $"waits={waits} gathers={gathers}(+{rose:0.##}) broke={broke} bare={bare}";
                }
                finally
                {
                    PlayerController.LeafLiveForTest = false;
                    PlayerController.HeadOverrideForTest = null;
                    ctl.LeafClearForTest();
                    ctl.State.CurrentMP = mp0;
                }
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_LEAFCIRCLET who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
