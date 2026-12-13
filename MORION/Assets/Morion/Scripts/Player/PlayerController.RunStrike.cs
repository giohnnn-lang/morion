using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // RUN_STRIKE: swinging out of a sprint. The first swing of a chain, started while she runs at sprint speed,
    // becomes a running strike: a longer, faster step-in carries her into the blow, it hits harder and shoves
    // further, dust bursts at her feet as she pushes off and a ring marks where the blade lands. The rest of the
    // chain is as before. Off in the automated runs (exact-damage tests), a test turns it on.
    // Numbers: HeroineMotionProfile.RunStrike*.
    public partial class PlayerController
    {
        internal static bool RunStrikeLiveForTest;
        internal static bool RunStrikeLive => MonsterAI.AutoRuns || RunStrikeLiveForTest;

        float _lungeBoost = 1f, _lungeSecs = -1f;
        bool _runStrikePending;

        public int RunStrikes { get; private set; }
        public int RunStrikesLanded { get; private set; }
        public float LastRunSpeed { get; private set; }
        public bool RunStrikePending => _runStrikePending;
        public float LungeBoostNow => _lungeBoost;

        // ---- pure rule ----
        public static bool IsRunStrike(HeroineMotionProfile P, int swing, float speed, float runSpeed, bool live)
            => P != null && P.RunStrikeEnabled && live && swing == 0 && runSpeed > 0f && speed >= runSpeed * Mathf.Max(0.1f, P.RunStrikeMinSpeedShare);

        // From DoAttack, before the aim turn: sets this swing's step-in and, on a running strike, its damage.
        void RunStrikeCheck(int swing, float runSpeed, ref float raw)
        {
            var P = MP;
            _lungeBoost = 1f; _lungeSecs = P.LungeSeconds; _runStrikePending = false;
            Vector3 flat = _moveVel; flat.y = 0f;
            float speed = flat.magnitude;
            if (!IsRunStrike(P, swing, speed, runSpeed, RunStrikeLive)) return;
            _lungeBoost = Mathf.Max(1f, P.RunStrikeLungeMul);
            _lungeSecs = Mathf.Max(0.01f, P.RunStrikeLungeSeconds);
            raw *= Mathf.Max(0f, P.RunStrikeDamageMul);
            _runStrikePending = true;
            RunStrikes++; LastRunSpeed = speed;
            if (P.RunStrikeDust > 0) EmitDust(P.RunStrikeDust);
        }

        // From Strike, as the blow lands: a running strike shoves further and rings the ground.
        void RunStrikeLand(int swing, Vector3 at, ref float knock)
        {
            if (!_runStrikePending || swing != 0) return;
            _runStrikePending = false;
            var P = MP;
            knock *= Mathf.Max(0f, P.RunStrikeKnockMul);
            RunStrikesLanded++;
            try
            {
                Vector3 ground = at; ground.y = transform.position.y;
                if (P.RunStrikeRing > 0f) CombatFx.Ring(ground, P.RunStrikeRingColor, P.RunStrikeRing);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
        }

        // Self-test: decide a swing as if running at `speed`, and land it.
        internal float RunStrikeForTest(int swing, float speed, float runSpeed, float raw)
        {
            _moveVel = transform.forward * speed;
            RunStrikeCheck(swing, runSpeed, ref raw);
            _moveVel = Vector3.zero;
            return raw;
        }
        internal float RunStrikeLandForTest(float knock) { RunStrikeLand(0, transform.position + transform.forward, ref knock); return knock; }
        internal void RunStrikeResetForTest() { _lungeBoost = 1f; _lungeSecs = -1f; _runStrikePending = false; }
    }
}
