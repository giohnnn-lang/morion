using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    public class MonsterAI : MonoBehaviour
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
        const float Windup = 0.42f, Pounce = 0.2f, Recover = 0.25f;

        // Body pose requested by the current action; MonsterBounce applies it to the visual.
        public Vector3 PoseOffset { get; private set; }
        public Vector3 PoseScale { get; private set; } = Vector3.one;
        public float PoseTilt { get; private set; }

        // The attack telegraph reads these: progress through the wind-up (the readable warning before the
        // pounce) and how far the pounce reaches.
        public bool WindingUp => _attackStart >= 0f && (_body == null || !_body.IsDead) && Time.time - _attackStart < Windup;
        public float WindupProgress => WindingUp ? Mathf.Clamp01((Time.time - _attackStart) / Windup) : 0f;
        public bool Attacking => _attackStart >= 0f;
        public float AttackReach => (Data != null ? Data.AttackRange : 1.5f) + 0.35f;
        // Self-test: start the attack animation without it being able to hurt anyone.
        public void ForceAttackForTest() { _attackCd = 1.5f; _attackStart = Time.time; _attackLanded = true; _moveVel = Vector3.zero; }

        void Awake()
        {
            _body = GetComponent<Combatant>();
            _cc = GetComponent<CharacterController>();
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
            bool heavy = Data != null && Data.XPReward >= 100; // the boss shrugs hits off
            if (heavy) return;
            _staggerUntil = Time.time + (crit ? 0.45f : 0.28f);
            _attackStart = -1f;
        }

        void ResetPose() { PoseOffset = Vector3.zero; PoseScale = Vector3.one; PoseTilt = 0f; }

        // Crouch back (readable warning, can be dodged), spring forward, settle.
        void RunAttack()
        {
            float t = Time.time - _attackStart;
            if (t < Windup)
            {
                float k = EaseOut(t / Windup);
                PoseOffset = new Vector3(0f, 0f, -0.25f * k);
                PoseScale = new Vector3(1f + 0.18f * k, 1f - 0.22f * k, 1f + 0.18f * k);
                PoseTilt = -10f * k;
            }
            else if (t < Windup + Pounce)
            {
                float k = (t - Windup) / Pounce;
                float arc = Mathf.Sin(k * Mathf.PI);
                PoseOffset = new Vector3(0f, arc * 0.45f, arc * 0.75f);
                PoseScale = new Vector3(1f - 0.12f * arc, 1f + 0.2f * arc, 1f - 0.12f * arc);
                PoseTilt = 22f * arc;
                if (!_attackLanded && k >= 0.5f)
                {
                    _attackLanded = true;
                    Vector3 gap = _target.position - transform.position; gap.y = 0f;
                    if (gap.magnitude <= Data.AttackRange + 0.35f)
                        _target.GetComponent<Combatant>()?.TakeDamage(Data.Attack, transform.position - _target.position, 3f);
                }
            }
            else if (t < Windup + Pounce + Recover)
            {
                float k = (t - Windup - Pounce) / Recover;
                float s = Mathf.Sin(k * Mathf.PI) * 0.14f;
                PoseOffset = Vector3.zero;
                PoseScale = new Vector3(1f + s, 1f - s, 1f + s);
                PoseTilt = 0f;
            }
            else { _attackStart = -1f; ResetPose(); }
        }

        private Quaternion _homeRot;
        private Vector3 _baseScale = Vector3.one;
        public bool Vanished { get; private set; }
        public int Respawns { get; private set; }

        // Pop-in after respawn and the death squash share this; Time-scaled so hit stop freezes them too.
        static float EaseOut(float k) => 1f - (1f - k) * (1f - k);

        void Start()
        {
            if (_target == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) _target = p.transform;
                if (Data != null) _body.Init(Data.MaxHP, Data.Defense);
            }
        }

        public void Bind(Transform target)
        {
            _target = target;
            if (Data != null) _body.Init(Data.MaxHP, Data.Defense);
        }

        void HandleDeath(Combatant c)
        {
            // rewards are handled by GameLoop; here: hop + spin + squash into a puff, then hide (and maybe respawn)
            StopAllCoroutines();
            _attackStart = -1f;
            ResetPose();
            StartCoroutine(DeathRoutine());
        }

        System.Collections.IEnumerator DeathRoutine()
        {
            Vector3 start = transform.position;
            Quaternion rot0 = transform.rotation;
            const float Pop = 0.22f, Squash = 0.38f;
            for (float t = 0f; t < Pop; t += Time.deltaTime)
            {
                float k = t / Pop;
                transform.position = start + Vector3.up * Mathf.Sin(k * Mathf.PI * 0.5f) * 0.45f;
                transform.localScale = Vector3.Scale(_baseScale, new Vector3(1f + 0.15f * k, 1f + 0.2f * k, 1f + 0.15f * k));
                transform.rotation = rot0 * Quaternion.Euler(0f, 220f * EaseOut(k), -18f * k);
                yield return null;
            }
            Vector3 top = transform.position;
            for (float t = 0f; t < Squash; t += Time.deltaTime)
            {
                float k = t / Squash;
                transform.position = Vector3.Lerp(top, start, k * k);
                float w = Mathf.Lerp(1.15f, 1.5f, k), h = Mathf.Lerp(1.2f, 0.05f, EaseOut(k));
                transform.localScale = Vector3.Scale(_baseScale, new Vector3(w, h, w)) * (1f - 0.5f * k);
                transform.rotation = rot0 * Quaternion.Euler(0f, 220f + 300f * k, -18f * (1f - k));
                yield return null;
            }
            var puffAt = start + Vector3.up * 0.4f;
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(puffAt, 26, Data != null ? Data.DeathPuffColor : Color.white);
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
            Respawns++;
            StartCoroutine(PopIn());
        }

        System.Collections.IEnumerator PopIn()
        {
            const float D = 0.35f;
            for (float t = 0f; t < D; t += Time.deltaTime)
            {
                float k = t / D;
                float s = EaseOut(k) + Mathf.Sin(k * Mathf.PI) * 0.15f;
                transform.localScale = _baseScale * s;
                yield return null;
            }
            transform.localScale = _baseScale;
            if (HitFeedback.Instance != null) HitFeedback.Instance.Burst(_home + Vector3.up * 0.3f, 12, Data != null ? Data.DeathPuffColor : Color.white);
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
            if (Time.time < _staggerUntil)
            {
                // reel backwards, then recover
                float k = Mathf.Clamp01((_staggerUntil - Time.time) / 0.28f);
                PoseOffset = Vector3.zero;
                PoseScale = Vector3.one;
                PoseTilt = -24f * k + Mathf.Sin(Time.time * 45f) * 5f * k;
                _moveVel = Vector3.zero;
                return;
            }
            _attackCd -= Time.deltaTime;
            if (_attackStart >= 0f) { RunAttack(); return; }
            ResetPose();
            Vector3 toTarget = _target.position - transform.position; toTarget.y = 0f;
            float dist = toTarget.magnitude;

            Vector3 move = Vector3.zero;
            float speedMul = (SlowFactor < 1f && Time.time < SlowUntil) ? SlowFactor : 1f;
            if (dist <= Data.SightRange && dist > Data.AttackRange)
            {
                move = toTarget.normalized * Data.MoveSpeed * speedMul;
                Face(toTarget);
            }
            else if (dist <= Data.AttackRange)
            {
                Face(toTarget);
                if (_attackCd <= 0f)
                {
                    _attackCd = 1.5f;
                    _attackStart = Time.time;
                    _attackLanded = false;
                    _moveVel = Vector3.zero;
                }
            }
            else
            {
                _wanderTimer -= Time.deltaTime;
                if (_wanderTimer <= 0f)
                {
                    _wanderTimer = 2.5f;
                    _wanderTarget = _home + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
                }
                Vector3 toWander = _wanderTarget - transform.position; toWander.y = 0f;
                if (toWander.magnitude > 0.5f) { move = toWander.normalized * Data.MoveSpeed * 0.35f; Face(toWander); }
            }

            _moveVel = Vector3.Lerp(_moveVel, move, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (_cc != null) _cc.Move(_moveVel * Time.deltaTime);
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion q = Quaternion.LookRotation(dir) * ModelRotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, q, Time.deltaTime * 8f);
        }
    }
}
