using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_FOOTFALL: offline, a 2 Hz stepping foot (12 cm lift, 60 fps, 3 s) plants 6 times (+-1), a
        // standing foot with 6 mm jitter never plants, and a foot on a slow slope does not false-trigger.
        // Live: the heroine's timed step dust is handed to the footfall layer.
        [AddonSelfTest]
        static IEnumerator FootfallTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            if (!P.FootfallEnabled) { results.Add("HMOTION_FOOTFALL off in profile PASS"); yield break; }
            const float dt = 1f / 60f;
            int Count(System.Func<float, float> height)
            {
                var d = new FootfallDetector(); int n = 0;
                for (int i = 0; i < 180; i++) if (d.Step(height(i * dt), P.FootLiftHeight, P.FootContactHeight, dt)) n++;
                return n;
            }
            int walk = Count(t => 0.08f + Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 2f)) * 0.12f);
            int stand = Count(t => 0.08f + Mathf.Sin(t * 37f) * 0.006f);
            int slope = Count(t => 0.08f + t * 0.03f + Mathf.Sin(t * 23f) * 0.004f);

            string live = "none";
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m != null && m.BonesFound) live = ctl.StepDustFromFeet ? "feet" : "TIMER";
            yield return null;

            bool ok = Mathf.Abs(walk - 6) <= 1 && stand == 0 && slope == 0 && live != "TIMER";
            results.Add($"HMOTION_FOOTFALL walkPlants={walk} standPlants={stand} slopePlants={slope} stepDust={live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
