using UnityEngine;

namespace Morion.Combat
{
    // After the squash ends the body overshoots tall and settles in a fading wobble, so a hit reads as a soft,
    // springy body instead of a scale that snaps back. Real time, like the squash. Tunables: HitFeelData.PunchWobble*.
    public partial class HitPunch
    {
        private float _wobShare, _wobHz = 7f, _wobSecs;

        public float WobbleShare => _wobShare;
        public float WobbleSeconds => _wobSecs;
        public static int Wobbles { get; private set; }

        public void SetWobble(float share, float hz, float seconds)
        {
            _wobShare = Mathf.Max(0f, share); _wobHz = Mathf.Max(0.1f, hz); _wobSecs = Mathf.Max(0f, seconds);
        }

        // Signed scale offset t real seconds after the squash ended; positive = taller and thinner.
        // Starts at 0 (the squash ends at 0, so there is no jump) and fades to exactly 0 at `seconds`.
        public static float WobbleAt(float t, float amount, float share, float hz, float seconds)
        {
            if (t <= 0f || seconds <= 0f || t >= seconds || share <= 0f) return 0f;
            float fade = 1f - t / seconds;
            return Mathf.Sin(t * hz * 2f * Mathf.PI) * share * amount * fade * fade;
        }

        public bool Wobbling
        {
            get
            {
                if (_start < 0f || _wobSecs <= 0f || _wobShare <= 0f) return false;
                float t = Time.realtimeSinceStartup - _start - _dur;
                return t > 0f && t < _wobSecs;
            }
        }

        partial void Kicked() { if (_wobShare > 0f && _wobSecs > 0f) Wobbles++; }

        Vector3 WobbleFactor()
        {
            if (_start < 0f) return Vector3.one;
            float s = WobbleAt(Time.realtimeSinceStartup - _start - _dur, _amount, _wobShare, _wobHz, _wobSecs);
            return new Vector3(1f - s, 1f + s, 1f - s);
        }
    }
}
