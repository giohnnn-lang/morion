using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_POTIONSNIFF (who smells it): every live creature within its own PotionSniffRadius of her when she drinks
    // a potion catches the scent (MonsterBounce.PotionSniff). Called by PlayerController.UsePotion.
    public partial class MonsterAI
    {
        public static int PotionWhiffs { get; private set; }

        public static int PotionWhiff(Vector3 at)
        {
            PotionWhiffs++;
            int n = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var m = Live[i];
                if (m == null || m.Vanished || m.FrozenNow || m._body == null || m._body.IsDead) continue;
                if (m.TryGetComponent<MonsterBounce>(out var mb) && mb.PotionSniff(at)) n++;
            }
            return n;
        }
    }
}
