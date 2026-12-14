using UnityEngine;

namespace Morion.Combat
{
    // The boss's enrage roar, told to anyone who wants to react to it (HeroineMotion.RoarBrace): where it roared
    // and how long the roar lasts. Raised from BeginEnrage. `test` marks a roar raised by a self-test on its own.
    public partial class MonsterAI
    {
        public static event System.Action<Vector3, float, bool> Roared;
        public static int RoarsRaised { get; private set; }

        static void RaiseRoared(Vector3 at, float seconds, bool test)
        {
            RoarsRaised++;
            var h = Roared;
            if (h == null) return;
            foreach (System.Action<Vector3, float, bool> f in h.GetInvocationList())
            {
                try { f(at, seconds, test); }
                catch (System.Exception e) { Debug.LogException(e); }   // one listener must not stop the others
            }
        }

        internal static void RoaredForTest(Vector3 at, float seconds, bool test = false) => RaiseRoared(at, seconds, test);
    }
}
