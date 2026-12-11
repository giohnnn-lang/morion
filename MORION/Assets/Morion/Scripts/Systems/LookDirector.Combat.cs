using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Morion.Combat;

namespace Morion.Systems
{
    // Combat layer of the grade: a red vignette + chromatic aberration pulse when the heroine is hit, a slow
    // heartbeat vignette with draining colour at low HP, and a tiny exposure flash when she kills a monster.
    // Real-time fades, so hit stop does not hold the screen red.
    public partial class LookDirector
    {
        ChromaticAberration _chroma;
        float _bChroma, _hurt, _kill, _low, _beatPhase, _findPlayerTimer;
        Combatant _player;
        bool _subscribed;

        public float ChromaticIntensity => _chroma != null ? _chroma.intensity.value : 0f;
        public float HurtPulse => _hurt;
        public float LowHpAmount => _low;
        public int HeartBeats { get; private set; }   // heartbeat sounds played (tests)

        // Did a phase going prev -> now (each 0..1, wrapping) pass `at`?
        public static bool PhaseCrossed(float prev, float now, float at)
        {
            if (now >= prev) return prev < at && now >= at;
            return prev < at || now >= at;   // wrapped past 1
        }
        [System.NonSerialized] public float? LowHpFractionOverride;   // self-tests: pretend the heroine is at this HP fraction

        partial void BindCombat(VolumeProfile p)
        {
            _chroma = Get<ChromaticAberration>(p);
            _bChroma = _chroma.intensity.value;
            if (!_subscribed) { Combatant.AnyDamaged += OnAnyDamaged; _subscribed = true; }
        }

        void OnDisable()
        {
            if (_subscribed) { Combatant.AnyDamaged -= OnAnyDamaged; _subscribed = false; }
        }

        void OnAnyDamaged(Combatant target, float dmg, bool crit, bool killed)
        {
            if (target == null || dmg <= 0f) return;
            if (target.IsPlayer) { if (!LowHpFractionOverride.HasValue) PulseHurt(crit); }   // a self-test holds the screen
            else if (killed && Data.KillFlashEnabled) _kill = 1f;
        }

        public void PulseHurt(bool crit)
        {
            if (!Data.HurtPulseEnabled) return;
            _hurt = Mathf.Max(_hurt, crit ? Data.HurtCritMul : 1f);
        }

        float PlayerHpFraction()
        {
            if (LowHpFractionOverride.HasValue) return LowHpFractionOverride.Value;
            if (_player == null)
            {
                _findPlayerTimer -= Time.unscaledDeltaTime;
                if (_findPlayerTimer > 0f) return 1f;
                _findPlayerTimer = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c; break; }
                if (_player == null) return 1f;
            }
            if (_player.IsDead || _player.MaxHP <= 0f) return 1f;   // death has its own screen
            return Mathf.Clamp01(_player.HP / _player.MaxHP);
        }

        partial void ComposeCombat(float dt, ref float exposure, ref float saturation, ref float vignette, ref Color vignetteColor)
        {
            var D = Data;
            if (_chroma == null) return;
            _hurt = Mathf.MoveTowards(_hurt, 0f, dt / Mathf.Max(0.02f, D.HurtPulseSeconds));
            _kill = Mathf.MoveTowards(_kill, 0f, dt / Mathf.Max(0.02f, D.KillFlashSeconds));
            float frac = PlayerHpFraction();
            float lowTarget = D.LowHpEnabled && frac < D.LowHpThreshold ? 1f - frac / D.LowHpThreshold : 0f;
            _low = Mathf.MoveTowards(_low, Mathf.Clamp01(lowTarget), dt * 1.5f);
            float prevPhase = _beatPhase;
            _beatPhase = Mathf.Repeat(_beatPhase + dt * D.LowHpBeatHz, 1f);
            var S = Sfx.Profile;
            if (S != null && S.HeartbeatEnabled && _low > S.HeartbeatMinLow && dt > 0f && PhaseCrossed(prevPhase, _beatPhase, S.HeartbeatPhase))
            {
                Sfx.PlayHeart(_low);
                HeartBeats++;
            }

            // Heartbeat: a quick double thump (lub-dub), then rest.
            float b1 = Mathf.Exp(-Mathf.Pow((_beatPhase - 0.08f) / 0.05f, 2f));
            float b2 = Mathf.Exp(-Mathf.Pow((_beatPhase - 0.26f) / 0.06f, 2f)) * 0.6f;
            float beat = Mathf.Clamp01(b1 + b2);

            float hurt = _hurt > 0f ? Mathf.Pow(Mathf.Min(_hurt, 1.5f), 1.5f) : 0f;   // eased fade
            float low = _low * (1f - D.LowHpBeatShare + D.LowHpBeatShare * beat);
            vignette += hurt * D.HurtVignette + low * D.LowHpVignette;
            float red = Mathf.Clamp01(Mathf.Max(hurt, _low * 0.85f));
            vignetteColor = Color.Lerp(vignetteColor, D.HurtVignetteColor, red);
            saturation += _low * D.LowHpDesaturation;
            exposure += _kill * _kill * D.KillFlashExposure;
            _chroma.intensity.Override(Mathf.Clamp01(_bChroma + hurt * D.HurtChromatic));
        }
    }
}
