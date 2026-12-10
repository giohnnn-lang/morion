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
        void Start() { _body = GetComponent<Combatant>(); _punch = GetComponent<HitPunch>(); }

        void Update()
        {
            if (Visual == null) return;
            if (_body != null && _body.IsDead) return;
            float hop = Mathf.Abs(Mathf.Sin(Time.time * Frequency)) * BounceHeight;
            Visual.localPosition = new Vector3(0f, hop, 0f);
            float squash = 1f - hop * 0.35f;
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            Visual.localScale = Vector3.Scale(new Vector3(1f + hop * 0.25f, squash, 1f + hop * 0.25f), punch);
        }
    }
}
