using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_LEADERFALL: when an elite falls, the light creatures near it lose heart. Each one in reach either turns
    // tail at once (the usual run of MonsterAI.Flee, look-backs and all) or, if it keeps its nerve, holds back its
    // next bite for a beat; the flinch at a fallen packmate (MonsterAI.Fallen) plays first either way. Bosses, heavies
    // and other elites are not shaken. It changes what creatures do, so it runs only in play (MonsterAI.AutoRuns) or
    // when a test asks. Numbers: CreatureMotionProfile.LeaderFall*.
    public partial class MonsterAI
    {
        public int LeaderFallFlees { get; private set; }    // runs started because a leader fell
        public int LeaderFallHolds { get; private set; }    // bites held back because a leader fell
        public int LeaderFallRouted { get; private set; }   // (on the elite) how many it shook as it fell

        internal static bool LeaderFallLiveForTest;
        static bool LeaderFallLive => AutoRuns || LeaderFallLiveForTest;

        public enum LeaderFallKind { None, Hold, Flee }

        // Rule: what a creature does when a leader falls `dist` away.
        public static LeaderFallKind LeaderFallFor(bool enabled, bool alive, bool sturdy, bool busy, float dist, float radius, float roll, float fleeChance)
        {
            if (!enabled || !alive || sturdy || dist > radius) return LeaderFallKind.None;
            if (!busy && roll < Mathf.Clamp01(fleeChance)) return LeaderFallKind.Flee;
            return LeaderFallKind.Hold;
        }

        partial void OnLeaderFell()
        {
            var M = Motion;
            if (!IsElite || M == null || !LeaderFallLive) return;
            LeaderFallRouted += RoutAround(transform.position, Mathf.Max(0f, M.LeaderFallRadius), this, null, -1f);
        }

        // Shakes the creatures within `radius` of `at` (all but `except`; only `only` when given). roll < 0 rolls each.
        internal static int RoutAround(Vector3 at, float radius, MonsterAI except, MonsterAI only, float roll)
        {
            int n = 0;
            foreach (var o in FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                if (o == null || o == except || (only != null && o != only) || o.Vanished || !o.isActiveAndEnabled || o.Motion == null || o.Data == null) continue;
                var M = o.Motion;
                var c = o.GetComponent<Combatant>();
                Vector3 d = o.transform.position - at; d.y = 0f;
                bool sturdy = o.Heavy || o.IsElite || o.GetComponent<BossPulse>() != null;
                bool busy = o._attackStart >= 0f || o.ChargeNow != ChargePhase.None || o.SlamNow != SlamPhase.None || o.FrozenNow || o.FreezeBusy;
                float r = roll >= 0f ? roll : (AutoCharge ? Random.value : 1f);
                var kind = LeaderFallFor(M.LeaderFallEnabled, c == null || !c.IsDead, sturdy, busy, d.magnitude, radius, r, M.LeaderFallFleeChance);
                if (kind == LeaderFallKind.Flee)
                {
                    o._fleeRolled = true; o._fleeLife = o.Respawns;
                    o.BeginFlee();
                    o.LeaderFallFlees++; n++;
                    if (Morion.MonsterAlerts.Instance != null) Morion.MonsterAlerts.Instance.ShowRout(o);   // UI_ROUTALERT
                }
                else if (kind == LeaderFallKind.Hold)
                {
                    o._attackCd = Mathf.Max(o._attackCd, Mathf.Max(0f, M.LeaderFallDelay));
                    o.LeaderFallHolds++; n++;
                }
            }
            return n;
        }

        internal bool FleeRolledForTest { get => _fleeRolled; set => _fleeRolled = value; }
        internal void FleeStopForTest() { _fleeStart = -99f; }
    }
}
