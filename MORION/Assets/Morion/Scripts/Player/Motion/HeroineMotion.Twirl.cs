using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // When a fight ends and she sighs (HeroineMotion.Sigh), she spins her sword once in hand: the blade wheels
    // around her grip, quick through the middle, and is caught with a tiny overshoot and a glint at the tip.
    // Only the sword's own transform turns (no bones); it is put back exactly at rest when the spin ends or is
    // cut short by a hop, a roll, an attack or a hit. Numbers: HeroineMotionProfile.Twirl.
    public partial class HeroineMotion
    {
        Transform _twBlade;
        Quaternion _twRest;
        Vector3 _twLen = Vector3.up, _twAxis = Vector3.right, _twTip;
        float _twT = -1f;
        int _twSighSeen;

        public int Twirls { get; private set; }
        public int TwirlCuts { get; private set; }
        public int TwirlGleams { get; private set; }
        public float TwirlAngleNow { get; private set; }
        public bool Twirling => _twT >= 0f;

        // Angle (deg) through the spin, u = 0..1 including the delay share d at the start: eased turns, then a
        // small overshoot past the full turn that settles back to exactly turns*360 at u = 1.
        public static float TwirlAngle(float u, float delayShare, float turns, float overshoot)
        {
            if (u <= delayShare) return 0f;
            if (u >= 1f) return 360f * turns;
            float k = (u - delayShare) / Mathf.Max(1e-4f, 1f - delayShare);
            const float spinShare = 0.82f;
            if (k < spinShare)
            {
                float s = k / spinShare;
                float e = s * s * (3f - 2f * s);
                return 360f * (turns + overshoot) * e;
            }
            float c = (k - spinShare) / (1f - spinShare);
            return 360f * (turns + overshoot * (1f - c * c * (3f - 2f * c)));
        }

        // Spin axis in the blade's own space: across the blade (perpendicular to its length), as close to the
        // given side direction (her right, in that space) as possible, so it wheels forward beside her.
        public static Vector3 TwirlAxis(Vector3 lengthLocal, Vector3 sideLocal)
        {
            Vector3 L = lengthLocal.sqrMagnitude > 1e-8f ? lengthLocal.normalized : Vector3.up;
            Vector3 a = sideLocal - Vector3.Dot(sideLocal, L) * L;
            if (a.sqrMagnitude < 1e-6f) a = Vector3.Cross(L, Mathf.Abs(L.x) < 0.9f ? Vector3.right : Vector3.forward);
            return a.normalized;
        }

        bool FindTwirlBlade()
        {
            if (_twBlade != null) return true;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "EquipSwordHD") { _twBlade = t; break; }
            if (_twBlade == null) return false;
            _twRest = _twBlade.localRotation;
            // The blade's length: the longest side of its meshes' bounds, measured in the sword's own space.
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            foreach (var mf in _twBlade.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var p = _twBlade.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            if (float.IsInfinity(lo.x)) { _twLen = Vector3.up; _twTip = Vector3.up * 0.8f; return true; }
            Vector3 size = hi - lo;
            int ax = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
            // The grip sits at the sword's origin; the tip is the far end along the length.
            float far = Mathf.Abs(hi[ax]) >= Mathf.Abs(lo[ax]) ? hi[ax] : lo[ax];
            _twLen = Vector3.zero; _twLen[ax] = Mathf.Sign(far == 0f ? 1f : far);
            _twTip = (lo + hi) * 0.5f; _twTip[ax] = far;
            return true;
        }

        void StartTwirl()
        {
            if (!FindTwirlBlade() || !_twBlade.gameObject.activeInHierarchy) return;
            Quaternion world = (_twBlade.parent != null ? _twBlade.parent.rotation : Quaternion.identity) * _twRest;
            _twAxis = TwirlAxis(_twLen, Quaternion.Inverse(world) * Right);
            _twT = 0f;
            Twirls++;
        }

        void EndTwirl(bool cut)
        {
            if (_twBlade != null) _twBlade.localRotation = _twRest;
            _twT = -1f;
            TwirlAngleNow = 0f;
            if (cut) TwirlCuts++;
        }

        // Self-test: start a spin now, as a sigh would.
        public bool TwirlNowForTest() { if (_twT >= 0f) EndTwirl(false); StartTwirl(); return _twT >= 0f; }
        public Transform TwirlBladeForTest => FindTwirlBlade() ? _twBlade : null;
        public Quaternion TwirlRestForTest => _twRest;

        partial void StepTwirl(float dt)
        {
            var P = Profile;
            if (Sighs != _twSighSeen)
            {
                _twSighSeen = Sighs;
                if (P.TwirlEnabled && _twT < 0f) StartTwirl();
            }
            if (_twT < 0f) return;
            if (!P.TwirlEnabled || _twBlade == null || !_twBlade.gameObject.activeInHierarchy) { EndTwirl(true); return; }
            bool busy = (_ctl != null && (_ctl.IsDodging || _ctl.AttackCooldownRemaining > 0f)) || (_sighAir > P.SighAirCut);
            if (busy) { EndTwirl(true); return; }
            _twT += dt;
            float total = Mathf.Max(0.05f, P.TwirlDelay) + Mathf.Max(0.15f, P.TwirlSeconds);
            float u = _twT / total;
            if (u >= 1f)
            {
                EndTwirl(false);
                if (P.TwirlGleamSparks > 0 && HitFeedback.Instance != null)
                {
                    HitFeedback.Instance.Burst(_twBlade.TransformPoint(_twTip), P.TwirlGleamSparks, P.TwirlGleamColor);
                    TwirlGleams++;
                }
                return;
            }
            float ang = TwirlAngle(u, Mathf.Max(0.05f, P.TwirlDelay) / total, P.TwirlTurns, P.TwirlCatchOvershoot);
            TwirlAngleNow = ang;
            _twBlade.localRotation = _twRest * Quaternion.AngleAxis(ang, _twAxis);
        }
    }
}
