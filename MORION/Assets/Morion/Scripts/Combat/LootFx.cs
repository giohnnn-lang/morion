using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // Drop presentation (the item itself is already granted by GameLoop). The item, shown as itself (its
    // cut-out icon, no card), pops out of the fallen monster in an arc, bounces onto the ground and rests there,
    // bobbing and swaying over a soft rarity-coloured glow with a contact shadow (rare+ also gets a short beam).
    // When she comes near (LootMagnetRadius) or after LootMaxWait it flies into her and vanishes.
    // Tunables: LookProfile.Loot*.
    public partial class LootFx : MonoBehaviour
    {
        public enum Phase { Waiting, Arc, Rest, Fly }
        public static readonly List<LootFx> Active = new();
        static Material _iconMat, _beamMat;
        static Mesh _quad;
        static Texture2D _disc;

        Transform _icon, _beam, _glow, _shadow, _target;
        Material _iconInst, _beamInst, _glowInst, _shadowInst;
        Vector3 _from, _land, _flyFrom;
        Color _rarity;
        float _t, _restT, _flyT, _seed, _size;
        bool _hasBeam;
        LookProfile L;

        public Phase State { get; private set; } = Phase.Waiting;
        public Vector3 LandPoint => _land;
        public Transform Icon => _icon;
        public bool Finished { get; private set; }

        public static LootFx Spawn(Vector3 pos, ItemInstance item, Transform target, float delay = 0f)
        {
            if (item?.Data == null) return null;
            if (_iconMat == null) _iconMat = Resources.Load<Material>("MorionLoot/LootIcon");
            if (_beamMat == null) _beamMat = Resources.Load<Material>("MorionLoot/LootBeam");
            if (_iconMat == null || _beamMat == null) return null;
            if (_quad == null) _quad = BuildQuad();
            if (_disc == null) _disc = BuildDisc();

            var go = new GameObject($"LootFx_{item.Data.Id}");
            go.transform.position = pos;
            var fx = go.AddComponent<LootFx>();
            var dir = LookDirector.Instance;
            fx.L = dir != null && dir.Data != null ? dir.Data : LookProfile.LoadOrDefault();
            fx._target = target; fx._t = -delay; fx._seed = Random.value * 10f;
            fx._size = Mathf.Max(0.2f, fx.L.LootItemSize);
            fx._rarity = Morion.IconLibrary.RarityColor(item.Data.Rarity);
            fx._from = pos + Vector3.up * 0.7f;
            Vector2 sc = Random.insideUnitCircle * fx.L.LootScatter;
            Vector3 flat = pos + new Vector3(sc.x, 0f, sc.y);
            fx._land = new Vector3(flat.x, GroundY(flat, pos.y), flat.z);

            fx._icon = Part(go.transform, "Item", _iconMat, out fx._iconInst);
            fx._iconInst.SetTexture("_BaseMap", Morion.IconLibrary.Item(item.Data));
            fx._iconInst.SetColor("_BaseColor", Color.white);
            fx._icon.localScale = Vector3.zero;

            fx._shadow = Part(go.transform, "Shadow", _iconMat, out fx._shadowInst);
            fx._shadowInst.SetTexture("_BaseMap", _disc);
            fx._shadowInst.SetColor("_BaseColor", new Color(0.15f, 0.1f, 0.08f, 0f));
            fx._shadow.rotation = Quaternion.Euler(90f, 0f, 0f);

            fx._glow = Part(go.transform, "Glow", _beamMat, out fx._glowInst);
            fx._glowInst.SetTexture("_BaseMap", _disc);
            fx._glowInst.SetColor("_BaseColor", Color.black);
            fx._glow.rotation = Quaternion.Euler(90f, 0f, 0f);

            fx._hasBeam = (int)item.Data.Rarity >= fx.L.LootBeamMinRarity;
            fx._beam = Part(go.transform, "Beam", _beamMat, out fx._beamInst);
            fx._beamInst.SetColor("_BaseColor", Color.black);
            fx._beam.gameObject.SetActive(fx._hasBeam);

            Active.Add(fx);
            fx.Place();
            return fx;
        }

        static Transform Part(Transform parent, string name, Material mat, out Material inst)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            inst = new Material(mat);
            r.sharedMaterial = inst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static float GroundY(Vector3 p, float fallback)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return float.IsNegativeInfinity(best) ? fallback : best;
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

        // Soft round spot (white, alpha and brightness falling off to the rim) for the glow and the shadow.
        static Texture2D BuildDisc()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LootDisc" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color(a, a, a, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        partial void Landed();
        partial void StepFloat(float dt);
        partial void NoteArrived();

        void Update() => Step(Time.deltaTime);

        // Public so tests can advance the effect deterministically.
        public void Step(float dt)
        {
            if (Finished) return;
            _t += dt;
            if (_t < 0f) { State = Phase.Waiting; return; }
            if (State == Phase.Waiting) State = Phase.Arc;
            if (State == Phase.Arc && _t >= L.LootArcTime) { State = Phase.Rest; _restT = 0f; Landed(); }
            if (State == Phase.Rest)
            {
                _restT += dt;
                StepFloat(dt);
                bool near = false;
                if (_target != null)
                {
                    Vector3 d = _target.position - _land; d.y = 0f;
                    near = d.magnitude <= L.LootMagnetRadius;
                }
                if ((near && _restT > 0.3f) || _restT >= L.LootMaxWait) { State = Phase.Fly; _flyT = 0f; _flyFrom = _icon.position; }
            }
            if (State == Phase.Fly)
            {
                _flyT += dt;
                if (_flyT >= L.LootFlyTime) { NoteArrived(); Finish(); return; }
            }
            Place();
        }

        void Place()
        {
            var cam = UnityEngine.Camera.main;
            float rest = L.LootRestHeight;
            Vector3 restPos = _land + Vector3.up * rest;
            Vector3 pos; float scale, sway = 0f, glowA, beamA, shadowA;
            switch (State)
            {
                case Phase.Arc:
                {
                    float k = Mathf.Clamp01(_t / Mathf.Max(0.05f, L.LootArcTime));
                    pos = Vector3.Lerp(_from, restPos, k) + Vector3.up * (4f * k * (1f - k) * L.LootArcHeight);
                    scale = Mathf.Lerp(0.35f, 1f, 1f - (1f - k) * (1f - k));
                    sway = (1f - k) * 220f * (Mathf.Sin(_seed) > 0f ? 1f : -1f) * k; // tumbles, settles upright
                    glowA = k * 0.5f; beamA = 0f; shadowA = k;
                    break;
                }
                case Phase.Rest:
                {
                    float bounce = Mathf.Exp(-_restT * 9f) * Mathf.Abs(Mathf.Sin(_restT * 18f)) * 0.18f;
                    pos = restPos + Vector3.up * (bounce + Mathf.Sin((_restT + _seed) * 2.6f) * L.LootBobHeight);
                    float squash = Mathf.Exp(-_restT * 10f) * 0.18f;
                    scale = 1f;
                    _icon.localScale = new Vector3(_size * (1f + squash), _size * (1f - squash), 1f);
                    sway = Mathf.Sin((_restT + _seed) * 1.7f) * L.LootSwayDeg;
                    float pulse = 0.85f + 0.15f * Mathf.Sin((_restT + _seed) * 3.1f);
                    glowA = Mathf.Clamp01(_restT * 4f) * pulse; beamA = Mathf.Clamp01(_restT * 3f); shadowA = 1f;
                    break;
                }
                case Phase.Fly:
                {
                    float k = Mathf.Clamp01(_flyT / Mathf.Max(0.05f, L.LootFlyTime));
                    Vector3 dest = _target != null ? _target.position + Vector3.up * 1.0f : restPos;
                    pos = Vector3.Lerp(_flyFrom, dest, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.7f;
                    scale = Mathf.Lerp(1f, 0.2f, k * k);
                    glowA = 1f - k; beamA = 1f - k; shadowA = 1f - k;
                    break;
                }
                default:
                    pos = _from; scale = 0f; glowA = beamA = shadowA = 0f; break;
            }
            _icon.position = pos;
            if (State != Phase.Rest) _icon.localScale = Vector3.one * (_size * scale);
            if (cam != null) _icon.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, sway);

            float g = L.LootGlowRadius * 2f;
            _glow.position = _land + Vector3.up * 0.03f; _glow.localScale = new Vector3(g, g, 1f);
            _glowInst.SetColor("_BaseColor", _rarity * (L.LootGlowStrength * glowA));
            float h = Mathf.Max(0f, pos.y - _land.y);
            float s = _size * Mathf.Lerp(0.9f, 0.5f, Mathf.Clamp01(h / 2f));
            _shadow.position = _land + Vector3.up * 0.02f; _shadow.localScale = new Vector3(s, s * 0.8f, 1f);
            _shadowInst.SetColor("_BaseColor", new Color(0.15f, 0.1f, 0.08f, 0.45f * shadowA * WaterShadow() * Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(h / 2f))));
            if (_hasBeam)
            {
                _beam.localScale = new Vector3(0.55f, L.LootBeamHeight, 1f);
                _beam.position = _land + Vector3.up * (L.LootBeamHeight * 0.5f);
                _beamInst.SetColor("_BaseColor", _rarity * (1.2f * beamA));
                if (cam != null)
                {
                    var flat = cam.transform.forward; flat.y = 0f;
                    if (flat.sqrMagnitude > 0.0001f) _beam.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                }
            }
        }

        void Finish()
        {
            Finished = true;
            Active.Remove(this);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Active.Remove(this);
            if (_iconInst != null) Destroy(_iconInst);
            if (_beamInst != null) Destroy(_beamInst);
            if (_glowInst != null) Destroy(_glowInst);
            if (_shadowInst != null) Destroy(_shadowInst);
        }
    }
}
