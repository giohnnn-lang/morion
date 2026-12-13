using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_STEAMSHY (who hears it): every live creature within its own SteamShyRadius of the hiss flinches
    // (MonsterBounce.SteamShy). Called by PlayerController.IronTemper when the heated blade cools.
    public partial class MonsterAI
    {
        public static int SteamHisses { get; private set; }

        public static int SteamStartle(Vector3 at)
        {
            SteamHisses++;
            int n = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m.Vanished || m.FrozenNow || m._body == null || m._body.IsDead) continue;
                if (m.TryGetComponent<MonsterBounce>(out var mb) && mb.SteamShy(at)) n++;
            }
            return n;
        }
    }
}
