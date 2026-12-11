using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Monsters and villagers part the grass too. The heroine's own push stays in _MorionPlayerPos; this adds a
    // global array _MorionGrassPushers[6] (xyz = feet, w = push radius, 0 = unused) for the nearest others,
    // which the grass shader leans away from the same way. Who is around is looked up every GrassPushersScan
    // seconds; their positions are sent every frame, so the grass follows them smoothly.
    public partial class GrassField
    {
        public const int MaxPushers = 6;
        static readonly int PushersId = Shader.PropertyToID("_MorionGrassPushers");
        readonly Vector4[] _pushers = new Vector4[MaxPushers];
        readonly List<Transform> _pushCandidates = new List<Transform>();
        readonly List<float> _pushRadius = new List<float>();
        readonly List<(float d, int i)> _pushOrder = new List<(float, int)>();
        float _pushScan;

        public int ActivePushers { get; private set; }
        public float MaterialPushOthers => _mat != null && _mat.HasProperty("_PushOthers") ? _mat.GetFloat("_PushOthers") : -1f;
        public void RescanPushersForTest() => _pushScan = 0f;
        public Vector4 PusherOf(int i) => i >= 0 && i < MaxPushers ? _pushers[i] : Vector4.zero;

        partial void PushOthers(LookProfile D, Vector3 focus)
        {
            ActivePushers = 0;
            for (int i = 0; i < MaxPushers; i++) _pushers[i] = Vector4.zero;
            if (D.GrassPushersEnabled && D.GrassPushersMax > 0)
            {
                _pushScan -= Time.unscaledDeltaTime;
                if (_pushScan <= 0f) { _pushScan = Mathf.Max(0.05f, D.GrassPushersScan); ScanPushers(D); }

                _pushOrder.Clear();
                float range2 = D.GrassPushersRange * D.GrassPushersRange;
                for (int i = 0; i < _pushCandidates.Count; i++)
                {
                    var t = _pushCandidates[i];
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    var c = t.GetComponent<Combatant>();
                    if (c != null && c.IsDead) continue;
                    Vector3 p = t.position;
                    float d2 = (p.x - focus.x) * (p.x - focus.x) + (p.z - focus.z) * (p.z - focus.z);
                    if (d2 > range2) continue;
                    _pushOrder.Add((d2, i));
                }
                _pushOrder.Sort((a, b) => a.d.CompareTo(b.d));
                int n = Mathf.Min(Mathf.Min(D.GrassPushersMax, MaxPushers), _pushOrder.Count);
                for (int k = 0; k < n; k++)
                {
                    int i = _pushOrder[k].i;
                    Vector3 p = _pushCandidates[i].position;
                    _pushers[k] = new Vector4(p.x, p.y, p.z, _pushRadius[i] + D.GrassPushersPad);
                }
                ActivePushers = n;
            }
            Shader.SetGlobalVectorArray(PushersId, _pushers);
        }

        void ScanPushers(LookProfile D)
        {
            _pushCandidates.Clear(); _pushRadius.Clear();
            foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None))
            {
                if (c.IsPlayer) continue;
                _pushCandidates.Add(c.transform);
                _pushRadius.Add(FootprintRadius(c.transform));
            }
            foreach (var n in FindObjectsByType<NpcLife>(FindObjectsSortMode.None))
            {
                if (n.GetComponent<Combatant>() != null) continue;
                _pushCandidates.Add(n.transform);
                _pushRadius.Add(FootprintRadius(n.transform));
            }
        }

        // Half the body's width on the ground, from its collider (a slime is small, the boss is wide).
        public static float FootprintRadius(Transform t)
        {
            var cc = t.GetComponent<CharacterController>();
            if (cc != null) return cc.radius * Mathf.Max(t.lossyScale.x, t.lossyScale.z);
            var col = t.GetComponent<Collider>();
            if (col != null && !col.isTrigger) { var e = col.bounds.extents; return Mathf.Clamp(Mathf.Max(e.x, e.z), 0.15f, 3f); }
            return 0.4f;
        }
    }
}
