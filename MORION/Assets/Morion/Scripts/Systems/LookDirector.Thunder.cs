using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Thunder: while the rain is heavy (WeatherSystem.Wet >= ThunderMinWet), a far-off strike now and then lights
    // the whole picture with a quick double flash (post exposure up, cooler and a little paler) and, a moment later,
    // a low procedural rumble rolls in. Each strike picks a distance: a near one flashes harder, rumbles sooner and
    // louder. Strikes only come on the weather's own timer, so automated runs (AutoChange off) never get one;
    // StrikeForTest triggers one by hand. Numbers: LookProfile.Thunder*.
    public partial class LookDirector
    {
        float _thunderIn = -1f;        // seconds to the next strike while it is heavy rain (-1 = not counting)
        float _flashT = -1f;           // seconds since the current strike's flash (-1 = none)
        float _flashGain;              // this strike's flash strength (by distance)
        float _rumbleIn = -1f;         // seconds until this strike's rumble (-1 = none pending)
        float _rumbleVol;
        float _rumbleNear;             // the pending strike's nearness (0 = farthest, 1 = nearest)
        AudioSource _thunderAudio;
        static AudioClip _rumbleClip;

        public float LastThunderFlash { get; private set; }
        public int ThunderStrikes { get; private set; }
        public int ThunderRumbles { get; private set; }
        public bool ThunderRumblePending => _rumbleIn >= 0f;

        // Fires as a strike's rumble rolls in, with its nearness 0..1 (creatures and the heroine react to it).
        public static event System.Action<float> Rumbled;

        // Pure: can strikes come now (enabled, rain heavy enough, the weather on its own timer)?
        public static bool ThunderDue(LookProfile D, float wet, bool weatherAuto)
            => D.ThunderEnabled && weatherAuto && wet >= D.ThunderMinWet && wet > 0f;

        // Pure: flash brightness 0..1 at t seconds after the strike: a sharp first flash, a weaker second flicker
        // starting a third of the way in, nothing before the strike or after ThunderFlashSeconds.
        public static float ThunderFlash(LookProfile D, float t)
        {
            float sec = Mathf.Max(0.1f, D.ThunderFlashSeconds);
            if (t < 0f || t > sec) return 0f;
            float first = Pulse(t, 0f, sec * 0.38f);
            float second = Mathf.Clamp01(D.ThunderSecondFlash) * Pulse(t, sec * 0.32f, sec * 0.68f);
            return Mathf.Clamp01(Mathf.Max(first, second));
        }

        static float Pulse(float t, float start, float len)
        {
            float u = (t - start) / Mathf.Max(1e-4f, len);
            if (u < 0f || u > 1f) return 0f;
            return u < 0.08f ? u / 0.08f : (1f - u) * (1f - u) / (0.92f * 0.92f);
        }

        // Pure: a strike at nearness n (0 = farthest, 1 = nearest): flash strength, rumble delay and level.
        public static void ThunderStrike(LookProfile D, float n, out float flash, out float delay, out float volume)
        {
            n = Mathf.Clamp01(n);
            flash = Mathf.Lerp(Mathf.Clamp01(D.ThunderFarFlash), 1f, n);
            delay = Mathf.Max(0f, Mathf.Lerp(D.ThunderRumbleDelay.y, D.ThunderRumbleDelay.x, n));
            volume = Mathf.Max(0f, D.ThunderVolume) * Mathf.Lerp(0.5f, 1f, n);
        }

        // The rumble: brown noise with a soft crack at the front, then a rolling decay with a few slow swells.
        public static AudioClip MakeThunderClip(float seconds)
        {
            const int rate = 22050;
            float dur = Mathf.Clamp(seconds, 1f, 6f);
            int n = Mathf.RoundToInt(dur * rate);
            var data = new float[n];
            var rng = new System.Random(7177);
            float brown = 0f, low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, u = t / dur;
                float white = (float)rng.NextDouble() * 2f - 1f;
                brown = Mathf.Clamp(brown + white * 0.06f, -1f, 1f) * 0.995f;
                low = low * 0.97f + brown * 0.03f;
                float attack = Mathf.Clamp01(t / 0.12f);
                float crack = Mathf.Exp(-t / 0.35f);
                float roll = (1f - u) * (1f - u) * (0.7f + 0.3f * Mathf.Sin(t * 5.3f) * Mathf.Sin(t * 1.7f + 0.6f));
                data[i] = attack * (brown * 0.35f * crack + low * 2.6f * Mathf.Max(roll, crack * 0.6f));
            }
            float peak = 0f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            float gain = peak > 1e-5f ? 0.8f / peak : 1f;
            for (int i = 0; i < n; i++) data[i] *= gain;
            var clip = AudioClip.Create("thunder_rumble", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Strike(LookProfile D, float nearness)
        {
            ThunderStrike(D, nearness, out _flashGain, out float delay, out _rumbleVol);
            _flashT = 0f;
            _rumbleIn = delay;
            _rumbleNear = Mathf.Clamp01(nearness);
            ThunderStrikes++;
        }

        void Rumble(LookProfile D)
        {
            _rumbleIn = -1f;
            if (_thunderAudio == null)
            {
                _thunderAudio = gameObject.AddComponent<AudioSource>();
                _thunderAudio.playOnAwake = false;
                _thunderAudio.loop = false;
                _thunderAudio.spatialBlend = 0f;
            }
            if (_rumbleClip == null || Mathf.Abs(_rumbleClip.length - Mathf.Clamp(D.ThunderRumbleSeconds, 1f, 6f)) > 0.05f)
                _rumbleClip = MakeThunderClip(D.ThunderRumbleSeconds);
            _thunderAudio.PlayOneShot(_rumbleClip, _rumbleVol);
            ThunderRumbles++;
            NoteRumble(_rumbleNear);
        }

        static void NoteRumble(float nearness)
        {
            try { Rumbled?.Invoke(nearness); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        partial void ComposeThunder(float unscaledDt, ref float temperature, ref float saturation, ref float exposure)
        {
            var D = Data;
            var w = WeatherSystem.Instance;
            bool due = w != null && ThunderDue(D, w.Wet, w.AutoChange);
            if (!due) _thunderIn = -1f;
            else
            {
                if (_thunderIn < 0f) _thunderIn = Random.Range(Mathf.Max(1f, D.ThunderEvery.x), Mathf.Max(1f, D.ThunderEvery.y));
                _thunderIn -= Time.deltaTime;   // paused game: no new strikes
                if (_thunderIn <= 0f) { _thunderIn = -1f; Strike(D, Random.value); }
            }

            float flash = 0f;
            if (_flashT >= 0f)
            {
                _flashT += unscaledDt;
                flash = ThunderFlash(D, _flashT) * _flashGain;
                if (_flashT > Mathf.Max(0.1f, D.ThunderFlashSeconds)) _flashT = -1f;
            }
            if (_rumbleIn >= 0f)
            {
                _rumbleIn -= unscaledDt;
                if (_rumbleIn <= 0f) Rumble(D);
            }
            LastThunderFlash = flash;
            if (flash <= 0f) return;
            exposure += flash * D.ThunderFlashExposure;
            temperature += flash * D.ThunderFlashTemperature;
            saturation += flash * D.ThunderFlashSaturation;
        }

        internal void StrikeForTest(float nearness) => Strike(Data, nearness);
        internal static void RumbleForTest(float nearness) => NoteRumble(nearness);
        internal void ClearThunderForTest() { _flashT = -1f; _rumbleIn = -1f; _thunderIn = -1f; LastThunderFlash = 0f; }
    }
}
