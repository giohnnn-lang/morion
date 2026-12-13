using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_RIPOSTE: a creature reeling from a parried bite (MonsterAI.Parry) is open: her first blow on it within
    // RiposteSeconds is a counter, the same reward as hitting a creature left dizzy by a missed charge
    // (Combatant.Counter: more damage, counted critical, a little extra freeze, "반격!"). One counter per parry.
    // Numbers: CreatureMotionProfile.Riposte*, the counter's own CounterMul/CounterHitStop/CounterText.
    public partial class MonsterAI
    {
        float _riposteUntil = -99f, _riposteLen = 1f;
        bool _riposteUsed;
        // Fired when a parry leaves a creature open (MonsterBars.Riposte shows the window over it).
        public static event System.Action<MonsterAI> AnyRiposteOpened;
        // How much of the open window is left, 1 just after the parry to 0 when it shuts (0 once used).
        public float RiposteLeft01 => ParryExposed ? RiposteLeftShare(_riposteUntil, Time.time, _riposteLen) : 0f;
        public float RiposteWindowLen => _riposteLen;   // read-out: how long the last opening was
        public static float RiposteLeftShare(float until, float now, float len) => Mathf.Clamp01((until - now) / Mathf.Max(0.01f, len));
        public bool ParryExposed => Time.time < _riposteUntil && !_riposteUsed;
        public int Ripostes { get; private set; }
        public int RipostesTaken { get; private set; }

        // Rule: how long it stays open after a parry.
        public static float RiposteOpenFor(bool enabled, float seconds) => enabled ? Mathf.Max(0f, seconds) : 0f;

        void OpenRiposte(CreatureMotionProfile M)
        {
            float open = RiposteOpenFor(M.RiposteEnabled, M.RiposteSeconds);
            if (open <= 0f) return;
            _riposteUntil = Time.time + open; _riposteLen = open;
            _riposteUsed = false;
            Ripostes++;
            ShowRiposteStars(M);   // MonsterAI.RiposteStars
            AnyRiposteOpened?.Invoke(this);
        }

        void RiposteTaken() { _riposteUsed = true; RipostesTaken++; RiposteStrikeFx(); }   // MonsterAI.RiposteStrike

        internal void RiposteOpenForTest(float seconds) { _riposteUntil = Time.time + seconds; _riposteLen = Mathf.Max(0.01f, seconds); _riposteUsed = false; }
        internal void OpenRiposteForTest() { if (Motion != null) OpenRiposte(Motion); }
        internal void RiposteClearForTest() { _riposteUntil = -99f; _riposteUsed = false; }
    }
}
