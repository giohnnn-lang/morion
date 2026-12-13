using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_NOVICELUCK: the trainee's wooden sword brings beginner's luck. Every NoviceLuckEvery-th landed swing with it
    // is a lucky one: it bites NoviceLuckMul harder, "행운!" pops over what it hits and green-gold sparkles burst round
    // it. Swings are counted once however many creatures one swing hits; a swing that misses does not count. The
    // extra damage is gameplay, so it is off in automated runs unless a test turns it on; the luck's look always shows.
    // Numbers: HeroineMotionProfile.NoviceLuck*.
    public partial class PlayerController
    {
        internal static bool NoviceLuckLiveForTest;
        internal static bool NoviceLuckLive => MonsterAI.AutoRuns || NoviceLuckLiveForTest;
        int _luckLanded;
        bool _luckSwing, _luckCounted;
        public int LuckyHits { get; private set; }
        public int LuckySwings { get; private set; }

        public static bool IsNoviceGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.NoviceLuckItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var t in P.NoviceLuckItems) if (t == id) return true;
            return false;
        }

        // Rule: is the swing after `landed` landed swings a lucky one? (every `every`-th: 5th, 10th, ...)
        public static bool LuckyNext(int landed, int every) => every > 0 && (Mathf.Max(0, landed) + 1) % every == 0;

        bool NoviceGearNow()
        {
            var w = WeaponSlash.WeaponOf(transform);
            return MP.NoviceLuckEnabled && w != null && w.Data != null && IsNoviceGear(MP, w.Data.Id);
        }

        partial void NoviceRaw(ref float raw)
        {
            _luckSwing = false; _luckCounted = false;
            if (!NoviceGearNow()) return;
            _luckCounted = true;   // armed: the first creature this swing lands on counts it
            if (!LuckyNext(_luckLanded, MP.NoviceLuckEvery)) return;
            _luckSwing = true;
            if (NoviceLuckLive) raw *= Mathf.Max(1f, MP.NoviceLuckMul);
        }

        partial void NoviceHit(Combatant c, float dealt)
        {
            if (c == null || dealt <= 0f) return;
            var P = MP;
            if (_luckSwing)
            {
                LuckyHits++;
                var at = c.transform.position;
                var hf = HitFeedback.Instance;
                if (hf != null && P.NoviceLuckSparks > 0) hf.Burst(at + Vector3.up * 1f, P.NoviceLuckSparks, P.NoviceLuckColor);
                if (!string.IsNullOrEmpty(P.NoviceLuckText)) DamageNumber.Show(at + Vector3.up * 2f, P.NoviceLuckText, DamageNumber.NumberKind.Crit);
                if (c.TryGetComponent<MonsterBounce>(out var mb)) mb.LuckDaze();   // MMOTION_LUCKDAZE: it sees stars
            }
            if (!_luckCounted) return;
            _luckCounted = false;
            _luckLanded++;
            if (_luckSwing) LuckySwings++;
        }

        // UI_LUCKCHIP: holding the wooden sword, how close the next lucky blow is: 0 right after a lucky one (or before
        // the first blow, so the chip is not always on), rising each landed swing, 1 when the next one will be lucky;
        // 0 with any other weapon.
        public static float LuckShare(int landed, int every) => every > 1 ? (Mathf.Max(0, landed) % every) / (float)(every - 1) : 0f;
        public float NoviceLuckShare => NoviceGearNow() ? LuckShare(_luckLanded, MP.NoviceLuckEvery) : 0f;
        // WEAPON_LUCKGLINT: holding the wooden sword, the swing about to be made is the lucky one if it lands.
        public bool LuckReadyNow => NoviceGearNow() && LuckyNext(_luckLanded, MP.NoviceLuckEvery);

        internal float NoviceRawForTest(float raw) { NoviceRaw(ref raw); return raw; }
        internal void NoviceHitForTest(Combatant c, float dealt) => NoviceHit(c, dealt);
        internal void NoviceClearForTest() { _luckLanded = 0; _luckSwing = false; _luckCounted = false; }
        internal int NoviceLandedForTest => _luckLanded;
        internal int NoviceEveryForTest => MP.NoviceLuckEvery;
        internal float NoviceMulForTest => MP.NoviceLuckMul;
        internal bool NoviceEnabledForTest => MP.NoviceLuckEnabled;
    }
}
