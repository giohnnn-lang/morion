using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_BEESHY: when a bee is startled off a flower right by a calm creature (Systems.FlowerBees.Startled), the
    // creature shies away from it: a quick step back, leaning away and ducking low, then a fast side-to-side shake to
    // be rid of the buzz, and it settles. Never the boss, nor one hunting her, dozing, frozen, knocked about or dead;
    // the bee self-tests' own bees are ignored. Pure look. Numbers: CreatureMotionProfile.BeeShy*.
    public partial class MonsterBounce
    {
        float _bsT = -1f;
        Vector3 _bsAway;   // flat world direction away from the bee
        public int BeeShies { get; private set; }
        public bool BeeShying => _bsT >= 0f;
        public Vector3 BeeShyLeanWorld { get; private set; }   // which way (world, flat) and how far (deg) it leans this frame
        public float BeeShyStepNow { get; private set; }   // the step back this frame (m)
        public float BeeShyShakeNow { get; private set; }  // the shake's yaw this frame (deg)
        [System.NonSerialized] internal bool BeeShyFreeForTest;   // self-tests: ignore what would bar it

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootBeeShy()
        {
            FlowerBees.Startled -= ShyOnBee;
            FlowerBees.Startled += ShyOnBee;
        }

        static void ShyOnBee(Vector3 at, bool testBee)
        {
            if (testBee) return;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b != null && b.isActiveAndEnabled) b.BeeShy(at);
        }

        // ---- pure rules ----
        // The shy-away over the shy's progress k: back fast by 0.15, held to 0.4, eased back by 0.8; 0 at both ends.
        public static float BeeShyAway(float k)
        {
            if (k <= 0f || k >= 0.8f) return 0f;
            if (k < 0.15f) return Mathf.SmoothStep(0f, 1f, k / 0.15f);
            if (k < 0.4f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.4f) / 0.4f);
        }
        // The shake's envelope over k: only from 0.35 to 0.95, rising and falling, never past 1.
        public static float BeeShyShakeEnv(float k)
        {
            float u = (k - 0.35f) / 0.6f;
            return u <= 0f || u >= 1f ? 0f : Mathf.Sin(u * Mathf.PI);
        }

        bool BeeShyBarred()
        {
            if (BeeShyFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f) return true;
            return false;
        }

        // A bee startled at `at`: shy away if close enough and free to. Returns whether it will.
        internal bool BeeShy(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.BeeShyEnabled || BeeShyBarred()) return false;
            Vector3 d = transform.position - at; d.y = 0f;
            if (d.magnitude > Mathf.Max(0f, P.BeeShyRadius)) return false;
            if (d.sqrMagnitude < 1e-4f) { d = -transform.forward; d.y = 0f; }
            if (d.sqrMagnitude < 1e-4f) d = Vector3.back;
            _bsAway = d.normalized;
            _bsT = 0f;
            BeeShies++;
            return true;
        }

        partial void StepBeeShy(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            BeeShyLeanWorld = Vector3.zero; BeeShyStepNow = 0f; BeeShyShakeNow = 0f;
            if (_bsT < 0f) return;
            var P = Profile;
            if (P == null || !P.BeeShyEnabled || BeeShyBarred()) { _bsT = -1f; return; }
            _bsT += dt;
            float k = _bsT / Mathf.Max(0.2f, P.BeeShySeconds);
            if (k >= 1f) { _bsT = -1f; return; }
            Transform frame = Visual != null && Visual.parent != null ? Visual.parent : transform;
            Vector3 l = frame.InverseTransformDirection(_bsAway);
            Vector2 u = new Vector2(l.x, l.z);
            if (u.sqrMagnitude > 1e-8f) u.Normalize();
            float away = BeeShyAway(k);
            BeeShyStepNow = Mathf.Max(0f, P.BeeShyStep) * away;
            pos.x += u.x * BeeShyStepNow;
            pos.z += u.y * BeeShyStepNow;
            float lean = P.BeeShyLeanDeg * away;
            euler.x += u.y * lean;               // a positive pitch tips the top toward local +z
            euler.z += -u.x * lean;              // a positive roll tips the top toward local -x
            BeeShyLeanWorld = _bsAway * lean;
            float duck = Mathf.Clamp(P.BeeShyDuck, 0f, 0.5f) * away;
            scale.y *= 1f - duck; scale.x *= 1f + duck * 0.5f; scale.z *= 1f + duck * 0.5f;
            BeeShyShakeNow = P.BeeShyShakeDeg * BeeShyShakeEnv(k) * Mathf.Sin(_bsT * Mathf.Max(0.1f, P.BeeShyShakeHz) * Mathf.PI * 2f);
            euler.y += BeeShyShakeNow;
        }

        internal void BeeShyClearForTest() { BeeShyFreeForTest = false; _bsT = -1f; BeeShyLeanWorld = Vector3.zero; BeeShyStepNow = 0f; BeeShyShakeNow = 0f; }
        internal bool BeeShyBarredForTest => BeeShyBarred();
        internal static void BeeStartledForTest(Vector3 at, bool testBee) => ShyOnBee(at, testBee);
    }
}
