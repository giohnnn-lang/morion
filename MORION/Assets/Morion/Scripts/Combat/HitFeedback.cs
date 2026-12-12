using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Central combat feel: hit stop, camera shake, flash overlay (fading, HitFeedback.FlashFade), squash punch, spark burst (stronger along a hit chain, HitFeedback.Chain).
    // Listens to Combatant.AnyDamaged so every damage source (melee, skills, projectiles, monsters) gets it.
    public partial class HitFeedback : MonoBehaviour
    {
        public HitFeelData Data;
        public static HitFeedback Instance { get; private set; }

        public float HitStopEndRealtime { get; private set; }
        public int ActiveFlashes => _flashes.Count;
        public ParticleSystem Sparks => _sparks;

        class Flash { public Renderer R; public Material[] Original; public Material Overlay; public float EndRealtime; }
        partial void FlashFadeStep(Flash f, float now);   // HitFeedback.FlashFade
        partial void FlashFadeClear(Flash f);
        private readonly List<Flash> _flashes = new();
        private ParticleSystem _sparks;
        private bool _stopping;

        void Awake()
        {
            Instance = this;
            if (Data == null) Data = Resources.Load<HitFeelData>("MorionFeel/HitFeel");
            if (Data == null) Data = ScriptableObject.CreateInstance<HitFeelData>();
            EnsureSparks();
        }

        void OnEnable() { Combatant.AnyDamaged += OnDamaged; }
        void OnDisable()
        {
            Combatant.AnyDamaged -= OnDamaged;
            if (_stopping && !Morion.PauseMenu.IsOpen) Time.timeScale = 1f;
            _stopping = false;
            foreach (var f in _flashes) if (f.R != null) { FlashFadeClear(f); f.R.sharedMaterials = f.Original; }
            _flashes.Clear();
        }

        void EnsureSparks()
        {
            if (_sparks != null) return;
            var go = new GameObject("HitSparks");
            go.transform.SetParent(transform, false);
            _sparks = go.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparks.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;          // sparks keep flying during hit stop
            main.maxParticles = 512;
            main.gravityModifier = 0.6f;
            var emission = _sparks.emission; emission.enabled = false;
            var shape = _sparks.shape; shape.enabled = false;
            var size = _sparks.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f; r.lengthScale = 1.5f;
            if (Data.SparkMaterial != null)
            {
                // round glowing dots; without a texture the particles show as paper squares
                var mat = new Material(Data.SparkMaterial);
                mat.SetTexture("_BaseMap", Morion.Systems.Atmosphere.SoftDot());
                r.sharedMaterial = mat;
            }
        }

        void OnDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null) return;
            if (dmg > 0f) Morion.Systems.Sfx.PlayHit(crit, killed, c.IsPlayer ? null : c.GetComponent<MonsterAI>()?.Data?.Id);
            if (c.IsPlayer)
            {
                if (dmg > 0f) ChainBreak();   // HitFeedback.Chain: her chain ends when she is hit
                ShakeCamera(Data.ShakePlayerHit);
                if (dmg > 0f) KickCamera(c.LastHitDirection, Data.KickPlayerHit);
                FlashRenderers(c, Data.PlayerFlashMaterial);
                return;
            }
            if (dmg <= 0f) return; // fully absorbed
            float stop = killed ? Data.HitStopKill : crit ? Data.HitStopCrit : Data.HitStopNormal;
            float shake = killed ? Data.ShakeKill : crit ? Data.ShakeCrit : Data.ShakeNormal;
            int count = killed ? Data.SparksKill : crit ? Data.SparksCrit : Data.SparksNormal;
            Color col = killed ? Data.KillColor : crit ? Data.CritColor : Data.SparkColor;
            ApplyChain(ref stop, ref shake, ref count);   // HitFeedback.Chain: quick follow-up hits land harder
            float finalPunch = ApplyFinalKill(c, killed, ref stop, ref shake);   // HitFeedback.FinalKill: last one close by
            HitStop(stop);
            ShakeCamera(shake);
            KickCamera(c.LastHitDirection, killed ? Data.KickKill : crit ? Data.KickCrit : Data.KickNormal);
            FlashRenderers(c, Data.FlashMaterial);
            PunchVisual(c);
            ShudderVictim(c, stop, crit);   // HitFeedback.Shudder: the body shakes along the blow during the stop
            Burst(HitPoint(c), count, col);
            CombatFx.ImpactLight(HitPoint(c), col, killed ? 7f : crit ? 5f : 3f);
            if (crit || killed)
            {
                CombatFx.Ring(c.transform.position, col, killed ? 2.2f : 1.5f);
                var main = UnityEngine.Camera.main;
                var follow = main != null ? main.GetComponent<Morion.Camera.QuarterViewCamera>() : null;
                if (follow != null) follow.Punch(Mathf.Max(killed ? 3.5f : 2f, finalPunch));
            }
        }

        public static Vector3 HitPoint(Combatant c)
        {
            var cc = c.GetComponent<CharacterController>();
            return cc != null ? c.transform.TransformPoint(cc.center) : c.transform.position + Vector3.up * 0.8f;
        }

        public void HitStop(float realSeconds)
        {
            if (realSeconds <= 0f || Morion.PauseMenu.IsOpen) return;   // never touch time while the game is paused
            HitStopEndRealtime = Mathf.Max(HitStopEndRealtime, Time.realtimeSinceStartup + realSeconds);
            if (!_stopping) { _stopping = true; Time.timeScale = Data.HitStopTimeScale; }
        }

        public void ShakeCamera(float amplitude)
        {
            var cam = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.GetComponent<Morion.Camera.QuarterViewCamera>() : null;
            if (cam != null) cam.Shake(amplitude, Data.ShakeDuration);
        }

        // Directional jolt along the hit (needs QuarterViewCamera.Kick); no-op without a direction.
        public void KickCamera(Vector3 dir, float meters)
        {
            var cam = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.GetComponent<Morion.Camera.QuarterViewCamera>() : null;
            if (cam != null) cam.Kick(dir, meters);
        }

        public void FlashRenderers(Combatant c, Material overlay)
        {
            if (overlay == null) return;
            float end = Time.realtimeSinceStartup + Data.FlashDuration;
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                var existing = _flashes.Find(f => f.R == r);
                if (existing != null) { existing.EndRealtime = end; continue; }
                var orig = r.sharedMaterials;
                var withFlash = new Material[orig.Length + 1];
                orig.CopyTo(withFlash, 0);
                withFlash[orig.Length] = overlay; // extra material re-draws the last submesh additively
                r.sharedMaterials = withFlash;
                _flashes.Add(new Flash { R = r, Original = orig, Overlay = overlay, EndRealtime = end });
            }
        }

        public void PunchVisual(Combatant c)
        {
            var p = c.GetComponent<HitPunch>();
            if (p == null) p = c.gameObject.AddComponent<HitPunch>();
            p.SetWobble(Data.PunchWobbleShare, Data.PunchWobbleHz, Data.PunchWobbleSeconds);
            p.Kick(Data.PunchDuration, Data.PunchScale);
        }

        public void Burst(Vector3 pos, int count, Color color)
        {
            EnsureSparks();
            if (!_sparks.isPlaying) _sparks.Play(); // must run before Emit: Play() on a stopped system clears particles
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;
                ep.position = pos;
                ep.velocity = dir.normalized * Data.SparkSpeed * Random.Range(0.6f, 1.3f);
                ep.startLifetime = Data.SparkLifetime * Random.Range(0.7f, 1.2f);
                ep.startSize = Data.SparkSize * Random.Range(0.7f, 1.3f);
                ep.startColor = color;
                _sparks.Emit(ep, 1);
            }
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            // end of the hit stop: back to normal speed, unless the pause menu opened meanwhile (it owns time then;
            // setting 1 here would let the game run on under the pause menu)
            if (_stopping && now >= HitStopEndRealtime) { _stopping = false; if (!Morion.PauseMenu.IsOpen) Time.timeScale = 1f; }

            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                var f = _flashes[i];
                if (f.R == null) { _flashes.RemoveAt(i); continue; }
                if (now >= f.EndRealtime) { FlashFadeClear(f); f.R.sharedMaterials = f.Original; _flashes.RemoveAt(i); }
                else FlashFadeStep(f, now);   // HitFeedback.FlashFade: hold, then fade
            }

        }
    }
}
