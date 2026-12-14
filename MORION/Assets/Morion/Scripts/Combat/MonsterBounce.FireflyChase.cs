using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_FIREFLYCHASE: on a night with fireflies about (Systems.AmbientMotes), a calm creature standing about
    // notices one drifting near: its face follows it and its top tips back to look up at it; when it floats close over
    // its head it hops up at it with a stretch, lands, and waits a little before trying again. Never the boss, nor one
    // hunting her, dozing, frozen, knocked about, dead or busy with something else of its own. Pure look; the fireflies
    // are not touched. Numbers: CreatureMotionProfile.FireflyChase*.
    public partial class MonsterBounce
    {
        float _fcW, _fcLook, _fcHopT = -1f, _fcNext;
        int _fcHopN;
        bool _fcHave;
        Vector3 _fcSpot;
        [System.NonSerialized] internal bool FireflyChaseFreeForTest;   // self-tests: ignore the night, idling and what would bar it

        public int FireflyChases { get; private set; }   // times it picked one up to follow
        public int FireflyHops { get; private set; }
        public bool FireflyWatching => _fcHave;
        public bool FireflyHopping => _fcHopT >= 0f;
        public float FireflyTurnNow { get; private set; }
        public float FireflyHopLiftNow { get; private set; }

        // ---- pure rules ----
        public static bool FireflyChaseOn(bool enabled, float night, float minNight, float energy, bool barred)
            => enabled && night >= minNight && energy < 0.15f && !barred;
        public static bool FireflyHopDue(float flat, float reach, float above, float now, float next)
            => flat <= Mathf.Max(0f, reach) && above > 0f && now >= next;
        public static float FireflyHopShare(float k) => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * k);

        bool FireflyChaseBarred()
        {
            if (FireflyChaseFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f || Scratching || Grazing || HiccupPerking || Nuzzling || TailChasing
                || ChestCurious || FlyPouncing || CopyStretching) return true;
            return false;
        }

        partial void StepFireflyChase(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            FireflyTurnNow = 0f; FireflyHopLiftNow = 0f;
            var P = Profile;
            var motes = AmbientMotes.Instance;
            bool on = P != null && motes != null && (FireflyChaseFreeForTest
                ? P.FireflyChaseEnabled && !(_body != null && _body.IsDead)
                : FireflyChaseOn(P.FireflyChaseEnabled, motes.Night, P.FireflyChaseMinNight, _energy, FireflyChaseBarred()));
            if (!on)
            {
                _fcHave = false; _fcHopT = -1f;
                _fcW = Mathf.MoveTowards(_fcW, 0f, dt * 4f);
                if (_fcW <= 0f || P == null) return;
            }
            else
            {
                _fcLook -= dt;
                if (_fcLook <= 0f)
                {
                    _fcLook = Mathf.Max(0.05f, P.FireflyChaseLookEvery) * (0.75f + 0.5f * ScratchSeed(IdleSeedId + 503, FireflyChases + _fcHopN));
                    bool had = _fcHave;
                    _fcHave = motes.NearestFirefly(transform.position + Vector3.up * P.FlyPounceEyeHeight, P.FireflyChaseRadius, out var at);
                    if (_fcHave) { _fcSpot = at; if (!had) FireflyChases++; }
                }
                _fcW = Mathf.MoveTowards(_fcW, _fcHave ? 1f : 0f, dt * Mathf.Max(0.1f, P.FireflyChaseEase));
            }

            Vector3 d = _fcSpot - transform.position;
            float above = d.y - P.FlyPounceEyeHeight;
            d.y = 0f;
            if (on && _fcHave && _fcHopT < 0f && FireflyHopDue(d.magnitude, P.FireflyChaseHopReach, above, Time.time, _fcNext))
            {
                _fcHopT = 0f; FireflyHops++; _fcHopN++;
                float a = Mathf.Min(P.FireflyChaseHopWait.x, P.FireflyChaseHopWait.y), b = Mathf.Max(P.FireflyChaseHopWait.x, P.FireflyChaseHopWait.y);
                _fcNext = Time.time + Mathf.Max(0.05f, P.FireflyChaseHopSeconds) + Mathf.Lerp(a, b, ScratchSeed(IdleSeedId + 601, _fcHopN));
            }
            if (_fcHopT >= 0f)
            {
                _fcHopT += dt;
                float k = _fcHopT / Mathf.Max(0.05f, P.FireflyChaseHopSeconds);
                if (k >= 1f) _fcHopT = -1f;
                else
                {
                    float h = FireflyHopShare(k);
                    FireflyHopLiftNow = Mathf.Max(0f, P.FireflyChaseHopHeight) * h;
                    pos.y += FireflyHopLiftNow;
                    float st = Mathf.Max(0f, P.FireflyChaseHopStretch) * h;
                    scale.y *= 1f + st;
                    float side = 1f / Mathf.Sqrt(1f + st);
                    scale.x *= side; scale.z *= side;
                }
            }
            if (_fcW <= 0f || d.sqrMagnitude < 1e-6f) return;
            float w = Mathf.SmoothStep(0f, 1f, _fcW);
            Transform frame = Visual != null && Visual.parent != null ? Visual.parent : transform;
            Vector3 l = frame.InverseTransformDirection(d.normalized);
            if (l.x * l.x + l.z * l.z < 1e-8f) return;
            FireflyTurnNow = NuzzleTurn(l.x, l.z, P.FireflyChaseTurnDeg) * w;
            euler.y += FireflyTurnNow;
            euler.x -= Mathf.Max(0f, P.FireflyChaseUpDeg) * w * Mathf.Clamp01(above / 0.5f);   // look up: top tips back
        }

        internal void FireflyChaseClearForTest() { FireflyChaseFreeForTest = false; _fcHave = false; _fcHopT = -1f; _fcW = 0f; _fcLook = 0f; _fcNext = 0f; FireflyTurnNow = 0f; FireflyHopLiftNow = 0f; }
    }
}
