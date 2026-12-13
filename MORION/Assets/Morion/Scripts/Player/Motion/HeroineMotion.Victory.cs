using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_VICTORY: a beat after the boss falls near her she stands proud: chest out, chin up, shoulders lifted,
    // two small satisfied nods, then she settles. An elite's fall gets a smaller version. Golden motes rise around
    // her feet for the boss. Moving fast, rolling, leaving the ground or a hit breaks it off.
    // Numbers: HeroineMotionProfile.Victory*.
    public partial class HeroineMotion
    {
        float _vicDue = -1f, _vicT = -1f, _vicK, _vicAir;
        bool _vicMotes;
        int _vicMotesShown;
        public int Victories { get; private set; }
        public int VictoryCuts { get; private set; }
        public float VictoryAmount { get; private set; }   // 0..1 this frame (pose weight x proud curve)
        public bool VictoryPending => _vicDue >= 0f;

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Pose weight for a fall: the boss 1, an elite its share, anything else none; only within range.
        public static float VictoryWeight(HeroineMotionProfile P, bool boss, bool elite, float distance)
        {
            if (P == null || !P.VictoryEnabled || distance > P.VictoryRange) return 0f;
            if (boss) return 1f;
            return elite ? Mathf.Clamp01(P.VictoryEliteShare) : 0f;
        }

        // Proud curve over u = 0..1: up by 0.2, held, down from 0.8.
        public static float VictoryCurve(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            if (u < 0.2f) return Mathf.SmoothStep(0f, 1f, u / 0.2f);
            if (u < 0.8f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (u - 0.8f) / 0.2f);
        }

        // Two nods between u 0.35 and 0.65 (0 outside, up to 1 at each nod's bottom).
        public static float VictoryNod(float u)
        {
            if (u <= 0.35f || u >= 0.65f) return 0f;
            float w = (u - 0.35f) / 0.3f;
            return Mathf.Max(0f, Mathf.Sin(w * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.5f + 0.5f) * (1f - Mathf.Abs(w - 0.5f) * 0.6f);
        }

        // ---- running ------------------------------------------------------------------------------------------
        public void VictoryNowForTest(float weight, bool motes) { BeginVictory(weight, motes); }
        public void VictoryClearForTest() { _vicDue = -1f; _vicT = -1f; VictoryAmount = 0f; }

        void EnableVictory() { Combatant.AnyDamaged += VictoryHeard; }
        void DisableVictory() { Combatant.AnyDamaged -= VictoryHeard; _vicDue = -1f; _vicT = -1f; }

        void VictoryHeard(Combatant c, float dmg, bool crit, bool killed)
        {
            if (!killed || c == null || c.IsPlayer || _body == null || _body.IsDead) return;
            var ai = c.GetComponent<MonsterAI>();
            bool boss = c.GetComponent<BossPulse>() != null || (ai != null && ai.Heavy);
            bool elite = ai != null && ai.IsElite;
            VictoryNote(boss, elite, c.transform.position);
        }

        internal void VictoryNoteForTest(bool boss, bool elite, Vector3 at) { VictoryNote(boss, elite, at); }

        void VictoryNote(bool boss, bool elite, Vector3 at)
        {
            float k = VictoryWeight(Profile, boss, elite, Vector3.Distance(at, transform.position));
            if (k <= 0f || k < _vicK && (_vicT >= 0f || _vicDue >= 0f)) return;
            _vicK = k; _vicMotes = boss;
            _vicDue = Time.time + Mathf.Max(0f, Profile.VictoryDelay);
        }

        void BeginVictory(float k, bool motes)
        {
            _vicK = Mathf.Clamp01(k); _vicMotes = motes;
            _vicDue = -1f; _vicT = 0f; _vicAir = 0f; _vicMotesShown = 0;
            Victories++;
        }

        void CutVictory() { if (_vicT >= 0f || _vicDue >= 0f) VictoryCuts++; _vicDue = -1f; _vicT = -1f; VictoryAmount = 0f; }

        partial void StepVictory(float dt)
        {
            VictoryAmount = 0f;
            var P = Profile;
            if (_vicDue >= 0f && Time.time >= _vicDue) BeginVictory(_vicK, _vicMotes);
            if (_vicT < 0f) return;
            _vicT += dt;
            float u = _vicT / Mathf.Max(0.3f, P.VictorySeconds);
            if (u >= 1f) { _vicT = -1f; return; }
            _vicAir = _grounded ? 0f : _vicAir + dt;
            if (_vicAir > P.SighAirCut || _speed > P.VictoryMaxSpeed || (_ctl != null && _ctl.IsDodging)) { CutVictory(); return; }

            float proud = VictoryCurve(u) * _vicK, nod = VictoryNod(u) * _vicK;
            VictoryAmount = proud;
            Vector3 up = Vector3.up, right = Right;
            float chest = proud * P.VictoryChestDeg, chin = proud * P.VictoryChinDeg, shoulder = proud * P.VictoryShoulderDeg, nd = nod * P.VictoryNodDeg;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-chin + nd, right) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;

            // golden motes rising around her feet over the first half
            if (_vicMotes && P.VictoryMoteBursts > 0 && HitFeedback.Instance != null)
            {
                int due = Mathf.Min(P.VictoryMoteBursts, Mathf.FloorToInt(u / 0.5f * P.VictoryMoteBursts) + 1);
                while (_vicMotesShown < due)
                {
                    float a = _vicMotesShown * 2.399963f;   // golden-angle steps go round her evenly
                    float rise = 0.15f + 0.6f * _vicMotesShown / Mathf.Max(1, P.VictoryMoteBursts);
                    Vector3 at = transform.position + new Vector3(Mathf.Cos(a) * P.VictoryMoteRadius, rise, Mathf.Sin(a) * P.VictoryMoteRadius);
                    HitFeedback.Instance.Burst(at, Mathf.Max(1, P.VictoryMoteSparks), P.VictoryMoteColor);
                    _vicMotesShown++;
                }
            }
        }
    }
}
