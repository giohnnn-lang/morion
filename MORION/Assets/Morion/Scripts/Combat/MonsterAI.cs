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
            _wanderTarget = _home;
        }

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
            // reward handled by GameLoop listener; visual: sink + disable after short delay
            enabled = false;
            StartCoroutine(SinkRoutine());
        }

        System.Collections.IEnumerator SinkRoutine()
        {
            yield return new WaitForSeconds(0.6f);
            float t = 0f;
            Vector3 start = transform.position;
            while (t < 1f)
            {
                t += Time.deltaTime * 2f;
                transform.position = start + Vector3.down * t * 0.8f;
                transform.localScale = Vector3.one * (1f - t * 0.5f);
                yield return null;
            }
            gameObject.SetActive(false);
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
