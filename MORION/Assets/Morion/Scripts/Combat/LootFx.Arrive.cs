using UnityEngine;

namespace Morion.Combat
{
    // Who caught the last drop: counted when a drop's flight reaches its target (HeroineMotion.Catch reads it).
    public partial class LootFx
    {
        public static int Arrivals { get; private set; }
        public static Transform LastArrivedAt { get; private set; }

        partial void NoteArrived()
        {
            Arrivals++;
            LastArrivedAt = _target;
        }
    }
}
