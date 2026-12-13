using System.Collections.Generic;
using UnityEngine;

namespace Morion.Combat
{
    // Shared helper: the live creatures (not vanished, frozen or dead) standing within `radius` of `at` on the ground
    // plane, for effects that touch everything round a point (PlayerController.StarSting).
    public partial class MonsterAI
    {
        public static int CollectLiveNear(Vector3 at, float radius, List<Combatant> into)
        {
            into.Clear();
            if (radius <= 0f) return 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m.Vanished || m.FrozenNow || m._body == null || m._body.IsDead) continue;
                var d = m.transform.position - at; d.y = 0f;
                if (d.magnitude <= radius) into.Add(m._body);
            }
            return into.Count;
        }
    }
}
