using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_RAIN: in the rain, villagers hunch against it: a little forward and squashed down, with a small chilly
    // shiver, growing and fading with the weather's wetness. When the rain stops after a good soaking, each one
    // shakes the water off (a quick fading side-to-side wiggle with a small hop), at slightly different moments so
    // the village doesn't move as one. Numbers: LookProfile.NpcRain*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float RainW, RainShakeT = -1f, RainShakeWait = -1f, RainPitch, RainRoll, RainSag;
        }

        public int RainShakes { get; private set; }
        [System.NonSerialized] public float? RainWetForTest;   // self-tests: pretend the weather is this wet
        float _rainPeak;

        // The hunch weight for this wetness.
        public static float RainHunchFor(bool enabled, float wet) => enabled ? Mathf.Clamp01(wet) : 0f;
        // Whether the rain has stopped after a soaking: it was this wet, and it isn't raining any more.
        public static bool RainStopped(float peak, bool raining, float from) => !raining && peak >= Mathf.Clamp01(from) && peak > 0f;
        // The shake t s in, lasting `dur`, at `hz`: a fading wiggle, 0 at both ends, never past 1.
        public static float RainShake(float t, float dur, float hz)
        {
            float u = t / Mathf.Max(0.05f, dur);
            if (u <= 0f || u >= 1f) return 0f;
            return Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f) * Mathf.Sin(u * Mathf.PI) * (1f - u);
        }
        // Each villager's own delay before shaking, 0..spread, from its phase.
        public static float RainShakeDelay(float phase, float spread) => Mathf.Repeat(phase * 0.618034f, 1f) * Mathf.Max(0f, spread);

        float RainWetNow()
        {
            if (RainWetForTest.HasValue) return RainWetForTest.Value;
            var w = WeatherSystem.Instance;
            return w != null ? w.Wet : 0f;
        }

        bool RainingNow()
        {
            if (RainWetForTest.HasValue) return RainWetForTest.Value > 0.01f;
            var w = WeatherSystem.Instance;
            return w != null && w.State == WeatherSystem.WeatherState.Rain;
        }

        // Once a frame (before the villagers step): has a soaking just ended? Then each villager gets its shake queued.
        partial void StepRainWorld(LookProfile L)
        {
            if (!L.NpcRainEnabled) { _rainPeak = 0f; return; }
            bool raining = RainingNow();
            if (raining) { _rainPeak = Mathf.Max(_rainPeak, RainWetNow()); return; }
            if (RainStopped(_rainPeak, false, L.NpcRainShakeFrom))
                foreach (var n in _npcs) QueueRainShake(n, L);
            _rainPeak = 0f;
        }

        void QueueRainShake(Npc n, LookProfile L) { n.RainShakeWait = RainShakeDelay(n.Phase, L.NpcRainShakeSpread); n.RainShakeT = -1f; }

        partial void StepRain(Npc n, LookProfile L, float dt)
        {
            n.RainPitch = 0f; n.RainRoll = 0f; n.RainSag = 0f;
            if (!L.NpcRainEnabled) { n.RainW = 0f; n.RainShakeT = n.RainShakeWait = -1f; return; }
            n.RainW = Mathf.MoveTowards(n.RainW, RainHunchFor(true, RainWetNow()), Mathf.Max(0.05f, L.NpcRainRate) * dt);
            float w = Mathf.SmoothStep(0f, 1f, n.RainW);
            if (w > 0f)
            {
                n.RainPitch = L.NpcRainHunchDeg * w;
                n.RainSag = Mathf.Max(0f, L.NpcRainSquash) * w;
                n.RainRoll = L.NpcRainShiverDeg * w * Mathf.Sin(n.Phase * Mathf.Max(0.1f, L.NpcRainShiverHz) * Mathf.PI * 2f);
            }
            if (n.RainShakeWait >= 0f)
            {
                n.RainShakeWait -= dt;
                if (n.RainShakeWait < 0f) { n.RainShakeT = 0f; RainShakes++; Kick(n, L.NpcGreetBounce * 0.5f); }
            }
            if (n.RainShakeT >= 0f)
            {
                n.RainShakeT += dt;
                if (n.RainShakeT >= Mathf.Max(0.05f, L.NpcRainShakeSeconds)) n.RainShakeT = -1f;
                else n.RainRoll += L.NpcRainShakeDeg * RainShake(n.RainShakeT, L.NpcRainShakeSeconds, L.NpcRainShakeHz);
            }
        }

        internal void RainShakeForTest(Npc n) => QueueRainShake(n, Look);
        internal void RainClearForTest() { RainWetForTest = null; _rainPeak = 0f; }
        internal float RainPeakForTest => _rainPeak;
        internal void RainWorldForTest(LookProfile L) => StepRainWorld(L);
    }
}
