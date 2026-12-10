using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    public class MonsterAI : MonoBehaviour
    {
        public MonsterData Data;
        public float SlowFactor = 1f;
        public float SlowUntil;
        private Combatant _body;
        private Transform _target;
        private CharacterController _cc;
        private float _attackCd;
        private float _wanderTimer;
        private Vector3 _home;
        private Vector3 _wanderTarget;

        void Awake()
        {
            _body = GetComponent<Combatant>();
            _cc = GetComponent<CharacterController>();
            _home = transform.position;
            _homeRot = transform.rotation;
            _baseScale = transform.localScale;
            _wanderTarget = _home;
            if (_body != null) _body.OnDied += HandleDeath;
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
            _attackCd -= Time.deltaTime;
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
                    _attackCd = 1.1f;
                    var pc = _target.GetComponent<Combatant>();
                    pc?.TakeDamage(Data.Attack, transform.position - _target.position, 3f);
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

            if (_cc != null) _cc.Move(move * Time.deltaTime + Vector3.down * 9.8f * Time.deltaTime * 0f);
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion q = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, q, Time.deltaTime * 8f);
        }
    }
}
