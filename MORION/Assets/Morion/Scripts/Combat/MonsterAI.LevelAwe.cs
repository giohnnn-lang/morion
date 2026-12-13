using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_LEVELAWE (who sees it): every live creature within its own LevelAweRadius of her when the level-up light
    // rises is dazzled (MonsterBounce.LevelAwe). Called by LevelUpFx.Play.
    public partial class MonsterAI
    {
        public static int LevelShows { get; private set; }

        public static int LevelAwe(Vector3 at)
        {
            LevelShows++;
            int n = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m.Vanished || m.FrozenNow || m._body == null || m._body.IsDead) continue;
                if (m.TryGetComponent<MonsterBounce>(out var mb) && mb.LevelAwe(at)) n++;
            }
            return n;
        }
    }
}
