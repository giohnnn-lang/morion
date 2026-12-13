using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // SKILL_HEALBLOOM: her heal soaks into the ground round her feet and leaves a patch of blessed ground
    // (HealBloomRadius) for HealBloomSeconds: its rim pulses with soft rings and little blooms of light keep rising
    // inside it. While she stands on it she is mended again in small ticks, HealBloomShare of the heal over the patch's
    // whole life. A new heal starts a new patch. The mending is gameplay, so it is off in automated runs unless a test
    // turns it on; the light always shows. Numbers: LookProfile.HealBloom*.
    public partial class SkillCaster
    {
        internal static bool BloomLiveForTest;
        internal static bool BloomLive => MonsterAI.AutoRuns || BloomLiveForTest;
        Vector3 _hbAt;
        float _hbLeft, _hbPerTick, _hbTick, _hbPulse, _hbPuff;
        public int HealBlooms { get; private set; }
        public int BloomTicks { get; private set; }
        public float BloomGiven { get; private set; }
        public int BloomPuffs { get; private set; }
        public float BloomLeft => _hbLeft;

        // Rules: is a spot `dist` from the patch's centre on it; and what each tick gives for a heal of `amount`.
        public static bool OnBloom(float dist, float radius) => dist <= Mathf.Max(0f, radius);
        public static float BloomPerTick(float amount, float share, float seconds, float tick)
        {
            if (seconds <= 0f || tick <= 0f) return 0f;
            float ticks = Mathf.Max(1f, Mathf.Floor(seconds / tick));
            return Mathf.Max(0f, amount) * Mathf.Clamp01(share) / ticks;
        }

        partial void HealBloomCast(Vector3 at, float amount)
        {
            var L = Morion.UiSkin.Look;
            if (L == null || !L.HealBloomEnabled || L.HealBloomSeconds <= 0f) return;
            _hbAt = at;
            _hbLeft = L.HealBloomSeconds;
            _hbPerTick = BloomPerTick(amount, L.HealBloomShare, L.HealBloomSeconds, L.HealBloomTick);
            _hbTick = Mathf.Max(0.05f, L.HealBloomTick);
            _hbPulse = 0f; _hbPuff = 0f;
            HealBlooms++;
            MonsterAI.BloomSoothe(at, L.HealBloomRadius, L.HealBloomSeconds);   // MMOTION_BLOOMLULL: creatures on the patch grow drowsy
        }

        partial void StepHealBloom(float dt)
        {
            if (_hbLeft <= 0f) return;
            var L = Morion.UiSkin.Look;
            _hbLeft -= dt;
            if (L == null || _hbLeft <= 0f) { _hbLeft = 0f; return; }
            float r = Mathf.Max(0.2f, L.HealBloomRadius);
            _hbPulse -= dt;
            if (_hbPulse <= 0f)
            {
                _hbPulse = Mathf.Max(0.2f, L.HealBloomPulseEvery);
                try { CombatFx.Ring(_hbAt + Vector3.up * 0.04f, L.HealBloomColor, r); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            _hbPuff -= dt;
            var hf = HitFeedback.Instance;
            if (_hbPuff <= 0f && hf != null && L.HealBloomPuff > 0)
            {
                _hbPuff = Mathf.Max(0.03f, L.HealBloomPuffEvery);
                Vector2 p = Random.insideUnitCircle * r * 0.9f;
                hf.Burst(_hbAt + new Vector3(p.x, 0.15f, p.y), L.HealBloomPuff, L.HealBloomColor);
                BloomPuffs++;
            }
            _hbTick -= dt;
            if (_hbTick > 0f) return;
            _hbTick = Mathf.Max(0.05f, L.HealBloomTick);
            if (_body == null || _body.IsDead) return;
            Vector3 d = transform.position - _hbAt; d.y = 0f;
            if (!OnBloom(d.magnitude, r)) return;
            BloomTicks++;
            if (!BloomLive || _hbPerTick <= 0f) return;
            _body.Heal(_hbPerTick);
            BloomGiven += _hbPerTick;
        }

        // HMOTION_BLOOMBASK: is `p` on her blessed patch while it lasts?
        public bool OnBloomAt(Vector3 p)
        {
            var L = Morion.UiSkin.Look;
            if (_hbLeft <= 0f || L == null) return false;
            Vector3 d = p - _hbAt; d.y = 0f;
            return OnBloom(d.magnitude, Mathf.Max(0.2f, L.HealBloomRadius));
        }

        internal void HealBloomForTest(Vector3 at, float amount) => HealBloomCast(at, amount);
        internal void HealBloomClearForTest() { _hbLeft = 0f; }
    }
}
