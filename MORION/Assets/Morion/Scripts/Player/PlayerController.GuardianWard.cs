using System.Collections;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_GUARDIANWARD: the guardian shield bears the village guard's crest. When she turns a bite aside with it on
    // her arm the crest lights: a blue ring and burst, then a faint shimmer of sparks circling her for
    // GuardianWardSeconds (longer after a just parry). While the ward lasts, each blow that reaches her is softened by
    // GuardianWardShare, with a flick of blue sparks where it lands. The softening is gameplay, so it is off in
    // automated runs unless a test turns it on; the crest's light always shows. Numbers: HeroineMotionProfile.GuardianWard*.
    public partial class PlayerController
    {
        internal static bool WardLiveForTest;
        internal static bool WardLive => MonsterAI.AutoRuns || WardLiveForTest;
        internal static string ShieldOverrideForTest;   // self-tests: pretend she wears this shield (null: her own)
        float _wardUntil = -99f;
        Coroutine _wardShimmer;
        public int GuardWards { get; private set; }
        public int GuardSoftened { get; private set; }
        public float WardLeft => Mathf.Max(0f, _wardUntil - Time.time);
        float _wardLen = 1f;
        public float WardShare => _wardLen > 0f ? Mathf.Clamp01(WardLeft / _wardLen) : 0f;   // UI GearChips: 1 as it starts, 0 when spent

        public static bool IsWardGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.GuardianWardItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var g in P.GuardianWardItems) if (g == id) return true;
            return false;
        }

        // Rules: how long the ward lasts, and what is left of a blow it softens.
        public static float WardSeconds(float seconds, bool just, float justMul) => Mathf.Max(0f, seconds) * (just ? Mathf.Max(1f, justMul) : 1f);
        public static float WardSoftened(float raw, float share) => raw * (1f - Mathf.Clamp01(share));

        string WornShieldId()
        {
            if (ShieldOverrideForTest != null) return ShieldOverrideForTest;
            var it = State != null ? State.GetEquipped(ItemSlot.Shield) : null;
            return it != null && it.Data != null ? it.Data.Id : null;
        }

        partial void GuardianWardStart(HeroineMotionProfile P, bool just)
        {
            if (!P.GuardianWardEnabled || !IsWardGear(P, WornShieldId())) return;
            float secs = WardSeconds(P.GuardianWardSeconds, just, P.GuardianWardJustMul);
            if (secs <= 0f) return;
            _wardUntil = Time.time + secs;
            _wardLen = secs;
            GuardWards++;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null && P.GuardianWardBurst > 0) hf.Burst(transform.position + Vector3.up * 1f, P.GuardianWardBurst, P.GuardianWardColor);
                if (P.GuardianWardRing > 0f) CombatFx.Ring(transform.position + Vector3.up * 0.05f, P.GuardianWardColor, P.GuardianWardRing);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop play
            if (_wardShimmer != null) StopCoroutine(_wardShimmer);
            _wardShimmer = StartCoroutine(WardShimmer());
        }

        IEnumerator WardShimmer()
        {
            float ang = Random.Range(0f, 360f);
            while (WardLeft > 0f)
            {
                var P = MP;
                var hf = HitFeedback.Instance;
                if (hf != null && P.GuardianWardShimmer > 0 && (_body == null || !_body.IsDead))
                {
                    ang += 137f;   // walk round her in uneven steps so the sparks never line up
                    Vector3 off = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * Mathf.Max(0.3f, P.GuardianWardRing * 0.6f);
                    hf.Burst(transform.position + off + Vector3.up * Random.Range(0.25f, 1.5f), P.GuardianWardShimmer, P.GuardianWardColor);
                }
                yield return new WaitForSeconds(Mathf.Max(0.05f, P.GuardianWardShimmerEvery));
            }
            _wardShimmer = null;
        }

        // Combatant.GuardianWard: a blow is about to reach her.
        internal void GuardianWardTake(ref float raw)
        {
            var P = MP;
            if (WardLeft <= 0f || !P.GuardianWardEnabled || raw <= 0f) return;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null && P.GuardianWardHitSparks > 0) hf.Burst(transform.position + Vector3.up * 1f, P.GuardianWardHitSparks, P.GuardianWardColor);
            }
            catch (System.Exception e) { Debug.LogException(e); }
            if (!WardLive) return;
            raw = WardSoftened(raw, P.GuardianWardShare);
            GuardSoftened++;
        }

        internal void GuardianWardForTest(bool just) => GuardianWardStart(MP, just);
        internal void WardClearForTest() { _wardUntil = -99f; }
        internal bool WardEnabledForTest => MP.GuardianWardEnabled;
        internal float WardSecondsForTest => MP.GuardianWardSeconds;
        internal float WardJustMulForTest => MP.GuardianWardJustMul;
        internal float WardShareForTest => MP.GuardianWardShare;
    }
}
