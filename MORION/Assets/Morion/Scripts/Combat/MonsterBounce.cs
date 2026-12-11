using UnityEngine;
using Morion.Combat;

namespace Morion.Combat
{
    // Procedural hop/bob for unrigged HD monsters (fox, mushroom). Bounces the Visual child only.
    public class MonsterBounce : MonoBehaviour
    {
        public Transform Visual;
        public float BounceHeight = 0.18f;
        public float Frequency = 6f;
        private Combatant _body;

        private HitPunch _punch;
        private MonsterAI _ai;
        private Vector3 _lastPos;
        private float _phase, _energy;
        void Start()
        {
            _body = GetComponent<Combatant>();
            _ai = GetComponent<MonsterAI>();
            _lastPos = transform.position;
            _phase = Random.value * 10f; // so a group doesn't hop in lockstep
        }

        void Update()
        {
            if (Visual == null) return;
            if (_body != null && _body.IsDead) return;
            if (Time.deltaTime <= 0f) return;
            if (_punch == null) _punch = GetComponent<HitPunch>();
            Vector3 moved = transform.position - _lastPos; moved.y = 0f;
            _lastPos = transform.position;
            // big hops while travelling, slow breathing while standing
            _energy = Mathf.Lerp(_energy, Mathf.Clamp01(moved.magnitude / Time.deltaTime / 1.2f), 1f - Mathf.Exp(-6f * Time.deltaTime));
            _phase += Time.deltaTime * Mathf.Lerp(2.4f, Frequency, _energy);
            float wave = Mathf.Abs(Mathf.Sin(_phase));
            float hop = wave * BounceHeight * _energy;
            float breathe = Mathf.Sin(_phase * 2f) * 0.035f * (1f - _energy);
            float landing = (1f - wave) * (1f - wave) * 0.14f * _energy; // squash on touchdown, stretch in the air
            float y = 1f + breathe - landing + hop * 0.35f;
            float xz = 1f - breathe * 0.6f + landing * 0.8f - hop * 0.15f;

            Vector3 offset = _ai != null ? _ai.PoseOffset : Vector3.zero;
            Vector3 pose = _ai != null ? _ai.PoseScale : Vector3.one;
            Visual.localPosition = offset + new Vector3(0f, hop, 0f);
            Visual.localRotation = Quaternion.Euler(_ai != null ? _ai.PoseTilt : 0f, 0f, 0f);
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            Visual.localScale = Vector3.Scale(Vector3.Scale(new Vector3(xz, y, xz), pose), punch);
        }
    }
}
