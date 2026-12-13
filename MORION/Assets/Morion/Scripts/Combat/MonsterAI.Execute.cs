using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_EXECUTE: the cue pass over the live creatures (ExecuteFx). A creature that her finisher could finish off,
    // within ExecuteCueRange of her, pulses a faint ring at its feet; at most ExecuteCueMax, nearest first.
    public partial class MonsterAI
    {
        static readonly List<(float d, MonsterAI m)> _exCue = new();

        // Whether a creature at this health shows the cue (alive, low enough, not a boss unless allowed).
        public static bool ExecuteCueFor(HitFeelData F, bool boss, float hp, float maxHp, float dist)
            => F != null && F.ExecuteCueEnabled && dist <= F.ExecuteCueRange && Combatant.ExecuteDue(F, true, boss, hp, maxHp);

        internal static int PulseExecuteCues(Vector3 from, HitFeelData F)
        {
            if (F == null || !F.ExecuteEnabled || !F.ExecuteCueEnabled) return 0;
            _exCue.Clear();
            foreach (var m in Live)
            {
                if (m == null || m._body == null || m._body.IsDead || m.Vanished) continue;
                Vector3 d = m.transform.position - from; d.y = 0f;
                float dist = d.magnitude;
                if (!ExecuteCueFor(F, Combatant.BossForExecute(m._body), m._body.HP, m._body.MaxHP, dist)) continue;
                _exCue.Add((dist, m));
            }
            _exCue.Sort((a, b) => a.d.CompareTo(b.d));
            int n = Mathf.Min(_exCue.Count, Mathf.Max(0, F.ExecuteCueMax));
            for (int i = 0; i < n; i++)
                CombatFx.Ring(_exCue[i].m.transform.position, F.ExecuteCueColor, Mathf.Max(0.2f, F.ExecuteCueRadius));
            _exCue.Clear();
            return n;
        }
    }
}
