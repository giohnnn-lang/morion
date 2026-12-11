using UnityEngine;
using Morion.Combat;

namespace Morion.Combat
{
    // Procedural locomotion for unrigged HD monsters. GOAL 14: hop phase is driven by DISTANCE
    // TRAVELLED (one hop per stride length) instead of raw time, so the bounce stays glued to the
    // ground speed instead of skating. Species patterns: fox gallop pitch, shroom waddle roll,
    // slime squash-hop. Attack pose (MonsterAI.Pose*) still layers on top.
    public class MonsterBounce : MonoBehaviour
    {
        public Transform Visual;
        public float BounceHeight = 0.18f;
        public float Frequency = 6f; // legacy field: idle breathing rate now derives from per-species cycle
        private Combatant _body;

        private HitPunch _punch;
        private MonsterAI _ai;
        private Vector3 _lastPos;
        private float _phase, _breathePhase, _energy, _prevWave = 1f;

        // Per-species gait (stride length in meters per hop cycle).
        private float _cycleDist = 0.9f, _hopH = 0.14f, _pitchAmp = 2f, _rollAmp = 2f, _squashAmp = 0.14f;
        public int Touchdowns { get; private set; }
        public float PhaseForTest => _phase;

        static readonly Color DustColor = new Color(0.78f, 0.72f, 0.62f);

        void Start()
        {
            _body = GetComponent<Combatant>();
            _ai = GetComponent<MonsterAI>();
            _lastPos = transform.position;
            _phase = Random.value * 10f; // so a group doesn't hop in lockstep
            string id = _ai != null && _ai.Data != null ? _ai.Data.Id : "";
            switch (id)
            {
                case "fox": _cycleDist = 1.15f; _hopH = 0.10f; _pitchAmp = 11f; _rollAmp = 2f; _squashAmp = 0.06f; break;
                case "shroom": _cycleDist = 0.75f; _hopH = 0.07f; _pitchAmp = 3f; _rollAmp = 13f; _squashAmp = 0.10f; break;
                case "slime_king": _cycleDist = 1.5f; _hopH = 0.13f; _pitchAmp = 2f; _rollAmp = 1f; _squashAmp = 0.17f; break;
                default: _cycleDist = 0.85f; _hopH = 0.16f; _pitchAmp = 2f; _rollAmp = 2f; _squashAmp = 0.18f; break; // slime
            }
            if (BounceHeight > 0.001f && id == "") _hopH = BounceHeight;
        }

        // Advance the gait by travelled distance; touchdown dust when |sin| crosses bottom.
        public void SimulateTravel(float dist)
        {
            if (dist <= 0f) return;
            _energy = Mathf.Max(_energy, 0.75f);
            _phase += dist * (Mathf.PI / _cycleDist);
            float w = Mathf.Abs(Mathf.Sin(_phase));
            if (_prevWave > 0.25f && w <= 0.25f && _energy > 0.4f)
            {
                Touchdowns++;
                if (HitFeedback.Instance != null)
                    HitFeedback.Instance.Burst(transform.position + Vector3.up * 0.12f, 2, DustColor);
            }
            _prevWave = w;
        }

        void Update()
        {
            if (Visual == null) return;
            if (_body != null && _body.IsDead) return;
            if (Time.deltaTime <= 0f) return;
            if (_punch == null) _punch = GetComponent<HitPunch>();
            Vector3 moved = transform.position - _lastPos; moved.y = 0f;
            _lastPos = transform.position;
            float speed = moved.magnitude / Time.deltaTime;
            _energy = Mathf.Lerp(_energy, Mathf.Clamp01(speed / 1.2f), 1f - Mathf.Exp(-6f * Time.deltaTime));
            SimulateTravel(moved.magnitude);
            _breathePhase += Time.deltaTime * 2.2f;

            float wave = Mathf.Abs(Mathf.Sin(_phase));
            float hop = wave * _hopH * _energy;
            float breathe = Mathf.Sin(_breathePhase) * 0.035f * (1f - _energy);
            float landing = (1f - wave) * (1f - wave) * _squashAmp * _energy;
            float y = 1f + breathe - landing + hop * 0.35f;
            float xz = 1f - breathe * 0.6f + landing * 0.8f - hop * 0.15f;

            // stride-synced body rock: pitch peaks mid-hop (gallop), roll peaks at touchdown (waddle)
            float pitch = Mathf.Sin(_phase) * _pitchAmp * _energy;
            float roll = Mathf.Cos(_phase) * _rollAmp * _energy;

            Vector3 offset = _ai != null ? _ai.PoseOffset : Vector3.zero;
            Vector3 pose = _ai != null ? _ai.PoseScale : Vector3.one;
            Visual.localPosition = offset + new Vector3(0f, hop, 0f);
            Visual.localRotation = Quaternion.Euler((_ai != null ? _ai.PoseTilt : 0f) + pitch, 0f, roll);
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            Visual.localScale = Vector3.Scale(Vector3.Scale(new Vector3(xz, y, xz), pose), punch);
        }
    }
}
