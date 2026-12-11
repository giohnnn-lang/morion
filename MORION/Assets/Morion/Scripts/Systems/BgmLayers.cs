using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    // Adaptive music, vertical layering: a combat layer (soft kick on 1 and 3, brushed snare on 2 and 4, a
    // plucked bass pulse in eighths on the calm loop's chord roots) runs in step with the calm loop at zero
    // volume and fades in while creatures are aware of her (MonsterAlerts) or blows land, then fades out a few
    // seconds after it calms down. Same length and rate as Bgm's loop, kept sample-aligned. Unscaled time, so
    // hit stop never stalls a fade. Numbers: SfxProfile.BgmCombat.
    public class BgmLayers : MonoBehaviour
    {
        public static BgmLayers Instance { get; private set; }
        public AudioSource Combat { get; private set; }
        public static AudioClip CombatClip { get; private set; }
        public float Heat { get; private set; }
        public bool Wanted { get; private set; }
        public int Resyncs { get; private set; }

        float _lastSignal = -999f;

        void Awake()
        {
            Instance = this;
            Combat = gameObject.AddComponent<AudioSource>();
            Combat.playOnAwake = false; Combat.loop = true; Combat.spatialBlend = 0f; Combat.volume = 0f;
            if (CombatClip == null) CombatClip = MakeCombatLoop();
            Combat.clip = CombatClip;
        }

        void OnEnable() { Combatant.AnyDamaged += OnDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnDamaged; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (dmg > 0f) _lastSignal = Time.unscaledTime;
            if (killed && c != null) { if (c.IsPlayer) { _fightKills = 0; _herDown = true; } else _fightKills++; }
        }

        // The fight's tally, for the "all clear": creatures felled since the layer came up; her fall cancels it.
        int _fightKills;
        bool _herDown;
        public int FightKills => _fightKills;
        public int Clears { get; private set; }

        // The all-clear plays once, as the fight winds down (wanted -> not wanted), if she felled something and
        // wasn't felled herself.
        public static bool ShouldClear(bool wasWanted, bool nowWanted, int kills, bool herDown)
            => wasWanted && !nowWanted && kills > 0 && !herDown;

        public void MarkCombatForTest() { _lastSignal = Time.unscaledTime; }

        // One step of the fade: toward 1 over fadeIn seconds while wanted, toward 0 over fadeOut otherwise.
        public static float StepHeat(float heat, bool want, float dt, float fadeIn, float fadeOut)
        {
            float rate = want ? 1f / Mathf.Max(0.05f, fadeIn) : 1f / Mathf.Max(0.05f, fadeOut);
            return Mathf.MoveTowards(heat, want ? 1f : 0f, rate * Mathf.Max(0f, dt));
        }

        void Update()
        {
            var P = Sfx.Profile;
            var calm = Bgm.Source;
            if (calm == null) return;
            float now = Time.unscaledTime;
            var alerts = Morion.MonsterAlerts.Instance;
            if (alerts != null && alerts.AwareCount > 0) _lastSignal = now;
            bool was = Wanted;
            Wanted = P.BgmCombatEnabled && now - _lastSignal < Mathf.Max(0f, P.BgmCombatHold);
            if (was && !Wanted)
            {
                if (ShouldClear(was, Wanted, _fightKills, _herDown)) { Sfx.PlayClear(); Clears++; }
                _fightKills = 0; _herDown = false;
            }
            else if (!was && Wanted) { _fightKills = 0; _herDown = false; }
            Heat = StepHeat(Heat, Wanted, Time.unscaledDeltaTime, P.BgmCombatFadeIn, P.BgmCombatFadeOut);
            float k = Heat * Heat * (3f - 2f * Heat);
            Combat.volume = P.BgmCombatVolume * k;
            calm.volume = P.BgmCalmVolume * Mathf.Lerp(1f, P.BgmCalmInCombat, k);

            // keep the layer on the calm loop's beat
            if (calm.isPlaying && !Combat.isPlaying) { Combat.timeSamples = calm.timeSamples; Combat.Play(); }
            else if (!calm.isPlaying && Combat.isPlaying) Combat.Pause();
            if (calm.isPlaying && Combat.isPlaying && CombatClip.samples == calm.clip.samples
                && Mathf.Abs(Combat.timeSamples - calm.timeSamples) > Bgm.Rate / 20)
            {
                Combat.timeSamples = calm.timeSamples; Resyncs++;
            }
        }

        public float DriftSeconds
        {
            get
            {
                var calm = Bgm.Source;
                if (calm == null || Combat == null) return -1f;
                return Mathf.Abs(Combat.timeSamples - calm.timeSamples) / (float)Bgm.Rate;
            }
        }

        static AudioClip MakeCombatLoop()
        {
            int rate = Bgm.Rate;
            int n = Mathf.RoundToInt(Bgm.LoopSeconds * rate);
            var data = new float[n];
            var roots = new[] { 65.41f, 49.00f, 55.00f, 43.65f };   // C G A F, an octave under the calm bass
            var rng = new System.Random(7);
            float lp = 0f, slow = 0f, peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                int ci = Mathf.Min(3, (int)(t / 4f));
                float beat = t % 1f;          // one bar = 2 s, a beat every half second
                float v = 0f;
                // soft kick on 1 and 3
                if (beat < 0.25f)
                {
                    float f = Mathf.Lerp(95f, 48f, Mathf.Clamp01(beat / 0.12f));
                    v += Mathf.Sin(2f * Mathf.PI * f * beat) * Mathf.Exp(-beat / 0.07f) * 0.8f;
                }
                // brushed snare on 2 and 4: band-passed noise
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.35f * (x - lp); slow += 0.04f * (x - slow);
                float sb = beat - 0.5f;
                if (sb >= 0f && sb < 0.2f) v += (lp - slow) * Mathf.Exp(-sb / 0.05f) * 0.9f;
                // plucked bass pulse in eighths on the chord root
                float e = t % 0.25f;
                float rootF = roots[ci];
                v += (Mathf.Sin(2f * Mathf.PI * rootF * e) + 0.35f * Mathf.Sin(4f * Mathf.PI * rootF * e)) * Mathf.Exp(-e / 0.09f) * Mathf.Clamp01(e / 0.004f) * 0.45f;
                // soft click-free edges of each chord span
                float lt = t - ci * 4f;
                v *= Mathf.Clamp01(lt / 0.01f) * Mathf.Clamp01((4f - lt) / 0.01f);
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            if (peak > 0.001f) { float g = 0.5f / peak; for (int i = 0; i < n; i++) data[i] *= g; }
            var clip = AudioClip.Create("bgm_combat_layer", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
