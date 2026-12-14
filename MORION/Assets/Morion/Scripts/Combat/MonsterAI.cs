using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    public partial class MonsterAI : MonoBehaviour
    {
        public MonsterData Data;
        public Quaternion ModelRotation = Quaternion.identity; // for meshes not authored upright and facing +Z
        public float SlowFactor = 1f;
        public float SlowUntil;
        private Combatant _body;
        private Transform _target;
        private CharacterController _cc;
        private float _attackCd;
        private float _wanderTimer;
        private Vector3 _home;
        private Vector3 _wanderTarget;
        private Vector3 _moveVel;
        private float _staggerUntil;
        private float _attackStart = -1f;
        private bool _attackLanded;
        // Attack timing, poses, stagger and steering: CreatureMotionProfile (per species, .Attack.cs).
        CreatureMotionProfile _motion;
        public CreatureMotionProfile Motion
        {
            get
            {
                if (_motion == null)
                {
                    var mb = GetComponent<MonsterBounce>();
                    _motion = mb != null && mb.Profile != null ? mb.Profile : CreatureMotionProfile.Load(Data != null ? Data.Id : null);
                }
                return _motion;
            }
        }
        float Windup => Mathf.Max(0.01f, Motion.AttackWindup);
        float Pounce => Mathf.Max(0.01f, Motion.AttackPounce);
        float Recover => Mathf.Max(0.01f, Motion.AttackRecover);

        // pose blend: when the action changes, ease from the last pose shown to the new one
        int _poseSrc = -1;
        float _blendT = 1f;
        Vector3 _fromOffset, _fromScale = Vector3.one;
        float _fromTilt;
        public int PoseSource => _poseSrc;
        public bool HasTarget => _target != null;

        // Body pose requested by the current action; MonsterBounce applies it to the visual.
        public Vector3 PoseOffset { get; private set; }
        public Vector3 PoseScale { get; private set; } = Vector3.one;
        public float PoseTilt { get; private set; }

        // The attack telegraph reads these: progress through the wind-up (the readable warning before the
        // pounce) and how far the pounce reaches.
        public bool WindingUp => (_attackStart >= 0f && (_body == null || !_body.IsDead) && Time.time - _attackStart < Windup) || FeintWindingUp;   // MonsterAI.Feint winds up the same
        public float WindupProgress => _attackStart >= 0f && WindingUp ? Mathf.Clamp01((Time.time - _attackStart) / Windup) : FeintWindupProgress;
        public bool Attacking => _attackStart >= 0f || ((ChargeNow != ChargePhase.None && ChargeNow != ChargePhase.Dizzy) || SlamNow == SlamPhase.Crouch || SlamNow == SlamPhase.Air) && (_body == null || !_body.IsDead);   // bite, charge (MonsterAI.Charge) or slam (MonsterAI.Slam)
        public float AttackReach => (Data != null ? Data.AttackRange : 1.5f) + 0.35f;
        // Self-test: start the attack animation without it being able to hurt anyone.
        public void ForceAttackForTest() { _attackCd = Motion.AttackCooldown; _attackStart = Time.time; _attackLanded = true; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero; }
        // Self-test: start a real bite at the current target (it can hurt, or whiff if she is evading).
        public void ForceBiteForTest() { _attackCd = Motion.AttackCooldown; _attackStart = Time.time; _attackLanded = false; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero; }

        // A dodged bite overreaches: the attack runs WhiffExtraSeconds longer with a forward pitch (WhiffPose).
        float _whiff;
        public int Whiffs { get; private set; }
        public int BitesLanded { get; private set; }   // bites that hurt her (the feint test tells its fox's own from others')
        public bool InWhiff => _attackStart >= 0f && _whiff > 0f && Time.time - _attackStart >= Windup + Pounce + Recover;
        // Overreach pose at k = 0..1 through the extra time: eases in and out (sin), so it joins the settle with no pop.
        public static void WhiffPose(CreatureMotionProfile M, float k, out Vector3 offset, out float tilt)
        {
            float a = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            offset = new Vector3(0f, 0f, M.WhiffForward * a);
            tilt = M.WhiffTiltDeg * a;
        }

        void Awake()
        {
            _body = GetComponent<Combatant>();
            _cc = GetComponent<CharacterController>();
            Morion.Core.SkinGround.Fit(_cc);   // root (soles) on the ground, not skinWidth above it
            _home = transform.position;
            _homeRot = transform.rotation;
            _baseScale = transform.localScale;
            _wanderTarget = _home;
            if (_body != null)
            {
                _body.OnDied += HandleDeath;
                _body.OnDamaged += HandleHurt;
            }
        }

        void HandleHurt(Combatant c, float dmg, bool crit)
        {
            if (dmg <= 0f) return;
            Provoke();
            CallPack();
            bool heavy = Data != null && Data.XPReward >= 100; // the boss shrugs hits off
            if (heavy) return;
            _staggerUntil = Time.time + (crit ? Motion.StaggerCritSeconds : Motion.StaggerSeconds);
            _attackStart = -1f;
        }

        // Provoked: after a hit it chases her past its sight range for a while (CreatureMotionProfile.Provoke).
        float _provokedUntil = -1f;
        public bool Provoked => Time.time < _provokedUntil;
        public int Provokes { get; private set; }
        public void Provoke()
        {
            float s = Motion != null ? Motion.ProvokeSeconds : 0f;
            if (s <= 0f) return;
            _provokedUntil = Mathf.Max(_provokedUntil, Time.time + s);
            Provokes++;
        }
        public void EndProvokeForTest() { _provokedUntil = -1f; _packCallAt = -1f; }

        // Pack call: a creature that is hit rouses packmates of its own species nearby; each joins a moment later
        // (the farther, the later), so they don't all turn at once. Packmates never pass the call on.
        static readonly List<MonsterAI> Live = new List<MonsterAI>();
        float _packCallAt = -1f;
        public int CalledByPack { get; private set; }
        public bool PackCallPending => _packCallAt >= 0f;
        void OnEnable() { if (!Live.Contains(this)) Live.Add(this); }
        void OnDisable() { Live.Remove(this); }

        void CallPack()
        {
            var M = Motion;
            if (M == null || Data == null || M.ProvokeSeconds <= 0f || M.ProvokeAllyRadius <= 0f) return;
            float r = M.ProvokeAllyRadius;
            foreach (var m in Live)
            {
                if (m == null || m == this || m.Data == null || m.Data.Id != Data.Id || m.Vanished) continue;
                if (m._body == null || m._body.IsDead) continue;
                Vector3 d = m.transform.position - transform.position; d.y = 0f;
                float dist = d.magnitude;
                if (dist > r) continue;
                float at = Time.time + PackDelay(dist, r, M.ProvokeAllyDelay);
                m._packCallAt = m._packCallAt < 0f ? at : Mathf.Min(m._packCallAt, at);
            }
        }

        // Packmates right next to it join at once; one at the edge of the radius after `maxDelay`.
        public static float PackDelay(float dist, float radius, float maxDelay)
            => radius <= 0f ? 0f : Mathf.Clamp01(dist / radius) * Mathf.Max(0f, maxDelay);

        void TickPackCall()
        {
            if (_packCallAt < 0f || Time.time < _packCallAt) return;
            _packCallAt = -1f;
            Provoke();
            CalledByPack++;
        }

        // How far it will chase: its sight, stretched while provoked.
        public static float ChaseRange(float sight, bool provoked, float provokeMul)
            => provoked ? sight * Mathf.Max(1f, provokeMul) : sight;

        void ResetPose() { SetPose(0, Vector3.zero, Vector3.one, 0f); }
        // one-off reset (death, respawn): no blend, since nothing calls SetPose again to finish it
        void SnapPose() { _poseSrc = 0; _blendT = 1f; PoseOffset = Vector3.zero; PoseScale = Vector3.one; PoseTilt = 0f; }

        // Every pose goes through here. src: 0 idle/move, 1 attack, 2 stagger, 3 notice (MonsterAI.Notice), 4 give up (MonsterAI.GiveUp), 5 packmate fell (MonsterAI.Fallen), 6 watching a butterfly (MonsterAI.WatchFly), 7 drinking at a pond (MonsterAI.Drink), 8 charging (MonsterAI.Charge), 9 boss slam (MonsterAI.Slam), 10 fleeing (MonsterAI.Flee), 11 sidestep hop (MonsterAI.Sidestep), 12 boss roar (MonsterAI.Enrage), 13 lying in wait / springing (MonsterAI.Ambush), 14 jelly barrage (MonsterAI.Globs), 15 spore puff (MonsterAI.SporeCloud), 16 flanking (MonsterAI.Flank), 17 feint (MonsterAI.Feint), 18 launched (MonsterAI.Launch), 19 cowering before her ultimate (MonsterAI.Dread), 20 panicking on fire (MonsterAI.BurnPanic), 21 knocked flat by her ultimate (MonsterAI.Knockdown), 22 groggy after a boss break (MonsterAI.Break), 23 mushroom ducking under its cap (MonsterAI.ShroomDuck), 24 bracing before her charged slash (MonsterAI.ChargeWary), 25 dazzled by her holy light (MonsterAI.HolyDazzle), 26 pinned by her arrows (MonsterAI.VolleyPin).
        // A change of source starts a short blend from what was on screen, so a hit mid-crouch or the end of an
        // attack no longer jumps.
        void SetPose(int src, Vector3 offset, Vector3 scale, float tilt)
        {
            float blend = Motion.PoseBlendSeconds;
            if (src != _poseSrc)
            {
                if (_poseSrc >= 0 && blend > 0f) { _fromOffset = PoseOffset; _fromScale = PoseScale; _fromTilt = PoseTilt; _blendT = 0f; }
                else _blendT = 1f;
                _poseSrc = src;
            }
            if (_blendT < 1f && blend > 0f)
            {
                _blendT = Mathf.Min(1f, _blendT + Time.deltaTime / blend);
                float w = _blendT * _blendT * (3f - 2f * _blendT);
                offset = Vector3.Lerp(_fromOffset, offset, w);
                scale = Vector3.Lerp(_fromScale, scale, w);
                tilt = Mathf.Lerp(_fromTilt, tilt, w);
            }
            PoseOffset = offset; PoseScale = scale; PoseTilt = tilt;
        }

        // The attack pose at time t into the attack (also used by the self-test). The crouch releases over the
        // first PounceRelease share of the pounce, so the pose is continuous where the crouch ends.
        public static void AttackPose(CreatureMotionProfile M, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            float wind = Mathf.Max(0.01f, M.AttackWindup), pounce = Mathf.Max(0.01f, M.AttackPounce), rec = Mathf.Max(0.01f, M.AttackRecover);
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            float crouch = 0f, arc = 0f;
            if (t < wind) crouch = EaseOut(Mathf.Clamp01(t / wind));
            else if (t < wind + pounce)
            {
                float k = (t - wind) / pounce;
                arc = Mathf.Sin(k * Mathf.PI);
                crouch = M.PounceRelease > 0f ? 1f - EaseOut(Mathf.Clamp01(k / M.PounceRelease)) : 0f;
            }
            else if (t < wind + pounce + rec)
            {
                float k = (t - wind - pounce) / rec;
                float s = Mathf.Sin(k * Mathf.PI) * M.RecoverWobble;
                scale = new Vector3(1f + s, 1f - s, 1f + s);
                return;
            }
            offset = new Vector3(0f, arc * M.PounceHeight, arc * M.PounceForward - M.CrouchBack * crouch);
            scale = new Vector3(1f + M.CrouchWiden * crouch - M.PounceNarrow * arc,
                                1f - M.CrouchFlatten * crouch + M.PounceStretch * arc,
                                1f + M.CrouchWiden * crouch - M.PounceNarrow * arc);
            tilt = -M.CrouchTiltDeg * crouch + M.PounceTiltDeg * arc;
        }

        partial void StepPounceLand(float t);
        partial void StepParryCue(float t);   // MonsterAI.ParryCue: a glint just before the bite lands
        partial void ContinueCharge(ref bool handled);
        partial void MaybeCharge(float dist, ref bool handled);

        // Crouch back (readable warning, can be dodged), spring forward, settle.
        void RunAttack()
        {
            float t = Time.time - _attackStart;
            var M = Motion;
            StepPounceLand(t);
            StepParryCue(t);
            if (t < Windup + Pounce + Recover)
            {
                AttackPose(M, t, out var po, out var ps, out var pt);
                SetPose(1, po, ps, pt);
            }
            else if (_whiff > 0f && t < Windup + Pounce + Recover + _whiff)
            {
                WhiffPose(M, (t - Windup - Pounce - Recover) / _whiff, out var wo, out var wt);
                SetPose(1, wo, Vector3.one, wt);
            }
            else if (_gloat > 0f && t < Windup + Pounce + Recover + _gloat)
            {
                GloatPose(M, (t - Windup - Pounce - Recover) / _gloat, out var go, out var gs);   // MonsterAI.Gloat
                SetPose(1, go, gs, 0f);
            }
            if (t >= Windup && t < Windup + Pounce)
            {
                float k = (t - Windup) / Pounce;
                if (!_attackLanded && k >= 0.5f)
                {
                    _attackLanded = true;
                    Vector3 gap = _target.position - transform.position; gap.y = 0f;
                    if (gap.magnitude <= Data.AttackRange + 0.35f)
                    {
                        var victim = _target.GetComponent<Combatant>();
                        if (victim != null && victim.TryEvade())   // a dodge in time makes the bite miss, and it overreaches
                        {
                            _whiff = Mathf.Max(0f, M.WhiffExtraSeconds);
                            if (_whiff > 0f) Whiffs++;
                        }
                        else if (victim != null && TryParried(victim)) { }   // MonsterAI.Parry: her raised blade turns the bite aside
                        else if (victim != null)
                        {
                            int sb0 = victim.ShieldBlows, sk0 = victim.ShieldBreaks;
                            float bit = victim.TakeDamage(Data.Attack * AttackMul, HitDirection(transform.position, _target.position), M.AttackKnockback);
                            BarrierRebuff(victim, sb0, sk0);   // MonsterAI.BarrierRebuff: her barrier held, so it is thrown back
                            AffixBite(bit);   // MonsterAI.EliteAffix: a vampiric elite drinks a share back
                            BitesLanded++;
                            StartGloat();   // MonsterAI.Gloat: a couple of pleased hops after the bite
                        }
                    }
                }
            }
            else if (t >= Windup + Pounce + Recover + _whiff + _gloat) { _attackStart = -1f; _whiff = 0f; _gloat = 0f; ResetPose(); }
        }

        private Quaternion _homeRot;
        private Vector3 _baseScale = Vector3.one;
        public bool Vanished { get; private set; }
        public int Respawns { get; private set; }

        // Pop-in after respawn and the death squash share this; Time-scaled so hit stop freezes them too.
        static float EaseOut(float k) => 1f - (1f - k) * (1f - k);

        // Direction a monster's hit pushes its target: from the attacker toward the target (what knockback, the
        // heroine's hurt lean and the camera kick expect). It used to be the other way round, which pulled her
        // toward the monster and tipped her into the blow.
        public static Vector3 HitDirection(Vector3 attacker, Vector3 target)
        {
            Vector3 d = target - attacker; d.y = 0f;
            return d;
        }

        void Start()
        {
            if (_target == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) _target = p.transform;
                if (Data != null) _body.Init(Data.MaxHP, Data.Defense);
            }
            OnSpawned();   // MonsterAI.Elite: may come out as an elite
        }

        partial void OnSpawned();

        public void Bind(Transform target)
        {
            _target = target;
            if (Data != null) _body.Init(Data.MaxHP, Data.Defense);
            OnSpawned();
        }

        void HandleDeath(Combatant c)
        {
            // rewards are handled by GameLoop; here: hop + spin + squash into a puff, then hide (and maybe respawn)
            StopAllCoroutines();
            _attackStart = -1f;
            SlamDropOnDeath();   // MonsterAI.Slam: felled in the air, it drops onto its landing spot first
            SnapPose();
            StartCoroutine(DeathRoutine());
            OnFell();   // MonsterAI.Fallen: the ones close by flinch
            NoteBurnOut();    // MonsterAI.BurnOut: still on fire as it falls? (before the fire notices it fell)
            OnLeaderFell();   // MonsterAI.LeaderFall: an elite's fall shakes the light ones near it
        }

        partial void OnFell();
        partial void OnLeaderFell();
        partial void NoteBurnOut();
        partial void BurnOutLanded(Vector3 land, bool inWater);   // MonsterAI.BurnOut
        partial void BarrierRebuff(Combatant victim, int blowsBefore, int breaksBefore);
        partial void OverkillDeath(bool boss, ref float travel, ref float hop, ref float spin);   // MonsterAI.Overkill
        partial void SlamDropOnDeath();
        partial void NewWanderLeg();                               // MonsterAI.WanderPace
        partial void DrinkLeg();                                   // MonsterAI.Drink
        partial void WanderPaceSpeed(float dist, ref float speed);  // MonsterAI.WanderPace

        // Read-outs for the self-test: how far the last defeat moved this monster and what it emitted.
        public float LastDeathTravel { get; private set; }
        public int LastDeathMotes { get; private set; }
        public int LastDeathDust { get; private set; }

        System.Collections.IEnumerator DeathRoutine()
        {
            var L = Morion.UiSkin.Look;
            Vector3 start = transform.position;
            Quaternion rot0 = transform.rotation;
            float pop = Mathf.Max(0.05f, L.DeathPopSeconds), squash = Mathf.Max(0.05f, L.DeathSquashSeconds);

            // the final blow knocks it away along the hit, stopping short of walls (the boss stays put)
            Vector3 dir = _body != null ? _body.LastHitDirection : Vector3.zero;
            bool boss = Data != null && Data.XPReward >= 100;
            float travel = boss || dir.sqrMagnitude < 0.01f ? 0f : Mathf.Max(0f, L.DeathLaunch);
            float hop = L.DeathHop, spin = L.DeathSpin;
            OverkillDeath(boss, ref travel, ref hop, ref spin);   // MonsterAI.Overkill: a blow far past zero blasts it off
            if (travel > 0f && Physics.SphereCast(start + Vector3.up * 0.4f, 0.25f, dir, out var wall, travel + 0.3f, ~0, QueryTriggerInteraction.Ignore)
                && !wall.collider.transform.IsChildOf(transform))
                travel = Mathf.Max(0f, wall.distance - 0.3f);
            Vector3 land = start + dir * travel;
            LastDeathTravel = travel;

            for (float t = 0f; t < pop; t += Time.deltaTime)
            {
                float k = t / pop;
                transform.position = Vector3.Lerp(start, land, EaseOut(k) * 0.6f) + Vector3.up * Mathf.Sin(k * Mathf.PI * 0.5f) * hop;
                transform.localScale = Vector3.Scale(_baseScale, new Vector3(1f + 0.15f * k, 1f + 0.2f * k, 1f + 0.15f * k));
                transform.rotation = rot0 * Quaternion.Euler(0f, spin * EaseOut(k), -L.DeathTilt * k);
                yield return null;
            }
            Vector3 top = transform.position;
            for (float t = 0f; t < squash; t += Time.deltaTime)
            {
                float k = t / squash;
                Vector3 flat = Vector3.Lerp(top, land, k);
                transform.position = new Vector3(flat.x, Mathf.Lerp(top.y, land.y, k * k), flat.z);
                float w = Mathf.Lerp(1.15f, 1.5f, k), h = Mathf.Lerp(1.2f, L.DeathFlatten, EaseOut(k));
                transform.localScale = Vector3.Scale(_baseScale, new Vector3(w, h, w)) * (1f - 0.5f * k);
                transform.rotation = rot0 * Quaternion.Euler(0f, spin + L.DeathSquashSpin * k, -L.DeathTilt * (1f - k));
                yield return null;
            }
            transform.position = land;
            var tint = Data != null ? Data.DeathPuffColor : Color.white;
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(land + Vector3.up * 0.4f, Mathf.Max(0, L.DeathPuffs), tint);
            bool wet = DeathGround(land, out var dustColor);
            EmitDeathDustAndMotes(land, tint, dustColor, wet);
            BurnOutLanded(land, wet);   // MonsterAI.BurnOut: fell burning: embers and smoke where it lands (steam in water)
            SetVisible(false);
            Vanished = true;

            if (Data == null || Data.RespawnSeconds <= 0f) yield break;
            yield return new WaitForSeconds(Data.RespawnSeconds);
            // don't pop in on top of the player
            while (_target != null && (_target.position - _home).sqrMagnitude < 36f) yield return new WaitForSeconds(1f);
            Respawn();
        }

        public void Respawn()
        {
            StopAllCoroutines();
            if (_cc != null) _cc.enabled = false;
            transform.SetPositionAndRotation(_home, _homeRot);
            if (_cc != null) _cc.enabled = true;
            if (Data != null) _body.Init(Data.MaxHP, Data.Defense);
            SetVisible(true);
            Vanished = false;
            _provokedUntil = -1f; _packCallAt = -1f;
            Respawns++;
            OnSpawned();
            StartCoroutine(PopIn());
        }

        System.Collections.IEnumerator PopIn()
        {
            var L = Morion.UiSkin.Look;
            float d = Mathf.Max(0.05f, L.RespawnPopSeconds);
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float k = t / d;
                float s = EaseOut(k) + Mathf.Sin(k * Mathf.PI) * L.RespawnOvershoot;
                transform.localScale = _baseScale * s;
                yield return null;
            }
            transform.localScale = _baseScale;
            if (HitFeedback.Instance != null) HitFeedback.Instance.Burst(_home + Vector3.up * 0.3f, Mathf.Max(0, L.RespawnPuffs), Data != null ? Data.DeathPuffColor : Color.white);
        }

        // A ring of ground dust thrown outward where it landed, and a few soft motes drifting up from it.
        void EmitDeathDustAndMotes(Vector3 at, Color tint, Color dustColor, bool noDust)
        {
            var L = Morion.UiSkin.Look;
            LastDeathMotes = 0; LastDeathDust = 0;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int dust = noDust ? 0 : Mathf.Max(0, L.DeathDust);
            for (int i = 0; i < dust; i++)
            {
                float a = (i + Random.value * 0.6f) / Mathf.Max(1, dust) * Mathf.PI * 2f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ep.position = at + out_ * 0.25f + Vector3.up * 0.08f;
                ep.velocity = out_ * L.DeathDustSpeed * Random.Range(0.75f, 1.2f) + Vector3.up * Random.Range(0.2f, 0.6f);
                ep.startLifetime = Random.Range(0.35f, 0.55f);
                ep.startSize = Random.Range(0.12f, 0.2f);
                ep.startColor = dustColor;
                ps.Emit(ep, 1);
                LastDeathDust++;
            }
            var mote = Color.Lerp(tint, Color.white, L.DeathMoteWhiten); mote.a = 0.9f;
            for (int i = 0; i < Mathf.Max(0, L.DeathMotes); i++)
            {
                var r = Random.insideUnitCircle * 0.35f;
                ep.position = at + new Vector3(r.x, 0.3f + Random.value * 0.3f, r.y);
                ep.velocity = new Vector3(r.x * 0.6f, L.DeathMoteRise * Random.Range(0.7f, 1.2f), r.y * 0.6f);
                ep.startLifetime = L.DeathMoteLife * Random.Range(0.8f, 1.2f);
                ep.startSize = L.DeathMoteSize * Random.Range(0.7f, 1.3f);
                ep.startColor = mote;
                ps.Emit(ep, 1);
                LastDeathMotes++;
            }
        }

        void SetVisible(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            if (_cc != null) _cc.enabled = on;
            if (on) transform.localScale = _baseScale;
        }

        void Update()
        {
            if (_body == null || _body.IsDead || _target == null || Data == null) return;
            TickPackCall();
            TickAffixFx();              // MonsterAI.AffixFx: an elite's trait shows (wind streaks, stone chips)
            TickRattle();               // MonsterAI.Rattle: nervous drops while it has lost its nerve
            TickJustSpin();             // MonsterAI.JustSpin: a just parry spins it half round
            if (StepFrozen()) return;   // MonsterAI.Freeze: frozen solid by the ice nova
            if (StepLaunch()) return;   // MonsterAI.Launch: popped into the air by a heavy hit
            if (StepKnockdown()) return;   // MonsterAI.Knockdown: knocked flat by her ultimate
            if (StepBreak()) return;       // MonsterAI.Break: the boss stands groggy after its break gauge fills
            if (StepShroomDuck()) return;  // MonsterAI.ShroomDuck: a hurt mushroom hides under its cap
            if (StepDread()) return;    // MonsterAI.Dread: cowering while her ultimate gathers
            if (StepDazzle()) return;   // MonsterAI.HolyDazzle: dazzled by her holy light, it shields its eyes
            if (StepPinned()) return;   // MonsterAI.VolleyPin: pinned by a quick run of her arrows
            TickRockfall();             // MonsterAI.Rockfall: enraged, the boss brings rocks down around her
            if (Time.time < _staggerUntil && SlamNow != SlamPhase.Air)   // a hit never stops a boss slam in mid-air
            {
                // reel backwards, then recover
                var M = Motion;
                float k = Mathf.Clamp01((_staggerUntil - Time.time) / Mathf.Max(0.01f, M.StaggerSeconds));
                SetPose(2, Vector3.zero, Vector3.one, -M.StaggerTiltDeg * k + Mathf.Sin(Time.time * M.StaggerShakeRate) * M.StaggerShakeDeg * k);
                _moveVel = Vector3.zero;
                return;
            }
            _attackCd -= Time.deltaTime;
            if (_attackStart >= 0f) { RunAttack(); return; }
            bool charging = false;
            ContinueCharge(ref charging);   // MonsterAI.Charge: a charge under way
            if (charging) return;
            if (StepAmbush()) return;   // MonsterAI.Ambush: a slime lying in wait, or springing at her
            if (StepNotice()) return;
            if (StepGiveUp()) return;
            if (StepFallen()) return;
            if (StepFlee()) return;     // MonsterAI.Flee: badly hurt, it may turn tail
            if (StepBurnPanic()) return; // MonsterAI.BurnPanic: set alight, it may dash about in a zigzag
            if (StepSidestep()) return; // MonsterAI.Sidestep: a nimble one may hop aside from her swing
            if (StepEnrage()) return;   // MonsterAI.Enrage: the boss at half health roars and turns fierce
            if (StepChargeWary()) return; // MonsterAI.ChargeWary: she holds a full charged slash, so it braces and gives ground
            if (StepGlobs()) return;    // MonsterAI.Globs: the boss swells and lobs a volley of jelly globs
            if (StepSporePuff()) return; // MonsterAI.SporeCloud: a mushroom squats and puffs a slowing spore cloud
            if (StepFlank()) return;     // MonsterAI.Flank: a fox may circle round her to bite from behind
            if (StepFeint()) return;     // MonsterAI.Feint: a fox in reach may fake a bite, hop back and bite for real
            bool flyPose = false;
            Vector3 toTarget = _target.position - transform.position; toTarget.y = 0f;
            float dist = toTarget.magnitude;

            Vector3 move = Vector3.zero;
            float speedMul = ((SlowFactor < 1f && Time.time < SlowUntil) ? SlowFactor : 1f) * EnrageSpeed * AffixSpeed;
            bool startedCharge = false;
            MaybeCharge(dist, ref startedCharge);   // MonsterAI.Charge: from mid range it may rush her
            if (startedCharge) return;
            if (dist <= ChaseRange(Data.SightRange, Provoked, Motion.ProvokeRangeMul) && dist > Data.AttackRange)
            {
                move = toTarget.normalized * Data.MoveSpeed * speedMul;
                Face(toTarget);
            }
            else if (dist <= Data.AttackRange)
            {
                Face(toTarget);
                if (_attackCd <= 0f)
                {
                    _attackCd = Motion.AttackCooldown * EnrageAttackCd * AffixAttackCd * MantleAttackCd;   // MonsterAI.KingsMantle: slimes hesitate before the king's mantle
                    _attackStart = Time.time;
                    _attackLanded = false;
                    _whiff = 0f;
                    _gloat = 0f;
                    _moveVel = Vector3.zero;
                }
            }
            else
            {
                _wanderTimer -= Time.deltaTime;
                if (_wanderTimer <= 0f)
                {
                    float wr = Motion.WanderRadius;
                    _wanderTimer = Motion.WanderInterval;
                    _wanderTarget = _home + new Vector3(Random.Range(-wr, wr), 0f, Random.Range(-wr, wr));
                    NewWanderLeg();   // MonsterAI.WanderPace: its own pace for this walk
                    DrinkLeg();       // MonsterAI.Drink: sometimes this walk goes to the pond to drink
                }
                Vector3 toWander = _wanderTarget - transform.position; toWander.y = 0f;
                if (toWander.magnitude > 0.5f)
                {
                    float wspeed = Data.MoveSpeed * Motion.WanderSpeedShare;
                    WanderPaceSpeed(toWander.magnitude, ref wspeed);   // MonsterAI.WanderPace: paced, slows into the stop
                    move = toWander.normalized * wspeed; Face(toWander); _lookAroundT = -1f;
                }
                else if (StepDrink()) flyPose = true;
                else if (StepWatchFly()) flyPose = true;
                else StepLookAround();
            }
            if (!flyPose) ResetPose();
            bool engaged = _attackStart < 0f && dist <= ChaseRange(Data.SightRange, Provoked, Motion.ProvokeRangeMul);
            SpacingSteer(ref move, toTarget, engaged, dist <= Data.AttackRange);   // MonsterAI.Spacing: room between packmates

            _moveVel = Vector3.Lerp(_moveVel, move, 1f - Mathf.Exp(-Mathf.Max(0.1f, Motion.MoveSmoothing) * Time.deltaTime));
            if (_cc != null) MoveWithGravity(_moveVel * Time.deltaTime, Time.deltaTime);
        }

        const float GroundStickSpeed = -2f;
        const float GravityAccel = 20f;
        const float MaxFallSpeed = -20f;
        float _fallVy;

        void MoveWithGravity(Vector3 horizontalStep, float dt)
        {
            // Gravity: keeps monsters grounded over dips, curbs and slopes instead of floating.
            _fallVy = _cc.isGrounded ? GroundStickSpeed : Mathf.Max(_fallVy - GravityAccel * dt, MaxFallSpeed);
            _cc.Move(horizontalStep + Vector3.up * (_fallVy * dt));
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion q = Quaternion.LookRotation(dir) * ModelRotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-Mathf.Max(0.1f, Motion.TurnRate) * Time.deltaTime));
        }
    }
}
