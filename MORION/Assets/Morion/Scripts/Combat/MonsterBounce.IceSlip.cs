using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // On a frozen patch (Combat.IcePatch) a creature loses its footing: it teeters side to side, windmills front to
    // back and skids a little in yaw, worse the faster it goes, and braces low and wide. It eases into the wobble
    // stepping on and steadies again stepping off. Numbers: CreatureMotionProfile.IceSlip.
    public partial class MonsterBounce
    {
        float _iceW, _iceT, _icePhase = -1f;
        [System.NonSerialized] public bool? OnIceOverride;   // self-tests: pretend it is (or is not) on ice

        public float IceSlipNow => _iceW;
        public Vector3 IceSlipEuler { get; private set; }

        // Pure: the wobble's weight moving toward on (1) or off (0) over `ease` seconds.
        public static float IceSlipWeight(float w, bool on, float ease, float dt)
            => Mathf.MoveTowards(w, on ? 1f : 0f, ease > 0f ? dt / ease : 1f);

        // Pure: teeter, windmill and skid (deg) at weight w, speed share e (0..1), time t.
        public static Vector3 IceSlipShape(CreatureMotionProfile P, float w, float e, float t, float phase)
        {
            if (w <= 0f) return Vector3.zero;
            float hz = Mathf.Max(0.1f, P.IceSlipHz) * (1f + 0.4f * e);
            float a = (t * hz + phase) * Mathf.PI * 2f;
            float roll = Mathf.Lerp(P.IceSlipRollStill, P.IceSlipRollMoving, e) * Mathf.Sin(a);
            float pitch = P.IceSlipPitch * e * Mathf.Sin(a * 1.37f + 1.1f);
            float yaw = P.IceSlipYaw * e * Mathf.Sin(a * 0.61f + 0.4f);
            return new Vector3(pitch, yaw, roll) * w;
        }

        partial void StepIceSlip(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            bool on = P.IceSlipEnabled && (OnIceOverride ?? IcePatch.Covers(transform.position));
            _iceW = IceSlipWeight(_iceW, on, P.IceSlipEase, dt);
            if (_iceW <= 0f) { _iceT = 0f; IceSlipEuler = Vector3.zero; return; }
            if (_icePhase < 0f) _icePhase = Random.value;
            _iceT += dt;
            var e3 = IceSlipShape(P, _iceW, Mathf.Clamp01(_energy), _iceT, _icePhase);
            IceSlipEuler = e3;
            euler += e3;
            float brace = _iceW * P.IceSlipBrace;
            scale = Vector3.Scale(scale, new Vector3(1f + brace, 1f - brace, 1f + brace));
        }
    }
}
