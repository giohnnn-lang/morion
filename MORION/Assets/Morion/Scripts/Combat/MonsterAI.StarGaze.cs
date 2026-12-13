using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_STARGAZE (who watches): every live creature within its own StarGazeRadius of her when the stardust goes
    // up watches it rise and fall (MonsterBounce.StarGaze). Called by PlayerController.StarStaff on a star staff cast.
    public partial class MonsterAI
    {
        public static int StarShows { get; private set; }

        public static int StarWatch(Vector3 at, float rise)
        {
            StarShows++;
            int n = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m.Vanished || m.FrozenNow || m._body == null || m._body.IsDead) continue;
                if (m.TryGetComponent<MonsterBounce>(out var mb) && mb.StarGaze(at, rise)) n++;
            }
            return n;
        }
    }
}
