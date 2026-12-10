using UnityEngine;
using Morion.Combat;

namespace Morion.Combat
{
    // Procedural jelly squash/bounce for the slime-king boss (mesh has no rig).
    public class BossPulse : MonoBehaviour
    {
        private Combatant _body;
        private Vector3 _baseScale = Vector3.one;
        private HitPunch _punch;

        void Start()
        {
            _body = GetComponent<Combatant>();
            _baseScale = transform.localScale;
            _punch = GetComponent<HitPunch>();
        }

        void Update()
        {
            if (_body != null && _body.IsDead) { enabled = false; return; }
            float t = Time.time * 2.4f;
            float sy = 1f + Mathf.Sin(t) * 0.07f;
            float sxz = 1f - Mathf.Sin(t) * 0.045f;
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            transform.localScale = Vector3.Scale(new Vector3(_baseScale.x * sxz, _baseScale.y * sy, _baseScale.z * sxz), punch);
        }
    }
}
