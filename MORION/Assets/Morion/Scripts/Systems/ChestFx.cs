using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    // Opening a treasure chest as a moment: a short wind-up squash, then the lid swings open on its back hinge
    // (the edge away from the heroine) with a little overshoot, a warm light blooms from inside, glitter rises
    // and a few coins tumble over the rim, the reward item rises out (LootFx) and "+N G" floats up, with a
    // creak-and-chime sound. Listens to Interactable.Opened; the chest's reward logic is unchanged.
    // The lid is any child named like "ChestLid" / "Lid"; its hinge is found from its bounds, so the model's
    // pivot does not matter. Tunables: LookProfile.Chest*, SfxProfile.Chest.
    public class ChestFx : MonoBehaviour
    {
        public static ChestFx Instance { get; private set; }

        public class Opening
        {
            public Interactable Chest;
            public Transform Body, Lid;
            public Vector3 BodyScale;
            public Vector3 Hinge, Axis, LidPos;   // world
            public Quaternion LidRot;
            public bool LidReady, Burst, Rewarded;
            public float T, Angle;
            public Light Glow;
            public ItemInstance Reward;
            public int Gold;
            public Transform Target;
        }

        readonly List<Opening> _open = new();

        // read-outs for the self-test
        public int Opened { get; private set; }
        public int LastGlints { get; private set; }
        public int GoldShown { get; private set; }
        public IReadOnlyList<Opening> Active => _open;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ChestFx").AddComponent<ChestFx>();
            else Instance.ClearAll();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { Interactable.Opened += OnOpened; }
        void OnDisable() { Interactable.Opened -= OnOpened; }
        void OnDestroy() { if (Instance == this) Instance = null; ClearAll(); }

        void ClearAll()
        {
            foreach (var o in _open) if (o.Glow != null) Destroy(o.Glow.gameObject);
            _open.Clear();
        }

        public static Transform FindLid(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                string n = t.name.ToLowerInvariant();
                if (n == "lid" || n.EndsWith("lid") || n.Contains("lid_") || n.Contains("_lid")) return t;
            }
            return null;
        }

        // The model under the chest root (what squashes in the wind-up); the root itself when it draws directly.
        static Transform BodyOf(Transform root, Transform lid)
        {
            foreach (Transform c in root)
                if (c != lid && c.GetComponentInChildren<Renderer>() != null) return c;
            return root;
        }

        void OnOpened(Interactable chest)
        {
            if (!Look.ChestFxEnabled || chest == null) return;
            var pc = FindAnyObjectByType<PlayerController>();
            var loop = FindAnyObjectByType<GameLoop>();
            Vector3 toHer = pc != null ? pc.transform.position - chest.transform.position : -chest.transform.forward;
            ItemInstance item = null;
            if (loop != null && loop.Catalog != null && !string.IsNullOrEmpty(chest.RewardItemId))
            {
                item = loop.Catalog.Create(chest.RewardItemId, chest.RewardQuality);
                if (item != null && (item.Data.Id == "potion_red" || item.Data.Id == "potion_blue")) item = null;
            }
            Play(chest, toHer, item, chest.RewardGold, loop != null ? loop.transform : null);
        }

        // Starts the opening. `towardHer` (world, any length) picks the front: the lid hinges on the far side.
        public Opening Play(Interactable chest, Vector3 towardHer, ItemInstance reward, int gold, Transform target)
        {
            var L = Look;
            var root = chest.transform;
            var lid = FindLid(root);
            var o = new Opening { Chest = chest, Lid = lid, Body = BodyOf(root, lid), Reward = reward, Gold = gold, Target = target };
            o.BodyScale = o.Body.localScale;
            if (lid != null) { chest.LidAnimatedElsewhere = true; }
            Opened++;
            Sfx.PlayChest();

            // front = the chest's own horizontal axis closest to the direction of the heroine
            Vector3 dir = towardHer; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = -root.forward;
            Vector3 best = root.forward; float bestDot = -2f;
            foreach (var a in new[] { root.forward, -root.forward, root.right, -root.right })
            {
                Vector3 h = a; h.y = 0f; h.Normalize();
                float d = Vector3.Dot(h, dir.normalized);
                if (d > bestDot) { bestDot = d; best = h; }
            }
            o.Axis = Vector3.Cross(best, Vector3.up).normalized;
            o.Hinge = best;   // store the front for now; the hinge point is measured when the lid starts moving
            _open.Add(o);
            return o;
        }

        static float EaseOutBack(float x, float s)
        {
            x = Mathf.Clamp01(x) - 1f;
            return x * x * ((s + 1f) * x + s) + 1f;
        }

        // Hinge on the lid's bottom edge on the side away from the front, measured from its renderers' bounds.
        static bool MeasureHinge(Transform lid, Vector3 front, out Vector3 hinge)
        {
            hinge = lid.position;
            var rs = lid.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return false;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            // the bounds corner/edge farthest back, at the lid's lowest point
            Vector3 c = b.center, e = b.extents;
            float back = Mathf.Abs(front.x) * e.x + Mathf.Abs(front.z) * e.z;
            hinge = new Vector3(c.x, b.min.y, c.z) - front * back;
            return true;
        }

        void Update() { Step(Time.deltaTime); }

        internal void Step(float dt)
        {
            var L = Look;
            for (int i = _open.Count - 1; i >= 0; i--)
            {
                var o = _open[i];
                if (o.Chest == null) { if (o.Glow != null) Destroy(o.Glow.gameObject); _open.RemoveAt(i); continue; }
                o.T += dt;
                float wind = Mathf.Max(0.01f, L.ChestWindup);

                // wind-up: squash down and a touch wider, then back exactly to rest before the lid moves
                if (o.T < wind)
                {
                    float k = Mathf.Sin(o.T / wind * Mathf.PI);
                    float sq = L.ChestSquash * k;
                    o.Body.localScale = new Vector3(o.BodyScale.x * (1f + sq * 0.5f), o.BodyScale.y * (1f - sq), o.BodyScale.z * (1f + sq * 0.5f));
                    continue;
                }
                o.Body.localScale = o.BodyScale;

                float t = o.T - wind;
                if (o.Lid != null && !o.LidReady)
                {
                    Vector3 front = o.Hinge;
                    if (!MeasureHinge(o.Lid, front, out var hinge)) hinge = o.Lid.position - front * 0.2f;
                    o.Hinge = hinge;
                    o.LidPos = o.Lid.position; o.LidRot = o.Lid.rotation;
                    o.LidReady = true;
                }
                float u = t / Mathf.Max(0.05f, L.ChestOpenSeconds);
                o.Angle = L.ChestOpenAngle * EaseOutBack(u, Mathf.Max(0f, L.ChestOvershoot));
                if (o.LidReady && o.Lid != null)
                {
                    var q = Quaternion.AngleAxis(o.Angle, o.Axis);
                    o.Lid.SetPositionAndRotation(o.Hinge + q * (o.LidPos - o.Hinge), q * o.LidRot);
                }

                // light and glitter as the gap opens
                if (!o.Burst && u >= 0.25f) { o.Burst = true; Burst(o, L); }
                if (o.Glow != null)
                {
                    float lt = t - L.ChestOpenSeconds * 0.25f;
                    float lu = Mathf.Clamp01(lt / Mathf.Max(0.1f, L.ChestLightSeconds));
                    o.Glow.intensity = L.ChestLightIntensity * Mathf.Clamp01(lt / 0.08f) * (1f - lu) * (1f - lu);
                }
                if (!o.Rewarded && t >= L.ChestRewardDelay) { o.Rewarded = true; Reward(o, L); }

                bool done = u >= 1f && o.Rewarded && (o.Glow == null || t - L.ChestOpenSeconds * 0.25f >= L.ChestLightSeconds);
                if (done)
                {
                    if (o.Glow != null) Destroy(o.Glow.gameObject);
                    o.Glow = null;
                    _open.RemoveAt(i);
                }
            }
        }

        Vector3 MouthOf(Opening o)
        {
            // top of the chest body (the lid left out, it is swinging away)
            bool any = false; Bounds b = default;
            foreach (var r in o.Body.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || (o.Lid != null && r.transform.IsChildOf(o.Lid))) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return o.Chest.transform.position + Vector3.up * 0.5f;
            return new Vector3(b.center.x, b.max.y - 0.05f, b.center.z);
        }

        void Burst(Opening o, LookProfile L)
        {
            Vector3 mouth = MouthOf(o);
            var go = new GameObject("ChestGlow");
            go.transform.position = mouth + Vector3.up * 0.25f;
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = L.ChestLightColor;
            lt.range = L.ChestLightRange;
            lt.intensity = 0f;
            lt.shadows = LightShadows.None;
            o.Glow = lt;

            LastGlints = 0;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < L.ChestGlints; i++)
            {
                var r = Random.insideUnitCircle * 0.3f;
                ep.position = mouth + new Vector3(r.x, 0f, r.y);
                ep.velocity = new Vector3(r.x * 1.5f, L.ChestGlintRise * Random.Range(0.6f, 1.15f), r.y * 1.5f);
                ep.startLifetime = Random.Range(0.6f, 1.1f);
                ep.startSize = Random.Range(0.05f, 0.11f);
                ep.startColor = Color.Lerp(L.ChestGlintColor, Color.white, Random.Range(0f, 0.4f));
                ps.Emit(ep, 1);
                LastGlints++;
            }
            for (int i = 0; i < L.ChestCoins; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ep.position = mouth + d * 0.15f;
                ep.velocity = d * L.ChestCoinToss * Random.Range(0.5f, 1.1f) + Vector3.up * Random.Range(2.2f, 3.4f);
                ep.startLifetime = Random.Range(0.7f, 1f);
                ep.startSize = Random.Range(0.12f, 0.17f);
                ep.startColor = L.ChestCoinColor;
                ps.Emit(ep, 1);
                LastGlints++;
            }
        }

        void Reward(Opening o, LookProfile L)
        {
            Vector3 mouth = MouthOf(o);
            if (o.Reward != null && o.Target != null) LootFx.Spawn(mouth + Vector3.up * 0.2f, o.Reward, o.Target, 0f);
            if (o.Gold > 0)
            {
                GoldShown++;
                DamageNumber.Show(mouth + Vector3.up * 0.9f, "+" + o.Gold + " G", DamageNumber.NumberKind.Gold);
            }
        }

        internal void ClearForTest() => ClearAll();
    }
}
