using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // HMOTION_GREETBOW: when a villager greets her as she comes near (NpcLife.Greeted, the little welcome bounce),
    // she answers with a small polite bow a moment later: her back tips forward from the waist, her head dips a
    // little further, she holds it briefly and straightens up. Full at a standstill, smaller while walking, none
    // at a run. Not while dodging, guarding, hiccuping or down. Game time. Bones only. Numbers:
    // HeroineMotionProfile.GreetBow*.
    public partial class HeroineMotion
    {
        float _bowT = -1f, _bowScale;
        bool _bowHooked;
        public int GreetBows { get; private set; }
        public bool Bowing => _bowT >= 0f;
        public float GreetBowNow { get; private set; }      // 0..1 how far into the bow she is this frame
        public float GreetBowSpineNow { get; private set; }  // back tipped forward (deg)
        public float GreetBowHeadNow { get; private set; }   // head dipped (deg)

        // ---- rules ----
        // How deep the bow is t s after the greeting: waits `delay`, goes down over `down`, holds `hold`, rises over
        // `up`; 0..1, 0 before and after.
        public static float GreetBowCurve(float t, float delay, float down, float hold, float up)
        {
            float u = t - Mathf.Max(0f, delay);
            float d = Mathf.Max(0.01f, down), h = Mathf.Max(0f, hold), r = Mathf.Max(0.01f, up);
            if (u <= 0f || u >= d + h + r) return 0f;
            if (u < d) return Mathf.SmoothStep(0f, 1f, u / d);
            if (u < d + h) return 1f;
            return Mathf.SmoothStep(1f, 0f, (u - d - h) / r);
        }
        public static float GreetBowLength(float delay, float down, float hold, float up)
            => Mathf.Max(0f, delay) + Mathf.Max(0.01f, down) + Mathf.Max(0f, hold) + Mathf.Max(0.01f, up);
        // How much of the bow her pace allows: all of it at or under `still` m/s, none at or over `none` m/s.
        public static float GreetBowPace(float speed, float still, float none)
        {
            if (none <= still) return speed <= still ? 1f : 0f;
            return 1f - Mathf.Clamp01((speed - still) / (none - still));
        }

        void OnGreeted(Vector3 npcAt, Vector3 targetAt)
        {
            if (this == null) { NpcLife.Greeted -= OnGreeted; return; }
            NoteGreeted(npcAt, targetAt);
        }

        // A villager at npcAt greeted someone at targetAt: bow back if that is her and she is free to.
        bool NoteGreeted(Vector3 npcAt, Vector3 targetAt)
        {
            var P = Profile;
            if (P == null || !P.GreetBowEnabled || _ctl == null) return false;
            Vector3 me = transform.position;
            Vector3 d = targetAt - me; d.y = 0f;
            if (d.sqrMagnitude > P.GreetBowMatch * P.GreetBowMatch) return false;    // the greeting was not for her
            Vector3 n = npcAt - me; n.y = 0f;
            if (n.sqrMagnitude > P.GreetBowReach * P.GreetBowReach) return false;
            if (!GreetBowFree()) return false;
            float pace = GreetBowPace(_speed, P.GreetBowStillSpeed, P.GreetBowNoneSpeed);
            if (pace <= 0.01f || _bowT >= 0f) return false;
            _bowT = 0f; _bowScale = pace;
            GreetBows++;
            return true;
        }

        bool GreetBowFree()
            => !(_body != null && _body.IsDead) && !(_ctl != null && _ctl.IsDodging) && _guardW < 0.3f && !Hiccuping;

        partial void StepGreetBow(float dt)
        {
            if (!_bowHooked) { NpcLife.Greeted += OnGreeted; _bowHooked = true; }
            GreetBowNow = 0f; GreetBowSpineNow = 0f; GreetBowHeadNow = 0f;
            if (_bowT < 0f) return;
            var P = Profile;
            _bowT += dt;
            float len = GreetBowLength(P.GreetBowDelay, P.GreetBowDown, P.GreetBowHold, P.GreetBowUp);
            if (!P.GreetBowEnabled || !GreetBowFree() || _bowT >= len) { _bowT = -1f; return; }
            // she may start walking off mid-bow: it shrinks with her pace but never grows back past where it was
            _bowScale = Mathf.Min(_bowScale, GreetBowPace(_speed, P.GreetBowStillSpeed, P.GreetBowNoneSpeed));
            float w = GreetBowCurve(_bowT, P.GreetBowDelay, P.GreetBowDown, P.GreetBowHold, P.GreetBowUp) * _bowScale;
            GreetBowNow = w;
            GreetBowSpineNow = P.GreetBowSpineDeg * w;
            GreetBowHeadNow = P.GreetBowHeadDeg * w;
            if (w <= 0f) return;
            Vector3 right = Right;
            float lowShare = Mathf.Clamp01(P.GreetBowLowShare);
            if (_spine1 != null) _spine1.rotation = Quaternion.AngleAxis(GreetBowSpineNow * lowShare, right) * _spine1.rotation;
            if (_spine2 != null) _spine2.rotation = Quaternion.AngleAxis(GreetBowSpineNow * (_spine1 != null ? 1f - lowShare : 1f), right) * _spine2.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(GreetBowHeadNow, right) * _head.rotation;   // a little nod down
        }

        internal bool GreetBowNoteForTest(Vector3 npcAt, Vector3 targetAt) => NoteGreeted(npcAt, targetAt);
        internal void GreetBowHookForTest(Vector3 npcAt, Vector3 targetAt) => OnGreeted(npcAt, targetAt);
        internal void GreetBowClearForTest() { _bowT = -1f; GreetBowNow = 0f; GreetBowSpineNow = 0f; GreetBowHeadNow = 0f; }
        internal bool GreetBowFreeForTest => GreetBowFree() && _ctl != null;
    }
}
