using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_HUDDLE: at night, creatures dozing off (MonsterBounce.Drowsy) close to another dozing one lean into it,
    // slowly, as if propping each other up, and the two sway together in time, so a sleepy field shows little pairs.
    // The lean follows how drowsy both are; it lets go as soon as either wakes, moves off or is disturbed. Never the
    // boss. Pure look. Numbers: CreatureMotionProfile.Huddle*.
    public partial class MonsterBounce
    {
        float _hdW, _hdLook;
        MonsterBounce _hdPartner;
        [System.NonSerialized] internal MonsterBounce HuddleWithForTest;   // self-tests: this partner, at any distance
        [System.NonSerialized] internal float? HuddleDrowsyForTest;        // self-tests: pretend both are this drowsy

        public int Huddles { get; private set; }
        public MonsterBounce HuddlePartner => _hdPartner;
        public float HuddleWeight => _hdW;
        public Vector3 HuddleLeanWorld { get; private set; }   // flat unit toward the partner times the weight

        // ---- pure rules ----
        // How much it leans in: both drowsy enough and the neighbour near enough, by the less drowsy of the two.
        public static float HuddleTarget(bool enabled, float mine, float theirs, float minDrowsy, float dist, float radius)
        {
            if (!enabled || dist > Mathf.Max(0f, radius) || mine < minDrowsy || theirs < minDrowsy) return 0f;
            return Mathf.Clamp01(Mathf.Min(mine, theirs));
        }
        // The shared sway at time `t`: the same for both, so they move in step.
        public static float HuddleSway(float t, float hz) => Mathf.Sin(t * Mathf.Max(0.01f, hz) * Mathf.PI * 2f);

        // The flat way across the line between two creatures, the same for either of them (the line is taken from the
        // one further west, or south when level).
        public static Vector3 HuddleAcross(Vector3 a, Vector3 b)
        {
            bool aFirst = a.x < b.x - 1e-4f || (Mathf.Abs(a.x - b.x) <= 1e-4f && a.z <= b.z);
            Vector3 line = aFirst ? b - a : a - b; line.y = 0f;
            if (line.sqrMagnitude < 1e-8f) return Vector3.right;
            return Vector3.Cross(Vector3.up, line.normalized);
        }

        float HuddleDrowsyOf(MonsterBounce b) => b.HuddleDrowsyForTest ?? b.DrowsyWeight;

        bool HuddleBarred()
        {
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            return Tumbling;
        }

        MonsterBounce HuddleFind(float radius, float minDrowsy)
        {
            MonsterBounce best = null; float bestD = radius;
            foreach (var ai in MonsterAI.LiveForFx)
            {
                if (ai == null || ai == _ai) continue;
                var b = ai.GetComponent<MonsterBounce>();
                if (b == null || b == this || !b.isActiveAndEnabled || HuddleDrowsyOf(b) < minDrowsy || b.HuddleBarred()) continue;
                Vector3 d = b.transform.position - transform.position; d.y = 0f;
                float m = d.magnitude;
                if (m <= bestD) { bestD = m; best = b; }
            }
            return best;
        }

        partial void StepHuddle(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            HuddleLeanWorld = Vector3.zero;
            var P = Profile;
            if (P == null) return;
            float mine = HuddleDrowsyOf(this);
            bool barred = HuddleBarred();
            if (HuddleWithForTest != null) _hdPartner = HuddleWithForTest;
            else if (!barred && P.HuddleEnabled && mine >= P.HuddleMinDrowsy)
            {
                _hdLook -= dt;
                if (_hdLook <= 0f)
                {
                    _hdLook = Mathf.Max(0.1f, P.HuddleLookEvery) * (0.75f + 0.5f * ScratchSeed(IdleSeedId + 701, Huddles));
                    var was = _hdPartner;
                    _hdPartner = HuddleFind(P.HuddleRadius, P.HuddleMinDrowsy);
                    if (_hdPartner != null && _hdPartner != was) Huddles++;
                }
            }
            else _hdLook = 0f;

            float target = 0f;
            Vector3 d = Vector3.zero;
            if (_hdPartner != null && !barred)
            {
                d = _hdPartner.transform.position - transform.position; d.y = 0f;
                float reach = HuddleWithForTest != null ? float.MaxValue : P.HuddleRadius * 1.3f;
                target = HuddleTarget(P.HuddleEnabled, mine, HuddleDrowsyOf(_hdPartner), P.HuddleMinDrowsy, d.magnitude, reach);
                if (_hdPartner.HuddleBarred() || !_hdPartner.isActiveAndEnabled) target = 0f;
            }
            _hdW = Mathf.MoveTowards(_hdW, target, dt * Mathf.Max(0.05f, P.HuddleRate) * (target < _hdW ? 3f : 1f));
            if (_hdW <= 1e-3f) { if (target <= 0f && HuddleWithForTest == null) _hdPartner = null; return; }
            if (d.sqrMagnitude < 1e-6f) return;
            Transform frame = Visual != null && Visual.parent != null ? Visual.parent : transform;
            Vector3 l = frame.InverseTransformDirection(d.normalized);
            Vector2 u = new Vector2(l.x, l.z);
            if (u.sqrMagnitude < 1e-8f) return;
            u.Normalize();
            float w = Mathf.SmoothStep(0f, 1f, _hdW);
            HuddleLeanWorld = d.normalized * w;
            float lean = Mathf.Max(0f, P.HuddleLeanDeg) * w;
            euler.x += u.y * lean;    // a positive pitch tips the top toward local +z
            euler.z += -u.x * lean;   // a positive roll tips the top toward local -x
            // the shared sway, across the line between them, the same world way and phase for both so they move in step
            Vector3 across = HuddleAcross(transform.position, _hdPartner.transform.position);
            Vector3 la = frame.InverseTransformDirection(across);
            float s = HuddleSway(Time.time, P.HuddleSwayHz) * P.HuddleSwayDeg * w;
            euler.x += la.z * s;
            euler.z += -la.x * s;
        }

        internal bool HuddleBarredForTest => HuddleBarred();
        internal void HuddleClearForTest() { HuddleWithForTest = null; HuddleDrowsyForTest = null; _hdPartner = null; _hdW = 0f; _hdLook = 0f; HuddleLeanWorld = Vector3.zero; }
    }
}
