using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerLocomotionTests
    {
        // HMOTION_LOCO: the movement numbers moved out of PlayerController into HeroineMotionProfile keep the old
        // values by default (sprint x1.5, ease .05/.045 s, swing keeps 30% for .12 s, step-in 4.2 m/s over .14 s,
        // turn 14/s, step dust every .24/.16 s x2, landing dust over 2 m/s up to full at 8 m/s x7), and the step-in
        // fades linearly to nothing. Prints what the loaded profile holds so a PC tweak shows up in the log.
        [AddonSelfTest]
        static IEnumerator LocomotionTest(List<string> results)
        {
            var d = ScriptableObject.CreateInstance<Data.HeroineMotionProfile>();
            var why = new List<string>();
            void Eq(string n, float a, float b) { if (Mathf.Abs(a - b) > 1e-5f) why.Add($"{n}={a}"); }
            Eq("sprint", d.SprintMultiplier, 1.5f); Eq("ease", d.MoveSmoothTime, 0.05f); Eq("stop", d.StopSmoothTime, 0.045f);
            Eq("swingShare", d.SwingMoveShare, 0.3f); Eq("settle", d.SwingSettleSeconds, 0.12f);
            Eq("lunge", d.LungeSpeed, 4.2f); Eq("lungeT", d.LungeSeconds, 0.14f); Eq("face", d.FaceTurnRate, 14f);
            Eq("stepW", d.StepIntervalWalk, 0.24f); Eq("stepS", d.StepIntervalSprint, 0.16f); Eq("stepPuffs", d.StepDustPuffs, 2f);
            Eq("landMin", d.LandDustMinFallSpeed, 2f); Eq("landFull", d.LandFullFallSpeed, 8f); Eq("landPuffs", d.LandDustPuffs, 7f);
            Object.Destroy(d);

            Eq("lungeStart", PlayerController.LungeSpeedAt(0.14f, 4.2f, 0.14f), 4.2f);
            Eq("lungeHalf", PlayerController.LungeSpeedAt(0.07f, 4.2f, 0.14f), 2.1f);
            Eq("lungeEnd", PlayerController.LungeSpeedAt(0f, 4.2f, 0.14f), 0f);
            Eq("lungeAfter", PlayerController.LungeSpeedAt(-0.05f, 4.2f, 0.14f), 0f);

            var P = Data.HeroineMotionProfile.LoadOrDefault();
            yield return null;
            bool ok = why.Count == 0;
            results.Add($"HMOTION_LOCO defaults {(ok ? "= old numbers" : string.Join(",", why))} loaded sprint={P.SprintMultiplier:0.00} " +
                        $"ease={P.MoveSmoothTime:0.000}/{P.StopSmoothTime:0.000} lunge={P.LungeSpeed:0.0}/{P.LungeSeconds:0.00} face={P.FaceTurnRate:0} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
