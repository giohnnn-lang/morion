using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_DAWNWAKE: a creature that dozed off in the night (MonsterBounce.Drowsy) and comes out of it because the
    // night is over, not because something startled it, wakes with a big stretch: it rears its face up, stretches
    // tall, holds it like a yawn, comes down and gives its head a little shake to clear the sleep. Same rear/shake
    // shape as MMOTION_LEVELAWE, slower and bigger. Pure look. Numbers: CreatureMotionProfile.DawnWake*.
    public partial class MonsterBounce
    {
        bool _dwArmed;
        float _dwT = -1f;
        public int DawnWakes { get; private set; }
        public bool DawnWaking => _dwT >= 0f;
        public float DawnWakePitchNow { get; private set; }   // + face up (deg)

        // Rule: does a creature that dozed off (armed) wake with a stretch now: its drowsiness has fallen to `wakeTo`,
        // the night is down to `nightMax` or less, and nothing is going on.
        public static bool DawnWakeDue(bool armed, float drowsy, float wakeTo, float night, float nightMax, bool busy)
            => armed && drowsy <= wakeTo && night <= nightMax && !busy;

        partial void StepDawnWake(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null || !P.DawnWakeEnabled) { _dwArmed = false; _dwT = -1f; DawnWakePitchNow = 0f; return; }
            if (_drowsy >= P.DawnWakeFrom) _dwArmed = true;
            if (_dwArmed && _drowsy <= P.DawnWakeTo)
            {
                bool busy = DrowsyBusy() || _energy > 0.5f || (_body != null && _body.IsDead);   // moving off woke it, not the dawn
                if (DawnWakeDue(true, _drowsy, P.DawnWakeTo, DrowsyNightNow, P.DawnWakeNightMax, busy)) { _dwT = 0f; DawnWakes++; }
                _dwArmed = false;   // woken one way or the other: it has to doze off again to stretch again
            }
            if (_dwT < 0f) { DawnWakePitchNow = 0f; return; }
            float len = Mathf.Max(0.1f, P.DawnWakeSeconds);
            _dwT += dt;
            float k = _dwT / len;
            if (k >= 1f) { _dwT = -1f; DawnWakePitchNow = 0f; return; }
            float rear = LevelAweRear(k);
            DawnWakePitchNow = P.DawnWakeRearDeg * rear;
            euler.x -= DawnWakePitchNow;   // face up is negative
            euler.z += P.DawnWakeShakeDeg * LevelAweShake(k, P.DawnWakeShakes);
            float st = Mathf.Max(0f, P.DawnWakeStretch) * rear;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);   // keep its volume
            scale.x *= side; scale.z *= side;
        }

        internal void DawnWakeArmForTest() => _dwArmed = true;
        internal void DawnWakeClearForTest() { _dwArmed = false; _dwT = -1f; DawnWakePitchNow = 0f; }
    }
}
