using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Combat
{
    // Floating damage text: pops in oversized, arcs up and sideways, then fades. With the warm skin on
    // (LookProfile.DmgSkinEnabled) the number gets a dark outline, draws over scenery so trees never hide it,
    // crits drop the CRIT word for a bigger gold number with a small wobble, hits that land together stack
    // upward instead of overlapping, and the heroine's own hurt shows in coral above her. Objects are pooled.
    public partial class DamageNumber : MonoBehaviour
    {
        public enum NumberKind { Normal, Crit, Hurt, Guard, Heal, Mana, Gold }

        TextMesh _text;
        readonly TextMesh[] _outline = new TextMesh[4];
        Vector3 _velocity;
        float _age, _size, _life, _pop, _wobble, _wobbleSeed;
        Color _color;

        public NumberKind Kind { get; private set; }
        public Color ShownColor => _color;
        // Recolour and resize a number just shown (a burn tick's small orange number, Combat/Burning).
        internal DamageNumber Tint(Color c, float sizeMul)
        {
            _color = c; if (_text != null) _text.color = c;
            _size *= Mathf.Max(0.1f, sizeMul); PeakScale = _size * _pop;
            return this;
        }
        public string ShownText => _text != null ? _text.text : "";
        public float PeakScale { get; private set; }
        public Vector3 StartPosition { get; private set; }
        public int StackLevel { get; private set; }

        public static int Active { get; private set; }
        public static int Created { get; private set; }
        public static DamageNumber Last { get; private set; }

        static readonly Stack<DamageNumber> Pool = new();
        static readonly List<(Vector3 pos, float time)> Recent = new();
        static Transform _root;
        static Material _mainMat, _outlineMat;
        static Font _font;
        static readonly Vector3[] OutlineDirs = { new(1, 1, 0), new(-1, 1, 0), new(1, -1, 0), new(-1, -1, 0) };

        static LookProfile Look => Morion.UiSkin.Look;
        static bool Skin => Look.DmgSkinEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Combatant.AnyDamaged -= OnAnyDamaged;
            Combatant.AnyDamaged += OnAnyDamaged;
        }

        // The heroine's own hurt: monsters, traps and projectiles all go through Combatant, so one listener covers them.
        internal static void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || !c.IsPlayer || !Skin || !Look.DmgShowHurt) return;
            var pos = c.transform.position + Vector3.up * Look.DmgHurtHeight;
            if (dmg <= 0.01f) Show(pos, Look.DmgGuardText, NumberKind.Guard);
            else Show(pos, "-" + Mathf.RoundToInt(dmg), NumberKind.Hurt);
        }

        // Existing callers pass "CRIT 42" or "42".
        public static void Spawn(Vector3 pos, string text)
        {
            bool crit = text != null && text.Contains("CRIT");
            if (crit && Skin) text = text.Replace("CRIT", "").Trim() + Look.DmgCritSuffix;
            var n = Show(pos, text ?? "", crit ? NumberKind.Crit : NumberKind.Normal);
            ScaleByHit(n);
        }

        public static DamageNumber Show(Vector3 pos, string text, NumberKind kind)
        {
            var L = Look;
            bool skin = L.DmgSkinEnabled;
            pos += new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.1f, 0.15f), 0f);
            int level = skin ? ComputeStackLevel(pos, L) : 0;
            pos.y += level * L.DmgStackStep;

            var n = Take();
            n.transform.position = pos;
            n.transform.rotation = Quaternion.identity;
            n.StartPosition = pos;
            n.StackLevel = level;
            n.Kind = kind;
            n._age = 0f;
            bool crit = kind == NumberKind.Crit;
            if (skin)
            {
                n._size = kind switch { NumberKind.Crit => L.DmgCritSize, NumberKind.Hurt => L.DmgHurtSize, NumberKind.Guard => L.DmgHurtSize, NumberKind.Heal or NumberKind.Mana => L.RestoreNumberSize, NumberKind.Gold => L.ChestGoldSize, _ => L.DmgSize };
                n._color = kind switch { NumberKind.Crit => L.DmgCritColor, NumberKind.Hurt => L.DmgHurtColor, NumberKind.Guard => L.DmgGuardColor, NumberKind.Heal => L.RestoreHealColor, NumberKind.Mana => L.RestoreManaColor, NumberKind.Gold => L.ChestGoldColor, _ => L.DmgColor };
                n._life = Mathf.Max(0.2f, crit ? L.DmgCritLife : L.DmgLife);
                n._pop = crit ? L.DmgCritPop : L.DmgPop;
                n._wobble = crit ? L.DmgCritWobble : 0f;
                n._velocity = new Vector3(Random.Range(-L.DmgSpread, L.DmgSpread), L.DmgRise, 0f);
            }
            else
            {
                n._size = crit ? 1.45f : 1f;
                n._color = crit ? new Color(1f, 0.78f, 0.2f) : Color.white;
                n._life = 0.85f; n._pop = 1.9f; n._wobble = 0f;
                n._velocity = new Vector3(Random.Range(-0.9f, 0.9f), 3.2f, 0f);
            }
            n._wobbleSeed = Random.value * 10f;
            n.PeakScale = n._size * n._pop;
            n._text.text = text;
            n._text.color = n._color;
            float w = skin ? L.DmgOutlineWidth : 0.035f;
            for (int i = 0; i < 4; i++)
            {
                var o = n._outline[i];
                bool on = skin || i == 3;   // skin off: one drop shadow like before
                o.gameObject.SetActive(on);
                if (!on) continue;
                o.text = text;
                o.color = skin ? L.DmgOutline : new Color(0.12f, 0.06f, 0.02f, 0.85f);
                var d = skin ? OutlineDirs[i] * w : new Vector3(w, -w, 0f);
                o.transform.localPosition = d + new Vector3(0f, 0f, 0.01f);
            }
            n.transform.localScale = Vector3.one * n.PeakScale;
            n.gameObject.SetActive(true);
            Active++;
            Last = n;
            return n;
        }

        static int ComputeStackLevel(Vector3 pos, LookProfile L)
        {
            float now = Time.unscaledTime;
            Recent.RemoveAll(r => now - r.time > L.DmgStackSeconds);
            int near = 0;
            foreach (var r in Recent)
            {
                var d = r.pos - pos; d.y = 0f;
                if (d.sqrMagnitude < 0.8f * 0.8f) near++;
            }
            Recent.Add((pos, now));
            return near;
        }

        static DamageNumber Take()
        {
            while (Pool.Count > 0)
            {
                var p = Pool.Pop();
                if (p != null) return p;
            }
            if (_root == null)
            {
                var r = new GameObject("DamageNumbers");
                DontDestroyOnLoad(r);
                _root = r.transform;
            }
            var go = new GameObject("DmgNum");
            go.transform.SetParent(_root, false);
            var n = go.AddComponent<DamageNumber>();
            for (int i = 0; i < 4; i++) n._outline[i] = MakeText(go.transform, "Outline", true);
            n._text = MakeText(go.transform, "Text", false);
            Created++;
            return n;
        }

        static TextMesh MakeText(Transform parent, string name, bool outline)
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_mainMat == null)
            {
                // Copies of the font material that draw over scenery (numbers must never hide behind a tree);
                // the outline queue sits just under the number so it always draws behind it.
                _mainMat = new Material(_font.material) { name = "DmgNumMain", renderQueue = 4001 };
                _outlineMat = new Material(_font.material) { name = "DmgNumOutline", renderQueue = 4000 };
                _mainMat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
                _outlineMat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = _font;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = (Skin) ? (outline ? _outlineMat : _mainMat) : _font.material;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            tm.fontSize = 64; tm.characterSize = 0.036f; tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            return tm;
        }

        void Release()
        {
            gameObject.SetActive(false);
            Active = Mathf.Max(0, Active - 1);
            if (Pool.Count < Mathf.Max(4, Look.DmgPool)) Pool.Push(this);
            else Destroy(gameObject);
        }

        void LateUpdate()
        {
            // Unscaled so a hit-stop freezes the world but not the number that explains it.
            float dt = Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
            _age += dt;
            float k = _age / _life;
            if (k >= 1f) { Release(); return; }
            float g = Skin ? Look.DmgGravity : 7f;
            _velocity.y -= g * dt;
            var cam = UnityEngine.Camera.main;
            var rot = cam != null ? cam.transform.rotation : transform.rotation;
            transform.position += (rot * Vector3.right * _velocity.x + Vector3.up * Mathf.Max(0.25f, _velocity.y)) * dt;
            float popT = Skin ? Mathf.Max(0.02f, Look.DmgPopTime) : 0.12f;
            float pk = Mathf.Clamp01(_age / popT);
            float pop = Mathf.Lerp(_pop, 1f, 1f - (1f - pk) * (1f - pk));
            if (_wobble > 0f)
            {
                float fade = 1f - Mathf.Clamp01(_age / (_life * 0.6f));
                rot *= Quaternion.Euler(0f, 0f, Mathf.Sin((_age + _wobbleSeed) * 38f) * _wobble * fade);
            }
            transform.rotation = rot;
            transform.localScale = Vector3.one * _size * pop;
            float alpha = 1f - Mathf.InverseLerp(0.65f, 1f, k);
            var c = _color; c.a *= alpha; _text.color = c;
            foreach (var o in _outline)
            {
                if (!o.gameObject.activeSelf) continue;
                var oc = o.color; oc.a = (Skin ? Look.DmgOutline.a : 0.85f) * alpha; o.color = oc;
            }
        }

        void OnDestroy()
        {
            if (gameObject.activeSelf) Active = Mathf.Max(0, Active - 1);
        }
    }
}
