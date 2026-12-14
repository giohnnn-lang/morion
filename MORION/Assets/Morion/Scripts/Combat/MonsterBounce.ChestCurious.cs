using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_CHESTCURIOUS: when a treasure chest pops open near them (Interactable.Opened), calm creatures want to see
    // what is inside: each, as the news reaches it (nearer ones first), turns its face to the chest, stretches up on
    // tiptoe leaning toward it and gives a few excited little hops, then settles back. Never the boss, never one
    // hunting her, dozing, frozen, knocked about or dead; anything like that ends it. Pure look; position and facing
    // stay the AI's. Numbers: CreatureMotionProfile.ChestCurious*.
    public partial class MonsterBounce
    {
        // the latest chest opened, for every creature to pick up (counted so each reacts once per chest)
        static bool _ccHooked;
        static int _ccSerial;
        static Vector3 _ccAt;

        int _ccSeen = -1;
        float _ccDelay = -1f, _ccT = -1f;
        Vector3 _ccChest;
        [System.NonSerialized] internal bool ChestCuriousFreeForTest;   // self-tests: ignore what would bar it

        public int ChestCuriosities { get; private set; }
        public bool ChestCurious => _ccT >= 0f;
        public bool ChestCuriousWaiting => _ccDelay >= 0f;
        public float ChestCuriousLiftNow { get; private set; }
        public Vector3 ChestCuriousLeanWorld { get; private set; }   // the way it leans (unit, flat), times how far in (0..1)

        // ---- pure rules ----
        // Whether a chest `dist` m away is near enough to look at.
        public static bool ChestCuriousIn(float dist, float radius) => dist <= Mathf.Max(0f, radius);
        // How long before this creature reacts: the news travelling `dist` m at `speed`, plus up to a quarter s by the seed.
        public static float ChestCuriousDelay(float dist, float speed, float seed01)
            => Mathf.Max(0f, dist) / Mathf.Max(0.5f, speed) + 0.25f * Mathf.Clamp01(seed01);
        // How far into the look at u = 0..1: up quickly, held, settled at the end; 0 at both ends.
        public static float ChestCuriousEnvelope(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float a = Mathf.Clamp01(u / 0.15f), b = Mathf.Clamp01((1f - u) / 0.3f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
        }
        // The hop height share t s in, during the first `share` of a look `dur` s long: a bounce at `hz`, 0 after.
        public static float ChestCuriousHops(float t, float dur, float hz, float share)
        {
            if (t <= 0f || t >= Mathf.Max(0.05f, dur) * Mathf.Clamp01(share)) return 0f;
            return Mathf.Abs(Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI));
        }

        static void ChestCuriousOpened(Interactable chest)
        {
            if (chest == null) return;
            _ccAt = chest.transform.position;
            _ccSerial++;
        }

        bool ChestCuriousBarred()
        {
            if (ChestCuriousFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f) return true;
            return false;
        }

        partial void StepChestCurious(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (!_ccHooked) { Interactable.Opened -= ChestCuriousOpened; Interactable.Opened += ChestCuriousOpened; _ccHooked = true; }
            ChestCuriousLiftNow = 0f; ChestCuriousLeanWorld = Vector3.zero;
            var P = Profile;
            if (_ccSeen < 0) _ccSeen = _ccSerial;   // a chest opened before it came along is old news
            if (P == null || !P.ChestCuriousEnabled) { _ccSeen = _ccSerial; _ccDelay = -1f; _ccT = -1f; return; }
            bool barred = ChestCuriousBarred();
            if (_ccSeen != _ccSerial)
            {
                _ccSeen = _ccSerial;
                Vector3 d0 = _ccAt - transform.position; d0.y = 0f;
                if (!barred && ChestCuriousIn(d0.magnitude, P.ChestCuriousRadius) && Mathf.Abs(_ccAt.y - transform.position.y) < 3f)
                {
                    _ccChest = _ccAt;
                    _ccDelay = ChestCuriousDelay(d0.magnitude, P.ChestCuriousRippleSpeed, ScratchSeed(IdleSeedId + 211, _ccSerial));
                    _ccT = -1f;
                }
            }
            if (barred) { _ccDelay = -1f; _ccT = -1f; return; }
            if (_ccDelay >= 0f)
            {
                _ccDelay -= dt;
                if (_ccDelay > 0f) return;
                _ccDelay = -1f; _ccT = 0f; ChestCuriosities++;
            }
            if (_ccT < 0f) return;
            _ccT += dt;
            float dur = Mathf.Max(0.2f, P.ChestCuriousSeconds);
            if (_ccT >= dur) { _ccT = -1f; return; }
            float e = ChestCuriousEnvelope(_ccT / dur);
            if (e <= 0f) return;
            float lift = Mathf.Max(0f, P.ChestCuriousLift) * e + Mathf.Max(0f, P.ChestCuriousHop) * ChestCuriousHops(_ccT, dur, P.ChestCuriousHopHz, P.ChestCuriousHopShare);
            ChestCuriousLiftNow = lift;
            pos.y += lift;
            float st = Mathf.Max(0f, P.ChestCuriousStretch) * e;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);
            scale.x *= side; scale.z *= side;
            Vector3 d = _ccChest - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            Transform frame = Visual != null && Visual.parent != null ? Visual.parent : transform;
            Vector3 l = frame.InverseTransformDirection(d.normalized);
            Vector2 u = new Vector2(l.x, l.z);
            if (u.sqrMagnitude < 1e-8f) return;
            u.Normalize();
            ChestCuriousLeanWorld = d.normalized * e;
            float lean = Mathf.Max(0f, P.ChestCuriousLeanDeg) * e;
            euler.x += u.y * lean;    // a positive pitch tips the top toward local +z
            euler.z += -u.x * lean;   // a positive roll tips the top toward local -x
            euler.y += NuzzleTurn(u.x, u.y, P.ChestCuriousTurnDeg) * e;
        }

        internal static void ChestCuriousRaiseForTest(Vector3 at) { _ccAt = at; _ccSerial++; }
        internal void ChestCuriousClearForTest() { ChestCuriousFreeForTest = false; _ccSeen = _ccSerial; _ccDelay = -1f; _ccT = -1f; ChestCuriousLiftNow = 0f; ChestCuriousLeanWorld = Vector3.zero; }
    }
}
