using System.Collections;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_STARSTAFF: the star staff has shards of fallen stars set in it. Each skill cast with it in hand throws a
    // spray of golden stardust up over her head; a moment later (StarStaffDelay) the dust falls back round her feet in
    // a little ring and StarStaffRefund of the skill's mana cost comes back to her (never past her max). The mana is
    // gameplay, so it is off in automated runs unless a test turns it on; the stardust always shows.
    // Numbers: HeroineMotionProfile.StarStaff*.
    public partial class PlayerController
    {
        internal static bool StarLiveForTest;
        internal static bool StarLive => MonsterAI.AutoRuns || StarLiveForTest;
        public int StarCasts { get; private set; }
        public int StarLandings { get; private set; }
        public float StarMpGiven { get; private set; }

        public static bool IsStarGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.StarStaffItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var s in P.StarStaffItems) if (s == id) return true;
            return false;
        }

        // Rule: mana the stardust gives back for a cast costing `cost`, with `mp` of `max` now.
        public static float StarRefund(float cost, float share, float mp, float max)
            => Mathf.Max(0f, Mathf.Min(Mathf.Max(0f, cost) * Mathf.Clamp01(share), max - mp));

        internal void StarStaffCast(float cost)
        {
            var P = MP;
            var w = WeaponSlash.WeaponOf(transform);
            if (!P.StarStaffEnabled || cost <= 0f || w == null || w.Data == null || !IsStarGear(P, w.Data.Id)) return;
            StarCasts++;
            var hf = HitFeedback.Instance;
            if (hf != null && P.StarStaffUp > 0) hf.Burst(transform.position + Vector3.up * 1.9f, P.StarStaffUp, P.StarStaffColor);
            MonsterAI.StarWatch(transform.position, Mathf.Max(0f, P.StarStaffDelay));   // MMOTION_STARGAZE: creatures close by watch the dust
            StartCoroutine(StarFall(cost));
        }

        IEnumerator StarFall(float cost)
        {
            var P = MP;
            float wait = Mathf.Max(0f, P.StarStaffDelay);
            if (wait > 0f) yield return new WaitForSeconds(wait);
            if (_body != null && _body.IsDead) yield break;
            StarLandings++;
            var hf = HitFeedback.Instance;
            if (hf != null && P.StarStaffDown > 0) hf.Burst(transform.position + Vector3.up * 0.25f, P.StarStaffDown, P.StarStaffColor);
            if (P.StarStaffRing > 0f)
            {
                try { CombatFx.Ring(transform.position + Vector3.up * 0.05f, P.StarStaffColor, P.StarStaffRing); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            StarSting(cost);   // PlayerController.StarSting: the dust stings creatures round her feet
            if (!StarLive || State == null) yield break;
            float give = StarRefund(cost, P.StarStaffRefund, State.CurrentMP, State.ComputeStats().MaxMP);
            if (give <= 0f) yield break;
            State.CurrentMP += give;
            StarMpGiven += give;
        }

        partial void StarSting(float cost);   // PlayerController.StarSting

        internal bool StarEnabledForTest => MP.StarStaffEnabled;
        internal float StarDelayForTest => MP.StarStaffDelay;
        internal float StarShareForTest => MP.StarStaffRefund;
    }
}
