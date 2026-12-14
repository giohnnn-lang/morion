using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Combat
{
    // Procedural locomotion for unrigged HD monsters. GOAL 14: hop phase is driven by DISTANCE
    // TRAVELLED (one hop per stride length) instead of raw time, so the bounce stays glued to the
    // ground speed instead of skating. Species patterns: fox gallop pitch, shroom waddle roll,
    // slime squash-hop. Attack pose (MonsterAI.Pose*) still layers on top.
    // Numbers come from CreatureMotionProfile (Resources/MorionMotion/Creature_<id>); species details live
    // in MonsterBounce.<Species>.cs partial files and plug in through the partial hooks below.
    public partial class MonsterBounce : MonoBehaviour
    {
        public Transform Visual;
        public float BounceHeight = 0.18f;
        public float Frequency = 6f; // legacy field: idle breathing rate now derives from the profile
        [Tooltip("Optional override; otherwise loaded by monster id.")]
        public CreatureMotionProfile Profile;
        private Combatant _body;

        private HitPunch _punch;
        private MonsterAI _ai;
        private Vector3 _lastPos;
        private float _phase, _breathePhase, _energy, _prevWave = 1f;

        // Per-species gait (stride length in meters per hop cycle), copied from the profile.
        private float _cycleDist = 0.9f, _hopH = 0.14f, _pitchAmp = 2f, _rollAmp = 2f, _squashAmp = 0.14f;
        private string _id = "";

        // Shared kinematics for species details (planar, smoothed).
        private Vector3 _vel, _prevVel;
        private float _speed, _accelFwd, _yawRate, _prevYaw;

        public int Touchdowns { get; private set; }
        public float PhaseForTest => _phase;
        public float Energy => _energy;
        public string SpeciesId => _id;

        static readonly Color DustColor = new Color(0.78f, 0.72f, 0.62f);

        partial void OnHitSlime(float dmg, bool crit);
        partial void OnHitFox(float dmg, bool crit);
        partial void OnHitShroom(float dmg, bool crit);
        partial void OnTouchdownSlime();
        partial void OnTouchdownFox();
        partial void OnTouchdownShroom();
        // Each species adds to the frame: local position, euler (pitch, yaw, roll) and scale of the Visual.
        partial void StepSlime(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);
        partial void StepFox(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);
        partial void StepShroom(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);
        // Shared (all species) hit reaction, MonsterBounce.Recoil.cs.
        partial void OnHitRecoil(float dmg, bool crit);
        partial void StepRecoil(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);
        // Shared (all species) hurt gait at low HP, MonsterBounce.Hurt.cs.
        partial void StepHurt(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);
        partial void StepRainShake(float dt);
        partial void StepPinShake(float dt);   // MonsterBounce.RainShake: before the shake-off, starts it once the rain stops
        partial void StepShakeOff(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);   // MonsterBounce.ShakeOff
        partial void StepIceSlip(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);    // MonsterBounce.IceSlip: teeters on a frozen patch
        partial void StepThawShake(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.ThawShake
        partial void DrowsyBreath(ref float rate, ref float amp);
        partial void StepDrowsy(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);     // MonsterBounce.Drowsy
        partial void WindedBreath(float speed, ref float rate, ref float amp);
        partial void StepWinded(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);     // MonsterBounce.Winded
        partial void StepTurnInPlace(float dt, float speed);   // MonsterBounce.TurnStep: turning on the spot hops round
        partial void StepWindupTremble(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);   // MonsterBounce.Tremble
        partial void StepChill(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);   // MonsterBounce.Chill: frozen by the ice nova
        partial void StepTumble(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.Tumble
        partial void StepSquish(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.Squish: pressed creatures flatten where they touch
        partial void StepSneeze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.SporeSneeze
        partial void StepWindLean(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.WindLean
        partial void StepBackJolt(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.BackJolt
        partial void StepEmberSting(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.EmberSting
        partial void StepSunBask(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.SunBask
        partial void StepMantleBow(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.MantleBow
        partial void StepDawnDread(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.DawnDread
        partial void StepSteamShy(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.SteamShy
        partial void StepStarGaze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.StarGaze
        partial void StepLuckDaze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.LuckDaze
        partial void StepBloomLull(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.BloomLull
        partial void StepLevelAwe(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.LevelAwe
        partial void StepDawnWake(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.DawnWake
        partial void StepPotionSniff(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.PotionSniff
        partial void StepFlyPounce(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.FlyPounce
        partial void StepRageCheer(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.RageCheer
        partial void StepRainSkid(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.RainSkid
        partial void StepScratch(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.Scratch
        partial void StepHiccupPerk(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.HiccupPerk
        partial void StepGraze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.Graze
        partial void StepHumSway(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.HumSway
        partial void StepNuzzle(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.Nuzzle
        partial void StepChestCurious(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.ChestCurious
        partial void StepTailChase(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.TailChase
        partial void StepCopyStretch(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.CopyStretch
        partial void StepFireflyChase(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.FireflyChase
        partial void StepHuddle(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.Huddle
        partial void StepCopyHop(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.CopyHop
        partial void StepBeeShy(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale);  // MonsterBounce.BeeShy

        void Start()
        {
            _body = GetComponent<Combatant>();
            _ai = GetComponent<MonsterAI>();
            _lastPos = transform.position;
            _phase = Random.value * 10f; // so a group doesn't hop in lockstep
            _id = _ai != null && _ai.Data != null ? _ai.Data.Id : "";
            if (Profile == null) Profile = CreatureMotionProfile.Load(_id);
            _cycleDist = Mathf.Max(0.05f, Profile.CycleDist); _hopH = Profile.HopHeight;
            _pitchAmp = Profile.PitchAmp; _rollAmp = Profile.RollAmp; _squashAmp = Profile.SquashAmp;
            if (BounceHeight > 0.001f && _id == "") _hopH = BounceHeight;
            _prevYaw = Heading();
            if (_body != null) _body.OnDamaged += (self, dmg, crit) => { if (dmg > 0f && !self.IsDead) OnHit(dmg, crit); };
        }

        // Facing direction on the ground (MonsterAI.Face composes ModelRotation into the root rotation).
        Vector3 HeadingDir()
        {
            Quaternion r = transform.rotation;
            if (_ai != null) r = r * Quaternion.Inverse(_ai.ModelRotation);
            Vector3 f = r * Vector3.forward; f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
        }
        float Heading() { Vector3 f = HeadingDir(); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }

        // Advance the gait by travelled distance; touchdown dust when |sin| crosses bottom.
        public void SimulateTravel(float dist)
        {
            if (dist <= 0f) return;
            _energy = Mathf.Max(_energy, 0.75f);
            _phase += dist * (Mathf.PI / _cycleDist);
            float w = Mathf.Abs(Mathf.Sin(_phase));
            float wave = Profile != null ? Profile.TouchdownWave : 0.25f;
            if (_prevWave > wave && w <= wave && _energy > (Profile != null ? Profile.TouchdownMinEnergy : 0.4f))
            {
                Touchdowns++;
                TouchdownFx();   // dust by ground + paw sound, MonsterBounce.Surface.cs
                OnTouchdownSlime(); OnTouchdownFox(); OnTouchdownShroom();
            }
            _prevWave = w;
        }

        void Update()
        {
            if (Visual == null || Profile == null) return;
            if (_body != null && _body.IsDead) return;
            if (_ai != null && _ai.FrozenNow) { _lastPos = transform.position; return; }   // Combat/Frozen: held still in the ice
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_punch == null) _punch = GetComponent<HitPunch>();
            var P = Profile;
            Vector3 moved = transform.position - _lastPos; moved.y = 0f;
            _lastPos = transform.position;
            float speed = moved.magnitude / dt;
            Measure(moved / dt, dt);
            _energy = Mathf.Lerp(_energy, Mathf.Clamp01(speed / Mathf.Max(0.05f, P.EnergySpeed)), 1f - Mathf.Exp(-P.EnergySmoothing * dt));
            SimulateTravel(moved.magnitude);
            StepTurnInPlace(dt, speed);
            float breathRate = P.BreathRate, breathAmp = P.BreathAmp;
            DrowsyBreath(ref breathRate, ref breathAmp);   // MonsterBounce.Drowsy: slow, deep breaths at night
            WindedBreath(speed, ref breathRate, ref breathAmp);   // MonsterBounce.Winded: panting after a long chase
            _breathePhase += dt * breathRate;

            float wave = Mathf.Abs(Mathf.Sin(_phase));
            float hop = wave * _hopH * _energy;
            float breathe = Mathf.Sin(_breathePhase) * breathAmp * (1f - _energy);
            float landing = (1f - wave) * (1f - wave) * _squashAmp * _energy;
            float y = 1f + breathe - landing + hop * P.HopStretchY;
            float xz = 1f - breathe * P.BreathThinXZ + landing * P.LandingSpreadXZ - hop * P.HopThinXZ;

            // stride-synced body rock: pitch peaks mid-hop (gallop), roll peaks at touchdown (waddle)
            float pitch = Mathf.Sin(_phase) * _pitchAmp * _energy;
            float roll = Mathf.Cos(_phase) * _rollAmp * _energy;

            Vector3 pos = new Vector3(0f, hop, 0f);
            Vector3 euler = new Vector3(pitch, 0f, roll);
            Vector3 scale = new Vector3(xz, y, xz);
            StepSlime(dt, ref pos, ref euler, ref scale);
            StepFox(dt, ref pos, ref euler, ref scale);
            StepShroom(dt, ref pos, ref euler, ref scale);
            StepHurt(dt, ref pos, ref euler, ref scale);
            StepRainShake(dt);
            StepPinShake(dt);   // MonsterBounce.PinShake: shaking free of her arrows' pin
            StepShakeOff(dt, ref pos, ref euler, ref scale);
            StepIceSlip(dt, ref pos, ref euler, ref scale);
            StepThawShake(dt, ref pos, ref euler, ref scale);
            StepDrowsy(dt, ref pos, ref euler, ref scale);
            StepWinded(dt, ref pos, ref euler, ref scale);
            StepWindupTremble(dt, ref pos, ref euler, ref scale);
            StepChill(dt, ref pos, ref euler, ref scale);
            StepSneeze(dt, ref pos, ref euler, ref scale);   // MonsterBounce.SporeSneeze: her healing spores tickle its nose
            StepWindLean(dt, ref pos, ref euler, ref scale);   // MonsterBounce.WindLean: leans into strong gusts
            StepBackJolt(dt, ref pos, ref euler, ref scale);   // MonsterBounce.BackJolt: struck from behind, it jumps and glances back
            StepEmberSting(dt, ref pos, ref euler, ref scale);   // MonsterBounce.EmberSting: a heated blade's sting, shaken off
            StepSunBask(dt, ref pos, ref euler, ref scale);   // MonsterBounce.SunBask: a still creature soaks up a bright day
            StepMantleBow(dt, ref pos, ref euler, ref scale);   // MonsterBounce.MantleBow: a slime bows to the king's mantle
            StepDawnDread(dt, ref pos, ref euler, ref scale);   // MonsterBounce.DawnDread: her ultimate gathering: it cowers and shivers
            StepSteamShy(dt, ref pos, ref euler, ref scale);   // MonsterBounce.SteamShy: her cooling blade hisses: it flinches away
            StepStarGaze(dt, ref pos, ref euler, ref scale);   // MonsterBounce.StarGaze: her star staff's dust: it watches it rise and fall
            StepLuckDaze(dt, ref pos, ref euler, ref scale);   // MonsterBounce.LuckDaze: the wooden sword's lucky blow: it sees stars
            StepBloomLull(dt, ref pos, ref euler, ref scale);  // MonsterBounce.BloomLull: on her heal's blessed patch: drowsy droop and sway
            StepLevelAwe(dt, ref pos, ref euler, ref scale);   // MonsterBounce.LevelAwe: her level-up light: it rears back dazzled
            StepDawnWake(dt, ref pos, ref euler, ref scale);   // MonsterBounce.DawnWake: dozed off in the night: wakes with a big stretch
            StepPotionSniff(dt, ref pos, ref euler, ref scale);   // MonsterBounce.PotionSniff: her potion's smell: nose up, a few sniffs
            StepFlyPounce(dt, ref pos, ref euler, ref scale);   // MonsterBounce.FlyPounce: a watched butterfly right over it: it hops up at it
            StepRageCheer(dt, ref pos, ref euler, ref scale);   // MonsterBounce.RageCheer: the boss roared into its second wind: fired-up hops
            StepRainSkid(dt, ref pos, ref euler, ref scale);    // MonsterBounce.RainSkid: stopping short on rain-soaked ground: skid and wobble
            StepScratch(dt, ref pos, ref euler, ref scale);     // MonsterBounce.Scratch: standing idle: now and then a quick sideways scratch
            StepHiccupPerk(dt, ref pos, ref euler, ref scale);  // MonsterBounce.HiccupPerk: her hiccup: a startled hop, a curious tilt toward her
            StepGraze(dt, ref pos, ref euler, ref scale);       // MonsterBounce.Graze: standing idle on the meadow: a few nibbles of grass
            StepHumSway(dt, ref pos, ref euler, ref scale);     // MonsterBounce.HumSway: she taps her toe and hums: it bops along to her beat
            StepNuzzle(dt, ref pos, ref euler, ref scale);      // MonsterBounce.Nuzzle: calm neighbours now and then lean in and rub together
            StepChestCurious(dt, ref pos, ref euler, ref scale);   // MonsterBounce.ChestCurious: a chest pops open nearby: tiptoe, lean, hop
            StepTailChase(dt, ref pos, ref euler, ref scale);   // MonsterBounce.TailChase: a playful fox spins after its tail, then wobbles dizzily
            StepCopyStretch(dt, ref pos, ref euler, ref scale); // MonsterBounce.CopyStretch: she stretches: calm creatures near her stretch along
            StepFireflyChase(dt, ref pos, ref euler, ref scale); // MonsterBounce.FireflyChase: night: its face follows a firefly, hops at it
            StepHuddle(dt, ref pos, ref euler, ref scale);       // MonsterBounce.Huddle: dozing pairs lean into each other and sway in time
            StepCopyHop(dt, ref pos, ref euler, ref scale);      // MonsterBounce.CopyHop: she jumps: calm creatures near her hop along
            StepBeeShy(dt, ref pos, ref euler, ref scale);       // MonsterBounce.BeeShy: a bee startled right by it: shy away, then shake
            StepRecoil(dt, ref pos, ref euler, ref scale);
            StepSquish(dt, ref pos, ref euler, ref scale);   // MonsterBounce.Squish: soft contact with a neighbour or her
            StepTumble(dt, ref pos, ref euler, ref scale);   // MonsterBounce.Tumble: a hard knock rolls it over

            Vector3 offset = _ai != null ? _ai.PoseOffset : Vector3.zero;
            Vector3 pose = _ai != null ? _ai.PoseScale : Vector3.one;
            Visual.localPosition = offset + pos + (_punch != null ? _punch.ShudderLocal(Visual.parent) : Vector3.zero);   // HitPunch.Shudder
            Visual.localRotation = Quaternion.Euler((_ai != null ? _ai.PoseTilt : 0f) + euler.x, euler.y, euler.z);
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            Visual.localScale = Vector3.Scale(Vector3.Scale(scale, pose), punch);
        }

        void OnHit(float dmg, bool crit) { OnHitSlime(dmg, crit); OnHitFox(dmg, crit); OnHitShroom(dmg, crit); OnHitRecoil(dmg, crit); }

        void Measure(Vector3 v, float dt)
        {
            if (v.magnitude > 30f) v = Vector3.zero;   // respawn teleport
            _vel = Vector3.Lerp(_vel, v, 1f - Mathf.Exp(-dt * 14f));
            _speed = _vel.magnitude;
            Vector3 acc = (_vel - _prevVel) / dt;
            _prevVel = _vel;
            _accelFwd = Mathf.Lerp(_accelFwd, Vector3.Dot(acc, HeadingDir()), 1f - Mathf.Exp(-dt * 10f));
            float yaw = Heading();
            _yawRate = Mathf.Lerp(_yawRate, Mathf.DeltaAngle(_prevYaw, yaw) / dt, 1f - Mathf.Exp(-dt * 12f));
            _prevYaw = yaw;
        }
    }
}
