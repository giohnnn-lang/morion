using UnityEngine;
using Morion.Systems;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // Quarter-view character controller: move / jump / dodge / combo attack / skill.
    // Input abstraction: swap implementation later for Input System without touching gameplay code.
    public partial class PlayerController : MonoBehaviour
    {
        public GameState State;
        public Transform WeaponSocket;      // procedural swing pivot (replaced by hero rig later)
        public Renderer WeaponRenderer;     // tint changes on equip (visible proof)
        public Renderer CapeRenderer;

        private CharacterController _cc;
        private Combatant _body;
        private Animator _animator;
        private HeroineMotion _motion;      // procedural bone layer (feet, look, breathing, gait)
        private float _vy;
        private float _dodgeTimer;
        private Vector3 _dodgeDir;
        private float _attackCd;
        private int _comboStep;
        private float _comboWindow;
        private float _skillCd;
        private float _swingT = 1f;
        private Vector3 _moveVel, _moveAccel;
        private float _lungeTimer, _lastYaw, _lean, _roll;
        // Locomotion rates from MotionDiag foot/stance measurements (playtest round 5):
        // walk clip avg foot-backward 0.74 m/s @rate1 (proper double-support gait) and run clip
        // 2.73 m/s @rate1 (asymmetric stance, but right gait for sprint). Move speeds lowered to
        // sword 2.6 / mage 2.5 / archer 2.8 m/s so walk rate 2.6/0.74 ~= 3.5 and sprint
        // 3.9/2.73 ~= 1.4 stay in a watchable cadence range. Applied by HeroineClips.FixLocomotion.
        public const float WalkPlaybackRate = 3.5f;
        public const float RunPlaybackRate = 1.4f;
        public const float DodgeDuration = 0.28f;
        // Combat pacing (round 6 feedback "attack gap too long"): swing interval = AttackInterval / AttackSpeed
        // (sword ~0.37s), the blade lands with the trimmed slash clip peak, and movement may cancel an action
        // state after its commit time instead of sliding in the attack pose.
        public const float AttackInterval = 0.42f;
        public const float SlashPlaybackRate = 2.6f, Attack2PlaybackRate = 2.9f; // trimmed slash_fast clip (PlayFeelFix)
        public const float StrikeDelay = 0.13f;
        public const float AttackCommit = 0.22f, CastCommit = 0.3f;
        public bool IsDodging => _dodgeTimer > 0f;
        Morion.Data.HeroineMotionProfile _mp;
        Morion.Data.HeroineMotionProfile MP => _mp != null ? _mp : (_mp = (_motion != null && _motion.Profile != null) ? _motion.Profile : Morion.Data.HeroineMotionProfile.LoadOrDefault());
        float _dodgeLen = DodgeDuration, _dodgeCooldown;
        // 0 at the start of a dash .. 1 at its end (tests / visuals)
        public float DodgeProgress => _dodgeTimer > 0f ? 1f - _dodgeTimer / Mathf.Max(0.01f, _dodgeLen) : 1f;
        // Fires when a sword swing starts (combo step 0, 1, 2); HeroineMotion.Swing adds wind-up/follow-through.
        public event System.Action<int> Swung;
        public float DodgePitchAmount { get; private set; }
        // Input buffer: presses made a moment early are held for InputBufferSeconds and fire when allowed.
        float _attackBuf = -1f, _dodgeBuf = -1f;
        bool _attackFresh, _dodgeFresh;
        Vector3 _dodgeBufDir;
        public int BufferedAttacks { get; private set; }
        public int BufferedDodges { get; private set; }
        public int Dodges { get; private set; }   // read-out: dodges started (self-tests spot a second one)
        public float AttackCooldownRemaining => Mathf.Max(0f, _attackCd);
        public float DodgeCooldownRemaining => Mathf.Max(0f, _dodgeCooldown);
        public bool AttackBuffered => _attackBuf > 0f;
        // Same path as the mouse/J and Space keys (tests use these).
        public void QueueAttack() { _attackBuf = Mathf.Max(0.01f, MP.InputBufferSeconds); _attackFresh = true; }
        public void QueueDodge(Vector3 dir) { _dodgeBuf = Mathf.Max(0.01f, MP.InputBufferSeconds); _dodgeBufDir = dir; _dodgeFresh = true; }
        private float _squash, _squashVel;
        private Transform _visual;
        private Quaternion _visualRest = Quaternion.identity;
        private Vector3 _visualRestPos, _visualRestScale = Vector3.one;
        private Morion.Camera.QuarterViewCamera _follow;
        private bool _wasGrounded = true;
        JumpGate _jump;
        bool _jumpFromKey;   // the current jump came from the key, so letting go early may cut it short
        // Jumps started (key, buffered press or playtest hook) and how many were cut short by an early release (tests).
        public int Jumps { get; private set; }
        public int JumpsCut { get; private set; }
        public float VerticalSpeed => _vy;
        public float SquashAmount => _squash;
        public float LastLandStrength { get; private set; }   // 0..1 of the last dusty landing (tests)
        public int LandCamDips { get; private set; }   // landing squash spring: + = squashed, - = stretched tall (tests)
        public bool JumpRising => _jump.Rising;
        // Remember a jump press (key or tests); it goes now if she may jump, or on touch-down within the buffer.
        public void QueueJump() { _jump.Press(MP.JumpBufferSeconds); }
        private float _stepTimer;
        public int DustPuffs { get; private set; }
        // Set by HeroineMotion's footfall layer: step dust comes from the real foot plants, not this timer.
        public bool StepDustFromFeet { get; set; }
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private float _respawnTimer = -1f;
        const float RespawnDelay = 2.0f; // fall-down anim plays, then respawn at spawn (10% gold lost)
        // Seconds until the respawn warp while she is down (-1 otherwise), and the moment it happens; ScreenFade
        // uses both to cover the cut.
        public float RespawnIn => _respawnTimer;
        public static event System.Action<PlayerController> Respawned;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            Morion.Core.SkinGround.Fit(_cc);   // soles on the ground, not skinWidth (8 cm) above it
            _body = GetComponent<Combatant>();
            _animator = GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                _motion = GetComponent<HeroineMotion>();
                if (_motion == null) _motion = gameObject.AddComponent<HeroineMotion>();
            }
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
            _visual = transform.Find("Visual");
            if (_visual != null)
            {
                _visualRest = _visual.localRotation;
                _visualRestPos = _visual.localPosition;
                _visualRestScale = _visual.localScale;
            }
            _lastYaw = transform.eulerAngles.y;
        }

        void Start()
        {
            if (State == null) State = new GameState();
            GetComponent<GameLoop>()?.Init(this);
            if (_body != null)
            {
                _body.OnDamaged += (self, dmg, crit) => _animator?.SetTrigger("Hurt");
                _body.OnDied += self => { _animator?.SetBool("IsDead", true); _respawnTimer = RespawnDelay; Sfx.PlayDeath(); };
            }
        }

        public Vector3 FacingInputDir => transform.forward;

        // Automated playtest hooks (-morionPlaytest): virtual movement/attack/jump drive the real
        // controller code paths so captures reflect actual gameplay feel.
        public Vector3 VirtualMoveDir;
        public bool VirtualMoveActive;
        public bool VirtualSprint;

        public bool DebugAttack()
        {
            if (_attackCd > 0f || (_body != null && _body.IsDead)) return false;
            DoAttack(State.ComputeStats());
            return true;
        }

        public bool DebugJump()
        {
            if (_cc == null || (_body != null && _body.IsDead)) return false;
            _jump.Tick(0f, _cc.isGrounded, _vy);
            _jump.Press(1f);
            if (!_jump.TryConsume(MP.JumpCoyoteSeconds, _vy)) { _jump.BufferLeft = -1f; return false; }
            StartJump(false);
            return true;
        }

        void StartJump(bool fromKey)
        {
            _vy = MP.JumpSpeed;
            _jumpFromKey = fromKey;
            Jumps++;
            _squashVel -= Mathf.Max(0f, MP.JumpTakeoffStretch);   // spring the body tall on take-off (negative = stretch)
            _animator?.SetTrigger("Jump");
        }

        void Update()
        {
            if (State == null) return;
            if (_body != null && _body.IsDead)
            {
                if (_respawnTimer > 0f)
                {
                    _respawnTimer -= Time.deltaTime;
                    if (_respawnTimer <= 0f) DoRespawn();
                }
                return;
            }
            var stats = State.ComputeStats();
            if (_body != null)
            {
                if (!Mathf.Approximately(_body.MaxHP, stats.MaxHP))
                {
                    float frac = _body.MaxHP > 0f ? Mathf.Clamp01(_body.HP / _body.MaxHP) : 1f;
                    _body.SetHealth(stats.MaxHP * frac, stats.MaxHP);
                }
                _body.DefenseStat = stats.Defense;
                State.CurrentHP = _body.HP;
            }

            _attackCd -= Time.deltaTime; _skillCd -= Time.deltaTime; _comboWindow -= Time.deltaTime;
            if (_comboWindow <= 0f) _comboStep = 0;

            // Inventory open: menu owns the keyboard (arrows/WS navigate), so no movement or attacks.
            bool menu = Morion.MenuState.AnyOpen;
            float h = menu ? 0f : (VirtualMoveActive ? VirtualMoveDir.x : Input.GetAxisRaw("Horizontal"));
            float v = menu ? 0f : (VirtualMoveActive ? VirtualMoveDir.z : Input.GetAxisRaw("Vertical"));
            Vector3 inputDir = new Vector3(h, 0f, v);
            bool hasInput = inputDir.sqrMagnitude > 0.01f;

            // Camera-relative movement (cam yaw from QuarterViewCamera)
            float camYaw = 0f;
            if (_follow == null) _follow = FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
            if (_follow != null) camYaw = _follow.YawRadians;
            Vector3 moveDir = Quaternion.Euler(0f, camYaw * Mathf.Rad2Deg, 0f) * inputDir;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            bool sprint = VirtualMoveActive ? VirtualSprint : Input.GetKey(KeyCode.LeftShift);

            // Dodge (buffered: Space pressed just before the cooldown ends still dodges)
            _dodgeBuf -= Time.deltaTime; _attackBuf -= Time.deltaTime;
            if (!menu && Input.GetKeyDown(KeyCode.Space) && Input.GetKey(KeyCode.LeftControl) == false && (hasInput || MP.DodgeWithoutInput))
            {
                Vector3 dDir = hasInput ? moveDir : transform.forward;
                if (_cc != null && !_cc.isGrounded) OnAbilityDodgePressed(dDir, menu);
                else QueueDodge(dDir);
            }
            if (menu) { _dodgeBuf = -1f; _attackBuf = -1f; }
            if (_dodgeBuf > 0f)
            {
                // steer by what is held now; fall back to the direction held at the press
                if (TryStartDodge(hasInput ? moveDir : _dodgeBufDir))
                {
                    if (!_dodgeFresh) BufferedDodges++;
                    _dodgeBuf = -1f; _attackBuf = -1f;   // a dodge drops a swing queued before it
                }
            }
            _dodgeFresh = false;
            // Jump = Space tap without move input? Keep simple: Space double duty avoided:
            // Use LeftAlt for jump in prototype (documented in HUD), Space = dodge when moving.
            // Coyote time + buffered press (JumpGate): a press a moment after leaving the ground or a moment before
            // landing still jumps; letting go early while rising cuts the jump short (HeroineMotionProfile.Jump).
            _jump.Tick(Time.deltaTime, _cc.isGrounded, _vy);
            bool jumpPressed = !menu && Input.GetKeyDown(KeyCode.LeftAlt);
            if (jumpPressed) QueueJump();
            if (menu || (_body != null && _body.IsDead)) _jump.BufferLeft = -1f;
            bool jumpedGround = _jump.TryConsume(MP.JumpCoyoteSeconds, _vy);
            if (jumpedGround) StartJump(true);
            else if (jumpPressed) OnAbilityJumpPressed(false);
            _jump.Age(Time.deltaTime);
            if (_jumpFromKey && _vy > 0f && !Input.GetKey(KeyCode.LeftAlt))
            {
                _vy *= Mathf.Clamp(MP.JumpReleaseCut, 0.2f, 1f);
                _jumpFromKey = false;
                if (MP.JumpReleaseCut < 0.999f) JumpsCut++;
            }
            if (_vy <= 0f) _jumpFromKey = false;

            _dodgeTimer -= Time.deltaTime;
            _dodgeCooldown -= Time.deltaTime;
            Vector3 velocity;
            if (_dodgeTimer > 0f)
            {
                // fast start, eased out into the run speed (no dead stop, no sudden jump at either end)
                float p = DodgeProgress, ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float mul = Mathf.Lerp(MP.DodgeSpeedStart, MP.DodgeSpeedEnd, ease);
                velocity = _dodgeDir * stats.MoveSpeed * mul;
            }
            else
            {
                // ease into and out of a run; while swinging, feet stay mostly planted
                Vector3 wanted = moveDir * stats.MoveSpeed * (sprint ? MP.SprintMultiplier : 1f) * (_lungeTimer > -MP.SwingSettleSeconds ? MP.SwingMoveShare : 1f) * SlowNow;   // PlayerController.Slow
                _moveVel = Vector3.SmoothDamp(_moveVel, wanted, ref _moveAccel, Mathf.Max(0.005f, hasInput ? MP.MoveSmoothTime : MP.StopSmoothTime));
                velocity = _moveVel;
                if (_lungeTimer > 0f) velocity += transform.forward * LungeSpeedAt(_lungeTimer, MP.LungeSpeed * _lungeBoost, _lungeSecs > 0f ? _lungeSecs : MP.LungeSeconds);   // PlayerController.RunStrike: longer out of a sprint
            }
            if (_dodgeTimer <= 0f) FoxStride(ref velocity);   // PlayerController.FoxCharm: a fox-charm burst after a dodge
            if (_dodgeTimer <= 0f) Wayfarer(ref velocity, hasInput);   // PlayerController.Wayfarer: the traveler's tunic finds its rhythm on a long walk
            ExtraVelocity(ref velocity);   // PlayerController.ParrySkid: a caught bite slides her back
            if (_dodgeTimer > 0f) _moveVel = velocity;
            _lungeTimer -= Time.deltaTime;

            float vyBefore = _vy;
            float gravScale = FallGravityScale(_vy, _cc.isGrounded, MP.JumpFallGravityScale);
            StepAbilitiesVelocity(Time.deltaTime, menu, moveDir, hasInput, ref velocity, ref gravScale);
            if (_cc.isGrounded && _vy < 0f) _vy = -1f;
            _vy += Physics.gravity.y * gravScale * Time.deltaTime;
            velocity.y = _vy;
            _cc.Move(velocity * Time.deltaTime);
            // footstep + landing dust
            bool groundedNow = _cc.isGrounded;
            if (groundedNow) OnAbilitiesGroundedReset();
            if (groundedNow && !_wasGrounded && vyBefore < -MP.LandDustMinFallSpeed)
            {
                float land = Mathf.Clamp01(-vyBefore / Mathf.Max(0.1f, MP.LandFullFallSpeed));
                EmitDust(MP.LandDustPuffs); ApplyLandingSquash(land); Sfx.PlayLand(land);
                LastLandStrength = land;
                float landRing = GrassField.LandWaveBend(Morion.UiSkin.Look, land);
                if (landRing > 0f) GrassField.Stomp(transform.position, landRing, transform);
                // a real drop nudges the camera down a touch, springing back (QuarterViewCamera.Kick, real time)
                if (land >= MP.LandCamDipMinStrength && MP.LandCamDip > 0f && _follow != null) { _follow.Kick(Vector3.down, MP.LandCamDip * land); LandCamDips++; }
            }
            _wasGrounded = groundedNow;
            Vector3 flatNow = velocity; flatNow.y = 0f;
            if (groundedNow && flatNow.magnitude > 0.5f)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f) { if (!StepDustFromFeet) EmitDust(MP.StepDustPuffs); _stepTimer = sprint ? MP.StepIntervalSprint : MP.StepIntervalWalk; }
            }

            if (_animator != null)
            {
                Vector3 flat = velocity; flat.y = 0f;
                float speed01 = flat.magnitude / Mathf.Max(0.1f, stats.MoveSpeed);
                if (_motion != null) _motion.FeedSpeed(speed01); else _animator.SetFloat("Speed", speed01);
                CancelActionIntoLocomotion(speed01);
            }

            AimFacing = hasInput ? moveDir : transform.forward;
            if (_dodgeTimer > 0f && _dodgeDir.sqrMagnitude > 0.01f)
            {
                _aimTurn = 0f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_dodgeDir), 1f - Mathf.Exp(-20f * Time.deltaTime));
            }
            else if (_aimTurn > 0f)
            {
                _aimTurn -= Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation, _aimRot, 1f - Mathf.Exp(-Mathf.Max(0.1f, MP.AimTurnRate) * Time.deltaTime));
                if (_aimTurn <= 0f && Quaternion.Angle(transform.rotation, _aimRot) < 4f) transform.rotation = _aimRot;
            }
            else if (hasInput && _dodgeTimer <= 0f && _lungeTimer <= -MP.SwingSettleSeconds)
            {
                Quaternion q = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-MP.FaceTurnRate * Time.deltaTime));
            }

            if (!menu && Input.GetKeyDown(KeyCode.R)) UsePotion(true);
            if (!menu && Input.GetKeyDown(KeyCode.F)) UsePotion(false);

            // Attack (mouse left / J), buffered: a press just before the swing or dodge ends still swings.
            if (!menu && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J))) QueueAttack();
            bool canSwing = _attackCd <= 0f && (_dodgeTimer <= 0f || DodgeProgress >= MP.DodgeAttackCancelProgress);
            if (_attackBuf > 0f && canSwing && (_body == null || !_body.IsDead))
            {
                if (!_attackFresh) BufferedAttacks++;
                _attackBuf = -1f;
                if (_dodgeTimer > 0f) { _dodgeTimer = 0f; DodgePitchAmount = 0f; }   // swing out of the roll
                DoAttack(stats);
            }
            _attackFresh = false;
            StepCharge(Time.deltaTime, !menu && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.J)), stats);
            StepParry(Time.deltaTime, !menu && Input.GetKeyDown(MP.ParryKey));   // PlayerController.Parry: a quick raised blade   // PlayerController.ChargeSlash: hold to wind up
            StepLeafCirclet(Time.deltaTime, hasInput, stats);   // PlayerController.LeafCirclet: standing still, the circlet's leaves gather mana
            // Skill 1 (K) — routed to SkillCaster when present (all-skills system)
            if (!menu && Input.GetKeyDown(KeyCode.K))
            {
                var caster = GetComponent<SkillCaster>();
                if (caster != null) caster.TryCastBySlot(1);
                else if (_skillCd <= 0f && State.CurrentMP >= 10f) DoSkill(stats);
            }
            // Interact (E) handled by GameLoop scanning Interactables
            // Procedural swing animation while hero rig pending
            if (WeaponSocket != null)
            {
                _swingT += Time.deltaTime * 6f;
                float a = _swingT < 1f ? Mathf.Sin(_swingT * Mathf.PI) : 0f;
                WeaponSocket.localRotation = Quaternion.Euler(-110f * a, 0f, 30f * a * (_comboStep % 2 == 0 ? 1f : -1f));
            }
            LeanBody(stats.MoveSpeed);
        }

        partial void OnAbilitiesGroundedReset();
        partial void OnAbilityJumpPressed(bool jumpedGround);
        partial void OnAbilityDodgePressed(Vector3 dir, bool menu);
        partial void StepAbilitiesVelocity(float dt, bool menu, Vector3 moveDir, bool hasInput, ref Vector3 velocity, ref float gravityScale);

        // Moving after an action's commit window blends straight into walk/run, so the body never
        // glides across the ground still holding a swing or cast pose.
        public bool CancelActionIntoLocomotion(float speed01)
        {
            if (_animator == null || speed01 < 0.3f || _animator.IsInTransition(0)) return false;
            var info = _animator.GetCurrentAnimatorStateInfo(0);
            bool attack = info.IsName("Slash") || info.IsName("Attack2");
            bool cast = info.IsName("Cast");
            if (!attack && !cast) return false;
            float elapsed = info.normalizedTime * info.length;
            if (elapsed < (attack ? AttackCommit : CastCommit)) return false;
            string loco = speed01 >= 1.4f ? "Run" : "Walk";
            if (_motion != null) _motion.CrossFadeLocomotion(loco, 0.1f); else _animator.CrossFadeInFixedTime(loco, 0.1f, 0);
            return true;
        }

        // Dodge start (input or tests): dash impulse + dust kick. Returns false while on cooldown.
        public bool TryStartDodge(Vector3 dir)
        {
            if (_dodgeTimer > 0f || _dodgeCooldown > 0f || (_body != null && _body.IsDead)) return false;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            _dodgeLen = Mathf.Max(0.05f, MP.DodgeSeconds);
            _dodgeTimer = _dodgeLen; _dodgeDir = dir.normalized;
            Dodges++;
            FoxCharmDodge();   // PlayerController.FoxCharm
            _dodgeCooldown = _dodgeLen + Mathf.Max(0f, MP.DodgeCooldown);
            _animator?.SetTrigger("Dodge");
            if (_body != null) _body.Evade(MP.DodgeEvadeSeconds);
            EmitDust(4);
            Sfx.PlayDodge();
            return true;
        }

        // Victory celebration (boss kill / quest complete): Tripo preset clip wired in HeroineClips.
        public void PlayVictory()
        {
            if (_body != null && _body.IsDead) return;
            _animator?.SetTrigger("Victory");
        }

        // Step-in speed on a swing: full at the start, fading linearly to 0 over `seconds`.
        public static float LungeSpeedAt(float timeLeft, float speed, float seconds) => timeLeft > 0f ? speed * Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, seconds)) : 0f;

        // Heavier gravity only while falling through the air (rising and standing keep plain gravity).
        public static float FallGravityScale(float vy, bool grounded, float scale) => (vy < 0f && !grounded) ? Mathf.Max(1f, scale) : 1f;

        // Landing impact feeds the squash spring in LeanBody (also called by tests).
        public void ApplyLandingSquash(float strength)
        {
            _squashVel += MP.SquashKick * Mathf.Clamp01(strength); // positive q squashes Y down in LeanBody
        }

        // Tip forward with speed and bank into turns, like a body with weight.
        // Also: dodge dive pitch+hop arc, and landing squash spring on the visual.
        void LeanBody(float moveSpeed)
        {
            if (_visual == null || Time.deltaTime <= 0f) return;
            var P = MP;
            float yaw = transform.eulerAngles.y;
            float rawTurn = Mathf.DeltaAngle(_lastYaw, yaw) / Time.deltaTime;
            _lastYaw = yaw;
            TurnRate = FilterTurnRate(P, TurnRate, rawTurn, Time.deltaTime);
            Vector3 flat = _moveVel; flat.y = 0f;
            float speed01 = Mathf.Clamp(flat.magnitude / Mathf.Max(0.1f, moveSpeed), 0f, 1.6f);
            float smooth = 1f - Mathf.Exp(-Mathf.Max(0.1f, P.BodyLeanSmoothing) * Time.deltaTime);
            _lean = Mathf.Lerp(_lean, speed01 * P.BodyLeanPerSpeed, smooth);
            _roll = Mathf.Lerp(_roll, BankFor(P, TurnRate, speed01) + WallRunRoll(), smooth);   // + lean into the wall while wall running

            float dodgePitch = 0f, hopY = 0f;
            if (_dodgeTimer > 0f)
            {
                float arc = Mathf.Sin(Mathf.Clamp01(DodgeProgress) * Mathf.PI);
                dodgePitch = arc * MP.DodgePitchDeg;
                hopY = arc * MP.DodgeHop;
            }
            DodgePitchAmount = dodgePitch;

            // landing squash spring (stiff, lightly damped -> quick settle with a hint of overshoot)
            _squashVel += (-P.SquashStiffness * _squash - P.SquashDamping * _squashVel) * Time.deltaTime;
            _squash = Mathf.Clamp(_squash + _squashVel * Time.deltaTime, -0.35f, 1f);

            WhirlSpinPose(out float spinYaw, out float spinLean);   // PlayerController.WhirlSpin: the whirlwind turns her body round
            _visual.localRotation = _visualRest * Quaternion.Euler(_lean + dodgePitch - spinLean, spinYaw, _roll);
            _visual.localPosition = _visualRestPos + new Vector3(0f, hopY, 0f);
            float q = _squash;
            _visual.localScale = new Vector3(
                _visualRestScale.x * (1f + P.SquashWiden * q),
                _visualRestScale.y * (1f - P.SquashFlatten * q),
                _visualRestScale.z * (1f + P.SquashWiden * q));
        }

        // Turn rate the bank reads: snaps (above the cap) are clipped, then smoothed (also used by the self-test).
        public float TurnRate { get; private set; }
        public float BankRoll => _roll;
        public static float FilterTurnRate(Morion.Data.HeroineMotionProfile P, float current, float rawDegS, float dt)
        {
            float cap = Mathf.Max(1f, P.BankTurnRateCap);
            float r = Mathf.Clamp(rawDegS, -cap, cap);
            return Mathf.Lerp(current, r, 1f - Mathf.Exp(-Mathf.Max(0.1f, P.BankTurnRateSmoothing) * dt));
        }
        public static float BankFor(Morion.Data.HeroineMotionProfile P, float turnDegS, float speed01) =>
            Mathf.Clamp(-turnDegS * P.BankPerDegS, -P.BankMaxDeg, P.BankMaxDeg) * speed01;

        // A potion was drunk: (who, red?, HP or MP restored). RestoreFx draws the sparkle, ring and number.
        public static event System.Action<PlayerController, bool, float> PotionUsed;

        // Red potion (R): heal 40% MaxHP. Blue potion (F): restore 40% MaxMP. Refused at full / when empty.
        public bool UsePotion(bool red)
        {
            if (State == null || _body == null || _body.IsDead) return false;
            var stats = State.ComputeStats();
            var loop = GetComponent<GameLoop>();
            float restored;
            if (red)
            {
                if (State.RedPotions <= 0) { loop?.Log("빨간 포션이 없어요"); PotionRefusedNow(true, true); return false; }
                if (_body.HP >= stats.MaxHP) { loop?.Log("체력이 가득 찼어요"); PotionRefusedNow(true, false); return false; }
                State.RedPotions--;
                float hp0 = _body.HP;
                _body.Heal(stats.MaxHP * 0.4f);
                State.CurrentHP = _body.HP;
                restored = _body.HP - hp0;
            }
            else
            {
                if (State.BluePotions <= 0) { loop?.Log("파란 포션이 없어요"); PotionRefusedNow(false, true); return false; }
                if (State.CurrentMP >= stats.MaxMP) { loop?.Log("마나가 가득 찼어요"); PotionRefusedNow(false, false); return false; }
                State.BluePotions--;
                float mp0 = State.CurrentMP;
                State.CurrentMP = Mathf.Min(stats.MaxMP, State.CurrentMP + stats.MaxMP * 0.4f);
                restored = State.CurrentMP - mp0;
            }
            Sfx.PlayPotion();
            try { PotionUsed?.Invoke(this, red, restored); }
            catch (System.Exception e) { Debug.LogException(e); }
            try { MonsterAI.PotionWhiff(transform.position); }   // MMOTION_POTIONSNIFF: creatures close by catch the smell
            catch (System.Exception e) { Debug.LogException(e); }
            return true;
        }

        // Dodge kicks, landings and step puffs at her feet; the ground decides what flies (PlayerController.Dust.cs).
        public void EmitDust(int count)
        {
            DustPuffs += count;
            KickGround(count);
        }

        // Death flow: fall-down anim (IsDead) -> respawn at spawn point, full HP/MP, 10% gold lost.
        void DoRespawn()
        {
            _respawnTimer = -1f;
            if (_cc != null) _cc.enabled = false;
            transform.SetPositionAndRotation(_spawnPos, _spawnRot);
            if (_cc != null) _cc.enabled = true;
            _vy = 0f; _dodgeTimer = 0f;
            _moveVel = _moveAccel = Vector3.zero; _lungeTimer = 0f; _aimTurn = 0f;
            _jump.Reset(); _jumpFromKey = false;
            if (_follow == null) _follow = FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
            if (_follow != null) _follow.Snap();   // a real warp: cut the camera there instead of sweeping
            var stats = State.ComputeStats();
            _body.Init(stats.MaxHP, stats.Defense);
            State.CurrentHP = _body.HP;
            State.CurrentMP = stats.MaxMP;
            int lost = State.Gold / 10;
            State.Gold -= lost;
            _animator?.SetBool("IsDead", false);
            GetComponent<GameLoop>()?.Log($"쓰러졌어요... 마을에서 다시 일어났어요 (골드 -{lost}G)");
            FindAnyObjectByType<HudController>()?.Refresh(this);
            try { Respawned?.Invoke(this); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        void DoAttack(Morion.Core.StatBlock stats)
        {
            int swing = _comboStep;
            Sfx.PlaySwing(swing);
            if (_animator != null)
            {
                // play the swing immediately (triggers queued behind the previous action and fired late)
                _animator.ResetTrigger("Attack"); _animator.ResetTrigger("Attack2");
                _animator.CrossFadeInFixedTime(swing == 1 ? "Attack2" : "Slash", 0.04f, 0, 0f);
            }
            _attackCd = AttackInterval / Mathf.Max(0.5f, stats.AttackSpeed);
            _comboStep = (_comboStep + 1) % 3;
            _comboWindow = Mathf.Max(0.1f, MP.ComboWindowSeconds);
            _swingT = 0f;
            float mult = 1f + _comboStep * 0.25f;
            bool crit = Random.value < stats.CritChance;
            float raw = stats.Attack * mult * (crit ? 1.8f : 1f) * (State.CurrentJob?.BasicAttackMultiplier ?? 1f);
            RunStrikeCheck(swing, stats.MoveSpeed, ref raw);   // PlayerController.RunStrike
            AimAtNearest(MP.AimRange);
            _lungeTimer = Mathf.Max(0.01f, _lungeSecs > 0f ? _lungeSecs : MP.LungeSeconds);
            Swung?.Invoke(swing);
            StartCoroutine(Strike(swing, raw, crit));
        }

        // Turn toward the living monster the swing is meant for, so swings connect the way the player means them
        // to: the nearest, with the ones in the direction she pushes (or faces) preferred (AimCost). TargetRing
        // shows the same pick. The turn is a quick steer (AimTurnRate), not a one-frame snap.
        void AimAtNearest(float range)
        {
            var P = MP;
            Combatant best = null;
            float bestCost = float.MaxValue;
            foreach (var hit in Physics.OverlapSphere(transform.position, range))
            {
                var c = hit.GetComponent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                if (d.magnitude > range) continue;
                float cost = AimCost(AimFacing, d, P.AimFacingWeight);
                if (cost < bestCost) { best = c; bestCost = cost; }
            }
            if (best == null) return;
            Vector3 to = best.transform.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            AimTarget = best;
            if (P.AimTurnRate <= 0f) transform.rotation = Quaternion.LookRotation(to);
            else { _aimRot = Quaternion.LookRotation(to); _aimTurn = Mathf.Max(0.02f, P.AimTurnSeconds); }
            if (to.magnitude < P.AimInReach) _lungeTimer = 0f; // already in reach: no step into the target
        }

        Quaternion _aimRot = Quaternion.identity;
        float _aimTurn;
        // Direction she is pushing (camera-relative input), or the way she faces when nothing is held.
        public Vector3 AimFacing { get; private set; } = Vector3.forward;
        public Combatant AimTarget { get; private set; }
        public bool AimTurning => _aimTurn > 0f;
        public float AimFacingWeight => MP.AimFacingWeight;

        // How "far" a creature at offset `to` counts for aiming: its distance, stretched by how far it is from
        // the facing direction (x1 straight ahead, x(1+weight) straight behind). Shared with TargetRing.
        public static float AimCost(Vector3 facing, Vector3 to, float weight)
        {
            to.y = 0f; facing.y = 0f;
            float dist = to.magnitude;
            if (dist < 1e-4f || facing.sqrMagnitude < 1e-6f || weight <= 0f) return dist;
            float cos = Vector3.Dot(facing.normalized, to / dist);
            return dist * (1f + weight * (1f - cos) * 0.5f);
        }

        // The hit lands a beat after the click, when the blade is actually in front.
        System.Collections.IEnumerator Strike(int swing, float raw, bool crit)
        {
            yield return new WaitForSeconds(StrikeDelay);
            if (_body != null && _body.IsDead) yield break;
            CombatFx.Slash(transform, swing);
            StrikeShape(MP, swing, out float reach, out float radius, out float knock);
            WeaponReach(ref reach, ref radius);   // PlayerController.WeaponReach: the hit follows the weapon's arc
            RunStrikeLand(swing, transform.position + transform.forward * reach, ref knock);   // PlayerController.RunStrike
            MoonlightRaw(ref raw);   // PlayerController.Moonlight: a moon blade bites harder at night
            AfterglowRaw(ref raw);   // PlayerController.Afterglow: after her ultimate the dawn light on her blade bites harder
            TemperRaw(ref raw);      // PlayerController.IronTemper: an iron blade heated by blow after blow bites harder
            NoviceRaw(ref raw);      // PlayerController.NoviceLuck: the wooden sword's beginner's luck every few blows
            Combatant.FinisherBlow = swing == 2;   // Combatant.Execute: the finisher can finish off a nearly beaten creature
            try { HitSphere(transform.position + transform.forward * reach, radius, raw, crit ? "CRIT " : "", knock); }
            finally { Combatant.FinisherBlow = false; }
            if (swing == 2) FinisherEcho(transform.position + transform.forward * reach, raw, crit);   // PlayerController.Echo: some weapons strike again
            if (swing == 2) MoonCrescent(transform.position + transform.forward * reach, radius, raw, crit);   // PlayerController.MoonCrescent: a moon blade's finisher sends a crescent at night
            if (swing == 2) GrassField.Wave(transform.position + transform.forward * (reach * 0.5f), Morion.UiSkin.Look.GrassWaveBend);
            GrassField.Clip(transform.position + transform.forward * reach, swing, transform);
            Wading.StrikeSplash(transform.position + transform.forward * reach, swing, transform.position.y);
        }

        // Where a swing's blade bites: reach ahead of her, radius, knockback; the finisher (3rd swing) hits wider and harder.
        public static void StrikeShape(Morion.Data.HeroineMotionProfile P, int swing, out float reach, out float radius, out float knockback)
        {
            bool finisher = swing == 2;
            reach = Mathf.Max(0f, P.StrikeReach);
            radius = Mathf.Max(0.1f, finisher ? P.FinisherStrikeRadius : P.StrikeRadius);
            knockback = Mathf.Max(0f, finisher ? P.FinisherKnockback : P.StrikeKnockback);
        }

        void DoSkill(Morion.Core.StatBlock stats)
        {
            State.CurrentMP -= 10f; _skillCd = 6f; _swingT = 0f;
            HitSphere(transform.position, 3.5f, stats.Attack * 2.2f * (State.CurrentJob?.MeleeDamageMultiplier ?? 1f), "SKILL ");
            GrassField.Wave(transform.position, Morion.UiSkin.Look.GrassWaveSkillBend);
            GrassField.Clip(transform.position, -1, transform);
            GetComponent<GameLoop>()?.Log("스킬: 별빛 회오리!");
        }

        partial void BladeHit(Combatant c, float dealt);   // PlayerController.FrostEdge
        partial void EmberHit(Combatant c, float dealt);   // PlayerController.EmberEdge
        partial void MoonlightRaw(ref float raw);   // PlayerController.Moonlight
        partial void AfterglowRaw(ref float raw);   // PlayerController.Afterglow
        partial void TemperRaw(ref float raw);      // PlayerController.IronTemper
        partial void TemperHit(Combatant c, float dealt);   // PlayerController.IronTemper
        partial void NoviceRaw(ref float raw);      // PlayerController.NoviceLuck
        partial void NoviceHit(Combatant c, float dealt);   // PlayerController.NoviceLuck
        partial void BladeLanded(Combatant c, float dealt);   // PlayerController.ChargeLaunch
        partial void StepParry(float dt, bool pressed);   // PlayerController.Parry
        partial void ExtraVelocity(ref Vector3 velocity);   // PlayerController.ParrySkid
        partial void FoxStride(ref Vector3 velocity);   // PlayerController.FoxCharm
        partial void Wayfarer(ref Vector3 velocity, bool moving);   // PlayerController.Wayfarer
        partial void FoxCharmDodge();                    // PlayerController.FoxCharm
        partial void MoonCrescent(Vector3 strikeAt, float strikeRadius, float raw, bool crit);   // PlayerController.MoonCrescent
        partial void StepLeafCirclet(float dt, bool moving, Morion.Core.StatBlock stats);   // PlayerController.LeafCirclet
        partial void StepCharge(float dt, bool held, Morion.Core.StatBlock stats);   // PlayerController.ChargeSlash

        void HitSphere(Vector3 center, float radius, float raw, string prefix, float knockback = 7f)
        {
            foreach (var hit in Physics.OverlapSphere(center, radius))
            {
                var c = hit.GetComponent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead) continue;
                if (c.TryEvade()) continue;   // a creature hopping aside (MonsterAI.Sidestep) slips the blade
                float dealt = c.TakeDamage(raw, hit.transform.position - transform.position, knockback, prefix.StartsWith("CRIT"));
                BladeHit(c, dealt);   // PlayerController.FrostEdge: a frosted blade chills
                EmberHit(c, dealt);   // PlayerController.EmberEdge: an ember blade sets it alight
                BladeLanded(c, dealt);   // PlayerController.ChargeLaunch: the charged slash pops creatures into the air
                TemperHit(c, dealt);     // PlayerController.IronTemper: a landed swing heats the iron blade
                NoviceHit(c, dealt);     // PlayerController.NoviceLuck: a landed swing counts toward the wooden sword's luck
                GetComponent<GameLoop>()?.SpawnDamageNumber(hit.transform.position + Vector3.up * 1.6f, prefix + Mathf.RoundToInt(dealt).ToString());
            }
        }

        public void ApplyEquipTint()
        {
            var weapon = State?.EquippedWeapon;
            if (weapon?.Data != null && WeaponRenderer != null) WeaponRenderer.material.color = weapon.Data.Tint;
            // Cape follows body armor when worn, otherwise the weapon color.
            var torso = State?.GetEquipped(ItemSlot.Torso) ?? weapon;
            if (torso?.Data != null && CapeRenderer != null) CapeRenderer.material.color = torso.Data.Tint;
            GetComponent<EquipPartTint>()?.Apply(State);
            ApplyJobVisual();
            // worn gear shows on her: circlet, hip charm, tinted sword/shield, equip sparkle (EquipLook.cs)
            var look = GetComponent<EquipLook>();
            if (look == null) look = gameObject.AddComponent<EquipLook>();
            look.Apply(State);
        }

        // Equipment-driven props: HD sword shows for a swordfighter holding a weapon, HD shield only when a shield is equipped.
        public void ApplyJobVisual()
        {
            if (State == null) return;
            bool isSword = State.CurrentJob?.Id == JobDefinitions.SwordfighterId;
            bool hasWeapon = State.EquippedWeapon?.Data != null;
            bool hasShield = State.GetEquipped(ItemSlot.Shield)?.Data != null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "EquipSwordHD") t.gameObject.SetActive(isSword && hasWeapon);
                else if (t.name == "EquipShieldHD") t.gameObject.SetActive(hasShield);
            }
        }
    }
}
