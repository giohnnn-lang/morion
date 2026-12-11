using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // Footfalls: watches each foot's final height (after foot IK) and fires when a lifted foot comes back
    // down. A small dust puff appears under that foot (walk 1, run 2), instead of PlayerController's timed
    // puff at the root, so the dust is in step with the legs. Hard stops and sharp turns at speed kick a
    // skid puff at both feet. The Footfall event (side 0 = left, 1 = right; planar speed) is there for
    // step sounds later.
    public partial class HeroineMotion
    {
        public struct FootfallDetector
        {
            public float Floor;      // lowest recent height (slowly rises so slopes and pose changes follow)
            public bool Lifted, Init;

            // Returns true on the frame a lifted foot plants again.
            public bool Step(float height, float lift, float contact, float dt)
            {
                if (!Init) { Floor = height; Init = true; Lifted = false; return false; }
                Floor = Mathf.Min(height, Floor + dt * 0.1f);
                float above = height - Floor;
                if (!Lifted) { if (above > lift) Lifted = true; return false; }
                if (above < contact) { Lifted = false; return true; }
                return false;
            }
        }

        FootfallDetector _lFall, _rFall;
        float _skidCooldown, _skidSpeedMem;
        public event System.Action<int, float> Footfall;
        public int FootfallsLeft { get; private set; }
        public int FootfallsRight { get; private set; }
        public int Skids { get; private set; }

        partial void AwakeFootfall()
        {
            if (_ctl != null) _ctl.StepDustFromFeet = Profile.FootfallEnabled && _lFoot != null && _rFoot != null;
        }

        partial void StepFootfall(float dt)
        {
            var P = Profile;
            if (!P.FootfallEnabled || _lFoot == null || _rFoot == null) return;
            if (!_grounded || (_ctl != null && _ctl.IsDodging)) { _lFall.Init = _rFall.Init = false; return; }
            float baseY = _root.position.y;
            if (_lFall.Step(_lFoot.position.y - baseY, P.FootLiftHeight, P.FootContactHeight, dt)) Plant(0, _lFoot.position);
            if (_rFall.Step(_rFoot.position.y - baseY, P.FootLiftHeight, P.FootContactHeight, dt)) Plant(1, _rFoot.position);

            if (!P.SkidEnabled) return;
            _skidCooldown -= dt;
            _skidSpeedMem = Mathf.Max(_speed, _skidSpeedMem - dt * 4f);
            bool stop = _accelFwd < -P.SkidDecel && _skidSpeedMem > P.SkidMinSpeed;
            bool turn = Mathf.Abs(_yawRate) > P.SkidTurnRate && _speed > P.SkidMinSpeed;
            if ((stop || turn) && _skidCooldown <= 0f)
            {
                _skidCooldown = P.SkidCooldown;
                Skids++;
                Puff(_lFoot.position, Mathf.Max(1, P.SkidPuffs / 2));
                Puff(_rFoot.position, Mathf.Max(1, P.SkidPuffs - P.SkidPuffs / 2));
            }
        }

        void Plant(int side, Vector3 footPos)
        {
            var P = Profile;
            if (side == 0) FootfallsLeft++; else FootfallsRight++;
            Footfall?.Invoke(side, _speed);
            if (_speed < P.FootfallMinSpeed) return;
            // in pond water the step splashes instead (droplets, ripple, splash sound) and raises no dust
            if (Morion.Systems.Wading.TakeStep(footPos, _speed, _root.position.y)) return;
            var surface = Morion.Systems.StepSurfaces.At(footPos, _root);
            LastPlantSurface = surface;
            Morion.Systems.Sfx.PlayStep(side, _speed, surface);
            // prints only in soft ground unless the profile says otherwise
            if (surface == Morion.Systems.StepSurface.Soil || P.FootprintsOnHardGround)
                Morion.Systems.Footprints.Leave(side, footPos, _root.forward, _speed, _root, _root.position.y);
            int puffs = PuffsFor(_speed >= P.FootfallRunSpeed ? P.FootfallRunPuffs : P.FootfallWalkPuffs, surface, P.FootfallHardPuffShare);
            Puff(footPos, puffs, DustColorFor(surface, P));
        }

        public Morion.Systems.StepSurface LastPlantSurface { get; private set; }

        // Dust colour for the ground under a step (also used by the self-test).
        public static Color DustColorFor(Morion.Systems.StepSurface surface, HeroineMotionProfile P)
            => surface == Morion.Systems.StepSurface.Stone ? P.FootfallStoneDustColor
             : surface == Morion.Systems.StepSurface.Wood ? P.FootfallWoodDustColor : P.FootfallDustColor;

        // Puffs for a step: soil keeps the count; hard ground keeps `hardShare` of it, rounded half up.
        public static int PuffsFor(int count, Morion.Systems.StepSurface surface, float hardShare)
            => surface == Morion.Systems.StepSurface.Soil ? count : Mathf.FloorToInt(count * Mathf.Clamp01(hardShare) + 0.5f);

        void Puff(Vector3 footPos, int count) => Puff(footPos, count, Profile.FootfallDustColor);

        void Puff(Vector3 footPos, int count, Color color)
        {
            var hf = HitFeedback.Instance;
            if (hf == null || count <= 0 || Morion.Systems.Wading.InWater(footPos)) return;
            hf.Burst(new Vector3(footPos.x, _root.position.y + 0.06f, footPos.z), count, color);
        }
    }
}
