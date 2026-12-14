using System.Collections.Generic;

namespace Morion.Combat
{
    // Read-only view of the creatures that are enabled right now, for effects that watch them all (AngerMark).
    public partial class MonsterAI
    {
        internal static IReadOnlyList<MonsterAI> LiveForFx => Live;
    }
}
