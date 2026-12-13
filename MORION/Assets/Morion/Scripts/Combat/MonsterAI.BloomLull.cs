using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_BLOOMLULL (who is told): every live creature hears of a new blessed patch from her heal
    // (SkillCaster.HealBloom); each one is lulled only while it stands on it (MonsterBounce.BloomLull).
    public partial class MonsterAI
    {
        public static int BloomSoothes { get; private set; }

        public static int BloomSoothe(Vector3 at, float radius, float seconds)
        {
            BloomSoothes++;
            int n = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m.Vanished || m._body == null || m._body.IsDead) continue;
                if (m.TryGetComponent<MonsterBounce>(out var mb) && mb.BloomLull(at, radius, seconds)) n++;
            }
            return n;
        }
    }
}
