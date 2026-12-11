using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Losing her (she got well out of its sight and nothing provokes it), a monster does not just turn away: it
    // stops, peers after where she went (stretch up, rear back), lets out a huff (squash, droop) and jiggles as it
    // settles, then goes back to wandering. Numbers: CreatureMotionProfile.GiveUp.
    public partial class MonsterAI
    {
        bool _wasAware;
        float _giveUpStart = -99f;
        Vector3 _giveUpLook;

        public int GiveUps { get; private set; }
        public bool GivingUp => _giveUpStart >= 0f && Motion != null && Time.time - _giveUpStart < Mathf.Max(0.1f, Motion.GiveUpSeconds);

        public static bool GiveUpDue(bool wasAware, bool aware, bool provoked) => wasAware && !aware && !provoked;

        // A monster that is hit (provoked) mid give-up drops it at once and comes for her.
        public static bool GiveUpHolds(bool givingUp, bool provoked) => givingUp && !provoked;

        // Pose at k = 0..1: peer (to 0.35), huff (to 0.6), settle with a fading jiggle; rest at both ends.
        public static void GiveUpPose(CreatureMotionProfile M, float k, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k);
            float peer = k < 0.35f ? Mathf.Sin(k / 0.35f * Mathf.PI) : 0f;
            float huff = k >= 0.35f && k < 0.6f ? Mathf.Sin((k - 0.35f) / 0.25f * Mathf.PI) : 0f;
            float jig = k >= 0.6f ? Mathf.Sin((k - 0.6f) / 0.4f * Mathf.PI * 3f) * (1f - (k - 0.6f) / 0.4f) * 0.4f : 0f;
            float y = M.GiveUpPeer * peer - M.GiveUpHuff * (huff + jig);
            offset = Vector3.zero;
            scale = new Vector3(1f - y * 0.5f, 1f + y, 1f - y * 0.5f);
            tilt = -M.GiveUpPeerTilt * peer + M.GiveUpHuffTilt * huff;
        }

        internal void GiveUpNowForTest() { _giveUpStart = Time.time; GiveUps++; _giveUpLook = _target != null ? _target.position : transform.position + transform.forward; }

        // Called each frame after StepNotice; true while the give-up holds the monster in place.
        bool StepGiveUp()
        {
            var M = Motion;
            if (M == null || _target == null) return false;
            if (M.GiveUpEnabled && GiveUpDue(_wasAware, _aware, Provoked))
            {
                _giveUpStart = Time.time;
                _giveUpLook = _target.position;
                GiveUps++;
            }
            _wasAware = _aware;
            if (!GiveUpHolds(GivingUp, Provoked)) { if (GivingUp) _giveUpStart = -99f; return false; }   // a hit cuts it short
            float k = (Time.time - _giveUpStart) / Mathf.Max(0.1f, M.GiveUpSeconds);
            GiveUpPose(M, k, out var o, out var s, out var t);
            SetPose(4, o, s, t);
            if (k < 0.35f) { Vector3 to = _giveUpLook - transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) Face(to); }
            _moveVel = Vector3.Lerp(_moveVel, Vector3.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            return true;
        }
    }
}
