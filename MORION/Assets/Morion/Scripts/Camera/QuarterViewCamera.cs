using UnityEngine;

namespace Morion.Camera
{
    // ADR-001: third-person quarter-view follow. Fixed ~42deg pitch, mouse-drag orbit (limited), wheel zoom.
    public class QuarterViewCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 9f;
        public float PitchDegrees = 42f;
        public float YawDegrees = 0f;
        public float YawRadians => YawDegrees * Mathf.Deg2Rad;
        private float _shakeAmp, _shakeDur, _shakeEnd;
        public bool Shaking => Time.realtimeSinceStartup < _shakeEnd;

        // Real-time based so it still plays during hit stop. Stronger shakes override weaker ones.
        public void Shake(float amplitude, float duration)
        {
            float remaining = Shaking ? _shakeAmp * (_shakeEnd - Time.realtimeSinceStartup) / Mathf.Max(0.01f, _shakeDur) : 0f;
            if (amplitude < remaining) return;
            _shakeAmp = amplitude; _shakeDur = duration; _shakeEnd = Time.realtimeSinceStartup + duration;
        }

        void LateUpdate()
        {
            if (Target == null) return;
            if (Input.GetMouseButton(1))
            {
                YawDegrees += Input.GetAxis("Mouse X") * 3f;
                PitchDegrees = Mathf.Clamp(PitchDegrees - Input.GetAxis("Mouse Y") * 2f, 25f, 60f);
            }
            if (Input.GetKey(KeyCode.Q)) YawDegrees -= 90f * Time.deltaTime;
            if (Input.GetKey(KeyCode.E) && !Input.GetKey(KeyCode.LeftControl)) { /* E is interact; orbit only with RMB */ }
            Distance = Mathf.Clamp(Distance - Input.GetAxis("Mouse ScrollWheel") * 2f, 5f, 15f);

            Quaternion rot = Quaternion.Euler(PitchDegrees, YawDegrees, 0f);
            Vector3 desired = Target.position + Vector3.up * 1.2f + rot * Vector3.back * Distance;
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 8f);
            transform.LookAt(Target.position + Vector3.up * 1.2f);
            if (Shaking)
            {
                float k = (_shakeEnd - Time.realtimeSinceStartup) / Mathf.Max(0.01f, _shakeDur);
                transform.position += (transform.right * (Random.value * 2f - 1f) + transform.up * (Random.value * 2f - 1f)) * _shakeAmp * k;
            }
        }

        public void Snap()
        {
            if (Target == null) return;
            Quaternion rot = Quaternion.Euler(PitchDegrees, YawDegrees, 0f);
            transform.position = Target.position + Vector3.up * 1.2f + rot * Vector3.back * Distance;
            transform.LookAt(Target.position + Vector3.up * 1.2f);
        }
    }
}
