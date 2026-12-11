using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    // Cut grass flies when a swing's blade point is over the grass field: one short raycast down from the point
    // must land on the field's own ground (flat enough to grow grass) inside the drawn radius. The bits are
    // their own small opaque particle slivers in two greens (not the glowing hit sparks). Creatures and
    // villagers standing at the point are looked through, since most swings land on one.
    public partial class GrassField
    {
        static readonly RaycastHit[] ClipHits = new RaycastHit[8];

        ParticleSystem _clipPs;

        public static int ClipBursts { get; private set; }
        public int ClipParticlesAlive => _clipPs != null ? _clipPs.particleCount : 0;
        public static int LastClipCount { get; private set; }

        // True when `p` is over grass that is drawn now; `ground` = the point on the ground under it.
        public static bool OverGrass(Vector3 p, Transform self, out Vector3 ground)
        {
            ground = p;
            var g = Instance;
            if (g == null || g._groundCol == null) return false;
            var D = g.Data;
            if (!D.GrassEnabled) return false;
            float dx = p.x - g.Focus.x, dz = p.z - g.Focus.z;
            if (dx * dx + dz * dz > D.GrassRadius * D.GrassRadius) return false;
            if (WaterPonds.Covers(p.x, p.z, D.WaterGrassMargin)) return false;   // no grass grows in or right by a pond
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, ClipHits, 3f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool onGrass = false;
            for (int i = 0; i < n; i++)
            {
                var c = ClipHits[i].collider;
                if (c == null || (self != null && c.transform.IsChildOf(self))) continue;
                if (c.GetComponentInParent<Combatant>() != null || c.GetComponentInParent<NpcLife>() != null) continue;   // the creature being hit stands on the grass, it is not the ground
                if (ClipHits[i].distance >= best) continue;
                best = ClipHits[i].distance;
                onGrass = c == g._groundCol && ClipHits[i].normal.y >= D.GrassMinUp;
                ground = ClipHits[i].point;
            }
            return onGrass;
        }

        // A spot on the drawn grass near `centre`: `centre` itself, else rings 2 m apart in 16 directions out to
        // `maxR` (the heroine may stand on a path or plaza). Used by the self-tests.
        public static bool FindGrassNear(Vector3 centre, float maxR, Transform self, out Vector3 spot, out Vector3 ground)
        {
            spot = centre;
            if (OverGrass(spot, self, out ground)) return true;
            for (float r = 2f; r < maxR; r += 2f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    spot = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (OverGrass(spot, self, out ground)) return true;
                }
            spot = centre;
            return false;
        }

        // How many bits a swing throws: swing 2 is the finisher, -1 the spin skill.
        public static int ClipsFor(Morion.Data.LookProfile D, int swing)
        {
            if (D == null || !D.GrassClipsEnabled) return 0;
            return Mathf.Max(0, swing < 0 ? D.GrassClipsSkill : swing == 2 ? D.GrassClipsFinisher : D.GrassClips);
        }

        // Throw clippings at the blade point if it is over grass; returns how many were thrown.
        public static int Clip(Vector3 point, int swing, Transform self)
        {
            var g = Instance;
            if (g == null) return 0;
            var D = g.Data;
            int count = ClipsFor(D, swing);
            if (count <= 0 || !OverGrass(point, self, out var ground)) return 0;
            LastClipCount = count;
            ClipBursts++;
            g.EmitClips(ground + Vector3.up * Mathf.Max(0f, D.GrassClipLift), count, D);
            return count;
        }
        // Cut grass: small opaque green slivers (unlit particle quads stretched along their flight) that pop up
        // and out, tumble down under gravity and shrink away; half fresh tip green, half darker stem green.
        void EmitClips(Vector3 at, int count, Morion.Data.LookProfile D)
        {
            if (count <= 0 || !EnsureClipSystem()) return;
            if (!_clipPs.isPlaying) _clipPs.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector2 flat = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f);
                ep.position = at + new Vector3(flat.x, 0f, flat.y) * 0.12f;
                ep.velocity = new Vector3(flat.x, 0f, flat.y) * D.GrassClipSpeed + Vector3.up * D.GrassClipUp * Random.Range(0.7f, 1.2f);
                ep.startLifetime = Mathf.Max(0.1f, D.GrassClipLife) * Random.Range(0.8f, 1.2f);
                ep.startSize = Mathf.Max(0.005f, D.GrassClipSize) * Random.Range(0.7f, 1.3f);
                ep.startColor = (i % 2 == 0) ? D.GrassClipColor : D.GrassClipColorDark;
                _clipPs.Emit(ep, 1);
            }
        }

        bool EnsureClipSystem()
        {
            if (_clipPs != null) return true;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return false;
            var go = new GameObject("GrassClippings");
            go.transform.SetParent(transform, false);
            _clipPs = go.AddComponent<ParticleSystem>();
            _clipPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _clipPs.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;
            main.gravityModifier = Data.GrassClipGravity;
            var emission = _clipPs.emission; emission.enabled = false;
            var shape = _clipPs.shape; shape.enabled = false;
            var size = _clipPs.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0f)));
            var drag = _clipPs.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.5f; drag.limit = 99f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f; r.lengthScale = 2.2f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial = new Material(sh) { name = "GrassClippings" };
            return true;
        }
    }
}
