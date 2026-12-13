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
        float _riposteUntil = -99f;
        bool _riposteUsed;
        public bool ParryExposed => Time.time < _riposteUntil && !_riposteUsed;
        public int Ripostes { get; private set; }
        public int RipostesTaken { get; private set; }

        // Rule: how long it stays open after a parry.
        public static float RiposteOpenFor(bool enabled, float seconds) => enabled ? Mathf.Max(0f, seconds) : 0f;

        void OpenRiposte(CreatureMotionProfile M)
        {
            float open = RiposteOpenFor(M.RiposteEnabled, M.RiposteSeconds);
            if (open <= 0f) return;
            _riposteUntil = Time.time + open;
            _riposteUsed = false;
            Ripostes++;
            ShowRiposteStars(M);   // MonsterAI.RiposteStars
        }

        void RiposteTaken() { _riposteUsed = true; RipostesTaken++; RiposteStrikeFx(); }   // MonsterAI.RiposteStrike

        internal void RiposteOpenForTest(float seconds) { _riposteUntil = Time.time + seconds; _riposteUsed = false; }
        internal void OpenRiposteForTest() { if (Motion != null) OpenRiposte(Motion); }
        internal void RiposteClearForTest() { _riposteUntil = -99f; _riposteUsed = false; }
    }
}
