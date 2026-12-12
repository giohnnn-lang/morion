using UnityEngine;

namespace Morion.Combat
{
    // Squash punch on hit. Procedural animators (MonsterBounce/BossPulse) multiply Factor into their own scale;
    // otherwise this applies it to the "Visual" child on top of its rest scale. A fading wobble follows (HitPunch.Wobble).
    public partial class HitPunch : MonoBehaviour
    {
        private float _start = -1f, _dur, _amount;
        private Transform _visual;
        private Vector3 _rest;
        private bool _driven;

        void Awake()
        {
            _visual = transform.Find("Visual");
            if (_visual != null) _rest = _visual.localScale;
            _driven = GetComponent<MonsterBounce>() != null || GetComponent<BossPulse>() != null;
        }

        public void Kick(float duration, float amount)
        {
            _start = Time.realtimeSinceStartup; _dur = Mathf.Max(0.01f, duration); _amount = amount;
            Kicked();
        }

        partial void Kicked();

        public bool Active => _start >= 0f && Time.realtimeSinceStartup - _start < _dur;

        // wide/short squash that settles back
        public Vector3 Factor
        {
            get
            {
                if (!Active) return WobbleFactor();
                float k = (Time.realtimeSinceStartup - _start) / _dur;
                float s = Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f) * _amount;
                return new Vector3(1f + s, 1f - s, 1f + s);
            }
        }

        void LateUpdate()
        {
            if (_driven || _visual == null) return;
            _visual.localScale = Vector3.Scale(_rest, Factor);
        }
    }
}
