using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Spotting the heroine (she comes within its sight while it was not chasing and nothing provoked it), a
    // monster stops, turns to her and gives a little startled hop: squash, hop with a stretch and a rear-back
    // tilt, land. Then the chase starts. It only forgets her once she is well out of sight, and does not startle
    // again for a few seconds. Numbers: CreatureMotionProfile.Notice.
    public partial class MonsterAI
    {
        bool _aware;
        float _noticeStart = -99f, _lastNotice = -99f;

        public int Notices { get; private set; }
        public bool Noticing => _noticeStart >= 0f && Motion != null && Time.time - _noticeStart < Mathf.Max(0.05f, Motion.NoticeSeconds);

        public static bool NoticeDue(bool aware, bool inSight, bool provoked, float sinceLast, float cooldown)
            => !aware && inSight && !provoked && sinceLast >= cooldown;

        // Pose at k = 0..1 through the startle: squash in the first fifth, hop over the rest.
        public static void NoticePose(CreatureMotionProfile M, float k, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k);
            float sq = k < 0.2f ? Mathf.Sin(k / 0.2f * Mathf.PI) : 0f;
            float hop = k >= 0.2f ? Mathf.Sin((k - 0.2f) / 0.8f * Mathf.PI) : 0f;
            offset = new Vector3(0f, hop * M.NoticeHop, 0f);
            float w = M.NoticeSquash * sq * 0.6f - M.NoticeStretch * hop * 0.5f;
            scale = new Vector3(1f + w, 1f - M.NoticeSquash * sq + M.NoticeStretch * hop, 1f + w);
            tilt = -M.NoticeTiltDeg * hop;
        }

        // Every monster's notice, counted, with where the last one stood (the heroine startles at a close one).
        public static int AnyNotices { get; private set; }
        public static Vector3 LastNoticeAt { get; private set; }
        internal static void FakeNoticeForTest(Vector3 at) { AnyNotices++; LastNoticeAt = at; }

        internal void ForgetForTest() { _aware = false; _lastNotice = -99f; _noticeStart = -99f; }

        partial void MantleNoticed();   // MonsterAI.KingsMantle

        // Called each frame before the move logic; true while the startle holds the monster in place.
        bool StepNotice()
        {
            var M = Motion;
            if (M == null || _target == null || Data == null) return false;
            Vector3 to = _target.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            bool inSight = dist <= Data.SightRange;
            if (M.NoticeEnabled && NoticeDue(_aware, inSight, Provoked, Time.time - _lastNotice, M.NoticeCooldown))
            {
                _noticeStart = Time.time; _lastNotice = Time.time;
                Notices++;
                AnyNotices++; LastNoticeAt = transform.position;   // HeroineMotion.Startle reads these
                MantleNoticed();   // MonsterAI.KingsMantle: a slime that knows the king's mantle bows to it after the startle
            }
            if (inSight || Provoked) _aware = true;
            else if (dist > Data.SightRange * Mathf.Max(1f, M.NoticeForgetMul)) _aware = false;

            if (!Noticing) return false;
            float k = (Time.time - _noticeStart) / Mathf.Max(0.05f, M.NoticeSeconds);
            NoticePose(M, k, out var o, out var s, out var t);
            SetPose(3, o, s, t);
            Face(to);
            _moveVel = Vector3.Lerp(_moveVel, Vector3.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            return true;
        }
    }
}
