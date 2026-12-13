using UnityEngine;

namespace Morion.Combat
{
    // Read-outs for MonsterBounce.Squish: who is around and what it chases.
    public partial class MonsterAI
    {
        internal static int SquishLiveCount => Live.Count;
        internal static MonsterAI SquishLiveAt(int i) => i >= 0 && i < Live.Count ? Live[i] : null;
        internal bool SquishSolid => !Vanished && _body != null && !_body.IsDead;
        internal Transform SquishTarget => _target;
    }
}
