using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_RESPAWNWAKE: when she gets back up in the village after falling (PlayerController.Respawned), she
    // comes to rather than snapping straight to attention: she starts slumped, chest folded forward, chin on her
    // chest and shoulders dropped, holds that a breath, then straightens up slowly, and partway up gives her head
    // one groggy shake side to side, fading out. If she sets off at once it all plays faster so she is never left
    // slumped while running; a dodge or falling again ends it. Game time. Bones only.
    // Numbers: HeroineMotionProfile.RespawnWake*.
    public partial class HeroineMotion
    {
        float _respawnWakeT = -1f;
        bool _respawnWakeHooked;
        public int RespawnWakes { get; private set; }
        public bool RespawnWaking => _respawnWakeT >= 0f;
        public float RespawnWakeSlumpNow { get; private set; }      // chest folded forward (deg)
        public float RespawnWakeHeadNow { get; private set; }       // chin down (deg)
        public float RespawnWakeShoulderNow { get; private set; }   // shoulders dropped (deg)
        public float RespawnWakeShakeNow { get; private set; }      // head shake yaw (deg about up)
        [System.NonSerialized] public float? RespawnWakeSpeedOverride;   // self-tests: pretend she is standing / running

        // Rules. How slumped she still is t s after getting up: fully at first, held for `hold`, then straightening
        // over `rise`; 0 before the start and once straight.
        public static float RespawnWakeSlump(float t, float hold, float rise)
        {
            if (t < 0f) return 0f;
            float h = Mathf.Max(0f, hold), r = Mathf.Max(0.01f, rise);
            if (t < h) return 1f;
            if (t >= h + r) return 0f;
            return Mathf.SmoothStep(1f, 0f, (t - h) / r);
        }

        // The groggy head shake: starts at `at`, lasts `dur`, swings both ways at `hz` and dies away; 0 outside.
        public static float RespawnWakeShake(float t, float at, float dur, float deg, float hz)
        {
            float u = t - at;
            if (u <= 0f || dur <= 0f || u >= dur) return 0f;
            return Mathf.Sin(u * Mathf.Max(0.1f, hz) * Mathf.PI * 2f) * deg * (1f - u / dur);
        }

        // How fast the wake plays: as set while she stands, `haste` times faster once she moves past `moveSpeed`.
        public static float RespawnWakeRate(float speed, float moveSpeed, float haste)
            => speed > Mathf.Max(0.01f, moveSpeed) ? Mathf.Max(1f, haste) : 1f;

        // Total length of the wake at the standing rate: the slump and rise, or the shake if that ends later.
        public static float RespawnWakeLength(float hold, float rise, float shakeAt, float shakeDur)
            => Mathf.Max(Mathf.Max(0f, hold) + Mathf.Max(0.01f, rise), Mathf.Max(0f, shakeAt + shakeDur));

        void OnRespawnedWake(PlayerController who)
        {
            if (this == null) { PlayerController.Respawned -= OnRespawnedWake; return; }
            if (who == null || _ctl == null || who != _ctl) return;
            TryRespawnWake();
        }

        bool TryRespawnWake()
        {
            var P = Profile;
            if (P == null || !P.RespawnWakeEnabled) return false;
            _respawnWakeT = 0f;
            RespawnWakes++;
            return true;
        }

        partial void StepRespawnWake(float dt)
        {
            if (!_respawnWakeHooked) { PlayerController.Respawned += OnRespawnedWake; _respawnWakeHooked = true; }
            if (_respawnWakeT < 0f) { RespawnWakeZero(); return; }
            var P = Profile;
            bool down = _body != null && _body.IsDead;
            bool dodging = _ctl != null && _ctl.IsDodging;
            float speed = RespawnWakeSpeedOverride ?? _speed;
            _respawnWakeT += dt * RespawnWakeRate(speed, P.RespawnWakeMoveSpeed, P.RespawnWakeMoveHaste);
            float len = RespawnWakeLength(P.RespawnWakeHold, P.RespawnWakeRise, P.RespawnWakeShakeAt, P.RespawnWakeShakeSeconds);
            if (!P.RespawnWakeEnabled || down || dodging || _respawnWakeT >= len) { _respawnWakeT = -1f; RespawnWakeZero(); return; }

            float s = RespawnWakeSlump(_respawnWakeT, P.RespawnWakeHold, P.RespawnWakeRise);
            RespawnWakeSlumpNow = P.RespawnWakeSlumpDeg * s;
            RespawnWakeHeadNow = P.RespawnWakeHeadDeg * s;
            RespawnWakeShoulderNow = P.RespawnWakeShoulderDeg * s;
            RespawnWakeShakeNow = RespawnWakeShake(_respawnWakeT, P.RespawnWakeShakeAt, P.RespawnWakeShakeSeconds, P.RespawnWakeShakeDeg, P.RespawnWakeShakeHz);

            Vector3 up = Vector3.up, right = Right;
            var chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(RespawnWakeSlumpNow, right) * chest.rotation;   // folds forward
            // shoulders drop: the opposite way to a shrug
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(-RespawnWakeShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(-RespawnWakeShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(RespawnWakeHeadNow, right) * _head.rotation;   // chin down
                _head.rotation = Quaternion.AngleAxis(RespawnWakeShakeNow, up) * _head.rotation;
            }
        }

        void RespawnWakeZero()
        {
            RespawnWakeSlumpNow = 0f; RespawnWakeHeadNow = 0f; RespawnWakeShoulderNow = 0f; RespawnWakeShakeNow = 0f;
        }

        internal bool RespawnWakeForTest() => TryRespawnWake();
        internal void RespawnWakeHookForTest(PlayerController who) => OnRespawnedWake(who);
        internal void RespawnWakeClearForTest() { _respawnWakeT = -1f; RespawnWakeZero(); RespawnWakeSpeedOverride = null; }
        internal PlayerController RespawnWakeCtlForTest => _ctl;
    }
}
