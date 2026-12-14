using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_FIGHTWATCH: when a fight breaks out near a villager, it turns to watch it (when she isn't right beside it),
    // leaning forward a little, and stops its idle glances. When a monster is beaten in sight, the villager gives a
    // little cheer hop; when the heroine is hurt in sight, it winces (leans back and shrinks for a moment). It goes
    // back to its own facing a while after the last hit. Numbers: LookProfile.NpcWatch*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public Vector3 WatchAt;
            public float WatchLeft = -1f, WatchCheerIn = -1f, WinceT = -1f, WatchPitch, WatchSag;
        }

        public int WatchCheers { get; private set; }
        public int WatchWinces { get; private set; }

        // ---- pure rules ----
        public static bool WatchInRange(Vector3 npc, Vector3 at, float range)
        {
            Vector3 d = at - npc; d.y = 0f;
            return d.sqrMagnitude <= range * range;
        }
        // The lean weight with `left` s of watching to go out of `hold`: quick in, eases out over the last half second.
        public static float WatchWeight(float left, float hold)
        {
            if (left <= 0f) return 0f;
            float into = Mathf.Max(0f, hold - left);
            return Mathf.Clamp01(left / 0.5f) * Mathf.Clamp01(into / 0.25f);
        }
        // The wince t s in, lasting `dur`: rises fast, eases back, 0 at both ends, never past 1.
        public static float WinceCurve(float t, float dur)
        {
            float u = t / Mathf.Max(0.05f, dur);
            if (u <= 0f || u >= 1f) return 0f;
            return Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI);
        }
        static bool Watching(Npc n) => n.WatchLeft > 0f;

        partial void EnableWatch() { Combatant.AnyDamaged += OnAnyDamaged; }
        partial void DisableWatch() { Combatant.AnyDamaged -= OnAnyDamaged; }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            var L = Look;
            if (c == null || L == null || !L.NpcLifeEnabled || !L.NpcWatchEnabled) return;
            Vector3 at = c.transform.position;
            foreach (var n in _npcs)
                if (n.Root != null && WatchInRange(n.Root.position, at, L.NpcWatchRange)) WatchHit(n, L, at, dmg, killed, c.IsPlayer);
        }

        void WatchHit(Npc n, LookProfile L, Vector3 at, float dmg, bool killed, bool player)
        {
            if (player)
            {
                if (dmg > 0f) { n.WinceT = 0f; WatchWinces++; }
                return;   // she is fighting nearby: the villager keeps its eyes on whatever she hits next
            }
            n.WatchAt = at;
            n.WatchLeft = Mathf.Max(0.1f, L.NpcWatchHold);
            if (killed) n.WatchCheerIn = Mathf.Max(0f, L.NpcWatchCheerDelay);
        }

        partial void StepWatch(Npc n, LookProfile L, float dt, bool near, ref float want)
        {
            n.WatchPitch = 0f; n.WatchSag = 0f;
            if (!L.NpcWatchEnabled) { n.WatchLeft = n.WatchCheerIn = n.WinceT = -1f; return; }
            if (n.WatchCheerIn >= 0f)
            {
                n.WatchCheerIn -= dt;
                if (n.WatchCheerIn < 0f) { WatchCheers++; Kick(n, L.NpcCheerBounce * Mathf.Max(0f, L.NpcWatchCheerShare)); }
            }
            if (n.WatchLeft > 0f)
            {
                n.WatchLeft -= dt;
                float w = WatchWeight(n.WatchLeft, Mathf.Max(0.1f, L.NpcWatchHold));
                if (!near)
                {
                    want = Mathf.Lerp(want, FaceYaw(n.Root, n.WatchAt, L.NpcMaxTurn), w);
                    n.WatchPitch = L.NpcWatchLeanDeg * w;
                }
            }
            if (n.WinceT >= 0f)
            {
                n.WinceT += dt;
                if (n.WinceT >= Mathf.Max(0.05f, L.NpcWatchWinceSeconds)) n.WinceT = -1f;
                else
                {
                    float k = WinceCurve(n.WinceT, L.NpcWatchWinceSeconds);
                    n.WatchPitch -= L.NpcWatchWinceDeg * k;
                    n.WatchSag += Mathf.Max(0f, L.NpcWatchWinceSquash) * k;
                }
            }
        }

        internal void WatchHitForTest(Npc n, Vector3 at, float dmg, bool killed, bool player) => WatchHit(n, Look, at, dmg, killed, player);
    }
}
