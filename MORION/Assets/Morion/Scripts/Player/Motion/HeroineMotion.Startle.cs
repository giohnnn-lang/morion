using UnityEngine;
using Morion.Data;
using Morion.Combat;

namespace Morion.Player
{
    // When a monster close by notices her before she is on guard, she gives a little start: shoulders snap up and
    // her chest pulls back, then she eases out of it (her ready stance follows). Numbers: HeroineMotionProfile.Startle.
    public partial class HeroineMotion
    {
        int _noticesSeen = -1;
        float _startleT = -1f, _lastStartle = -99f;

        public int Startles { get; private set; }
        public float StartleAmount { get; private set; }
        public float SinceStartle => Time.time - _lastStartle;

        public static bool StartleDue(bool enabled, float dist, float range, float guardW, float maxGuard, float sinceLast, float cooldown)
            => enabled && dist <= range && guardW <= maxGuard && sinceLast >= cooldown;

        // u = 0..1: snaps up to 1 by 0.2, eases back to 0.
        public static float StartleCurve(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            if (u < 0.2f) return Mathf.Sin(u / 0.2f * Mathf.PI * 0.5f);
            float c = Mathf.Cos((u - 0.2f) / 0.8f * Mathf.PI * 0.5f);
            return c * c;
        }

        public void StartleNowForTest() { _startleT = 0f; _lastStartle = Time.time; Startles++; }

        partial void StepStartle(float dt)
        {
            var P = Profile;
            StartleAmount = 0f;
            int now = MonsterAI.AnyNotices;
            if (_noticesSeen < 0) _noticesSeen = now;
            if (now != _noticesSeen)
            {
                _noticesSeen = now;
                Vector3 d = MonsterAI.LastNoticeAt - _root.position; d.y = 0f;
                if (_startleT < 0f && StartleDue(P.StartleEnabled, d.magnitude, P.StartleRange, _guardW, P.StartleMaxGuard, Time.time - _lastStartle, P.StartleCooldown))
                { _startleT = 0f; _lastStartle = Time.time; Startles++; }
            }
            if (_startleT < 0f) return;
            _startleT += dt;
            float u = _startleT / Mathf.Max(0.1f, P.StartleSeconds);
            if (u >= 1f) { _startleT = -1f; return; }
            float s = StartleCurve(u);
            StartleAmount = s;
            Vector3 up = Vector3.up, right = Right;
            float chest = s * P.StartleChestDeg, shoulder = s * P.StartleShoulderDeg;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(chest * 0.5f, right) * _head.rotation;   // eyes stay on it
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
        }
    }
}
