using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_JUSTPARRY (creature side): after a just parry (PlayerController.JustParry) it reels longer and its
    // opening to her counter (MonsterAI.Riposte) lasts longer, by CreatureMotionProfile.JustParryStretch.
    public partial class MonsterAI
    {
        public int JustParried { get; private set; }

        // Rule: an end time pushed out so the span from now grows by `mul` (never shortened).
        public static float JustStretchUntil(float until, float now, float mul) => until <= now ? until : now + (until - now) * Mathf.Max(1f, mul);

        void JustParryStretch(CreatureMotionProfile M)
        {
            float mul = Mathf.Max(1f, M.JustParryStretch);
            JustParried++;
            StartJustSpin(M);   // MonsterAI.JustSpin
            if (mul <= 1f) return;
            float now = Time.time;
            _staggerUntil = JustStretchUntil(_staggerUntil, now, mul);
            if (_riposteUntil > now && !_riposteUsed)
            {
                _riposteUntil = JustStretchUntil(_riposteUntil, now, mul);
                _riposteLen = Mathf.Max(0.01f, _riposteUntil - now);
            }
        }

        internal void JustParryStretchForTest() { if (Motion != null) JustParryStretch(Motion); }
    }
}
