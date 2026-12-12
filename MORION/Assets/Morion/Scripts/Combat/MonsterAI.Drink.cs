using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // Now and then a calm monster whose home is near a pond walks to the shore instead of a random wander spot,
    // faces the water, dips its front down and laps for a few seconds, each lap leaving a small ring on the water,
    // then straightens up and goes back to wandering. Being provoked ends it. Numbers: CreatureMotionProfile.Drink.
    public partial class MonsterAI
    {
        Vector3? _drinkSpot;
        Vector3 _drinkWater;
        float _drinkSince = -1f, _drinkCoolUntil = -99f;
        int _drinkFrame = -9, _drinkLap;
        Vector3? _drinkWaterForTest;   // self-test: drink toward this point while resting

        public int Drinks { get; private set; }
        public int DrinkLaps { get; private set; }
        public bool Drinking => _drinkFrame >= Time.frameCount - 1;
        public Vector3? DrinkSpot => _drinkSpot;
        internal Vector3 HomeForTest => _home;

        // Self-test: drink toward this water point the next time it rests (ignores the cooldown).
        internal void DrinkForTest(Vector3 water) { _drinkWaterForTest = water; _drinkSince = -1f; _drinkCoolUntil = -99f; }
        internal void StopDrinkForTest() { _drinkWaterForTest = null; _drinkSpot = null; _drinkSince = -1f; _drinkFrame = -9; }

        // Where to stand to drink from this pond, coming from `from`: on the shore line facing the monster, `gap`
        // back on land; dir points from the pond centre out to that spot. False when the spot is beyond reach of home.
        public static bool ShoreSpot(PondSpec s, Vector3 home, Vector3 from, float reach, float gap, out Vector3 spot, out Vector3 dir)
        {
            spot = from; dir = Vector3.forward;
            if (s == null || s.Radius <= 0.1f) return false;
            Vector3 c = new Vector3(s.Center.x, from.y, s.Center.y);
            Vector3 d = from - c; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) { d = home - c; d.y = 0f; }
            if (d.sqrMagnitude < 1e-4f) d = Vector3.forward;
            dir = d.normalized;
            float r = WaterPonds.ShoreRadius(s, Mathf.Atan2(dir.z, dir.x));
            spot = c + dir * (r + Mathf.Max(0f, gap));
            Vector3 h = spot - home; h.y = 0f;
            return h.magnitude <= reach;
        }

        // Pose at time t into a drink of `seconds`: eases down, laps, eases back up. lap = 0..1 nod of the current lap.
        public static void DrinkPose(CreatureMotionProfile M, float t, float seconds, out Vector3 offset, out Vector3 scale, out float tilt, out float lap)
        {
            float ease = Mathf.Max(0.01f, M.DrinkEase);
            float k = Mathf.Min(Mathf.Clamp01(t / ease), Mathf.Clamp01((seconds - t) / ease));
            k = k * k * (3f - 2f * k);
            lap = t > ease ? 0.5f - 0.5f * Mathf.Cos((t - ease) * Mathf.Max(0f, M.DrinkLapHz) * 2f * Mathf.PI) : 0f;
            lap *= k;
            tilt = Mathf.Max(0f, M.DrinkDipDeg) * k + Mathf.Max(0f, M.DrinkLapDeg) * lap;
            offset = Vector3.down * Mathf.Max(0f, M.DrinkDipDrop) * k;
            float sq = Mathf.Max(0f, M.DrinkLapSquash) * lap;
            scale = new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f);
        }

        static float PondWaterY(PondSpec s, LookProfile D) =>
            (WaterPonds.GroundHeight(s.Center.x, s.Center.y, out float gy) ? gy : 0f) + D.WaterLift + 0.012f;

        // A new wander leg: sometimes it heads to the nearest pond shore within reach of home instead.
        partial void DrinkLeg()
        {
            _drinkSpot = null; _drinkSince = -1f;
            var M = Motion;
            if (M == null || !M.DrinkEnabled || Provoked || Time.time < _drinkCoolUntil || Random.value >= M.DrinkChance) return;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (D == null || !D.WaterEnabled || D.Ponds == null) return;
            float best = float.MaxValue;
            foreach (var s in D.Ponds)
            {
                if (!ShoreSpot(s, _home, transform.position, M.DrinkReach, M.DrinkGap, out var spot, out var dir)) continue;
                if (WaterPonds.Covers(spot.x, spot.z, 0.05f)) continue;   // the spot is on another pond's water
                float d = (spot - transform.position).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                _drinkSpot = spot;
                float r = WaterPonds.ShoreRadius(s, Mathf.Atan2(dir.z, dir.x));
                Vector3 w = new Vector3(s.Center.x, 0f, s.Center.y) + dir * Mathf.Max(0.1f, r - 0.25f);
                _drinkWater = new Vector3(w.x, PondWaterY(s, D), w.z);
            }
            if (!_drinkSpot.HasValue) return;
            // aim half a stop short beyond the spot so it comes to rest on it, and give it time to get there and drink
            Vector3 to = _drinkSpot.Value - transform.position; to.y = 0f;
            Vector3 out_ = (_drinkSpot.Value - _drinkWater); out_.y = 0f;
            _wanderTarget = _drinkSpot.Value - (out_.sqrMagnitude > 1e-4f ? out_.normalized : Vector3.zero) * WanderStopDist;
            float speed = Mathf.Max(0.2f, (Data != null ? Data.MoveSpeed : 2f) * M.WanderSpeedShare * 0.5f);
            _wanderTimer = Mathf.Max(_wanderTimer, to.magnitude / speed + M.DrinkSeconds + 1f);
        }

        // Called while it rests at its wander spot, before watching butterflies: true while it drinks.
        bool StepDrink()
        {
            var M = Motion;
            float now = Time.time;
            bool forced = _drinkWaterForTest.HasValue && now >= _drinkCoolUntil;
            if (M == null || !M.DrinkEnabled || Provoked || (!forced && !_drinkSpot.HasValue)) { _drinkSince = -1f; return false; }
            Vector3 water = forced ? _drinkWaterForTest.Value : _drinkWater;
            bool was = Drinking;
            if (!was || _drinkSince < 0f) { _drinkSince = now; _drinkLap = 0; Drinks++; }
            float t = now - _drinkSince, secs = Mathf.Max(0.2f, M.DrinkSeconds);
            if (t >= secs)
            {
                _drinkSpot = null; _drinkSince = -1f; _drinkFrame = -9;
                _drinkCoolUntil = now + M.DrinkCooldown;
                return false;
            }
            _drinkFrame = Time.frameCount;
            Vector3 flat = water - transform.position; flat.y = 0f;
            Face(flat);
            _lookAroundT = -1f;
            DrinkPose(M, t, secs, out var offset, out var scale, out float tilt, out float lap);
            SetPose(7, offset, scale, tilt);
            float ease = Mathf.Max(0.01f, M.DrinkEase);
            int n = t > ease && t < secs - ease ? Mathf.FloorToInt((t - ease) * Mathf.Max(0f, M.DrinkLapHz) + 0.5f) : 0;
            if (n > _drinkLap)
            {
                _drinkLap = n; DrinkLaps++;
                if (Wading.Instance != null && M.DrinkRingScale > 0f) Wading.Instance.AddRing(water, M.DrinkRingScale);
            }
            return true;
        }
    }
}
