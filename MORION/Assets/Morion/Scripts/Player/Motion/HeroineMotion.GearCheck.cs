using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_GEARCHECK: when she puts on a new piece (EquipLook.GearPutOn), she looks it over the way anyone does
    // with something new: a new weapon, she turns her head to her sword hand and looks down at it, her chest turning
    // with her; a new shield, the same to her shield side; something for her head, she tips her head from side to
    // side as if feeling how it sits, chin up a little; anything else she wears, she looks down at herself and turns
    // a little one way and the other to see it. Rarer pieces get a slightly bigger look. Eases in, holds, eases out.
    // A dodge or falling ends it. Game time (put on in a paused menu, she looks it over once play resumes).
    // Bones only. Numbers: HeroineMotionProfile.GearCheck*.
    public partial class HeroineMotion
    {
        float _gearCheckT = -1f, _gearCheckMul = 1f;
        int _gearCheckKind;
        bool _gearCheckHooked;
        public int GearChecks { get; private set; }
        public bool GearChecking => _gearCheckT >= 0f;
        public int GearCheckKindNow => _gearCheckKind;
        public float GearCheckYawNow { get; private set; }     // head yaw (deg about up, + to her right)
        public float GearCheckDownNow { get; private set; }    // chin down (deg; - is chin up)
        public float GearCheckRollNow { get; private set; }    // head side tip (deg about forward, + top to her left)
        public float GearCheckChestNow { get; private set; }   // chest yaw (deg about up)

        // Rules. Which kind of look a slot gets: 0 sword hand, 1 shield side, 2 head, 3 the rest of her.
        public static int GearCheckKind(ItemSlot slot) => slot switch
        {
            ItemSlot.Weapon => 0,
            ItemSlot.Shield => 1,
            ItemSlot.Head => 2, ItemSlot.Hair => 2, ItemSlot.Face => 2,
            _ => 3
        };

        // A rarer piece gets a bigger look: 1 for common, `step` more per rarity step, at most 1 + `max`.
        public static float GearCheckRarityMul(Rarity r, float step, float max)
            => 1f + Mathf.Min(Mathf.Max(0f, max), Mathf.Max(0f, step) * (int)r);

        // The whole look's length (s).
        public static float GearCheckLength(float hold, float outSec) => Mathf.Max(0.01f, hold) + Mathf.Max(0.01f, outSec);

        void OnGearPutOn(EquipLook who, ItemSlot slot, Rarity r)
        {
            if (this == null) { EquipLook.GearPutOn -= OnGearPutOn; return; }
            if (who == null || who.gameObject != gameObject) return;
            TryGearCheck(slot, r);
        }

        bool TryGearCheck(ItemSlot slot, Rarity r)
        {
            var P = Profile;
            if (P == null || !P.GearCheckEnabled || (_body != null && _body.IsDead)) return false;
            _gearCheckKind = GearCheckKind(slot);
            _gearCheckMul = GearCheckRarityMul(r, P.GearCheckRarityStep, P.GearCheckRarityMax);
            _gearCheckT = 0f;
            GearChecks++;
            return true;
        }

        partial void StepGearCheck(float dt)
        {
            if (!_gearCheckHooked) { EquipLook.GearPutOn += OnGearPutOn; _gearCheckHooked = true; }
            if (_gearCheckT < 0f) { GearCheckZero(); return; }
            var P = Profile;
            _gearCheckT += dt;
            bool down = _body != null && _body.IsDead, dodging = _ctl != null && _ctl.IsDodging;
            float hold = Mathf.Max(0.01f, P.GearCheckHold);
            if (!P.GearCheckEnabled || down || dodging || _gearCheckT >= GearCheckLength(hold, P.GearCheckOut)) { _gearCheckT = -1f; GearCheckZero(); return; }
            float e = RoarBraceEnvelope(_gearCheckT, P.GearCheckIn, hold, P.GearCheckOut) * _gearCheckMul;
            float u = Mathf.Clamp01(_gearCheckT / hold);
            GearCheckZero();
            switch (_gearCheckKind)
            {
                case 0:   // sword hand: right
                case 1:   // shield: left
                    float side = _gearCheckKind == 0 ? 1f : -1f;
                    GearCheckYawNow = side * P.GearCheckTurnDeg * e;
                    GearCheckDownNow = P.GearCheckDownDeg * e;
                    GearCheckChestNow = side * P.GearCheckChestDeg * e;
                    break;
                case 2:   // head: feel how it sits
                    GearCheckRollNow = Mathf.Sin(u * Mathf.Max(1, P.GearCheckWaggles) * Mathf.PI * 2f) * P.GearCheckWaggleDeg * e;
                    GearCheckDownNow = -P.GearCheckDownDeg * 0.35f * e;
                    break;
                default:  // the rest of her: look down, turn one way and the other
                    GearCheckDownNow = P.GearCheckDownDeg * 1.2f * e;
                    GearCheckChestNow = Mathf.Sin(u * Mathf.PI * 2f) * P.GearCheckSweepDeg * e;
                    GearCheckYawNow = GearCheckChestNow * 0.5f;
                    break;
            }

            Vector3 up = Vector3.up, right = Right, fwd = Fwd;
            var chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null && Mathf.Abs(GearCheckChestNow) > 1e-4f) chest.rotation = Quaternion.AngleAxis(GearCheckChestNow, up) * chest.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(GearCheckYawNow, up) * _head.rotation;
                _head.rotation = Quaternion.AngleAxis(GearCheckDownNow, right) * _head.rotation;   // + chin down
                _head.rotation = Quaternion.AngleAxis(GearCheckRollNow, fwd) * _head.rotation;
            }
        }

        void GearCheckZero() { GearCheckYawNow = 0f; GearCheckDownNow = 0f; GearCheckRollNow = 0f; GearCheckChestNow = 0f; }

        internal bool GearCheckForTest(ItemSlot slot, Rarity r) => TryGearCheck(slot, r);
        internal void GearCheckClearForTest() { _gearCheckT = -1f; GearCheckZero(); }
    }
}
