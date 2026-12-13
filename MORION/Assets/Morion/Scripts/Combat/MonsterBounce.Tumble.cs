using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // KNOCK_TUMBLE: a creature knocked hard tumbles with the blow instead of sliding stiffly. Past the full speed it
    // rolls head over heels once, about whichever of its front, back or sides is nearest the blow (a clean roll,
    // not a skewed spin), lifting so it turns about its middle, and lands with a squash and the touchdown's dust;
    // a weaker knock past the least speed only rocks it back along the slide and springs upright. A new, harder
    // knock mid-tumble starts it again. Never the boss, nor while it is knocked down or launched (those have their
    // own poses). Numbers: CreatureMotionProfile.Tumble*.
    public partial class MonsterBounce
    {
        float _tbStart = -1f, _tbSpeed, _tbDur;
        int _tbTurns;
        Vector2 _tbAxis;     // (pitch sign, roll sign): which way the top goes over
        bool _tbLanded;
        float _tbPrevKnock;

        public int Tumbles { get; private set; }
        public int TumbleRolls { get; private set; }
        public int TumbleLandings { get; private set; }
        public bool Tumbling => _tbStart >= 0f;
        public float TumbleAngleNow { get; private set; }

        // ---- pure rules ----
        // 1 for a full roll, 0 for a lean, -1 for nothing.
        public static int TumbleTurns(CreatureMotionProfile P, float knockSpeed)
        {
            if (P == null || !P.TumbleEnabled) return -1;
            if (knockSpeed >= Mathf.Max(P.TumbleMinSpeed, P.TumbleFullSpeed)) return 1;
            return knockSpeed >= Mathf.Max(0.1f, P.TumbleMinSpeed) ? 0 : -1;
        }
        // The clean axis for a push in the body's own frame: front/back roll (pitch) or side roll, whichever is nearer.
        public static Vector2 TumbleAxis(Vector3 localPush)
        {
            localPush.y = 0f;
            if (localPush.sqrMagnitude < 1e-6f) return new Vector2(-1f, 0f);
            // +x euler tips the top toward +z; +z euler tips it toward -x (same as the recoil)
            return Mathf.Abs(localPush.z) >= Mathf.Abs(localPush.x) ? new Vector2(Mathf.Sign(localPush.z), 0f) : new Vector2(0f, -Mathf.Sign(localPush.x));
        }
        // Tumble angle (degrees) at progress k (0..1): a full eased turn per roll, or a lean that rises and falls.
        public static float TumbleAngle(CreatureMotionProfile P, float k, int turns, float knockSpeed)
        {
            if (P == null || turns < 0) return 0f;
            k = Mathf.Clamp01(k);
            if (turns >= 1)
            {
                float e = k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) * 0.5f;   // ease in-out
                return 360f * turns * e;
            }
            float share = Mathf.InverseLerp(P.TumbleMinSpeed, Mathf.Max(P.TumbleMinSpeed + 0.01f, P.TumbleFullSpeed), knockSpeed);
            return Mathf.Max(0f, P.TumbleLeanDeg) * Mathf.Lerp(0.4f, 1f, share) * Mathf.Sin(k * Mathf.PI);
        }

        bool TumbleBarred => GetComponent<BossPulse>() != null || (_ai != null && (_ai.KnockedDown || _ai.Launching));

        // Starts a tumble for a knock of `speed` along world direction `push`. Returns whether one started.
        bool BeginTumble(Vector3 push, float speed)
        {
            var P = Profile;
            int turns = TumbleTurns(P, speed);
            if (turns < 0 || TumbleBarred) return false;
            if (Tumbling && turns <= _tbTurns && speed <= _tbSpeed * 1.3f) return false;   // only a clearly harder knock restarts it
            _tbAxis = TumbleAxis(transform.InverseTransformDirection(push));
            _tbTurns = turns; _tbSpeed = speed; _tbStart = Time.time; _tbLanded = false;
            _tbDur = Mathf.Max(0.05f, turns >= 1 ? P.TumbleRollSeconds : P.TumbleLeanSeconds);
            Tumbles++; if (turns >= 1) TumbleRolls++;
            return true;
        }

        partial void StepTumble(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null || !P.TumbleEnabled || _body == null) { _tbStart = -1f; return; }
            Vector3 kv = _body.KnockVelocity; kv.y = 0f;
            float ks = kv.magnitude;
            if (ks > _tbPrevKnock + 0.5f) BeginTumble(kv, ks);   // a fresh knock (the slide only ever slows)
            _tbPrevKnock = ks;
            if (!Tumbling) { TumbleAngleNow = 0f; return; }
            if (TumbleBarred) { _tbStart = -1f; TumbleAngleNow = 0f; return; }
            float k = (Time.time - _tbStart) / _tbDur;
            if (k >= 1f + (_tbTurns >= 1 ? 0.35f : 0f)) { _tbStart = -1f; TumbleAngleNow = 0f; return; }
            float a = TumbleAngle(P, k, _tbTurns, _tbSpeed);
            TumbleAngleNow = a;
            euler.x += a * _tbAxis.x;
            euler.z += a * _tbAxis.y;
            if (_tbTurns >= 1)
            {
                if (k < 1f) pos.y += Mathf.Max(0f, P.TumbleLift) * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                else
                {
                    // landing: a quick squash that springs back over the tail of the tumble
                    if (!_tbLanded) { _tbLanded = true; TumbleLandings++; TouchdownFx(); }
                    float s = Mathf.Sin(Mathf.Clamp01((k - 1f) / 0.35f) * Mathf.PI) * Mathf.Clamp(P.TumbleLandSquash, 0f, 0.5f);
                    scale.y *= 1f - s; scale.x *= 1f + s * 0.6f; scale.z *= 1f + s * 0.6f;
                }
            }
        }

        internal bool BeginTumbleForTest(Vector3 push, float speed) { _tbPrevKnock = 999f; return BeginTumble(push, speed); }
        internal void EndTumbleForTest() { _tbStart = -1f; TumbleAngleNow = 0f; _tbPrevKnock = 0f; }
        internal void AgeTumbleForTest(float secs) { if (_tbStart >= 0f) _tbStart = Time.time - secs; }
    }
}
