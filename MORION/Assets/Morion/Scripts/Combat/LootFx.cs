using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // Drop presentation (the item itself is already granted by GameLoop): the icon pops up where the
    // monster fell inside a rarity-colored light beam, bobs, then flies into the player and vanishes.
    public class LootFx : MonoBehaviour
    {
        public static readonly List<LootFx> Active = new();
        static Material _iconMat, _beamMat;
        static Mesh _quad;

        const float PopTime = 0.35f, HoldTime = 0.9f, FlyTime = 0.45f;

        Transform _icon, _beam, _target;
        Material _beamInst;
        Vector3 _origin;
        Color _beamColor;
        float _t;

        public static LootFx Spawn(Vector3 pos, ItemInstance item, Transform target, float delay = 0f)
        {
            if (item?.Data == null) return null;
            if (_iconMat == null) _iconMat = Resources.Load<Material>("MorionLoot/LootIcon");
            if (_beamMat == null) _beamMat = Resources.Load<Material>("MorionLoot/LootBeam");
            if (_iconMat == null || _beamMat == null) return null;
            if (_quad == null) _quad = BuildQuad();

            var go = new GameObject($"LootFx_{item.Data.Id}");
            go.transform.position = pos;
            var fx = go.AddComponent<LootFx>();
            fx._origin = pos; fx._target = target; fx._t = -delay;

            var icon = new GameObject("Icon");
            icon.transform.SetParent(go.transform, false);
            icon.AddComponent<MeshFilter>().sharedMesh = _quad;
            var ir = icon.AddComponent<MeshRenderer>();
            var im = new Material(_iconMat);
            im.SetTexture("_BaseMap", Morion.IconLibrary.Item(item.Data));
            ir.sharedMaterial = im;
            ir.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx._icon = icon.transform;
            fx._icon.localScale = Vector3.zero;

            var beam = new GameObject("Beam");
            beam.transform.SetParent(go.transform, false);
            beam.AddComponent<MeshFilter>().sharedMesh = _quad;
            var br = beam.AddComponent<MeshRenderer>();
            fx._beamInst = new Material(_beamMat);
            fx._beamColor = Morion.IconLibrary.RarityColor(item.Data.Rarity) * 1.7f;
            fx._beamInst.SetColor("_BaseColor", Color.black);
            br.sharedMaterial = fx._beamInst;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx._beam = beam.transform;
            fx._beam.localScale = new Vector3(0.9f, 3.6f, 1f);
            fx._beam.localPosition = Vector3.up * 1.8f;

            Active.Add(fx);
            return fx;
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "LootQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        void Update() => Step(Time.deltaTime);

        // Public so tests can advance the effect deterministically.
        public void Step(float dt)
        {
            _t += dt;
            if (_t < 0f) return;
            var cam = UnityEngine.Camera.main;
            float total = PopTime + HoldTime;
            Vector3 hover = _origin + Vector3.up * 1.3f;
            float beamA;
            if (_t < PopTime)
            {
                float k = _t / PopTime;
                float e = 1f - (1f - k) * (1f - k);
                _icon.position = Vector3.Lerp(_origin + Vector3.up * 0.3f, hover, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.5f;
                _icon.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, e);
                beamA = k;
            }
            else if (_t < total)
            {
                float k = _t - PopTime;
                _icon.position = hover + Vector3.up * Mathf.Sin(k * 6f) * 0.08f;
                _icon.localScale = Vector3.one * 0.9f;
                beamA = 1f;
            }
            else
            {
                float k = Mathf.Clamp01((_t - total) / FlyTime);
                Vector3 dest = _target != null ? _target.position + Vector3.up * 1.0f : hover;
                _icon.position = Vector3.Lerp(hover, dest, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                _icon.localScale = Vector3.one * Mathf.Lerp(0.9f, 0.15f, k);
                beamA = 1f - k;
                if (k >= 1f) { Finish(); return; }
            }
            _beamInst.SetColor("_BaseColor", _beamColor * beamA);
            if (cam != null)
            {
                _icon.rotation = cam.transform.rotation;
                var flat = cam.transform.forward; flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f) _beam.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }
        }

        public bool Finished { get; private set; }

        void Finish()
        {
            Finished = true;
            Active.Remove(this);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Active.Remove(this);
            if (_beamInst != null) Destroy(_beamInst);
            if (_icon != null) Destroy(_icon.GetComponent<MeshRenderer>().sharedMaterial);
        }
    }
}
