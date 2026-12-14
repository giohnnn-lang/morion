using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_RAGECHEER (who hears it): when the boss roars into its second wind (MonsterAI.Enrage), the small live
    // creatures round it, within their own RageCheerRadius, bounce in excitement (MonsterBounce.RageCheer). Bosses,
    // heavies and elites stay as they are. Called by BeginEnrage.
    public partial class MonsterAI
    {
        public static int RageRallies { get; private set; }

        internal static int RageCheerAround(Vector3 at, MonsterAI boss)
        {
            RageRallies++;
            int n = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m == boss || m.Vanished || m.FrozenNow || m._body == null || m._body.IsDead) continue;
                if (m.Heavy || m.IsElite || m.GetComponent<BossPulse>() != null) continue;
                if (m.TryGetComponent<MonsterBounce>(out var mb) && mb.RageCheer(at)) n++;
            }
            return n;
        }
    }
}
