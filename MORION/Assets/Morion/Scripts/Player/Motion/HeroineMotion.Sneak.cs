using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_SNEAK: close behind a creature that has not noticed anyone (the setup for a sneak attack, see
    // Combatant.Backstab) she creeps: her hips drop, her chest leans forward and her head comes back up so her eyes
    // stay on it. It settles in and out smoothly and gives way to her ready stance once a fight starts. Bones only.
    // Numbers: HeroineMotionProfile.Sneak*.
    public partial class HeroineMotion
    {
        float _sneakW, _sneakScanT;
        bool _sneakNear;
        [System.NonSerialized] public bool? SneakNearOverride;   // self-tests: pretend she is (or is not) behind an unaware creature

        public float SneakNow { get; private set; }   // weight applied this frame, 0..1
        public bool SneakNear => SneakNearOverride ?? _sneakNear;
        public float SneakDrop { get; private set; }

        // Rules: is she at `her` behind a creature at `it` facing `facing`; and the creep weight.
        public static bool BehindUnaware(Vector3 her, Vector3 it, Vector3 facing, float range, float deg)
        {
            Vector3 d = it - her; d.y = 0f;
            if (d.sqrMagnitude > range * range || d.sqrMagnitude < 1e-6f) return false;
            return Combatant.StruckFromBehind(facing, d, deg);   // she would strike it travelling the way it faces
        }
        public static float SneakTarget(bool enabled, bool near, float guardW) => enabled && near ? 1f - Mathf.Clamp01(guardW) : 0f;

        void ScanSneak()
        {
            var P = Profile;
            _sneakNear = false;
            if (_root == null) return;
            Vector3 me = _root.position;
            foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                if (m == null || m.Vanished || !m.isActiveAndEnabled || m.HasTarget) continue;
                var c = m.GetComponent<Combatant>();
                if (c != null && c.IsDead) continue;
                if (BehindUnaware(me, m.transform.position, m.FacingDir(), P.SneakRange, P.SneakDeg)) { _sneakNear = true; return; }
            }
        }

        partial void StepSneak(float dt)
        {
            var P = Profile;
            SneakDrop = 0f;
            _sneakScanT -= dt;
            if (_sneakScanT <= 0f) { _sneakScanT = 0.3f; if (P.SneakEnabled && !GuardIgnoreSceneForTest) ScanSneak(); }
            _sneakW = Mathf.MoveTowards(_sneakW, SneakTarget(P.SneakEnabled, SneakNear, _guardW), dt * Mathf.Max(0.1f, P.SneakRate));
            SneakNow = _sneakW;
            if (_sneakW <= 1e-3f) return;
            float w = Mathf.SmoothStep(0f, 1f, _sneakW);
            SneakDrop = Mathf.Max(0f, P.SneakDrop) * w * _ikWeight;   // only as far as the foot IK can keep her feet down
            if (SneakDrop > 0f && _hip != null) _hip.position -= Vector3.up * SneakDrop;
            float lean = P.SneakChestDeg * w;
            Vector3 right = Right;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(lean, right) * chest.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-lean * Mathf.Clamp01(P.SneakHeadKeep), right) * _head.rotation;
        }
    }
}
