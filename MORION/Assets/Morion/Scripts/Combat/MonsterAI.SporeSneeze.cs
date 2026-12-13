using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_SPORESNEEZE (bite wait): a sneezing creature's next bite waits (MonsterBounce.SporeSneeze).
    public partial class MonsterAI
    {
        public int SneezeHolds { get; private set; }

        internal void SneezeHold(float seconds)
        {
            if (seconds <= 0f) return;
            _attackCd = Mathf.Max(_attackCd, seconds);
            SneezeHolds++;
        }
    }
}
