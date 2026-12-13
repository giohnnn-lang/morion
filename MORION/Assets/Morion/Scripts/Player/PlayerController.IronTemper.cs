using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_IRONTEMPER: the iron longsword was tempered twice at the forge, and it likes the heat. Each of her swings
    // that lands heats it one step (IronTemperMax at most; a swing that hits several creatures counts once). Each step
    // makes her next swings bite IronTemperPerStep harder and spray more embers where they land; the blade glows and
    // sheds embers (EquipLook.IronTemper). IronTemperHold without a landed swing and it cools right down with a puff
    // of steam. The extra damage is gameplay, so it is off in automated runs unless a test turns it on; the heat's look
    // always shows. Numbers: HeroineMotionProfile.IronTemper*.
    public partial class PlayerController
    {
        internal static bool TemperLiveForTest;
        internal static bool TemperLive => MonsterAI.AutoRuns || TemperLiveForTest;
        int _temper;
        float _temperAt = -99f;
        bool _temperSwing, _temperWasHot;
        public int TemperRises { get; private set; }
        public int TemperCools { get; private set; }

        public static bool IsTemperGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.IronTemperItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var t in P.IronTemperItems) if (t == id) return true;
            return false;
        }

        // Rules: the multiplier at `steps` of heat, and the next step after a landed swing.
        public static float TemperMul(int steps, float perStep) => 1f + Mathf.Max(0, steps) * Mathf.Max(0f, perStep);
        public static int TemperNext(int steps, int max) => Mathf.Clamp(steps + 1, 0, Mathf.Max(0, max));

        bool TemperGearNow()
        {
            var w = WeaponSlash.WeaponOf(transform);
            return MP.IronTemperEnabled && w != null && w.Data != null && IsTemperGear(MP, w.Data.Id);
        }

        // Heat steps now (cools right down once IronTemperHold has passed since the last landed swing, or off the iron blade).
        public int TemperSteps
        {
            get
            {
                if (_temper > 0 && (Time.time - _temperAt > Mathf.Max(0f, MP.IronTemperHold) || !TemperGearNow())) CoolTemper();
                return _temper;
            }
        }
        public float TemperShare => MP.IronTemperMax > 0 ? Mathf.Clamp01(TemperSteps / (float)MP.IronTemperMax) : 0f;

        void CoolTemper()
        {
            _temper = 0;
            if (!_temperWasHot) return;
            _temperWasHot = false;
            TemperCools++;
            var hf = HitFeedback.Instance;
            if (hf != null && MP.IronTemperSteam > 0) hf.Burst(BladeTip(), MP.IronTemperSteam, MP.IronTemperSteamColor);   // the hiss of a blade going cold
            MonsterAI.SteamStartle(BladeTip());   // MMOTION_STEAMSHY: creatures close by flinch from the hiss
        }

        partial void TemperRaw(ref float raw)
        {
            _temperSwing = false;
            if (!TemperGearNow()) { if (_temper > 0) CoolTemper(); return; }
            _temperSwing = true;   // the first creature this swing lands on heats the blade
            int steps = TemperSteps;
            if (steps <= 0 || !TemperLive) return;
            raw *= TemperMul(steps, MP.IronTemperPerStep);
        }

        partial void TemperHit(Combatant c, float dealt)
        {
            if (c == null || !_temperSwing) return;
            var P = MP;
            int steps = TemperSteps;
            if (steps > 0 && P.IronTemperSparks > 0)
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(c.transform.position + Vector3.up * 0.9f, P.IronTemperSparks * steps, P.IronTemperColor);
            }
            if (steps > 0 && dealt > 0f && P.IronTemperMax > 0 && c.TryGetComponent<MonsterBounce>(out var mb))
                mb.EmberSting(steps / (float)P.IronTemperMax);   // MonsterBounce.EmberSting: it yelps and shakes off the heat
            if (dealt <= 0f) return;
            _temperSwing = false;
            _temper = TemperNext(steps, P.IronTemperMax);
            _temperAt = Time.time;
            _temperWasHot = _temper > 0;
            TemperRises++;
        }

        internal float TemperRawForTest(float raw) { TemperRaw(ref raw); return raw; }
        internal void TemperHitForTest(Combatant c, float dealt) => TemperHit(c, dealt);
        internal void TemperAgeForTest(float seconds) { _temperAt -= seconds; }
        internal void TemperClearForTest() { _temper = 0; _temperWasHot = false; _temperSwing = false; _temperAt = -99f; }
        internal int TemperMaxForTest => MP.IronTemperMax;
        internal float TemperPerStepForTest => MP.IronTemperPerStep;
        internal float TemperHoldForTest => MP.IronTemperHold;
        internal bool TemperEnabledForTest => MP.IronTemperEnabled;
        internal HeroineMotionProfile MotionProfileForLook => MP;   // EquipLook.IronTemper reads the ember numbers
    }
}
