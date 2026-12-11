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
            // the imported mesh is tipped upright, so find which of its axes is "up" before squashing
            Vector3 up = transform.InverseTransformDirection(Vector3.up).normalized;
            var weight = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            var pulse = new Vector3(Mathf.Lerp(sxz, sy, weight.x), Mathf.Lerp(sxz, sy, weight.y), Mathf.Lerp(sxz, sy, weight.z));
            var hit = new Vector3(Mathf.Lerp(punch.x, punch.y, weight.x), Mathf.Lerp(punch.x, punch.y, weight.y), Mathf.Lerp(punch.x, punch.y, weight.z));
            transform.localScale = Vector3.Scale(_baseScale, Vector3.Scale(pulse, hit));
        }
    }
}
