using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // A quiet bed of sound under the music that follows the area the heroine is in: birdsong and leaves in the
    // village, wind gusts and grass in the field, a low hum with water drips in the cave. The area comes from
    // RegionTitle (LookProfile.Regions); which bed plays where is SfxProfile.AmbienceZones. Two sources cross-
    // fade on a change. Birds go quiet at night (DayNightCycle), every bed ducks while a menu is open.
    // All three beds are synthesized here as seamless 12 s loops, so there is nothing to license.
    public class Ambience : MonoBehaviour
    {
        public static Ambience Instance { get; private set; }

        const int Rate = 22050;
        const float LoopSeconds = 12f;
        const float SeamSeconds = 0.5f;

        static readonly Dictionary<AmbienceBed, AudioClip> _clips = new();
        // sample data is made on a worker thread at boot so entering an area never hitches the frame
        static readonly Dictionary<AmbienceBed, float[]> _data = new();
        static readonly object _lock = new object();
        static bool _warming;

        AudioSource _a, _b;            // _a is the one fading in
        AmbienceBed _bedA = AmbienceBed.None, _bedB = AmbienceBed.None;
        float _zoneVolA = 1f;

        // read-outs for the self-test
        public AmbienceBed CurrentBed => _bedA;
        public float CurrentVolume => _a != null ? _a.volume : 0f;
        public float OutgoingVolume => _b != null ? _b.volume : 0f;
        public int Changes { get; private set; }
        internal string ForcedRegionForTest;

        static SfxProfile P => Sfx.Profile;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Ambience").AddComponent<Ambience>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _a = MakeSource(); _b = MakeSource();
            Prewarm();
        }

        static void Prewarm()
        {
            if (_warming) return;
            _warming = true;
            System.Threading.Tasks.Task.Run(() =>
            {
                try { foreach (var bed in new[] { AmbienceBed.Birds, AmbienceBed.Breeze, AmbienceBed.Cave }) Data(bed); }
                catch (System.Exception e) { Debug.LogWarning("[Ambience] prewarm: " + e.Message); }
            });
        }

        static bool Ready(AmbienceBed bed)
        {
            if (bed == AmbienceBed.None) return true;
            lock (_lock) return _data.ContainsKey(bed);
        }

        static float[] Data(AmbienceBed bed)
        {
            lock (_lock) { if (_data.TryGetValue(bed, out var have)) return have; }
            float[] made = bed switch
            {
                AmbienceBed.Birds => Birds(),
                AmbienceBed.Cave => Cave(),
                _ => Breeze(),
            };
            lock (_lock)
            {
                if (_data.TryGetValue(bed, out var raced)) return raced;
                _data[bed] = made;
            }
            return made;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        AudioSource MakeSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.priority = 200; s.volume = 0f;
            return s;
        }

        public static AmbienceBed BedFor(string region, out float zoneVolume)
        {
            var p = P;
            zoneVolume = 1f;
            if (p.AmbienceZones != null && !string.IsNullOrEmpty(region))
                foreach (var z in p.AmbienceZones)
                    if (z != null && z.Region == region) { zoneVolume = Mathf.Max(0f, z.Volume); return z.Bed; }
            return p.AmbienceDefaultBed;
        }

        void Update()
        {
            var p = P;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            string region = ForcedRegionForTest ?? (Morion.RegionTitle.Instance != null ? Morion.RegionTitle.Instance.Current : "");
            // before the first area is known (scene start) stay silent instead of guessing
            AmbienceBed want = !p.AmbienceEnabled || (string.IsNullOrEmpty(region) && ForcedRegionForTest == null)
                ? AmbienceBed.None : BedFor(region, out _zoneVolA);
            // wait for the worker to finish that bed rather than build it on this frame
            if (want != _bedA && Ready(want)) Switch(want);

            float fade = Mathf.Max(0.05f, p.AmbienceFade);
            float target = TargetVolume(p, _bedA) * _zoneVolA;
            _a.volume = Mathf.MoveTowards(_a.volume, target, dt / fade * Mathf.Max(0.05f, p.AmbienceVolume));
            _b.volume = Mathf.MoveTowards(_b.volume, 0f, dt / fade * Mathf.Max(0.05f, p.AmbienceVolume));
            if (_b.isPlaying && _b.volume <= 0f) { _b.Stop(); _bedB = AmbienceBed.None; }
        }

        float TargetVolume(SfxProfile p, AmbienceBed bed)
        {
            if (bed == AmbienceBed.None) return 0f;
            float v = p.AmbienceVolume * p.Master;
            if (bed == AmbienceBed.Birds) v *= Mathf.Lerp(p.AmbienceNightBirds, 1f, Daylight());
            if (Morion.MenuState.AnyOpen) v *= p.AmbienceMenuDuck;
            return v;
        }

        // 1 by day, 0 at night; same curve DayNightCycle lights the sun with
        static float Daylight()
        {
            var d = DayNightCycle.Instance;
            if (d == null) return 1f;
            return Mathf.Clamp01(Mathf.Sin(d.Time01 * Mathf.PI * 2f) * 1.7f + 0.12f);
        }

        void Switch(AmbienceBed bed)
        {
            Changes++;
            // the outgoing bed keeps fading on the second source
            (_a, _b) = (_b, _a);
            (_bedA, _bedB) = (bed, _bedA);
            if (bed == AmbienceBed.None) { _a.Stop(); _a.volume = 0f; return; }
            var clip = Clip(bed);
            if (_a.clip != clip || !_a.isPlaying)
            {
                _a.clip = clip;
                _a.volume = 0f;
                _a.time = Random.Range(0f, LoopSeconds * 0.9f);
                _a.Play();
            }
        }

        public static AudioClip Clip(AmbienceBed bed)
        {
            if (bed == AmbienceBed.None) return null;
            if (_clips.TryGetValue(bed, out var c) && c != null) return c;
            var data = Data(bed);
            c = AudioClip.Create("amb_" + bed.ToString().ToLowerInvariant(), data.Length, 1, Rate, false);
            c.SetData(data, 0);
            _clips[bed] = c;
            return c;
        }

        // ---- synthesis ----------------------------------------------------------------------------------

        static int Loop => Mathf.RoundToInt(LoopSeconds * Rate);
        static int Seam => Mathf.RoundToInt(SeamSeconds * Rate);

        // Everything is written into Loop+Seam samples, then the overhang is folded back over the start with an
        // equal-power cross-fade, so the end flows into the beginning without a click.
        static float[] Fold(float[] buf)
        {
            int n = Loop, f = Seam;
            var o = new float[n];
            System.Array.Copy(buf, o, n);
            for (int i = 0; i < f; i++)
            {
                float u = (i + 0.5f) / f;
                o[i] = buf[i] * Mathf.Sin(u * Mathf.PI * 0.5f) + buf[n + i] * Mathf.Cos(u * Mathf.PI * 0.5f);
            }
            float peak = 0f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(o[i]));
            if (peak > 0.9f) { float k = 0.9f / peak; for (int i = 0; i < n; i++) o[i] *= k; }
            return o;
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        static float[] Birds()
        {
            int total = Loop + Seam;
            var buf = new float[total];
            var r = new System.Random(7);
            // leaves: band-passed noise that breathes slowly
            float lo = 0f, lo2 = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / Rate;
                float w = Noise(r);
                lo += (w - lo) * 0.08f; lo2 += (lo - lo2) * 0.01f;
                float breathe = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f / 6f) * Mathf.Sin(t * Mathf.PI * 2f / 4f + 1f);
                buf[i] = (lo - lo2) * 0.11f * breathe;
            }
            // birds: little phrases of falling tweets or a quick trill, at varied distances
            float at = 0.4f;
            while (at < LoopSeconds)
            {
                float amp = 0.08f + (float)r.NextDouble() * 0.12f;
                if (r.NextDouble() < 0.7)
                {
                    int notes = 2 + r.Next(3);
                    float f0 = 3100f + (float)r.NextDouble() * 1100f, drop = 500f + (float)r.NextDouble() * 600f;
                    float dur = 0.06f + (float)r.NextDouble() * 0.04f;
                    for (int k = 0; k < notes; k++)
                    {
                        Tone(buf, at, dur, f0 * (1f - 0.04f * k), f0 * (1f - 0.04f * k) - drop, amp, 3);
                        at += dur + 0.05f + (float)r.NextDouble() * 0.04f;
                    }
                }
                else
                {
                    float f0 = 4600f + (float)r.NextDouble() * 900f;
                    int pulses = 6 + r.Next(5);
                    for (int k = 0; k < pulses; k++) { Tone(buf, at, 0.025f, f0 + 300f, f0 - 200f, amp * 0.8f, 2); at += 0.04f; }
                }
                at += 0.7f + (float)r.NextDouble() * 1.6f;
            }
            return Fold(buf);
        }

        static float[] Breeze()
        {
            int total = Loop + Seam;
            var buf = new float[total];
            var r = new System.Random(11);
            float lo = 0f, hi = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / Rate;
                // gusts: slow swells whose periods divide the loop
                float g = 0.5f + 0.3f * Mathf.Sin(t * Mathf.PI * 2f / 12f) + 0.2f * Mathf.Sin(t * Mathf.PI * 2f / 4f + 0.7f) * Mathf.Sin(t * Mathf.PI * 2f / 3f);
                g = Mathf.Clamp01(g);
                float w = Noise(r);
                lo += (w - lo) * (0.015f + 0.05f * g);
                hi += (w - hi) * 0.35f;
                buf[i] = lo * 0.5f * (0.3f + 0.7f * g) + (w - hi) * 0.012f * g;
            }
            // grass rustles: short brushes of brighter noise
            float at = 0.8f;
            while (at < LoopSeconds)
            {
                float dur = 0.25f + (float)r.NextDouble() * 0.3f, amp = 0.03f + (float)r.NextDouble() * 0.03f;
                int s0 = Mathf.RoundToInt(at * Rate), len = Mathf.RoundToInt(dur * Rate);
                float h = 0f;
                for (int j = 0; j < len && s0 + j < total; j++)
                {
                    float u = (float)j / len, w = Noise(r);
                    h += (w - h) * 0.5f;
                    buf[s0 + j] += (w - h) * amp * Mathf.Sin(u * Mathf.PI);
                }
                at += 1.2f + (float)r.NextDouble() * 2.2f;
            }
            return Fold(buf);
        }

        static float[] Cave()
        {
            int total = Loop + Seam;
            var buf = new float[total];
            var r = new System.Random(23);
            float lo = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / Rate;
                float hum = 0.05f * Mathf.Sin(t * Mathf.PI * 2f * 55f) + 0.03f * Mathf.Sin(t * Mathf.PI * 2f * 82.5f + 0.4f);
                hum *= 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI * 2f / 6f);
                lo += (Noise(r) - lo) * 0.012f;
                buf[i] = hum + lo * 0.35f;
            }
            // drips: a quick falling ping with two fainter echoes off the walls
            float at = 0.6f;
            while (at < LoopSeconds)
            {
                float f0 = 1400f + (float)r.NextDouble() * 800f, amp = 0.12f + (float)r.NextDouble() * 0.1f;
                Drip(buf, at, f0, amp);
                Drip(buf, at + 0.21f, f0, amp * 0.32f);
                Drip(buf, at + 0.43f, f0, amp * 0.12f);
                at += 0.9f + (float)r.NextDouble() * 1.7f;
            }
            return Fold(buf);
        }

        // a sine whose pitch glides from f0 to f1, under a soft bell envelope raised to `shape`
        static void Tone(float[] buf, float at, float dur, float f0, float f1, float amp, int shape)
        {
            int s0 = Mathf.RoundToInt(at * Rate), len = Mathf.Max(1, Mathf.RoundToInt(dur * Rate));
            float ph = 0f;
            for (int j = 0; j < len && s0 + j < buf.Length; j++)
            {
                float u = (float)j / len;
                ph += Mathf.PI * 2f * Mathf.Lerp(f0, f1, u) / Rate;
                buf[s0 + j] += Mathf.Sin(ph) * amp * Mathf.Pow(Mathf.Sin(u * Mathf.PI), shape);
            }
        }

        static void Drip(float[] buf, float at, float f0, float amp)
        {
            int s0 = Mathf.RoundToInt(at * Rate), len = Mathf.RoundToInt(0.12f * Rate);
            float ph = 0f;
            for (int j = 0; j < len && s0 + j < buf.Length; j++)
            {
                float t = (float)j / Rate;
                ph += Mathf.PI * 2f * f0 * (0.55f + 0.45f * Mathf.Exp(-t / 0.02f)) / Rate;
                float env = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t / 0.025f);
                buf[s0 + j] += Mathf.Sin(ph) * amp * env;
            }
        }
    }
}
