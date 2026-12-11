using UnityEngine;

namespace Morion.Core
{
    // Damped harmonic spring (semi-implicit Euler, sub-stepped so low frame rates stay stable).
    // Used for jelly squash, wobble, flinches and other secondary motion.
    public struct Spring
    {
        public float Value;
        public float Velocity;

        public void Kick(float velocity) { Velocity += velocity; }

        public float Step(float target, float hz, float damping, float dt)
        {
            if (dt <= 0f) return Value;
            float w = 2f * Mathf.PI * Mathf.Max(0.01f, hz);
            float k = w * w, c = 2f * Mathf.Clamp01(damping) * w;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120f), 1, 8);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                float a = -k * (Value - target) - c * Velocity;
                Velocity += a * h;
                Value += Velocity * h;
            }
            return Value;
        }

        public void Reset(float v = 0f) { Value = v; Velocity = 0f; }
    }

    public static class MotionMath
    {
        // Analytic two-bone IK (upper -> lower -> end). Bends in the plane the limb already has, so the knee
        // keeps pointing where the animation put it. World-space only: independent of bone axis conventions.
        public static void SolveTwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 bendHint, float weight)
        {
            if (upper == null || lower == null || end == null || weight <= 0f) return;
            Vector3 a = upper.position, b = lower.position, c = end.position;
            Vector3 t = Vector3.Lerp(c, target, Mathf.Clamp01(weight));

            float lab = (b - a).magnitude, lcb = (b - c).magnitude;
            if (lab < 1e-4f || lcb < 1e-4f) return;
            float lat = Mathf.Clamp((t - a).magnitude, 1e-4f, (lab + lcb) * 0.9995f);

            Vector3 ac = c - a, ab = b - a, at = t - a;
            float acab0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot(ac.normalized, ab.normalized), -1f, 1f));
            float babc0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((a - b).normalized, (c - b).normalized), -1f, 1f));
            float acab1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
            float babc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));

            Vector3 axis = Vector3.Cross(ac, ab);
            if (axis.sqrMagnitude < 1e-8f) axis = Vector3.Cross(ac, bendHint);   // straight limb: bend toward hint
            if (axis.sqrMagnitude < 1e-8f) return;
            axis.Normalize();

            upper.rotation = Quaternion.AngleAxis((acab1 - acab0) * Mathf.Rad2Deg, axis) * upper.rotation;
            lower.rotation = Quaternion.AngleAxis((babc1 - babc0) * Mathf.Rad2Deg, axis) * lower.rotation;
            Vector3 acNow = end.position - a;
            if (acNow.sqrMagnitude > 1e-8f && at.sqrMagnitude > 1e-8f)
                upper.rotation = Quaternion.FromToRotation(acNow, at) * upper.rotation;
        }

        public static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        // Yaw about `up`, then pitch about `right` (positive pitch = look down), as a world-space delta rotation.
        public static Quaternion YawPitch(Vector3 up, Vector3 right, float yawDeg, float pitchDeg)
            => Quaternion.AngleAxis(yawDeg, up) * Quaternion.AngleAxis(pitchDeg, right);
    }
}
