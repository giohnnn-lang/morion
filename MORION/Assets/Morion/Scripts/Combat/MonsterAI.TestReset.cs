using UnityEngine;

namespace Morion.Combat
{
    // Self-test hygiene: a test that made a creature lie in wait, spring, circle her, puff or lob puts it back as it
    // found it, so the tests after it (which pick creatures the same way) meet the same world. Back at its place,
    // aware of her or not as it was before (so it neither startles nor gives up over it), not lying in wait or
    // flanking, its pose at rest.
    public partial class MonsterAI
    {
        internal bool AwareForTest => _aware;

        internal void ResetForTest(Vector3 at, bool aware)
        {
            _lurking = false; _popStart = -99f;
            _aware = aware; _wasAware = aware; _noticeStart = -99f;
            _giveUpStart = -99f;
            _flStart = -1f; _flRolled = false; _feStart = -1f; _laStart = -1f; _dreading = false; DreadCenterForTest = null;
            _bpStart = -1f; _bpForced = false; _kdStart = -1f; _brStart = -1f; _brPending = false;
            _attackStart = -1f; _moveVel = Vector3.zero;
            if (_body == null || _body.IsDead || Vanished) return;
            bool on = _cc != null && _cc.enabled;
            if (on) _cc.enabled = false;
            transform.position = at;
            if (on) _cc.enabled = true;
            ResetPose();
        }
    }
}
