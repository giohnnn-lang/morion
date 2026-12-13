using UnityEngine;

namespace Morion.Systems
{
    // HMOTION_BEEDUCK (source side): when the heroine startles a bee off its flower, the bee zips away; this tells
    // anyone listening where it was (the heroine ducks her head away from it, Player.HeroineMotion.BeeDuck).
    public partial class FlowerBees
    {
        // A bee was startled at this spot (world). `test` is true for the bee self-tests' own bees.
        public static event System.Action<Vector3, bool> Startled;
        public static int StartledCount { get; private set; }

        void BeeStartled(Bee b)
        {
            if (b == null) return;
            StartledCount++;
            try { Startled?.Invoke(b.Pos, b.Test); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // Self-tests: as if a natural bee had been startled at `at`.
        internal static void StartledForTest(Vector3 at, bool testBee = false) { StartledCount++; Startled?.Invoke(at, testBee); }
    }
}
