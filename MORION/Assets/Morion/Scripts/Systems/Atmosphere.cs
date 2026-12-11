using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    // Living-world layer: drifting pollen by day / fireflies by night, trees swaying in the wind,
    // and a soft warm light that follows the heroine after dark.
    public class Atmosphere : MonoBehaviour
    {
        struct Tree { public Transform T; public Vector3 Pos, Base; public Quaternion Rot; public float Phase; }

        readonly List<Tree> _trees = new List<Tree>();
        ParticleSystem _motes;
        Light _lantern;
        Transform _player;
        float _emit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Atmosphere").AddComponent<Atmosphere>();

        void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) _player = p.transform;

            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (!t.name.StartsWith("TreeHD_")) continue;
                var r = t.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                var b = r.bounds;
                _trees.Add(new Tree { T = t, Pos = t.position, Rot = t.rotation, Base = new Vector3(b.center.x, b.min.y, b.center.z), Phase = b.center.x * 0.37f + b.center.z * 0.21f });
            }

            var feel = Combat.HitFeedback.Instance;
            if (feel != null && feel.Data != null && feel.Data.SparkMaterial != null) BuildMotes(feel.Data.SparkMaterial);

            var lg = new GameObject("HeroLantern");
            lg.transform.SetParent(transform, false);
            _lantern = lg.AddComponent<Light>();
            _lantern.type = LightType.Point;
            _lantern.color = new Color(1f, 0.78f, 0.5f);
            _lantern.range = 7f;
            _lantern.intensity = 0f;
        }

        void BuildMotes(Material additive)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            _motes = go.AddComponent<ParticleSystem>();
            _motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _motes.main;
            main.loop = true; main.playOnAwake = false; main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = _motes.emission; emission.enabled = false;
            var shape = _motes.shape; shape.enabled = false;
            var noise = _motes.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.5f;
            var color = _motes.colorOverLifetime; color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.black, 0f), new GradientColorKey(Color.white, 0.25f), new GradientColorKey(Color.white, 0.7f), new GradientColorKey(Color.black, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            color.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(additive);
            mat.SetTexture("_BaseMap", SoftDot());
            r.sharedMaterial = mat;
            _motes.Play();
        }

        static Texture2D _dot;

        public static Texture2D SoftDot()
        {
            if (_dot != null) return _dot;
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
                    tex.SetPixel(x, y, new Color(a, a, a, a));
                }
            tex.Apply();
            return _dot = tex;
        }

        void Update()
        {
            float t = Time.time;
            float gust = 0.7f + 0.5f * Mathf.PerlinNoise(t * 0.15f, 0.3f);
            foreach (var tree in _trees)
            {
                if (tree.T == null) continue;
                float a = Mathf.Sin(t * 1.3f + tree.Phase) * 1.1f * gust;
                float b = Mathf.Sin(t * 2.1f + tree.Phase * 1.7f) * 0.5f * gust;
                var q = Quaternion.Euler(b, 0f, a);
                tree.T.SetPositionAndRotation(tree.Base + q * (tree.Pos - tree.Base), q * tree.Rot);
            }

            if (_player == null) return;
            var day = DayNightCycle.Instance;
            float night = day != null ? Mathf.Clamp01(-Mathf.Sin(day.Time01 * Mathf.PI * 2f) * 2f + 0.25f) : 0f;
            _lantern.intensity = night * 4f;
            _lantern.transform.position = _player.position + new Vector3(0f, 2.1f, -0.6f);

            if (_motes == null) return;
            _emit += Time.deltaTime * 14f;
            while (_emit >= 1f)
            {
                _emit -= 1f;
                bool firefly = night > 0.5f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = _player.position + new Vector3(Random.Range(-9f, 9f), Random.Range(0.3f, 3f), Random.Range(-6f, 9f)),
                    velocity = new Vector3(Random.Range(0.1f, 0.5f) * gust, Random.Range(-0.05f, 0.2f), Random.Range(-0.15f, 0.15f)),
                    startLifetime = Random.Range(3f, 6f),
                    startSize = firefly ? Random.Range(0.09f, 0.17f) : Random.Range(0.04f, 0.09f),
                    startColor = firefly ? new Color(0.9f, 1f, 0.35f) : new Color(0.75f, 0.68f, 0.45f),
                };
                _motes.Emit(ep, 1);
            }
        }
    }
}
