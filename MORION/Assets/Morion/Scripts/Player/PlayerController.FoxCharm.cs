using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_FOXCHARM: the fox charm carries the fox's quickness. With it worn, each dodge ends in a short burst of
    // speed that eases back to her run over FoxCharmSeconds, and while it lasts she leaves little orange fox-fire
    // wisps at her feet. The speed is gameplay, so it is off in automated runs unless a test turns it on; the
    // wisps always show. Numbers: HeroineMotionProfile.FoxCharm*.
    public partial class PlayerController
    {
        internal static bool FoxLiveForTest;
        internal static bool FoxLive => MonsterAI.AutoRuns || FoxLiveForTest;
        internal static string AccessoryOverrideForTest;   // self-tests: pretend she wears this accessory (null: her own)
        float _foxFrom = -1f, _foxUntil = -1f, _foxWisp;
        public int FoxBursts { get; private set; }
        public int FoxWispPuffs { get; private set; }
        public float LastFoxMul { get; private set; } = 1f;

        public static bool IsFoxGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.FoxCharmItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var f in P.FoxCharmItems) if (f == id) return true;
            return false;
        }

        // Rule: her speed multiplier with `left` of `seconds` of the burst remaining (1 = no burst).
        public static float FoxSpeedMul(float left, float seconds, float mul)
        {
            if (seconds <= 0f || left <= 0f) return 1f;
            return 1f + (Mathf.Max(1f, mul) - 1f) * Mathf.Clamp01(left / seconds);
        }

        public float FoxLeft => Time.time >= _foxFrom ? Mathf.Max(0f, _foxUntil - Time.time) : 0f;
        public float FoxShare => MP.FoxCharmSeconds > 0f ? Mathf.Clamp01(FoxLeft / MP.FoxCharmSeconds) : 0f;

        string WornAccessoryId()
        {
            if (AccessoryOverrideForTest != null) return AccessoryOverrideForTest;
            var it = State != null ? State.GetEquipped(ItemSlot.Accessory) : null;
            return it != null && it.Data != null ? it.Data.Id : null;
        }

        partial void FoxCharmDodge()
        {
            var P = MP;
            if (!P.FoxCharmEnabled || P.FoxCharmSeconds <= 0f || !IsFoxGear(P, WornAccessoryId())) return;
            _foxFrom = Time.time + _dodgeLen;   // the burst starts as the dodge ends
            _foxUntil = _foxFrom + P.FoxCharmSeconds;
            _foxWisp = 0f;
            FoxBursts++;
        }

        partial void FoxStride(ref Vector3 velocity)
        {
            LastFoxMul = 1f;
            float left = FoxLeft;
            if (left <= 0f) return;
            var P = MP;
            _foxWisp -= Time.deltaTime;
            var hf = HitFeedback.Instance;
            if (_foxWisp <= 0f && hf != null && P.FoxCharmWisps > 0)
            {
                _foxWisp = Mathf.Max(0.02f, P.FoxCharmWispEvery);
                hf.Burst(transform.position + Vector3.up * 0.15f, P.FoxCharmWisps, P.FoxCharmColor);
                FoxWispPuffs++;
            }
            if (!FoxLive) return;
            float mul = FoxSpeedMul(left, P.FoxCharmSeconds, P.FoxCharmSpeedMul);
            velocity.x *= mul; velocity.z *= mul;
            LastFoxMul = mul;
        }

        internal void FoxDodgeForTest() => FoxCharmDodge();
        internal void FoxStartNowForTest() { if (_foxUntil > 0f) { float len = _foxUntil - _foxFrom; _foxFrom = Time.time; _foxUntil = Time.time + len; } }
        internal Vector3 FoxStrideForTest(Vector3 v) { FoxStride(ref v); return v; }
        internal void FoxClearForTest() { _foxFrom = -1f; _foxUntil = -1f; }
        internal float FoxSecondsForTest => MP.FoxCharmSeconds;
        internal float FoxMulForTest => MP.FoxCharmSpeedMul;
        internal bool FoxEnabledForTest => MP.FoxCharmEnabled;
    }
}
