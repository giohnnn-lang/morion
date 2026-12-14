using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // MMOTION_HICCUPPERK: each of the heroine's hiccups (HeroineMotion.Hiccup) makes creatures close by that are not
    // after her perk up at the odd little sound: a quick startled hop that stretches it tall, then a curious tilt
    // of the whole body toward her, held a moment and eased off. The farther away, the later the sound reaches it.
    // Never the boss, nor one hunting her, dozing, frozen, knocked about or dead. Pure look.
    // Numbers: CreatureMotionProfile.HiccupPerk*.
    public partial class MonsterBounce
    {
        float _hpT = -1f, _hpDelay, _hpSide = 1f;
        public int HiccupPerks { get; private set; }
        public bool HiccupPerking => _hpT >= 0f;
        public float HiccupPerkHopNow { get; private set; }    // lift (m)
        public float HiccupPerkTiltNow { get; private set; }   // roll (deg, toward her)
        [System.NonSerialized] internal bool HiccupPerkFreeForTest;   // self-tests: ignore what would bar it

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootHiccupPerk()
        {
            HeroineMotion.HiccupJolted -= PerkOnHiccup;
            HeroineMotion.HiccupJolted += PerkOnHiccup;
        }

        static void PerkOnHiccup(HeroineMotion who, Vector3 at)
        {
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b != null && b.isActiveAndEnabled) b.HiccupPerk(at);
        }

        // ---- pure rules ----
        // When the sound reaches it: distance over the sound's pace, never later than `maxWait`.
        public static float HiccupPerkDelay(float dist, float pace, float maxWait)
            => Mathf.Min(Mathf.Max(0f, maxWait), Mathf.Max(0f, dist) / Mathf.Max(0.1f, pace));
        // The startled hop over the perk's progress k: up and down in the first `share` of it; 0 elsewhere.
        public static float HiccupPerkHop(float k, float share)
        {
            float s = Mathf.Clamp(share, 0.05f, 1f);
            if (k <= 0f || k >= s) return 0f;
            return Mathf.Sin(Mathf.PI * k / s);
        }
        // The curious tilt over k: in by 0.25, held to 0.65, out by the end; 0 at both ends.
        public static float HiccupPerkTilt(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.25f) return Mathf.SmoothStep(0f, 1f, k / 0.25f);
            if (k < 0.65f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.65f) / 0.35f);
        }
        // Which way it rolls so its top leans toward her: her side along its right (+ = she is on its right).
        // A positive roll tips the top to its left, so she on its right means a negative roll.
        public static float HiccupPerkSide(float alongRight) => alongRight >= 0f ? -1f : 1f;

        bool HiccupPerkBarred()
        {
            if (HiccupPerkFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f) return true;
            return false;
        }

        // Her hiccup at `at`: perk up if close enough and free to. Returns whether it will.
        internal bool HiccupPerk(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.HiccupPerkEnabled || HiccupPerkBarred()) return false;
            Vector3 d = at - transform.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist > Mathf.Max(0f, P.HiccupPerkRadius)) return false;
            _hpDelay = HiccupPerkDelay(dist, P.HiccupPerkPace, P.HiccupPerkMaxWait);
            _hpSide = HiccupPerkSide(Vector3.Dot(transform.right, d));
            _hpT = 0f;
            HiccupPerks++;
            return true;
        }

        partial void StepHiccupPerk(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            HiccupPerkHopNow = 0f; HiccupPerkTiltNow = 0f;
            if (_hpT < 0f) return;
            var P = Profile;
            if (P == null || !P.HiccupPerkEnabled || HiccupPerkBarred()) { _hpT = -1f; return; }
            _hpT += dt;
            float len = Mathf.Max(0.1f, P.HiccupPerkSeconds);
            float k = (_hpT - _hpDelay) / len;
            if (k >= 1f) { _hpT = -1f; return; }
            if (k <= 0f) return;
            float hop = HiccupPerkHop(k, P.HiccupPerkHopShare);
            float tilt = HiccupPerkTilt(k);
            HiccupPerkHopNow = P.HiccupPerkHop * hop;
            HiccupPerkTiltNow = _hpSide * P.HiccupPerkTiltDeg * tilt;
            pos.y += HiccupPerkHopNow;
            euler.z += HiccupPerkTiltNow;
            float st = Mathf.Max(0f, P.HiccupPerkStretch) * hop;   // stretched tall in the hop, thinner to keep its bulk
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);
            scale.x *= side; scale.z *= side;
        }

        internal void HiccupPerkClearForTest() { HiccupPerkFreeForTest = false; _hpT = -1f; HiccupPerkHopNow = 0f; HiccupPerkTiltNow = 0f; }
        internal bool HiccupPerkBarredForTest => HiccupPerkBarred();
        internal static void HiccupHeardForTest(Vector3 at) => PerkOnHiccup(null, at);
    }
}
