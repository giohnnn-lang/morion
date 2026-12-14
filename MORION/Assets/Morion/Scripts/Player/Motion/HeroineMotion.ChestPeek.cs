using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_CHESTPEEK: when a treasure chest near her opens (Interactable.Opened, the same moment Systems.ChestFx
    // swings its lid), she leans in to peek with her head down toward it, then straightens up and back with her
    // head raised and shoulders lifted, delighted, and eases out of it. Her head turns toward the chest throughout.
    // Game time. Bones only, no blend shapes. Numbers: HeroineMotionProfile.ChestPeek*.
    public partial class HeroineMotion
    {
        float _cpT = -1f, _cpYaw;
        bool _cpHooked;
        public int ChestPeeks { get; private set; }
        public bool ChestPeeking => _cpT >= 0f;
        public float ChestPeekLeanNow { get; private set; }       // chest pitch (deg, + forward)
        public float ChestPeekHeadNow { get; private set; }       // head pitch (deg, + down)
        public float ChestPeekShoulderNow { get; private set; }   // shoulders up (deg)
        public float ChestPeekYawNow { get; private set; }        // head turn toward the chest (deg, + right)

        // Rules over the moment's progress k (0..1) with the lean-in share s. The peek: in by 0.6 s, held to s, out
        // over 0.15 after it. The delight: after s, up by a quarter of the rest, held to 0.55 of it, out by 1. Both 0
        // at both ends.
        public static float ChestPeekIn(float k, float s)
        {
            s = Mathf.Clamp(s, 0.05f, 0.8f);
            if (k <= 0f || k >= s + 0.15f) return 0f;
            if (k < s * 0.6f) return Mathf.SmoothStep(0f, 1f, k / (s * 0.6f));
            if (k < s) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - s) / 0.15f);
        }
        public static float ChestPeekJoy(float k, float s)
        {
            s = Mathf.Clamp(s, 0.05f, 0.8f);
            if (k <= s || k >= 1f) return 0f;
            float u = (k - s) / (1f - s);
            if (u < 0.25f) return Mathf.SmoothStep(0f, 1f, u / 0.25f);
            if (u < 0.55f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (u - 0.55f) / 0.45f);
        }
        // Signed angle (deg, + right) from her facing to the chest, held to +-max.
        public static float ChestPeekTurn(Vector3 fwd, Vector3 toChest, float max)
        {
            fwd.y = 0f; toChest.y = 0f;
            if (fwd.sqrMagnitude < 1e-6f || toChest.sqrMagnitude < 1e-6f) return 0f;
            float a = Vector3.SignedAngle(fwd, toChest, Vector3.up);
            float m = Mathf.Max(0f, max);
            return Mathf.Clamp(a, -m, m);
        }

        void OnChestOpened(Interactable chest)
        {
            if (this == null) { Interactable.Opened -= OnChestOpened; return; }
            if (chest != null) TryChestPeek(chest.transform.position);
        }

        bool TryChestPeek(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.ChestPeekEnabled || _root == null || (_body != null && _body.IsDead)) return false;
            Vector3 d = at - _root.position; d.y = 0f;
            if (d.magnitude > Mathf.Max(0f, P.ChestPeekRadius)) return false;
            _cpYaw = ChestPeekTurn(Fwd, d, P.ChestPeekTurnDeg);
            _cpT = 0f;
            ChestPeeks++;
            return true;
        }

        partial void StepChestPeek(float dt)
        {
            if (!_cpHooked) { Interactable.Opened += OnChestOpened; _cpHooked = true; }
            if (_cpT < 0f) { ChestPeekZero(); return; }
            var P = Profile;
            float len = Mathf.Max(0.2f, P.ChestPeekSeconds);
            _cpT += dt;
            float k = _cpT / len;
            if (!P.ChestPeekEnabled || k >= 1f) { _cpT = -1f; ChestPeekZero(); return; }
            float pin = ChestPeekIn(k, P.ChestPeekShare), joy = ChestPeekJoy(k, P.ChestPeekShare);
            ChestPeekLeanNow = P.ChestPeekLeanDeg * pin - P.ChestPeekBackDeg * joy;
            ChestPeekHeadNow = P.ChestPeekHeadDownDeg * pin - P.ChestPeekHeadUpDeg * joy;
            ChestPeekShoulderNow = P.ChestPeekShoulderDeg * joy;
            ChestPeekYawNow = _cpYaw * Mathf.Max(pin, joy);
            Vector3 right = Right, up = Vector3.up;
            // the lean is shared down the spine so it bends rather than tips from one joint
            if (_spine1 != null) _spine1.rotation = Quaternion.AngleAxis(ChestPeekLeanNow * 0.5f, right) * _spine1.rotation;
            if (_spine2 != null) _spine2.rotation = Quaternion.AngleAxis(ChestPeekLeanNow * (_spine1 != null ? 0.5f : 1f), right) * _spine2.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(ChestPeekShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(ChestPeekShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(ChestPeekHeadNow, right) * _head.rotation;   // about Right, + tips forward
                _head.rotation = Quaternion.AngleAxis(ChestPeekYawNow, up) * _head.rotation;
            }
        }

        void ChestPeekZero() { ChestPeekLeanNow = 0f; ChestPeekHeadNow = 0f; ChestPeekShoulderNow = 0f; ChestPeekYawNow = 0f; }

        internal bool ChestPeekForTest(Vector3 at) => TryChestPeek(at);
        internal void ChestPeekClearForTest() { _cpT = -1f; ChestPeekZero(); }
        internal Vector3 ChestPeekFeetForTest => _root != null ? _root.position : transform.position;
        internal Vector3 ChestPeekFwdForTest => _root != null ? Fwd : Vector3.forward;
    }
}
