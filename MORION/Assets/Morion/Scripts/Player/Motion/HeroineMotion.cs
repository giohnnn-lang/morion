using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // Procedural bone layer on top of the heroine's Animator. Runs in LateUpdate (after the clips are
    // applied) on the Tripo generic rig, by bone name and in world space only.
    // This file is the host: bone lookup, pose bookkeeping and shared kinematics. Each feature lives in
    // its own HeroineMotion.<Feature>.cs partial file and plugs into the partial hooks below, so any
    // subset of features can be cherry-picked; missing hooks compile away.
    // Every touched bone is restored to its animated pose if the Animator did not write it this frame
    // (pause, culling, hit stop), so the additive offsets never pile up.
    [DefaultExecutionOrder(200)]
    public partial class HeroineMotion : MonoBehaviour
    {
        public HeroineMotionProfile Profile;

        public bool BonesFound => _hip != null && _spine1 != null && _head != null;
        public int FramesApplied { get; private set; }
        public float PlanarSpeed => _speed;

        Animator _anim;
        CharacterController _cc;
        PlayerController _ctl;
        Combatant _body;
        Transform _root, _visual;
        int _speedHash;

        Transform _hip, _spine1, _spine2, _neck, _head, _lEye, _rEye, _lClav, _rClav;
        Transform _lThigh, _lCalf, _lFoot, _rThigh, _rCalf, _rFoot;

        readonly List<Transform> _touched = new List<Transform>();
        readonly Dictionary<Transform, Quaternion> _preRot = new Dictionary<Transform, Quaternion>();
        readonly Dictionary<Transform, Quaternion> _postRot = new Dictionary<Transform, Quaternion>();
        Vector3 _hipPrePos, _hipPostPos;
        bool _hasPost;

        // shared kinematics (root = player transform)
        Vector3 _prevPos, _vel, _prevVel;
        float _prevYaw, _speed, _accelFwd, _yawRate;
        bool _grounded = true;
        float _airT;
        public bool GroundedRaw { get; private set; } = true;
        public bool Grounded => _grounded;
        public int GroundFlickers { get; private set; }   // frames the raw flag dropped but she was held on the ground
        float _hurtFlinchMul = 1f;   // share of the generic (always-backward) hurt flinch; a directional react lowers it

        // feature hooks (implemented in HeroineMotion.<Feature>.cs)
        partial void AwakeFootIK();
        partial void AwakeLook();
        partial void AwakeBreath();
        partial void AwakeGait();
        partial void AwakeSwing();
        partial void AwakeFootfall();
        partial void HurtReact(float dmg, bool crit);   // before HurtBreath: may turn down the generic flinch
        partial void HurtBreath(float dmg, bool crit);
        partial void HurtBlink(float dmg, bool crit);   // a reflex blink on a hit
        partial void FilterLocomotion(ref float speed01, float dt);
        partial void CrossFadeGait(string state, float duration, ref bool handled);
        partial void StepGroundPelvis(float dt);   // before the upper body, moves the hip
        partial void StepGaitLean(float dt);
        partial void StepSlopeLean(float dt);      // after the gait lean: lean into an uphill, sit back downhill
        partial void StepGuard(float dt);          // after the feet are measured: ready stance sinks the pelvis
        partial void GuardEnded(float peak);       // the fight is over: peak stance weight while it lasted
        partial void StepSwing(float dt);
        partial void StepWeary(float dt);          // before the breath: low HP raises the wind floor
        partial void StepBreath(float dt);
        partial void StepStretch(float dt);        // after the sigh: a stretch after standing a while
        partial void StepSigh(float dt);           // after the breath: one sigh when a fight ends
        partial void StepJustTwirl(float dt);      // before the twirl: a just parry sets her spinning her sword too
        partial void StepTwirl(float dt);          // after the sigh: she spins her sword once in hand
        partial void StepVictory(float dt);        // after the twirl: proud stance when the boss falls
        partial void StepLevelUpPose(float dt);    // after the victory: gather in, then open up into the level-up light
        partial void StepCatch(float dt);          // after the breath: a caught drop lifts the chest
        partial void StepWade(float dt);           // pond water: lean and shoulders up; a shake on stepping out
        partial void StepRainHunch(float dt);      // rain: shoulders up, head down
        partial void StepRainDry(float dt);        // soaked, the rain stops: she shakes herself dry
        partial void StepWindBrace(float dt);      // strong gusts: chest leans into the wind, head tucked, a sway with each gust
        partial void StepSneak(float dt);          // behind an unaware creature: hips low, chest forward, eyes up
        partial void StepStrideProud(float dt);    // the traveler's tunic's walking rhythm: chest up, chin up
        partial void StepPotionSip(float dt);      // drinking a potion: head back for the swig, then a satisfied nod
        partial void StepBladeAdmire(float dt);    // her iron blade at full heat: a pleased glance down at it
        partial void StepStarGlance(float dt);     // her star staff's dust: she watches it rise and fall
        partial void StepLuckCheer(float dt);      // her wooden sword's lucky blow: a delighted wiggle
        partial void StepBloomBask(float dt);      // standing on her heal's blessed patch: she basks in its light
        partial void StepPotionShrug(float dt);    // a potion refused (none left / already full): head shake and shrug
        partial void StepBeeDuck(float dt);        // a bee she startled zips past: she ducks her head away from it
        partial void StepChestPeek(float dt);      // a chest by her opens: she leans in to peek, then straightens up delighted
        partial void StepGiggle(float dt);         // a creature in front of her plays (tail chase, nuzzle): she giggles
        partial void StepHappySkip(float dt);      // after a good find or a level up: a spring in her step for a while
        partial void StepButterflyPerch(float dt); // standing still a long while: a butterfly lands on her; she looks at it (after the gaze)
        partial void StepRainSlip(float dt);       // stopping short from a run in the rain: she slips and catches her balance
        partial void StepRoarBrace(float dt);      // the boss roars into its second wind near her: she braces against it
        partial void StepBreathFog(float dt);      // cold night: each breath out leaves a puff of mist at her mouth
        partial void StepColdShiver(float dt);     // cold night, standing about: a shiver now and then, ended with a 'brr'
        partial void StepRespawnWake(float dt);    // back up after falling: she comes to slowly, with a groggy head shake
        partial void StepGearCheck(float dt);      // a new piece put on: she looks it over
        partial void StepHiccup(float dt);         // potions gulped back to back: a short fit of hiccups
        partial void StepGreetBow(float dt);       // a villager's welcome: a small polite bow back
        partial void StepFootTap(float dt);        // standing about a long while: she taps her toe (after leg IK)
        partial void StepSporeCough(float dt);     // in a spore cloud: face aside, shoulders up, a cough now and then
        partial void StepAirPose(float dt);        // in the air: chin up rising, eyes on the landing falling
        partial void StepLandAbsorb(float dt);     // after the air pose: touchdown dip of chest and head
        partial void StepThunderStartle(float dt); // before the startle: a near thunderclap starts her
        partial void StepStartle(float dt);        // a close monster notices her: a little start
        partial void StepJustGlance(float dt);     // after the startle: a snap look at the creature she dodged perfectly
        partial void StepUltPose(float dt);        // after the glance: fold in through her ultimate's gather, arch back as it blooms
        partial void StepHitReact(float dt);
        partial void StepBarrierBrace(float dt);
        partial void StepConnect(float dt);        // after the swing: her blade landing kicks back into her chest
        partial void StepCastPose(float dt);       // after the swing: draw back on a skill wind-up, lean into its release
        partial void StepChargePose(float dt);     // after the cast pose: coil back while she winds up a charged slash
        partial void StepParryPose(float dt);      // after the charge pose: blade up for a parry, and the jolt of a catch
        partial void StepCounterPose(float dt);    // after the parry pose: drive through a counter blow
        partial void EnableConnect();
        partial void EnableThunderStartle();       // HeroineMotion.ThunderStartle: listens for thunder
        partial void DisableThunderStartle();
        partial void DisableConnect();
        partial void EnableSquint();               // HeroineMotion.Squint: eyes narrow into a swing
        partial void DisableSquint();
        partial void BlinkFloor(float dt, ref float w);   // StepBlink: the lids close at least this far (squint)
        partial void StepLookFly(float dt);        // keeps the butterfly probe on its butterfly
        partial void StepLookSplash(float dt);     // keeps the splash probe on the leaping fish
        partial void StepLookBirds(float dt);      // keeps the birds probe on a flock flying off
        partial void StepLook(float dt);
        partial void HoldKillTarget(ref bool hold); // Look's scan: keep a just-fallen target a moment
        partial void ThreatScore(MonsterAI m, ref float score);   // Look's scan: a monster attacking her wins
        partial void ThreatSmoothing(ref float smoothing);         // Look: the head snaps quicker to an attacker
        partial void StepSaccade(float dt);        // after Look: eye darts on top of the gaze
        partial void DartBlink();                  // a wide eye dart asks for a blink
        partial void StepBlink(float dt);          // eyelid blend shapes, independent of the bones
        partial void StepLegIK(float dt);          // last: plants feet after everything moved the hip
        partial void StepFootfall(float dt);       // after the pose is final: reads where the feet ended up
        partial void OnDeadFrame();

        void Awake()
        {
            if (Profile == null) Profile = HeroineMotionProfile.LoadOrDefault();
            _root = transform;
            _visual = transform.Find("Visual");
            _cc = GetComponent<CharacterController>();
            _ctl = GetComponent<PlayerController>();
            _body = GetComponent<Combatant>();
            _anim = GetComponentInChildren<Animator>();
            _speedHash = Animator.StringToHash("Speed");
            ResolveBones();
            _prevPos = _root.position;
            _prevYaw = _root.eulerAngles.y;
            AwakeFootIK(); AwakeLook(); AwakeBreath(); AwakeGait(); AwakeSwing(); AwakeFootfall();
        }

        void OnEnable()
        {
            if (_body == null) _body = GetComponent<Combatant>();
            if (_body != null) _body.OnDamaged += OnHurt;
            EnableConnect();
            EnableSquint();
            EnableVictory();
            EnableThunderStartle();
        }

        void OnDisable()
        {
            if (_body != null) _body.OnDamaged -= OnHurt;
            DisableConnect();
            DisableSquint();
            DisableVictory();
            DisableThunderStartle();
            if (Twirling) EndTwirl(false);   // put the sword back at rest
        }

        void OnHurt(Combatant c, float dmg, bool crit)
        {
            if (dmg <= 0f || c.IsDead) return;
            if (Twirling) EndTwirl(true);   // a hit cuts a sword twirl short
            CutVictory();                    // a hit breaks the victory stance
            CutLevelUp();                    // and the level-up pose
            HurtReact(dmg, crit);
            HurtBreath(dmg, crit);
            HurtBlink(dmg, crit);
        }

        // PlayerController feeds the Speed parameter through here so gait features can filter it.
        public void FeedSpeed(float speed01)
        {
            if (_anim == null) return;
            float s = speed01;
            FilterLocomotion(ref s, Time.deltaTime);
            _anim.SetFloat(_speedHash, s);
        }

        // PlayerController's action-cancel cross-fade into Walk/Run (a gait feature may phase-match it).
        public void CrossFadeLocomotion(string state, float duration)
        {
            if (_anim == null) return;
            bool handled = false;
            CrossFadeGait(state, duration, ref handled);
            if (!handled) _anim.CrossFadeInFixedTime(state, duration, 0);
        }

        void ResolveBones()
        {
            var map = new Dictionary<string, Transform>();
            if (_anim != null)
                foreach (var t in _anim.GetComponentsInChildren<Transform>(true))
                    if (!map.ContainsKey(t.name)) map[t.name] = t;
            Transform B(string n) => map.TryGetValue(n, out var t) ? t : null;
            _hip = B("Hip") ?? B("Pelvis");
            _spine1 = B("Spine01"); _spine2 = B("Spine02");
            _neck = B("NeckTwist01") ?? B("Neck");
            _head = B("Head");
            _lEye = B("L_Eye"); _rEye = B("R_Eye");
            _lClav = B("L_Clavicle"); _rClav = B("R_Clavicle");
            _lThigh = B("L_Thigh"); _lCalf = B("L_Calf"); _lFoot = B("L_Foot");
            _rThigh = B("R_Thigh"); _rCalf = B("R_Calf"); _rFoot = B("R_Foot");
            _touched.Clear();
            foreach (var t in new[] { _hip, _spine1, _spine2, _neck, _head, _lEye, _rEye, _lClav, _rClav, _lThigh, _lCalf, _lFoot, _rThigh, _rCalf, _rFoot })
                if (t != null && !_touched.Contains(t)) _touched.Add(t);
            if (Profile.LogBones)
                Debug.Log($"[MOTION] heroine bones hip={_hip?.name} spine={_spine1 != null}/{_spine2 != null} neck={_neck?.name} head={_head != null} eyes={_lEye != null}/{_rEye != null} clav={_lClav != null}/{_rClav != null} legL={_lThigh != null}/{_lCalf != null}/{_lFoot != null} legR={_rThigh != null}/{_rCalf != null}/{_rFoot != null} animator={_anim != null}");
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_anim == null || !BonesFound || !Profile.Enabled || dt <= 1e-5f) return; // paused: keep last pose
            RestoreIfNotAnimated();
            CapturePre();
            Measure(dt);
            if (_body != null && _body.IsDead) { OnDeadFrame(); if (Twirling) EndTwirl(true); }
            else
            {
                StepGroundPelvis(dt);
                StepGaitLean(dt);
                StepSlopeLean(dt);
                StepGuard(dt);
                StepSwing(dt);
                StepConnect(dt);
                StepCastPose(dt);
                StepChargePose(dt);
                StepParryPose(dt);
                StepCounterPose(dt);
                StepWeary(dt);
                StepBreath(dt);
                StepSigh(dt);
                StepJustTwirl(dt);
                StepTwirl(dt);
                StepVictory(dt);
                StepLevelUpPose(dt);
                StepStretch(dt);
                StepCatch(dt);
                StepWade(dt);
                StepRainHunch(dt);
                StepRainDry(dt);        // HeroineMotion.RainDry: soaked, then the rain stops: a puppy-like shake with droplets
                StepWindBrace(dt);      // HeroineMotion.WindBrace: strong gusts: she leans into the wind
                StepSneak(dt);          // HeroineMotion.Sneak: creeping up behind a creature that has not seen her
                StepStrideProud(dt);    // HeroineMotion.StrideProud: a long calm walk in the traveler's tunic: she walks tall
                StepHappySkip(dt);      // HeroineMotion.HappySkip: in a good mood: shoulders pop and head sways on each step
                StepPotionSip(dt);      // HeroineMotion.PotionSip: a potion drunk: the swig and the nod
                StepBladeAdmire(dt);    // HeroineMotion.BladeAdmire: the iron blade hits full heat: she glances at it
                StepStarGlance(dt);     // HeroineMotion.StarGlance: star staff cast: she watches the dust go up and come down
                StepLuckCheer(dt);      // HeroineMotion.LuckCheer: lucky blow landed: she wiggles, delighted
                StepBloomBask(dt);      // HeroineMotion.BloomBask: on her blessed patch: face tipped up to the warm light
                StepPotionShrug(dt);    // HeroineMotion.PotionShrug: reached for a potion she can't drink: shake and shrug
                StepBeeDuck(dt);        // HeroineMotion.BeeDuck: a bee zips off right by her: she ducks away from it
                StepChestPeek(dt);      // HeroineMotion.ChestPeek: a chest opens by her: peek in, then up delighted
                StepGiggle(dt);         // HeroineMotion.Giggle: a creature in front of her plays: shoulders bounce, head tilts
                StepRainSlip(dt);       // HeroineMotion.RainSlip: a run stopped short on wet ground: slip and catch
                StepRoarBrace(dt);      // HeroineMotion.RoarBrace: the boss roars near her: lean back, tuck, hunch, shiver
                StepBreathFog(dt);      // HeroineMotion.BreathFog: on cold nights her breath out mists at her mouth
                StepColdShiver(dt);     // HeroineMotion.ColdShiver: cold night, standing about: shoulders up, tremble, 'brr'
                StepRespawnWake(dt);    // HeroineMotion.RespawnWake: back up after falling: slumped, straightens, shakes her head
                StepGearCheck(dt);      // HeroineMotion.GearCheck: a new piece put on: she looks it over
                StepHiccup(dt);         // HeroineMotion.Hiccup: potions gulped back to back: chest jolts, shoulders hop
                StepGreetBow(dt);       // HeroineMotion.GreetBow: a villager's welcome bounce: she bows back
                StepSporeCough(dt);
                StepAirPose(dt);
                StepLandAbsorb(dt);
                StepThunderStartle(dt);
                StepStartle(dt);
                StepJustGlance(dt);
                StepUltPose(dt);
                StepBarrierBrace(dt);   // HeroineMotion.BarrierBrace: a blow the barrier takes still rocks her
                StepHitReact(dt);
                StepLookFly(dt);
                StepLookSplash(dt);
                StepLookBirds(dt);
                StepLook(dt);
                StepButterflyPerch(dt); // HeroineMotion.ButterflyPerch: a butterfly lands on her shoulder or head; she looks at it
                StepSaccade(dt);
                StepBlink(dt);
                StepLegIK(dt);
                StepFootTap(dt);        // HeroineMotion.FootTap: standing about a long while: toe taps in rounds (after the IK, which resets the feet)
                StepFootfall(dt);
            }
            CapturePost();
            FramesApplied++;
        }

        // ---- helpers shared by features --------------------------------------------------------------
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }
        Vector3 Fwd => Flat(_root.forward);
        Vector3 Right => Vector3.Cross(Vector3.up, Fwd);
        bool StateIs(params string[] names)
        {
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            foreach (var n in names) if (st.IsName(n)) return true;
            return false;
        }

        void RestoreIfNotAnimated()
        {
            if (!_hasPost) return;
            foreach (var t in _touched)
                if (_postRot.TryGetValue(t, out var post) && _preRot.TryGetValue(t, out var pre)
                    && Same(t.localRotation, post) && !Same(pre, post))
                    t.localRotation = pre;   // nobody overwrote our offset this frame: undo it before re-applying
            if (_hip.localPosition == _hipPostPos && _hipPrePos != _hipPostPos) _hip.localPosition = _hipPrePos;
        }

        // Exact compare on purpose: "the Animator did not touch this value since we wrote it".
        static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        void CapturePre()
        {
            foreach (var t in _touched) _preRot[t] = t.localRotation;
            _hipPrePos = _hip.localPosition;
        }

        void CapturePost()
        {
            foreach (var t in _touched) _postRot[t] = t.localRotation;
            _hipPostPos = _hip.localPosition;
            _hasPost = true;
        }

        void Measure(float dt)
        {
            Vector3 p = _root.position;
            Vector3 v = (p - _prevPos) / dt;
            v.y = 0f;
            if (v.magnitude > 30f) v = Vector3.zero;   // respawn teleport
            _vel = Vector3.Lerp(_vel, v, 1f - Mathf.Exp(-dt * Profile.VelocitySmoothing));
            _speed = _vel.magnitude;
            Vector3 acc = (_vel - _prevVel) / dt;
            _accelFwd = Mathf.Lerp(_accelFwd, Vector3.Dot(acc, Fwd), 1f - Mathf.Exp(-dt * Profile.AccelSmoothing));
            _prevVel = _vel;
            float yaw = _root.eulerAngles.y;
            _yawRate = Mathf.Lerp(_yawRate, Mathf.DeltaAngle(_prevYaw, yaw) / dt, 1f - Mathf.Exp(-dt * Profile.TurnRateSmoothing));
            _prevYaw = yaw;
            float vy = (p.y - _prevPos.y) / dt;
            _prevPos = p;
            GroundedRaw = _cc == null || _cc.isGrounded;
            _airT = GroundedRaw ? 0f : _airT + dt;
            _grounded = SteadyGrounded(GroundedRaw, _airT, vy, Profile.GroundFlickerSeconds, Profile.GroundFlickerMaxVy);
            if (!GroundedRaw && _grounded) GroundFlickers++;
        }

        // On the ground unless the controller says otherwise for longer than `flicker` s, or she is clearly rising
        // or falling (|vy| > maxVy): CharacterController.isGrounded drops for single frames on flat ground.
        public static bool SteadyGrounded(bool raw, float airT, float vy, float flicker, float maxVy)
            => raw || (airT <= flicker && Mathf.Abs(vy) <= maxVy);
    }
}
