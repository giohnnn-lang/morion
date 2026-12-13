using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // GEAR_KINGSMANTLE: the slime king's mantle carries the king's colours, and the slimes know them. While she wears
    // it, each slime (KingsMantleSpecies; never the king or an elite) waits KingsMantleHesitate longer between bites,
    // and royal green motes rise over it as it holds back (not more often than KingsMantleGap). The longer wait is
    // gameplay, so it is off in automated runs unless a test turns it on; the motes always show. Numbers:
    // CreatureMotionProfile.KingsMantle*.
    public partial class MonsterAI
    {
        internal static bool MantleLiveForTest;
        internal static bool MantleLive => AutoRuns || MantleLiveForTest;
        float _mantleShown = -99f;
        public int MantleHesitations { get; private set; }

        public static bool MantleSpeciesOf(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.KingsMantleSpecies)) return false;
            foreach (var s in M.KingsMantleSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool IsMantleGear(CreatureMotionProfile M, string id)
        {
            if (M == null || M.KingsMantleItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var m in M.KingsMantleItems) if (m == id) return true;
            return false;
        }

        // Rule: the bite-wait multiplier.
        public static float MantleCdMul(bool enabled, bool species, bool wears, bool boss, bool elite, float hesitate)
            => enabled && species && wears && !boss && !elite ? 1f + Mathf.Max(0f, hesitate) : 1f;

        float MantleCdFor(PlayerController pc)
        {
            var M = Motion;
            if (M == null || pc == null) return 1f;
            bool boss = GetComponent<BossPulse>() != null || Data.XPReward >= 100;
            float mul = MantleCdMul(M.KingsMantleEnabled, MantleSpeciesOf(M, Data.Id), IsMantleGear(M, pc.WornTorsoIdForAI), boss, IsElite, M.KingsMantleHesitate);
            if (mul <= 1f) return 1f;
            MantleHesitations++;
            if (Time.time - _mantleShown >= Mathf.Max(0f, M.KingsMantleGap))
            {
                _mantleShown = Time.time;
                var hf = HitFeedback.Instance;
                if (hf != null && M.KingsMantleMotes > 0) hf.Burst(transform.position + Vector3.up * 1.2f, M.KingsMantleMotes, M.KingsMantleColor);
            }
            return MantleLive ? mul : 1f;
        }

        // The bite wait's share from her mantle (read where the wait is set).
        float MantleAttackCd => _target != null && _target.TryGetComponent<PlayerController>(out var pc) ? MantleCdFor(pc) : 1f;

        internal float MantleCdForTest(PlayerController pc) => MantleCdFor(pc);

        // MMOTION_MANTLEBOW: a slime that knows the mantle, spotting her in it, bows to it once its startle is over.
        bool MantleKnows(PlayerController pc)
        {
            var M = Motion;
            if (M == null || pc == null || Data == null) return false;
            bool boss = GetComponent<BossPulse>() != null || Data.XPReward >= 100;
            return MantleCdMul(M.KingsMantleEnabled, MantleSpeciesOf(M, Data.Id), IsMantleGear(M, pc.WornTorsoIdForAI), boss, IsElite, 1f) > 1f;
        }

        partial void MantleNoticed()
        {
            var M = Motion;
            if (M == null || _target == null || !_target.TryGetComponent<PlayerController>(out var pc) || !MantleKnows(pc)) return;
            if (TryGetComponent<MonsterBounce>(out var mb)) mb.MantleBow(Mathf.Max(0.05f, M.NoticeSeconds));
        }

        internal void MantleNoticedForTest() => MantleNoticed();
        internal bool MantleKnowsForTest(PlayerController pc) => MantleKnows(pc);
    }
}
