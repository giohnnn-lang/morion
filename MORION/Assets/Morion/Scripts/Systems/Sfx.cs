using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Procedural sound effects: all clips synthesized in code (no audio assets to license).
    // A small round-robin pool of AudioSources so every sound gets its own pitch and overlapping sounds
    // don't retune each other. Levels and pitches come from SfxProfile (Resources/MorionFeel/Sfx).
    // Layering follows the usual recipe for readable impacts: a short bright transient, a pitched body,
    // and a filtered noise tail.
    public static class Sfx
    {
        static readonly List<AudioSource> _voices = new();
        static int _next;
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> Peaks = new Dictionary<string, float>();
        static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
        const int Rate = 22050;
        const float TargetPeak = 0.85f;

        static SfxProfile _profile;
        public static SfxProfile Profile => _profile != null ? _profile : (_profile = SfxProfile.LoadOrDefault());

        static AudioSource Voice()
        {
            int want = Mathf.Clamp(Profile.Voices, 1, 32);
            _voices.RemoveAll(v => v == null);
            if (_voices.Count < want)
            {
                GameObject host = _voices.Count > 0 ? _voices[0].gameObject : null;
                if (host == null) { host = new GameObject("SfxPlayer"); Object.DontDestroyOnLoad(host); }
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f;
                _voices.Add(s);
                return s;
            }
            _next = (_next + 1) % _voices.Count;
            return _voices[_next];
        }

        // ---- synthesis helpers ----
        static float Lp(float cutoff) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
        static float Env(float t, float dur) => Mathf.Exp(-3.2f * t / dur);
        static float Dec(float t, float tau) => Mathf.Exp(-t / tau);
        static float Noise() => Random.value * 2f - 1f;
        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
        // Swell that rises fast and falls slower, peaking at `at` (0..1) of the duration.
        static float Swell(float t, float dur, float at)
        {
            float k = Mathf.Clamp01(t / dur);
            float x = k < at ? k / at : 1f - (k - at) / (1f - at);
            return x * x * (3f - 2f * x);
        }

        static AudioClip Make(string name, float duration, System.Func<float, float> sample)
        {
            int n = Mathf.RoundToInt(duration * Rate);
            var data = new float[n];
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = sample(t);
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            // Same loudness ceiling for every clip, so the mix lives in SfxProfile and not in the synth code.
            float gain = peak > 1e-4f ? TargetPeak / peak : 1f;
            int fade = Mathf.Min(n, 64);
            for (int i = 0; i < n; i++)
            {
                float v = data[i] * gain;
                if (i >= n - fade) v *= (n - 1 - i) / (float)fade;   // no click at the end
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            Clips[name] = clip;
            Peaks[name] = peak > 1e-4f ? TargetPeak : 0f;
            return clip;
        }

        // Noise run through a one-pole low-pass whose cutoff follows `cutoff(t)`, minus a slower copy (a soft
        // band-pass): the "air" in whooshes and the grit in steps.
        static System.Func<float, float> AirNoise(System.Func<float, float> cutoff, float bodyCut)
        {
            float a = 0f, b = 0f;
            return t =>
            {
                float x = Noise();
                a += Lp(cutoff(t)) * (x - a);
                b += Lp(bodyCut) * (x - b);
                return a - b * 0.7f;
            };
        }

        static System.Func<float, float> LowNoise(float cutoff)
        {
            float a = 0f, k = Lp(cutoff);
            return t => { a += k * (Noise() - a); return a; };
        }

        public static int EnsureClips()
        {
            if (Clips.Count > 0) return Clips.Count;

            var hitTail = LowNoise(2600f);
            Make("hit", 0.16f, t =>
            {
                float click = Noise() * Dec(t, 0.0025f) * 0.9f;
                float thump = Sin(Mathf.Lerp(190f, 60f, t / 0.16f), t) * Dec(t, 0.045f) * 0.85f;
                float tail = hitTail(t) * Dec(t, 0.05f) * 1.6f;
                return click + thump + tail;
            });
            var critTail = LowNoise(4000f);
            Make("crit", 0.26f, t =>
            {
                float click = Noise() * Dec(t, 0.003f);
                float thump = Sin(Mathf.Lerp(210f, 70f, t / 0.26f), t) * Dec(t, 0.05f) * 0.8f;
                float ring = (Sin(1320f, t) * 0.45f + Sin(1980f, t) * 0.25f + Sin(2840f, t) * 0.12f) * Dec(t, 0.08f);
                return click + thump + ring + critTail(t) * Dec(t, 0.06f) * 1.2f;
            });
            var killTail = LowNoise(1600f);
            Make("kill", 0.34f, t =>
            {
                float click = Noise() * Dec(t, 0.004f) * 0.8f;
                float thump = Sin(Mathf.Lerp(230f, 38f, t / 0.34f), t) * Dec(t, 0.09f);
                float pop = Sin(Mathf.Lerp(600f, 900f, t / 0.34f), t) * Swell(t, 0.34f, 0.25f) * 0.18f;
                return click + thump + pop + killTail(t) * Dec(t, 0.1f) * 1.4f;
            });
            Make("pickup", 0.24f, t =>
            {
                float f = t < 0.1f ? 660f : 990f;
                return Sin(f, t) * 0.45f * Env(t, 0.24f);
            });
            Make("levelup", 0.55f, t =>
            {
                int step = Mathf.Min(3, (int)(t / 0.12f));
                float f = new[] { 523f, 659f, 784f, 1046f }[step];
                return (Sin(f, t) * 0.5f + Sin(f * 2f, t) * 0.12f) * Env(t, 0.55f);
            });
            Make("skill", 0.32f, t =>
            {
                float sweep = Sin(Mathf.Lerp(300f, 1400f, t / 0.32f), t) * 0.45f;
                float sparkle = Sin(2200f, t) * 0.15f * Mathf.Sin(Mathf.PI * t / 0.32f);
                return (sweep + sparkle) * Env(t, 0.32f);
            });
            Make("death", 0.65f, t =>
            {
                float dive = Sin(Mathf.Lerp(420f, 55f, t / 0.65f), t) * 0.6f;
                return (dive + Noise() * 0.15f) * Env(t, 0.65f);
            });

            // Swing: a short band of air that sweeps up then down, peaking early like a blade passing.
            var swingAir = AirNoise(t => Mathf.Lerp(900f, 3400f, Swell(t, 0.17f, 0.35f)), 420f);
            Make("swing", 0.17f, t => swingAir(t) * Swell(t, 0.17f, 0.3f));
            // Dodge: a longer, lower rush of air with a little cloth flutter.
            var dodgeAir = AirNoise(t => Mathf.Lerp(500f, 2000f, Swell(t, 0.3f, 0.3f)), 260f);
            Make("dodge", 0.3f, t => dodgeAir(t) * Swell(t, 0.3f, 0.22f) * (1f + 0.25f * Sin(34f, t)));
            // Step on grass and soil: a soft low thud and a short crunch of filtered noise.
            var stepGrit = AirNoise(t => 2400f, 700f);
            Make("step", 0.1f, t =>
            {
                float thud = Sin(Mathf.Lerp(105f, 62f, t / 0.1f), t) * Dec(t, 0.018f);
                return thud * 0.9f + stepGrit(t) * Dec(t, 0.028f) * 1.6f;
            });
            // Step on stone: a short hard click with a bright tick and only a little low body.
            var stoneTick = AirNoise(t => 5200f, 1500f);
            Make("step_stone", 0.08f, t =>
            {
                float click = Sin(Mathf.Lerp(230f, 150f, t / 0.08f), t) * Dec(t, 0.008f);
                return click * 0.7f + stoneTick(t) * Dec(t, 0.01f) * 1.4f + Sin(90f, t) * Dec(t, 0.012f) * 0.4f;
            });
            // Step on wood: a hollow knock (two body tones) with a little low grit.
            var woodGrit = AirNoise(t => 1800f, 500f);
            Make("step_wood", 0.12f, t =>
            {
                float knock = Sin(Mathf.Lerp(260f, 230f, t / 0.12f), t) * 0.7f + Sin(520f, t) * 0.3f;
                return knock * Dec(t, 0.025f) + woodGrit(t) * Dec(t, 0.015f) * 0.6f;
            });
            // Squish (soft creatures): a falling wet bloop over low, slightly wobbling noise.
            var squishBody = LowNoise(900f);
            Make("squish", 0.14f, t =>
            {
                float bloop = Sin(Mathf.Lerp(320f, 140f, t / 0.14f), t) * Dec(t, 0.03f);
                return bloop * 0.6f + squishBody(t) * Dec(t, 0.04f) * 1.2f * (1f + 0.3f * Sin(38f, t));
            });
            // Creature paw pad: a muffled low thump with a short brush of dull noise (softer and rounder than her boot).
            var pawBrush = AirNoise(t => 1300f, 380f);
            Make("paw", 0.09f, t =>
            {
                float pad = Sin(Mathf.Lerp(88f, 52f, t / 0.09f), t) * Dec(t, 0.022f);
                return pad + pawBrush(t) * Dec(t, 0.018f) * 0.9f;
            });
            // Blob (squishy creatures landing): a short rising plop over a little wet noise.
            var blobBody = LowNoise(700f);
            Make("blob", 0.1f, t =>
            {
                float plop = Sin(Mathf.Lerp(150f, 260f, t / 0.1f), t) * Dec(t, 0.024f);
                return plop * 0.8f + blobBody(t) * Dec(t, 0.03f) * 0.9f;
            });
            // heartbeat: two soft low thumps (lub-dub) 0.15 s apart, like the low-HP vignette's pulse
            Make("heart", 0.42f, t =>
            {
                float lub = Sin(Mathf.Lerp(70f, 48f, Mathf.Clamp01(t / 0.12f)), t) * Dec(t, 0.035f);
                float t2 = t - 0.15f;
                float dub = t2 > 0f ? Sin(Mathf.Lerp(64f, 44f, Mathf.Clamp01(t2 / 0.12f)), t2) * Dec(t2, 0.04f) * 0.6f : 0f;
                return (lub + dub) * 0.9f;
            });
            var landTail = LowNoise(1200f);
            Make("land", 0.18f, t =>
            {
                float thud = Sin(Mathf.Lerp(120f, 45f, t / 0.18f), t) * Dec(t, 0.05f);
                return thud + landTail(t) * Dec(t, 0.05f) * 1.5f;
            });

            // UI: soft wooden tick, a two-note lift for opening, a two-note drop for "can't", a coin pair for buying.
            Make("ui_click", 0.06f, t => (Sin(1700f, t) * 0.6f + Sin(850f, t) * 0.4f) * Dec(t, 0.009f));
            Make("ui_open", 0.2f, t =>
            {
                float f = t < 0.07f ? 660f : 880f;
                float local = t < 0.07f ? t : t - 0.07f;
                return (Sin(f, t) * 0.7f + Sin(f * 3f, t) * 0.08f) * Dec(local, 0.05f);
            });
            Make("ui_deny", 0.24f, t =>
            {
                float f = t < 0.1f ? 330f : 247f;
                float local = t < 0.1f ? t : t - 0.1f;
                float tone = Sin(f, t) * 0.6f + Sin(f * 2f, t) * 0.25f + Sin(f * 3f, t) * 0.12f;
                return tone * Dec(local, 0.06f);
            });
            Make("buy", 0.34f, t =>
            {
                float Coin(float lt) => lt < 0f ? 0f : (Sin(1568f, lt) * 0.5f + Sin(2093f, lt) * 0.35f + Sin(3307f, lt) * 0.15f) * Dec(lt, 0.07f);
                return Coin(t) + Coin(t - 0.09f) * 0.85f;
            });
            // Orb: a small glassy chime (two partials, fast decay).
            Make("orb", 0.12f, t => (Sin(1760f, t) * 0.6f + Sin(2640f, t) * 0.3f + Sin(3520f, t) * 0.1f) * Dec(t, 0.035f));
            // Quest: a soft wooden pluck for each counted kill; a three-note lift for "goal reached";
            // a four-note arpeggio with a bright shimmer on top for "quest complete".
            Make("quest_tick", 0.13f, t => (Sin(988f, t) * 0.55f + Sin(1976f, t) * 0.2f + Sin(494f, t) * 0.25f) * Dec(t, 0.03f));
            Make("quest_ready", 0.5f, t =>
            {
                float Note(float hz, float at) => t < at ? 0f : (Sin(hz, t) * 0.55f + Sin(hz * 2f, t) * 0.15f) * Dec(t - at, 0.12f);
                return Note(784f, 0f) + Note(988f, 0.09f) + Note(1175f, 0.18f) * 1.1f;
            });
            Make("quest_done", 0.8f, t =>
            {
                float Note(float hz, float at) => t < at ? 0f : (Sin(hz, t) * 0.5f + Sin(hz * 2f, t) * 0.14f + Sin(hz * 3f, t) * 0.05f) * Dec(t - at, 0.16f);
                float arp = Note(523f, 0f) + Note(659f, 0.08f) + Note(784f, 0.16f) + Note(1046f, 0.24f) * 1.15f;
                float shimmer = t < 0.24f ? 0f : (Sin(2093f, t) * 0.12f + Sin(3136f, t) * 0.07f) * Dec(t - 0.24f, 0.22f) * (0.75f + 0.25f * Sin(11f, t));
                return arp + shimmer;
            });
            // All clear: two soft chords, the dominant resolving home (G -> C), with a small bell on the second.
            Make("clear", 0.9f, t =>
            {
                float e1 = t < 0.38f ? Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t / 0.25f) * Mathf.Clamp01((0.38f - t) / 0.03f) : 0f;
                float u = t - 0.34f;
                float e2 = u >= 0f ? Mathf.Clamp01(u / 0.03f) * Mathf.Exp(-u / 0.3f) : 0f;
                float c1 = (Sin(196f, t) + Sin(246.94f, t) + Sin(293.66f, t)) * 0.3f;
                float c2 = (Sin(261.63f, t) + Sin(329.63f, t) + Sin(392f, t) + Sin(523.25f, t) * 0.6f) * 0.3f;
                return c1 * e1 + c2 * e2 + Sin(1046.5f, t) * 0.18f * e2;
            });
            // Equip: a short swish of cloth, then a small metal clasp click.
            var equipAir = AirNoise(t => Mathf.Lerp(700f, 2600f, Swell(t, 0.16f, 0.4f)), 300f);
            Make("equip", 0.26f, t =>
            {
                float swish = t < 0.16f ? equipAir(t) * Swell(t, 0.16f, 0.4f) * 0.8f : 0f;
                float ct = t - 0.13f;
                float clasp = ct < 0f ? 0f : (Sin(2350f, ct) * 0.5f + Sin(3720f, ct) * 0.3f + Noise() * 0.25f) * Dec(ct, 0.018f);
                return swish + clasp;
            });
            // Alert: two quick rising pips, the second a fourth higher.
            Make("alert", 0.16f, t =>
            {
                float f = t < 0.06f ? 990f : 1320f;
                float local = t < 0.06f ? t : t - 0.06f;
                return (Sin(f, t) * 0.65f + Sin(f * 2f, t) * 0.12f) * Mathf.Min(1f, local / 0.004f) * Dec(local, 0.03f);
            });
            // Potion: two soft bubble blips (pitch bends up as each bubble pops), then a short rising sparkle.
            Make("potion", 0.42f, t =>
            {
                float b1 = t < 0.07f ? Sin(420f + 900f * t / 0.07f, t) * Dec(t, 0.025f) : 0f;
                float t2 = t - 0.08f;
                float b2 = t2 >= 0f && t2 < 0.07f ? Sin(520f + 1100f * t2 / 0.07f, t2) * Dec(t2, 0.025f) : 0f;
                float t3 = t - 0.16f;
                float sparkle = 0f;
                if (t3 >= 0f)
                {
                    float f = 1320f * Mathf.Pow(2f, Mathf.Floor(t3 / 0.05f) * (4f / 12f));
                    sparkle = (Sin(f, t3) * 0.45f + Sin(f * 2f, t3) * 0.1f) * Dec(t3 % 0.05f, 0.03f) * Dec(t3, 0.16f);
                }
                return (b1 + b2) * 0.6f + sparkle;
            });
            // Wade: a soft splash (filtered noise sweeping down) with two small bubble blips after it.
            var wadeAir = AirNoise(t => Mathf.Lerp(3000f, 900f, Mathf.Clamp01(t / 0.25f)), 260f);
            Make("wade", 0.3f, t =>
            {
                float splash = wadeAir(t) * Mathf.Clamp01(t / 0.008f) * Dec(t, 0.06f) * 1.7f;
                float t1 = t - 0.05f, t2 = t - 0.13f;
                float b1 = t1 >= 0f && t1 < 0.06f ? Sin(360f + 640f * t1 / 0.06f, t1) * Dec(t1, 0.022f) : 0f;
                float b2 = t2 >= 0f && t2 < 0.05f ? Sin(540f + 760f * t2 / 0.05f, t2) * Dec(t2, 0.018f) : 0f;
                return splash + b1 * 0.35f + b2 * 0.22f;
            });
            // Chest: a short wooden creak (low buzzy tone wobbling in pitch over a little grit), then a bright
            // five-note rising chime with a soft shimmer on top.
            var creakGrit = AirNoise(t => 1400f, 300f);
            float[] chestSemis = { 0f, 4f, 7f, 12f, 16f };
            Make("chest", 0.9f, t =>
            {
                float creak = 0f;
                if (t < 0.24f)
                {
                    float hz = 140f + 60f * Mathf.Sin(t * 38f) + 90f * t;
                    float buzz = Mathf.Sign(Sin(hz, t)) * 0.35f + Sin(hz * 2f, t) * 0.25f;
                    creak = (buzz + creakGrit(t) * 0.8f) * Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.24f - t) / 0.06f) * 0.55f;
                }
                float chime = 0f, tc = t - 0.22f;
                if (tc >= 0f)
                {
                    int note = Mathf.Min(4, Mathf.FloorToInt(tc / 0.07f));
                    for (int k = 0; k <= note; k++)
                    {
                        float tk = tc - k * 0.07f;
                        float f = 880f * Mathf.Pow(2f, chestSemis[k] / 12f);
                        chime += (Sin(f, tk) * 0.5f + Sin(f * 2.01f, tk) * 0.12f) * Dec(tk, k == 4 ? 0.3f : 0.12f);
                    }
                    chime += Sin(2637f, tc) * 0.05f * Dec(tc, 0.35f) * (0.6f + 0.4f * Sin(9f, tc));
                }
                return creak + chime * 0.7f;
            });
            // Boss intro: a deep drum hit (falling pitch + thump of noise), then a soft rising minor chord.
            Make("boss", 1.3f, t =>
            {
                float drum = Mathf.Sin(2f * Mathf.PI * (70f * t - 60f * t * t)) * Dec(t, 0.22f) * 0.9f + Noise() * Dec(t, 0.02f) * 0.35f;
                float ct = t - 0.12f;
                float chord = 0f;
                if (ct > 0f)
                {
                    float swell = Mathf.Min(1f, ct / 0.35f) * Dec(ct, 0.55f);
                    chord = (Sin(220f, ct) + Sin(261.6f, ct) * 0.8f + Sin(329.6f, ct) * 0.6f + Sin(440f, ct) * 0.3f) * 0.18f * swell;
                }
                return drum + chord;
            });
            return Clips.Count;
        }

        public static float Peak(string name) => Peaks.TryGetValue(name, out var p) ? p : 0f;
        public static float Length(string name) => Clips.TryGetValue(name, out var c) && c != null ? c.length : 0f;
        public static int VoiceCount => _voices.Count;
        public static int PlayCount(string name) => Counts.TryGetValue(name, out var n) ? n : 0;

        static void Play(string name, float volume, float pitch = 1f)
        {
            EnsureClips();
            Counts[name] = PlayCount(name) + 1;
            if (!Clips.TryGetValue(name, out var clip)) return;
            float v = volume * Profile.Master;
            if (v <= 0.001f) return;
            var s = Voice();
            float j = Mathf.Max(0f, Profile.PitchJitter);
            s.pitch = pitch * Random.Range(1f - j, 1f + j);
            s.clip = clip; s.volume = v;
            s.Play();   // each voice plays one sound at a time, so its pitch belongs to this sound alone
        }

        public static void PlayHit(bool crit, bool killed, string species = null)
        {
            var P = Profile;
            if (killed) Play("kill", P.Kill);
            else Play(crit ? "crit" : "hit", crit ? P.Crit : P.Hit);
            LastHitSquish = IsSquishy(species);
            if (LastHitSquish && P.HitSquishMix > 0f)
                Play("squish", (killed ? P.Kill : crit ? P.Crit : P.Hit) * P.HitSquishMix, killed ? 0.85f : crit ? 0.92f : 1f);
        }

        public static bool LastHitSquish { get; private set; }
        static string _squishKeys;
        static string[] _squish = new string[0];
        // Whether a species id is on the profile's squish list (exact id match, case-insensitive).
        public static bool IsSquishy(string species)
        {
            if (string.IsNullOrEmpty(species)) return false;
            var P = Profile;
            if (P.HitSquishSpecies != _squishKeys)
            {
                _squishKeys = P.HitSquishSpecies;
                var list = new List<string>();
                if (!string.IsNullOrEmpty(_squishKeys))
                    foreach (var k in _squishKeys.Split(',')) { var t = k.Trim().ToLowerInvariant(); if (t.Length > 0) list.Add(t); }
                _squish = list.ToArray();
            }
            string id = species.ToLowerInvariant();
            foreach (var k in _squish) if (k == id) return true;
            return false;
        }

        public static void PlayPickup() => Play("pickup", Profile.Pickup);
        public static void PlayLevelUp() => Play("levelup", Profile.LevelUp);
        public static void PlaySkill() => Play("skill", Profile.Skill);
        public static void PlayDeath() => Play("death", Profile.Death);

        // Combo step 0, 1, 2 (2 = finisher, lower and heavier).
        public static void PlaySwing(int comboStep)
        {
            var p = Profile.SwingPitch;
            float pitch = comboStep <= 0 ? p.x : comboStep == 1 ? p.y : p.z;
            Play("swing", Profile.Swing, pitch);
        }

        public static void PlayDodge() => Play("dodge", Profile.Dodge);
        public static void PlayLand(float strength) => Play("land", Profile.Land * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(strength)));

        static float _lastStep = -1f;
        public static StepSurface LastStepSurface { get; private set; }
        public static string StepClip(StepSurface surface) => surface == StepSurface.Stone ? "step_stone" : surface == StepSurface.Wood ? "step_wood" : "step";

        public static void PlayStep(int side, float speed, StepSurface surface = StepSurface.Soil)
        {
            var P = Profile;
            float now = Time.unscaledTime;
            if (now - _lastStep < P.StepMinGap) return;
            _lastStep = now;
            bool run = speed >= P.StepRunSpeed;
            float pitch = (side == 0 ? 1f - P.StepPitchSplit * 0.5f : 1f + P.StepPitchSplit * 0.5f) * (run ? 1.05f : 1f);
            float level = surface == StepSurface.Stone ? P.StepStoneVolume : surface == StepSurface.Wood ? P.StepWoodVolume : 1f;
            LastStepSurface = surface;
            Play(StepClip(surface), (run ? P.StepRun : P.Step) * level, pitch);
        }

        // Creature footfalls (MonsterBounce touchdowns). A soft paw pad, or a wet blob for squishy species, with
        // its own gap so they never hold back her steps; quieter the farther the creature is from her.
        static float _lastCreatureStep = -1f;
        public static int CreatureSteps { get; private set; }
        public static string LastCreatureStepClip { get; private set; } = "";
        public static float LastCreatureStepVolume { get; private set; }

        // 1 within `near` metres, 0 from `far` on, smooth in between.
        public static float CreatureStepFalloff(float distance, float near, float far)
        {
            if (far <= near) return distance <= near ? 1f : 0f;
            float k = Mathf.Clamp01((distance - near) / (far - near));
            return 1f - k * k * (3f - 2f * k);
        }

        // `distance` = metres from the heroine (negative = unknown: full level). Returns whether a sound started.
        public static bool PlayCreatureStep(StepSurface surface, bool squishy, float distance, float pitch = 1f, float level = 1f)
        {
            var P = Profile;
            if (!P.CreatureStepsEnabled) return false;
            float now = Time.unscaledTime;
            if (now - _lastCreatureStep < P.CreatureStepMinGap) return false;
            float fall = distance < 0f ? 1f : CreatureStepFalloff(distance, P.CreatureStepNear, P.CreatureStepFar);
            float v = P.CreatureStep * fall * Mathf.Clamp01(level)
                    * (squishy ? P.CreatureStepBlobMix : surface == StepSurface.Stone ? P.StepStoneVolume : surface == StepSurface.Wood ? P.StepWoodVolume : 1f);
            if (v <= 0.001f) return false;
            _lastCreatureStep = now;
            float sp = squishy ? 1f : surface == StepSurface.Stone ? P.CreatureStepStonePitch : surface == StepSurface.Wood ? P.CreatureStepWoodPitch : 1f;
            LastCreatureStepClip = squishy ? "blob" : "paw";
            LastCreatureStepVolume = v;
            CreatureSteps++;
            Play(LastCreatureStepClip, v, pitch * sp);
            return true;
        }

        public static void ResetCreatureStepGapForTest() => _lastCreatureStep = -1f;

        static float _lastOrb = -1f, _orbPitch = 1f;
        public static void PlayOrb()
        {
            var P = Profile;
            float now = Time.unscaledTime;
            if (now - _lastOrb < P.OrbMinGap) return;
            _orbPitch = now - _lastOrb < 0.35f ? Mathf.Min(P.OrbPitchMax, _orbPitch + P.OrbPitchStep) : 1f;
            _lastOrb = now;
            Play("orb", P.Orb, _orbPitch);
        }

        // frac: how far toward the goal this kill brought the quest (0..1); the tick rises with it.
        public static void PlayQuestTick(float frac) => Play("quest_tick", Profile.QuestTick, 1f + Mathf.Clamp01(frac) * Mathf.Max(0f, Profile.QuestTickRise));
        public static void PlayQuestChime(bool complete) => Play(complete ? "quest_done" : "quest_ready", Profile.QuestChime);
        public static void PlayHeart(float level) { if (Profile.HeartbeatEnabled) Play("heart", Profile.Heartbeat * Mathf.Clamp01(level)); }
        public static void PlayClear() { if (Profile.BgmClearEnabled) Play("clear", Profile.BgmClear); }
        public static void PlayEquip() => Play("equip", Profile.Equip);
        public static void PlayAlert() => Play("alert", Profile.Alert);
        public static void PlayPotion() => Play("potion", Profile.Potion);
        public static void PlayBossIntro() => Play("boss", Profile.BossIntro);
        public static void PlayChest() => Play("chest", Profile.Chest);
        public static void PlayWade(float volumeScale = 1f, float pitch = 1f) => Play("wade", Profile.Wade * Mathf.Clamp01(volumeScale), pitch);
        public static void PlayUiClick() => Play("ui_click", Profile.UiClick);
        public static void PlayUiOpen() => Play("ui_open", Profile.UiOpen);
        public static void PlayUiDeny() => Play("ui_deny", Profile.UiDeny);
        public static void PlayBuy() => Play("buy", Profile.Buy);
    }
}
