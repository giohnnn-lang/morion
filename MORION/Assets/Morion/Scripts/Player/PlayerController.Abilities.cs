using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    // R1 movement abilities: Double Jump (midair jump + cyan wind ring), Surge Dash (midair/ground burst),
    // and Wall Run (run along vertical walls while holding jump, press jump again to kick off).
    public partial class PlayerController
    {
        int _airJumpsUsed;
        bool _airDashUsed;
        float _airDashTimer;
        float _airDashCd;
        Vector3 _airDashDir;

        float _wallRunTime;
        float _wallReattachCd;
        float _wallSparkTimer;
        Vector3 _wallNormal;
        Vector3 _wallTangent;
        Vector3 _wallKickVel;
        float _wallKickTimer;
        int _wallSide; // -1 left wall, +1 right wall, 0 none

        public bool IsAirDashing => _airDashTimer > 0f;
        public bool IsWallRunning { get; private set; }
        public int DoubleJumps { get; private set; }
        public int AirDashes { get; private set; }
        public int WallRuns { get; private set; }
        public int WallKicks { get; private set; }
        public int DoubleJumpRingsSpawned { get; private set; }
        // Held-jump override for tests / scripted moves (the keyboard path reads LeftAlt).
        public bool VirtualJumpHeld;

        // Body roll toward the wall while running on it (feeds LeanBody's bank; + rolls left, so a wall on the
        // right (+1) leans her right).
        float WallRunRoll() => IsWallRunning ? -_wallSide * MP.WallRunTiltDeg : 0f;
        public float WallRunRollTarget => WallRunRoll();

        // ---- pure rules (unit-tested independently of scene state) ----
        public static bool CanDoubleJump(bool unlocked, bool grounded, int airJumpsUsed, int limit)
            => unlocked && !grounded && airJumpsUsed < Mathf.Max(0, limit);

        public static bool CanAirDash(bool unlocked, bool grounded, bool usedInAir, float cooldownLeft)
            => unlocked && !grounded && !usedInAir && cooldownLeft <= 0f;

        public static bool ValidWallNormal(Vector3 normal, float maxNormalY)
            => normal.sqrMagnitude > 0.5f && Mathf.Abs(normal.y) <= Mathf.Clamp01(maxNormalY);

        public static Vector3 ComputeWallTangent(Vector3 wallNormal, Vector3 desiredMove)
        {
            Vector3 t = Vector3.Cross(wallNormal, Vector3.up);
            t.y = 0f;
            if (t.sqrMagnitude < 1e-4f) return Vector3.forward;
            t.Normalize();
            Vector3 flatMove = new Vector3(desiredMove.x, 0f, desiredMove.z);
            if (flatMove.sqrMagnitude > 1e-4f && Vector3.Dot(t, flatMove) < 0f) t = -t;
            return t;
        }

        public static Vector3 ComputeWallKickVelocity(Vector3 wallNormal, float kickOut, float kickUp)
        {
            Vector3 flatN = new Vector3(wallNormal.x, 0f, wallNormal.z);
            if (flatN.sqrMagnitude > 1e-4f) flatN.Normalize();
            return flatN * Mathf.Max(0f, kickOut) + Vector3.up * Mathf.Max(0f, kickUp);
        }

        // ---- public triggers (input + tests) ----
        public bool TryDoubleJump()
        {
            if (State == null || _cc == null || (_body != null && _body.IsDead)) return false;
            if (IsWallRunning) return TryWallKick();
            if (!CanDoubleJump(State.HasAbility(MovementAbility.DoubleJump), _cc.isGrounded, _airJumpsUsed, MP.DoubleJumpAirLimit))
                return false;
            _airJumpsUsed++;
            DoubleJumps++;
            _vy = MP.DoubleJumpSpeed;
            _jumpFromKey = false;
            _squashVel -= Mathf.Max(0f, MP.JumpTakeoffStretch) * 1.15f;
            _animator?.SetTrigger("Jump");
            Sfx.PlayLand(0.45f);
            SpawnDoubleJumpRing(transform.position + Vector3.up * 0.08f);
            return true;
        }

        public bool TryAirDash(Vector3 dir)
        {
            if (State == null || _cc == null || (_body != null && _body.IsDead)) return false;
            if (!CanAirDash(State.HasAbility(MovementAbility.Dash), _cc.isGrounded, _airDashUsed, _airDashCd))
                return false;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            _airDashDir = dir.normalized;
            _airDashUsed = true;
            _airDashTimer = Mathf.Max(0.05f, MP.AirDashSeconds);
            _airDashCd = _airDashTimer + Mathf.Max(0f, MP.AirDashCooldown);
            AirDashes++;
            _vy = 0f;
            StopWallRun(false);
            _animator?.SetTrigger("Dodge");
            if (_body != null) _body.Evade(MP.AirDashEvadeSeconds);
            SpawnDashBurst(transform.position + Vector3.up * 0.55f, _airDashDir);
            return true;
        }

        public bool TryWallKick()
        {
            if (!IsWallRunning || State == null || !State.HasAbility(MovementAbility.WallRun)) return false;
            Vector3 kick = ComputeWallKickVelocity(_wallNormal, MP.WallRunKickOut, MP.WallRunKickUp);
            _wallKickVel = new Vector3(kick.x, 0f, kick.z);
            _wallKickTimer = 0.24f;
            _vy = kick.y;
            WallKicks++;
            _squashVel -= Mathf.Max(0f, MP.JumpTakeoffStretch);
            _animator?.SetTrigger("Jump");
            SpawnDashBurst(transform.position + Vector3.up * 0.45f, _wallNormal);
            StopWallRun(true);
            return true;
        }

        // ---- hooks called by PlayerController.Update ----
        partial void OnAbilitiesGroundedReset()
        {
            _airJumpsUsed = 0;
            _airDashUsed = false;
            _wallRunTime = 0f;
            if (IsWallRunning) StopWallRun(false);
        }

        partial void OnAbilityJumpPressed(bool jumpedGround)
        {
            if (jumpedGround) return;
            if (IsWallRunning) { TryWallKick(); return; }
            TryDoubleJump();
        }

        partial void OnAbilityDodgePressed(Vector3 dir, bool menu)
        {
            if (menu || _cc == null || _cc.isGrounded) return;
            TryAirDash(dir);
        }

        partial void StepAbilitiesVelocity(float dt, bool menu, Vector3 moveDir, bool hasInput, ref Vector3 velocity, ref float gravityScale)
        {
            _airDashCd -= dt;
            _wallReattachCd -= dt;

            if (_airDashTimer > 0f)
            {
                _airDashTimer -= dt;
                velocity = _airDashDir * MP.AirDashSpeed;
                _vy = 0f;
                gravityScale = 0f;
                return;
            }

            if (_wallKickTimer > 0f)
            {
                _wallKickTimer -= dt;
                float k = Mathf.Clamp01(_wallKickTimer / 0.24f);
                velocity += _wallKickVel * k;
            }

            bool holdingJump = !menu && (Input.GetKey(KeyCode.LeftAlt) || VirtualJumpHeld);
            StepWallRun(dt, holdingJump, moveDir, hasInput, ref velocity, ref gravityScale);
        }

        void StepWallRun(float dt, bool holdingJump, Vector3 moveDir, bool hasInput, ref Vector3 velocity, ref float gravityScale)
        {
            bool canRun = State != null && State.HasAbility(MovementAbility.WallRun)
                          && _cc != null && !_cc.isGrounded && holdingJump && hasInput
                          && _wallReattachCd <= 0f && _wallRunTime < MP.WallRunMaxSeconds;
            if (!canRun) { if (IsWallRunning) StopWallRun(false); return; }

            if (ProbeWall(moveDir, out var normal, out int side))
            {
                if (!IsWallRunning) { IsWallRunning = true; WallRuns++; _vy = Mathf.Max(_vy, 0.5f); }
                _wallNormal = normal;
                _wallSide = side;
                _wallTangent = ComputeWallTangent(normal, moveDir);
                _wallRunTime += dt;
                velocity = _wallTangent * MP.WallRunSpeed;
                gravityScale = MP.WallRunGravityScale;
                _wallSparkTimer -= dt;
                if (_wallSparkTimer <= 0f)
                {
                    _wallSparkTimer = 0.08f;
                    var hf = HitFeedback.Instance;
                    if (hf != null) hf.Burst(transform.position + Vector3.up * 0.35f - _wallNormal * 0.25f, 3, new Color(1f, 0.78f, 0.36f));
                }
            }
            else if (IsWallRunning)
            {
                StopWallRun(false);
            }
        }

        void StopWallRun(bool withCooldown)
        {
            IsWallRunning = false;
            _wallSide = 0;
            if (withCooldown) _wallReattachCd = 0.22f;
        }

        internal bool ProbeWall(Vector3 moveDir, out Vector3 normal, out int side)
        {
            normal = Vector3.zero;
            side = 0;
            Vector3 fwd = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 origin = transform.position + Vector3.up * 0.75f;
            float dist = Mathf.Max(0.35f, MP.WallRunProbeDist);

            if (CastWallRay(origin, right, dist, out normal)) { side = 1; return true; }
            if (CastWallRay(origin, -right, dist, out normal)) { side = -1; return true; }
            return false;
        }

        bool CastWallRay(Vector3 origin, Vector3 dir, float dist, out Vector3 normal)
        {
            normal = Vector3.zero;
            if (!Physics.Raycast(origin, dir, out var hit, dist, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) return false;
            if (hit.collider.GetComponentInParent<Combatant>() != null) return false;
            if (!ValidWallNormal(hit.normal, MP.WallRunMinNormalY)) return false;
            normal = hit.normal;
            return true;
        }

        // ---- VFX helpers (cyan double-jump wind ring + dash burst) ----
        void SpawnDoubleJumpRing(Vector3 pos)
        {
            DoubleJumpRingsSpawned++;
            var go = new GameObject("DoubleJumpRing");
            go.transform.position = pos;
            var fx = go.AddComponent<AbilityWindRingFx>();
            fx.Init(MP.DoubleJumpRingRadius, MP.DoubleJumpRingSeconds, MP.DoubleJumpRingColor);
            // a second, smaller and brighter ring a little higher reads as a gust pushing her up
            var inner = new GameObject("DoubleJumpRingInner");
            inner.transform.position = pos + Vector3.up * 0.12f;
            var c2 = Color.Lerp(MP.DoubleJumpRingColor, Color.white, 0.45f);
            inner.AddComponent<AbilityWindRingFx>().Init(MP.DoubleJumpRingRadius * 0.62f, MP.DoubleJumpRingSeconds * 0.85f, c2);
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(pos, 8, MP.DoubleJumpRingColor);
        }

        void SpawnDashBurst(Vector3 pos, Vector3 dir)
        {
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(pos - dir * 0.25f, 10, MP.DoubleJumpRingColor);
        }

        // Self-test helper: clear every leftover dash / kick / jump motion and the dash i-frames so a test
        // that teleports her home leaves no momentum or evasion behind for the tests that follow.
        internal void ResetAbilityMotionForTest()
        {
            _airDashTimer = 0f; _airDashCd = 0f; _airDashUsed = false;
            _wallKickTimer = 0f; _wallKickVel = Vector3.zero;
            _airJumpsUsed = 0; _wallRunTime = 0f; _wallReattachCd = 0f;
            StopWallRun(false);
            VirtualJumpHeld = false;
            _vy = 0f;
            if (_body != null) _body.EndEvade();
        }

        // Self-test helper: simulate wall-run active state for WallKick verification.
        internal void ForceWallRunForTest(Vector3 wallNormal)
        {
            IsWallRunning = true;
            _wallNormal = wallNormal.normalized;
            _wallSide = 1;
            _wallRunTime = 0f;
        }
    }

    // Expanding glowing cyan wind ring spawned beneath the heroine on Double Jump.
    public sealed class AbilityWindRingFx : MonoBehaviour
    {
        float _radius = 0.95f, _duration = 0.32f, _age;
        Color _color = new Color(0.42f, 0.92f, 0.96f, 0.85f);
        LineRenderer _lr;
        Material _mat;
        const int Segments = 28;

        public void Init(float radius, float duration, Color color)
        {
            _radius = Mathf.Max(0.2f, radius);
            _duration = Mathf.Max(0.08f, duration);
            _color = color;
            _lr = gameObject.AddComponent<LineRenderer>();
            _lr.useWorldSpace = false;
            _lr.loop = true;
            _lr.positionCount = Segments;
            _lr.startWidth = 0.14f;
            _lr.endWidth = 0.14f;
            _lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lr.receiveShadows = false;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            _mat = new Material(sh);
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", color);
            else _mat.color = color;
            _lr.sharedMaterial = _mat;
            UpdateRing(0f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float t = _age / _duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            UpdateRing(t);
        }

        void UpdateRing(float t)
        {
            if (_lr == null) return;
            float ease = 1f - (1f - t) * (1f - t);
            float r = Mathf.Lerp(_radius * 0.35f, _radius * 1.15f, ease);
            float spin = t * 140f * Mathf.Deg2Rad;
            for (int i = 0; i < Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f + spin;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r));
            }
            float alpha = (1f - t) * _color.a;
            float w = Mathf.Lerp(0.16f, 0.02f, t);
            _lr.startWidth = w; _lr.endWidth = w;
            Color c = new Color(_color.r, _color.g, _color.b, alpha);
            _lr.startColor = c; _lr.endColor = c;
        }

        void OnDestroy() { if (_mat != null) Destroy(_mat); }
    }
}
