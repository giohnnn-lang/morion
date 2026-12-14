using UnityEngine;

namespace Morion.Systems
{
    public partial class NpcLife
    {
        // A villager's greeting as it happens (HeroineMotion.GreetBow: she bows back): where the villager stands and
        // where the one it greeted is.
        public static event System.Action<Vector3, Vector3> Greeted;
        public static int GreetedRaised { get; private set; }

        static void RaiseGreeted(Vector3 npcAt, Vector3 targetAt)
        {
            GreetedRaised++;
            try { Greeted?.Invoke(npcAt, targetAt); }
            catch (System.Exception e) { Debug.LogException(e); }
        }
    }
}
