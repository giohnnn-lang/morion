using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // Worn gear shows on the heroine, built from code and attached to her bones (her own model is untouched):
    // - Head: a circlet sits around her head (a vine with leaves for leafy items, a band with small gems
    //   otherwise), in the item's colour.
    // - Accessory: a charm hangs at her hip on a short cord and swings with her; ring items glow softly at her
    //   left hand instead.
    // - Weapon / shield: the held sword and the shield take on a share of the item colour; rare+ weapons shed a
    //   few glowing motes.
    // - Putting a piece on plays a rarity ring at her feet and sparkles at the new piece.
    // Called from PlayerController.ApplyEquipTint. Tunables: LookProfile.Circlet*/Charm*/GearTint*/WeaponAura*/EquipBurst*.
    public partial class EquipLook : MonoBehaviour
    {
        Transform _head, _hip, _handR, _handL;
        float _height = 1.6f, _headH = 0.35f;
        GameObject _circlet, _charm, _ringGlow;
        Transform _charmBob, _charmCord;
        Vector3 _bobPos, _bobVel;
        readonly List<Mote> _motes = new();
        readonly Dictionary<ItemSlot, string> _worn = new();
        Material _glowMat;
        public int Bursts { get; private set; }
        public GameObject Circlet => _circlet;
        public GameObject Charm => _charm;
        public GameObject RingGlow => _ringGlow;
        public Transform Head => _head;
        public Transform CharmBob => _charmBob;
        public float HeroHeight => _height;

        struct Mote { public Transform T; public Material M; public Mesh Q; public Vector3 Vel; public float Age, Life; public Color C; public bool Aura; }

        static LookProfile Look
        {
            get
            {
                var d = LookDirector.Instance;
                return d != null && d.Data != null ? d.Data : LookProfile.LoadOrDefault();
            }
        }

        void FindBones()
        {
            if (_head != null) return;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Head" && t.GetComponent<Renderer>() == null) _head = t;
                else if ((t.name == "Hip" || t.name == "Pelvis") && _hip == null) _hip = t;
                else if (t.name == "R_Hand") _handR = t;
                else if (t.name == "L_Hand") _handL = t;
            }
            FitGearProportions();
            SkinnedMeshRenderer body = null; int best = 0;
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (s.sharedMesh != null && s.sharedMesh.vertexCount > best) { best = s.sharedMesh.vertexCount; body = s; }
            if (body != null)
            {
                var b = body.bounds;
                _height = Mathf.Max(0.5f, b.max.y - transform.position.y);
                if (_head != null) _headH = Mathf.Clamp(b.max.y - _head.position.y, 0.12f, _height * 0.5f);
            }
        }

        public void Apply(GameState st)
        {
            FindBones();
            var L = Look;
            bool on = L.EquipLookEnabled && st != null;
            var head = on ? st.GetEquipped(ItemSlot.Head) : null;
            var acc = on ? st.GetEquipped(ItemSlot.Accessory) : null;
            var weapon = on ? st.EquippedWeapon : null;
            var shield = on ? st.GetEquipped(ItemSlot.Shield) : null;

            BuildCirclet(head?.Data, L);
            BuildCharm(acc?.Data, L);
            TintGear("EquipSwordHD", weapon?.Data, L);
            TintGear("EquipShieldHD", shield?.Data, L);

            if (st != null)
                foreach (var slot in GameState.EquipSlots)
                {
                    var it = st.GetEquipped(slot);
                    string id = it?.Data != null ? it.Data.Id + "#" + it.Quality + "+" + it.Enhance : null;
                    _worn.TryGetValue(slot, out var was);
                    bool first = !_worn.ContainsKey(slot);
                    _worn[slot] = id;
                    if (!first && id != null && id != was && on && L.EquipBurst) Burst(slot, it.Data, L);
                }
            if (st != null) NoteSets(st, L);   // a set bonus switching on plays its own ring and banner (EquipLook.SetFx.cs)
        }

        // ---- head: circlet -----------------------------------------------------------------------------
        void BuildCirclet(ItemData d, LookProfile L)
        {
            if (_circlet != null) { Destroy(_circlet); _circlet = null; }
            if (d == null || _head == null) return;
            _circlet = new GameObject("EquipLook_Circlet");
            var root = _circlet.transform;
            // The head size is read off the renderer bounds, which the big hair puff and ponytail inflate: the band came out
            // ~1 m across and ringed her whole body like a hoop. Its size is capped to a real head; its place on the head is
            // set every frame (PlaceCirclet) because a pose taken once at build time (often before the first animated
            // frame) left it hanging at her neck.
            float hh = Mathf.Min(_headH, L.CircletMaxHeadSize);
            _crownUp = _headH * L.CircletHeight;
            root.SetParent(_head, false);
            PlaceCirclet(L);
            float R = hh * L.CircletRadius;
            bool leafy = d.Id.Contains("leaf") || d.Id.Contains("vine") || d.Id.Contains("flower");
            Color band = leafy ? Color.Lerp(new Color(0.42f, 0.3f, 0.18f), d.Tint, 0.25f) : Color.Lerp(new Color(1f, 0.86f, 0.5f), d.Tint, 0.35f);
            Part(root, "Band", Torus(R, Mathf.Max(0.004f, hh * L.CircletTube), 40, 8), Lit(band, leafy ? 0.25f : 0.75f, Color.black), Vector3.zero, Quaternion.identity, Vector3.one);
            int n = Mathf.Clamp(L.CircletLeaves, 0, 24);
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * R;
                if (leafy)
                {
                    // leaves lie along the vine, tipped up and out
                    var rot = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)), Vector3.up) * Quaternion.Euler(-35f, (i % 2 == 0 ? 20f : -20f), 0f);
                    float s = hh * L.CircletLeafSize * (0.8f + 0.4f * Mathf.Abs(Mathf.Sin(i * 2.3f)));
                    var c = Color.Lerp(d.Tint, Color.white, (i % 3) * 0.08f);
                    Part(root, "Leaf" + i, Leaf(), Lit(c, 0.35f, Color.black, true), p, rot, new Vector3(s * 0.55f, s, s));
                    if (i % 3 == 1) Part(root, "Bloom" + i, Gem(), Lit(Color.white, 0.5f, new Color(0.25f, 0.24f, 0.2f)), p + Vector3.up * s * 0.15f, Quaternion.identity, Vector3.one * s * 0.28f);
                }
                else if (i == 0 || i % 3 == 0)
                {
                    float s = hh * L.CircletLeafSize * (i == 0 ? 0.6f : 0.35f);
                    Part(root, "Gem" + i, Gem(), Lit(d.Tint, 0.9f, d.Tint * 0.35f), p, Quaternion.identity, Vector3.one * s);
                }
            }
        }

        // ---- accessory: hip charm or ring glow ---------------------------------------------------------
        void BuildCharm(ItemData d, LookProfile L)
        {
            if (_charm != null) { Destroy(_charm); _charm = null; _charmBob = null; }
            if (_ringGlow != null) { Destroy(_ringGlow); _ringGlow = null; }
            if (d == null || d.Id.StartsWith("potion_")) return;
            if (d.Id.Contains("ring"))
            {
                var hand = _handL != null ? _handL : _handR;
                if (hand == null) return;
                _ringGlow = new GameObject("EquipLook_RingGlow");
                _ringGlow.transform.SetParent(hand, false);
                Part(_ringGlow.transform, "Band", Torus(_height * 0.012f, _height * 0.0035f, 20, 6), Lit(Color.Lerp(new Color(1f, 0.85f, 0.5f), d.Tint, 0.4f), 0.8f, d.Tint * 0.4f), Vector3.zero, Quaternion.Euler(0f, 0f, 90f), Vector3.one);
                AddMote(_ringGlow.transform.position, d.Tint, true, _ringGlow.transform);
                return;
            }
            if (_hip == null) return;
            _charm = new GameObject("EquipLook_Charm");
            var cord = Part(_charm.transform, "Cord", Cylinder(), Lit(new Color(0.45f, 0.3f, 0.2f), 0.2f, Color.black), Vector3.zero, Quaternion.identity, Vector3.one);
            float s = _height * L.CharmSize;
            var bob = new GameObject("Bob").transform;
            bob.SetParent(_charm.transform, false);
            Part(bob, "Gem", Gem(), Lit(d.Tint, 0.85f, d.Tint * ((int)d.Rarity >= 2 ? 0.5f : 0.2f)), Vector3.down * s * 0.5f, Quaternion.identity, new Vector3(s * 0.75f, s, s * 0.75f));
            // a little tassel under the gem
            Part(bob, "Tassel", Cylinder(), Lit(Color.Lerp(d.Tint, Color.white, 0.35f), 0.1f, Color.black), Vector3.down * s * 1.25f, Quaternion.identity, new Vector3(s * 0.18f, s * 0.45f, s * 0.18f));
            _charmBob = bob; _charmCord = cord;
            _bobPos = CharmAnchor(L) + Vector3.down * _height * L.CharmCord; _bobVel = Vector3.zero;
        }

        Vector3 CharmAnchor(LookProfile L)
        {
            var o = L.CharmOffset * _height;
            return _hip.position + transform.right * o.x + transform.up * o.y + transform.forward * o.z;
        }

        // ---- sword / shield colour ---------------------------------------------------------------------
        MaterialPropertyBlock _mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        void TintGear(string name, ItemData d, LookProfile L)
        {
            Transform t = null;
            foreach (var c in GetComponentsInChildren<Transform>(true)) if (c.name == name) { t = c; break; }
            if (t == null) return;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_mpb);
                if (d != null && L.EquipLookEnabled)
                {
                    var c = Color.Lerp(Color.white, d.Tint, L.GearTintAmount); c.a = 1f;
                    _mpb.SetColor(BaseColorId, c);
                }
                else _mpb.Clear();
                r.SetPropertyBlock(_mpb);
            }
        }

        // ---- per-frame: charm swing, motes ---------------------------------------------------------------
        // The sword and shield models were sized for a full-height figure (0.95 m blade, 0.9 m shield); on the 1.1 m
        // SD heroine the blade's tip went into the ground and the shield towered over her head. Scaled once, about the
        // hand (sword: the grip stays in her palm) and about a point on her upper back (shield).
        bool _gearFitted;
        void FitGearProportions()
        {
            if (_gearFitted) return;
            _gearFitted = true;
            var L = Look;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "EquipSwordHD" && L.SwordScaleMul > 0f && !Mathf.Approximately(L.SwordScaleMul, 1f))
                {
                    t.localPosition *= L.SwordScaleMul;
                    t.localScale *= L.SwordScaleMul;
                }
                else if (t.name == "EquipShieldHD" && L.ShieldScaleMul > 0f && !Mathf.Approximately(L.ShieldScaleMul, 1f))
                {
                    t.localScale *= L.ShieldScaleMul;
                    var p = t.localPosition;
                    p.y *= L.ShieldHeightMul;
                    t.localPosition = p;
                }
            }
        }

        float _auraTimer, _crownUp;
        void PlaceCirclet(LookProfile L)
        {
            if (_circlet == null || _head == null) return;
            Vector3 up = transform.up, fwd = transform.forward;
            _circlet.transform.SetPositionAndRotation(_head.position + up * _crownUp,
                Quaternion.AngleAxis(L.CircletTilt, transform.right) * Quaternion.LookRotation(fwd, up));
        }

        void LateUpdate()
        {
            var L = Look;
            PlaceCirclet(L);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_charmBob != null && _hip != null)
            {
                Vector3 anchor = CharmAnchor(L);
                float len = _height * L.CharmCord;
                Vector3 rest = anchor + Vector3.down * len;
                _bobVel += ((rest - _bobPos) * L.CharmSpring * L.CharmSpring - _bobVel * L.CharmDamping * 2f) * dt;
                _bobPos += _bobVel * dt;
                Vector3 d = _bobPos - anchor;
                if (d.sqrMagnitude < 1e-6f) d = Vector3.down * len;
                _bobPos = anchor + d.normalized * len; // keep the cord length
                _charmBob.position = _bobPos;
                _charmBob.rotation = Quaternion.FromToRotation(Vector3.down, d.normalized) * transform.rotation;
                _charmCord.position = (anchor + _bobPos) * 0.5f;
                _charmCord.rotation = Quaternion.FromToRotation(Vector3.up, -d.normalized);
                float w = _height * 0.006f;
                _charmCord.localScale = new Vector3(w, len * 0.5f, w);
            }

            var weapon = GetComponent<PlayerController>()?.State?.EquippedWeapon;
            if (L.EquipLookEnabled && weapon?.Data != null && (int)weapon.Data.Rarity >= L.WeaponAuraMinRarity && _handR != null && L.WeaponAuraMotes > 0)
            {
                _auraTimer -= dt;
                if (_auraTimer <= 0f)
                {
                    _auraTimer = 1.2f / L.WeaponAuraMotes;
                    Transform blade = null;
                    foreach (var c in _handR.GetComponentsInChildren<Transform>()) if (c.name == "EquipSwordHD") { blade = c; break; }
                    var src = blade != null ? blade.GetComponentInChildren<Renderer>() : null;
                    Vector3 p = src != null ? Vector3.Lerp(src.bounds.min, src.bounds.max, Random.value) : _handR.position;
                    AddMote(p, IconLibrary.RarityColor(weapon.Data.Rarity), false, null, 0.9f);
                }
            }

            StepEnhanceGlow(dt, L);   // enhanced weapons: tier-coloured motes and a blade gleam (EquipLook.Enhance.cs)
            StepGlint(dt, L);         // a new weapon's shine runs up the blade (EquipLook.Glint.cs)
            StepFrostEdge(dt);        // frost shed along the blade after an ice nova (EquipLook.FrostEdge.cs)
            StepChargeEdge(dt);       // a full charge sheds light along the whole blade (EquipLook.ChargeEdge.cs)
            StepEmberEdge(dt);        // embers shed along the blade after a fireball (EquipLook.EmberEdge.cs)
            StepMoonlight(dt);        // a moon blade sheds silver motes at night (EquipLook.Moonlight.cs)
            StepAfterglow(dt);        // after her ultimate the blade sheds golden dawn motes (EquipLook.Afterglow.cs)
            StepTemper(dt);           // an iron blade heated by her blows glows and sheds embers, then steams as it cools (EquipLook.IronTemper.cs)
            StepQuench(dt);           // a hot iron blade in the rain hisses steam (EquipLook.RainQuench.cs)
            StepLuckGleam(dt);        // the wooden sword's lucky swing is ripe: gold twinkles on the blade (EquipLook.LuckGleam.cs)

            for (int i = _motes.Count - 1; i >= 0; i--)
            {
                var m = _motes[i];
                m.Age += dt;
                if (m.T == null || (m.Life > 0f && m.Age >= m.Life)) { if (m.T != null) Destroy(m.T.gameObject); if (m.M != null) Destroy(m.M); if (m.Q != null) Destroy(m.Q); _motes.RemoveAt(i); continue; }
                float k = m.Life > 0f ? m.Age / m.Life : 0.5f + 0.5f * Mathf.Sin(m.Age * 3f);
                if (!m.Aura) m.T.position += m.Vel * dt;
                float a = m.Life > 0f ? Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) : 0.6f + 0.4f * k;
                m.M.SetFloat("_Intensity", 1.8f * a);
                var cam = UnityEngine.Camera.main;
                if (cam != null) m.T.rotation = cam.transform.rotation;
                _motes[i] = m;
            }
        }

        partial void StepEnhanceGlow(float dt, LookProfile L);
        partial void StartGlint(ItemSlot slot, ItemData d, LookProfile L);   // EquipLook.Glint: a new blade's hilt-to-tip shine
        partial void StepGlint(float dt, LookProfile L);
        partial void StepFrostEdge(float dt);   // EquipLook.FrostEdge
        partial void StepChargeEdge(float dt);  // EquipLook.ChargeEdge
        partial void StepEmberEdge(float dt);   // EquipLook.EmberEdge
        partial void StepMoonlight(float dt);   // EquipLook.Moonlight
        partial void StepAfterglow(float dt);   // EquipLook.Afterglow
        partial void StepTemper(float dt);      // EquipLook.IronTemper
        partial void StepQuench(float dt);      // EquipLook.RainQuench
        partial void StepLuckGleam(float dt);   // EquipLook.LuckGleam
        partial void NoteSets(GameState st, LookProfile L);

        void Burst(ItemSlot slot, ItemData d, LookProfile L)
        {
            Bursts++;
            Color c = IconLibrary.RarityColor(d.Rarity);
            Morion.Combat.CombatFx.Ring(transform.position + Vector3.up * 0.05f, c, 1.1f);
            Vector3 at = slot switch
            {
                ItemSlot.Head => _head != null ? _head.position + transform.up * _headH * 0.5f : transform.position + Vector3.up * _height,
                ItemSlot.Accessory => _hip != null ? _hip.position : transform.position + Vector3.up * _height * 0.5f,
                ItemSlot.Weapon => _handR != null ? _handR.position : transform.position + Vector3.up * _height * 0.5f,
                _ => transform.position + Vector3.up * _height * 0.55f
            };
            StartGlint(slot, d, L);   // EquipLook.Glint
            RaiseGearPutOn(slot, d);   // EquipLook.GearPutOn: she looks the new piece over (HeroineMotion.GearCheck)
            for (int i = 0; i < L.EquipBurstSparkles; i++)
            {
                Vector3 off = Random.insideUnitSphere * _height * 0.12f;
                AddMote(at + off, Color.Lerp(c, Color.white, 0.3f), false, null, 0.55f + Random.value * 0.3f, (off.normalized + Vector3.up) * 0.7f);
            }
        }

        void AddMote(Vector3 pos, Color c, bool sticky, Transform parent, float life = 0f, Vector3 vel = default)
        {
            if (_glowMat == null) _glowMat = Resources.Load<Material>("MorionFeel/MoteGlow");
            if (_glowMat == null) return;
            var q = BuildQuad();
            var col = new Color(c.r, c.g, c.b, 1f);
            q.colors = new[] { col, col, col, col };
            var go = new GameObject("EquipMote");
            go.transform.position = pos;
            if (parent != null) go.transform.SetParent(parent, true);
            go.AddComponent<MeshFilter>().sharedMesh = q;
            var r = go.AddComponent<MeshRenderer>();
            var m = new Material(_glowMat);
            m.SetFloat("_Intensity", 0f);
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            go.transform.localScale = Vector3.one * _height * (sticky ? 0.05f : 0.035f);
            if (vel == default && !sticky) vel = Vector3.up * 0.35f + Random.insideUnitSphere * 0.1f;
            _motes.Add(new Mote { T = go.transform, M = m, Q = q, Vel = vel, Life = sticky ? 0f : life, C = c, Aura = sticky });
        }

        // ---- procedural meshes & materials ---------------------------------------------------------------
        static Material _litTemplate;
        static Material Lit(Color c, float smooth, Color emission, bool twoSided = false)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            Material m;
            if (sh != null) m = new Material(sh);
            else
            {
                if (_litTemplate == null) _litTemplate = Resources.Load<Material>("MorionFeel/MoteLeaf");
                m = _litTemplate != null ? new Material(_litTemplate) : new Material(Shader.Find("Sprites/Default"));
            }
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0.001f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); }
            if (twoSided) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            return m;
        }

        static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 lp, Quaternion lr, Vector3 ls)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp; go.transform.localRotation = lr; go.transform.localScale = ls;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void OnDestroy()
        {
            foreach (var m in _motes) { if (m.T != null) Destroy(m.T.gameObject); if (m.M != null) Destroy(m.M); if (m.Q != null) Destroy(m.Q); }
        }

        static readonly Dictionary<string, Mesh> Meshes = new();

        public static Mesh Torus(float R, float r, int seg, int sides)
        {
            string key = $"torus{R:0.0000}/{r:0.0000}/{seg}/{sides}";
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    Vector3 dir = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c * R + dir * r); n.Add(dir);
                }
            }
            int row = sides + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = i * row + j, a1 = a0 + 1, b0 = a0 + row, b1 = b0 + 1;
                    t.AddRange(new[] { a0, a1, b0, b0, a1, b1 });
                }
            var m = new Mesh { name = "EquipTorus" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            Meshes[key] = m; return m;
        }

        // Lens-shaped leaf in the XY plane (base at the origin, tip at +Y), folded a little along its midrib.
        public static Mesh Leaf()
        {
            if (Meshes.TryGetValue("leaf", out var cached) && cached != null) return cached;
            var v = new List<Vector3>(); var t = new List<int>();
            const int N = 8;
            v.Add(Vector3.zero);
            for (int i = 1; i <= N; i++)
            {
                float y = i / (float)N, w = Mathf.Sin(y * Mathf.PI) * 0.5f * (1f - y * 0.25f);
                v.Add(new Vector3(-w, y, w * 0.35f)); v.Add(new Vector3(0f, y, -0.02f)); v.Add(new Vector3(w, y, w * 0.35f));
            }
            for (int i = 0; i < N; i++)
            {
                int pl = i == 0 ? 0 : 1 + (i - 1) * 3, pm = i == 0 ? 0 : pl + 1, pr = i == 0 ? 0 : pl + 2;
                int l = 1 + i * 3, m2 = l + 1, r = l + 2;
                if (i == 0) { t.AddRange(new[] { 0, l, m2, 0, m2, r }); continue; }
                t.AddRange(new[] { pl, l, pm, pm, l, m2, pm, m2, pr, pr, m2, r });
            }
            var m = new Mesh { name = "EquipLeaf" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Meshes["leaf"] = m; return m;
        }

        // Faceted teardrop gem, unit height, centred.
        public static Mesh Gem()
        {
            if (Meshes.TryGetValue("gem", out var cached) && cached != null) return cached;
            var v = new List<Vector3>(); var t = new List<int>();
            const int S = 6;
            Vector3 top = new Vector3(0f, 0.5f, 0f), bottom = new Vector3(0f, -0.5f, 0f);
            for (int i = 0; i < S; i++)
            {
                float a0 = i / (float)S * Mathf.PI * 2f, a1 = (i + 1) / (float)S * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Sin(a0), 0.1f, Mathf.Cos(a0)) * 0.5f, p1 = new Vector3(Mathf.Sin(a1), 0.1f, Mathf.Cos(a1)) * 0.5f;
                p0.y = 0.1f; p1.y = 0.1f;
                int b = v.Count; v.Add(top); v.Add(p0); v.Add(p1); t.AddRange(new[] { b, b + 1, b + 2 });
                b = v.Count; v.Add(bottom); v.Add(p1); v.Add(p0); t.AddRange(new[] { b, b + 1, b + 2 });
            }
            var m = new Mesh { name = "EquipGem" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Meshes["gem"] = m; return m;
        }

        // Unit cylinder along Y (-1..1), radius 1.
        public static Mesh Cylinder()
        {
            if (Meshes.TryGetValue("cyl", out var cached) && cached != null) return cached;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            const int S = 8;
            for (int i = 0; i <= S; i++)
            {
                float a = i / (float)S * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v.Add(d + Vector3.down); n.Add(d); v.Add(d + Vector3.up); n.Add(d);
            }
            for (int i = 0; i < S; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
            var m = new Mesh { name = "EquipCylinder" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            Meshes["cyl"] = m; return m;
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "EquipMoteQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
