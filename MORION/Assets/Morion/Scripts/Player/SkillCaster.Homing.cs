using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // SKILL_HOMING: a fireball or a triple-shot bolt no longer flies dead straight past a creature it nearly
    // touched. After a short straight start it bends gently (HomingTurnDeg per second, speed kept) toward the
    // living creature closest to its own line inside a cone ahead of it, and turns its comet to face the new
    // heading. Each shot picks for itself, so the triple shot's side bolts go for side creatures when there are
    // any. In the automated runs it stays off (tests aim exactly), and a test turns it on.
    // Numbers: LookProfile.Homing*.
    public partial class SkillCaster
    {
        internal static bool HomingLiveForTest;
        internal static bool HomingLive => MonsterAI.AutoRuns || HomingLiveForTest;

        public int HomingTurns { get; private set; }

        static readonly List<Combatant> _homingPool = new();
        static int _homingPoolFrame = -1;

        // ---- pure rules ----
        public static bool HomingOn(LookProfile L, bool live) => L != null && L.HomingEnabled && live && L.HomingTurnDeg > 0f;
        // Is a creature `to` away (from the shot) inside the cone ahead of `fwd` and in range? Judged on the ground plane for the angle.
        public static bool InHomingCone(LookProfile L, Vector3 fwd, Vector3 to)
        {
            if (L == null) return false;
            if (to.magnitude > Mathf.Max(0f, L.HomingRange)) return false;
            Vector3 f = fwd; f.y = 0f; Vector3 t = to; t.y = 0f;
            if (f.sqrMagnitude < 1e-6f || t.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(f, t) <= Mathf.Clamp(L.HomingConeDeg, 5f, 90f);
        }
        // Turn `vel` toward `to` by at most maxDeg, keeping its speed.
        public static Vector3 SteerToward(Vector3 vel, Vector3 to, float maxDeg)
        {
            float speed = vel.magnitude;
            if (speed < 1e-5f || to.sqrMagnitude < 1e-6f || maxDeg <= 0f) return vel;
            return Vector3.RotateTowards(vel, to.normalized * speed, maxDeg * Mathf.Deg2Rad, 0f).normalized * speed;
        }

        // The creature this shot should bend toward: the one closest to its line inside the cone, or none.
        static Combatant HomingTarget(LookProfile L, Vector3 pos, Vector3 vel)
        {
            if (_homingPoolFrame != Time.frameCount)
            {
                _homingPoolFrame = Time.frameCount;
                _homingPool.Clear();
                _homingPool.AddRange(Object.FindObjectsByType<Combatant>(FindObjectsInactive.Exclude));
            }
            Combatant best = null; float bestAngle = float.MaxValue;
            foreach (var c in _homingPool)
            {
                if (c == null || c.IsPlayer || c.IsDead || c.Evading) continue;   // never chase a creature hopping clear
                Vector3 to = c.transform.position + Vector3.up * 0.8f - pos;
                if (!InHomingCone(L, vel, to)) continue;
                Vector3 f = vel; f.y = 0f; Vector3 t = to; t.y = 0f;
                float a = Vector3.Angle(f, t);
                if (a < bestAngle) { bestAngle = a; best = c; }
            }
            return best;
        }

        // One frame of homing for a shot at `pos` flying `vel`, `age` seconds old. Returns the new velocity.
        Vector3 HomingStep(Vector3 pos, Vector3 vel, float age, float dt)
        {
            var L = UiSkin.Look;
            if (!HomingOn(L, HomingLive) || age < Mathf.Max(0f, L.HomingDelay)) return vel;
            var target = HomingTarget(L, pos, vel);
            if (target == null) return vel;
            Vector3 to = target.transform.position + Vector3.up * 0.8f - pos;
            Vector3 nv = SteerToward(vel, to, L.HomingTurnDeg * Mathf.Max(0f, dt));
            if (nv != vel) HomingTurns++;
            return nv;
        }

        partial void HomeProjectile(Proj p)
        {
            if (p == null || p.T == null) return;
            Vector3 nv = HomingStep(p.T.position, p.Vel, Time.time - p.Born, Time.deltaTime);
            if (nv == p.Vel) return;
            p.Vel = nv;
            p.T.rotation = Quaternion.LookRotation(nv.normalized);   // the comet and its trail follow the bend
        }

        internal Vector3 HomingStepForTest(Vector3 pos, Vector3 vel, float age, float dt)
        {
            _homingPoolFrame = -1;   // the stand-ins were just made this frame
            return HomingStep(pos, vel, age, dt);
        }
    }
}
