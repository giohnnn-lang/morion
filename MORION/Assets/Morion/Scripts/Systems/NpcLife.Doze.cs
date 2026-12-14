using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_DOZE: at night, a villager left alone for a while nods off: it droops forward, sags a little and nods
    // slowly. When the heroine comes near one that has dozed off, it wakes with a start (a jump and a quick shake of
    // the head) before greeting her as usual. By day, or with her near, it stays awake. Numbers: LookProfile.NpcDoze*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float DozeW, DozeShakeT = -1f, DozePitch, DozeSag, DozeRoll;
        }

        public int DozeStartles { get; private set; }
        [System.NonSerialized] public float? NightForTest;   // self-tests: pretend it is this much night

        // ---- pure rules ----
        // How dozy it should be: night, she is away and has been for a while.
        public static float DozeTarget(bool enabled, float night, bool near, float awayFor, float after)
            => enabled && !near && awayFor >= Mathf.Max(0f, after) ? Mathf.Clamp01(night) : 0f;
        // The startled shake t s in, lasting `dur`: a fading side-to-side wobble, 0 at both ends.
        public static float DozeShake(float t, float dur)
        {
            float u = t / Mathf.Max(0.05f, dur);
            if (u <= 0f || u >= 1f) return 0f;
            return Mathf.Sin(u * Mathf.PI * 6f) * (1f - u);
        }

        // Nodding off: no idle glances around (NpcLife.Glance) while this sleepy.
        static bool DozingOff(Npc n) => n.DozeW >= 0.5f;

        float NightNow()
        {
            if (NightForTest.HasValue) return NightForTest.Value;
            var day = DayNightCycle.Instance;
            return day != null ? AmbientMotes.NightWeight(day.Time01) : 0f;
        }

        partial void StepDoze(Npc n, LookProfile L, float dt, bool near)
        {
            n.DozePitch = 0f; n.DozeSag = 0f; n.DozeRoll = 0f;
            if (!L.NpcDozeEnabled) { n.DozeW = 0f; n.DozeShakeT = -1f; return; }
            if (near && !n.Near && n.DozeW >= L.NpcDozeStartleFrom)
            {
                DozeStartles++;
                n.DozeShakeT = 0f;
                Kick(n, L.NpcDozeStartleBounce);
            }
            float target = DozeTarget(true, NightNow(), near, n.AwayFor, L.NpcDozeAfter);
            float rate = Mathf.Max(0.01f, L.NpcDozeRate) * (target < n.DozeW ? Mathf.Max(1f, L.NpcDozeWakeMul) : 1f);
            n.DozeW = Mathf.MoveTowards(n.DozeW, target, rate * dt);
            float w = Mathf.SmoothStep(0f, 1f, n.DozeW);
            if (w > 0f)
            {
                n.DozePitch = (L.NpcDozeDroopDeg + L.NpcDozeNodDeg * Mathf.Sin(n.Phase * Mathf.Max(0.01f, L.NpcDozeNodHz) * Mathf.PI * 2f)) * w;
                n.DozeSag = Mathf.Max(0f, L.NpcDozeSag) * w;
            }
            if (n.DozeShakeT >= 0f)
            {
                n.DozeShakeT += dt;
                if (n.DozeShakeT >= Mathf.Max(0.05f, L.NpcDozeShakeSeconds)) n.DozeShakeT = -1f;
                else n.DozeRoll = L.NpcDozeShakeDeg * DozeShake(n.DozeShakeT, L.NpcDozeShakeSeconds);
            }
        }

        internal void DozeClearForTest() { NightForTest = null; foreach (var n in _npcs) { n.DozeW = 0f; n.DozeShakeT = -1f; } }
    }
}
