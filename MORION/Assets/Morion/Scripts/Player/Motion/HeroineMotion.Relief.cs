using UnityEngine;

namespace Morion.Player
{
    // Healed out of weariness (HP back above WearyHpFraction while she was still sagging), she lets out one deep
    // breath: the wind jumps up once and the breathing calms down from there. Numbers: HeroineMotionProfile.Relief.
    public partial class HeroineMotion
    {
        float _wearyTargetPrev;

        public int Reliefs { get; private set; }

        // The frame the heal lifts her out (the target drops to 0) while she is still weary enough.
        public static bool ReliefDue(float prevTarget, float target, float weary, float minWeary)
            => prevTarget > 0f && target <= 0f && weary >= minWeary && weary > 0f;

        void StepRelief(float target)
        {
            var P = Profile;
            bool due = ReliefDue(_wearyTargetPrev, target, _weary, P.ReliefMinWeary);
            _wearyTargetPrev = target;
            if (!due || !P.ReliefEnabled) return;
            _wind = Mathf.Max(_wind, Mathf.Clamp01(P.ReliefWind));
            Reliefs++;
        }
    }
}
