using UnityEngine;

namespace Morion.Combat
{
    // FX_BURNOUT (hook): remembers, as it falls, whether the creature was still on fire, and once it has landed
    // leaves the burn-out (or the hiss, in water) there. Never the boss.
    public partial class MonsterAI
    {
        bool _burnOutDue;
        public int BurnOuts { get; private set; }

        partial void NoteBurnOut()
        {
            var b = GetComponent<Burning>();
            bool boss = GetComponent<BossPulse>() != null;
            var D = Feel;
            _burnOutDue = BurnOut.Due(D != null && D.BurnOutEnabled, b != null && b.Lit, boss);
        }

        partial void BurnOutLanded(Vector3 land, bool inWater)
        {
            if (!_burnOutDue) return;
            _burnOutDue = false;
            try { BurnOut.At(land, inWater); BurnOuts++; }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        internal void BurnOutNoteForTest() => NoteBurnOut();
        internal void BurnOutClearForTest() { _burnOutDue = false; }
        internal bool BurnOutDueForTest => _burnOutDue;
    }
}
