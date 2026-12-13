using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Enhancement shows on the held weapon: from +3 it sheds sparks in the tier colour, from +6 a line of light
    // runs from hilt to tip now and then, and the colour climbs to sky blue at +9 and rose at +10.
    // Built from glow motes only; her model and the weapon mesh are untouched. Tunables: LookProfile.EnhanceGlow*.
    public partial class EquipLook
    {
        float _enhMoteT, _enhGleamT;
        Renderer _blade;
        public int EnhanceLevelShown { get; private set; }
        public int EnhanceTierShown { get; private set; } = -1;
        public int EnhanceMotesShown { get; private set; }
        public int GleamsShown { get; private set; }
        public Color EnhanceColorShown { get; private set; }
        public bool HasHand { get { FindBones(); return _handR != null; } }

        // Pure rule: index of the highest tier whose FromLevel is at or below the level; -1 when none.
        public static int EnhanceTierFor(int level, EnhanceGlowTier[] tiers)
        {
            int best = -1, bestFrom = int.MinValue;
            if (tiers == null) return -1;
            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                if (t == null || level < t.FromLevel || t.FromLevel < bestFrom) continue;
                best = i; bestFrom = t.FromLevel;
            }
            return best;
        }

        Renderer Blade()
        {
            if (_blade != null && _blade.gameObject.activeInHierarchy) return _blade;
            _blade = null;
            if (_handR == null) return null;
            foreach (var c in _handR.GetComponentsInChildren<Transform>())
                if (c.name == "EquipSwordHD") { _blade = c.GetComponentInChildren<Renderer>(); break; }
            return _blade;
        }

        partial void StepEnhanceGlow(float dt, LookProfile L)
        {
            var weapon = GetComponent<PlayerController>()?.State?.EquippedWeapon;
            int level = weapon?.Data != null && L.EquipLookEnabled && L.EnhanceGlowEnabled ? weapon.Enhance : 0;
            int tier = EnhanceTierFor(level, L.EnhanceGlowTiers);
            if (tier != EnhanceTierShown) { _enhMoteT = 0f; _enhGleamT = 0f; }
            EnhanceLevelShown = level; EnhanceTierShown = tier;
            if (tier < 0 || dt <= 0f || _handR == null) return;
            var T = L.EnhanceGlowTiers[tier];
            EnhanceColorShown = T.Color;

            var blade = Blade();
            Vector3 lo = blade != null ? blade.bounds.min : _handR.position;
            Vector3 hi = blade != null ? blade.bounds.max : _handR.position + transform.up * _height * 0.3f;

            if (T.MotesPerSecond > 0f)
            {
                _enhMoteT -= dt;
                if (_enhMoteT <= 0f)
                {
                    _enhMoteT = 1f / T.MotesPerSecond;
                    var p = Vector3.Lerp(lo, hi, Random.value);
                    AddMote(p, T.Color, false, null, Mathf.Max(0.1f, L.EnhanceMoteLife), Vector3.up * L.EnhanceMoteRise + Random.insideUnitSphere * 0.08f);
                    EnhanceMotesShown++;
                }
            }

            if (T.Gleam && T.GleamMotes > 0)
            {
                _enhGleamT -= dt;
                if (_enhGleamT <= 0f)
                {
                    _enhGleamT = Mathf.Max(0.3f, T.GleamEvery);
                    var white = Color.Lerp(T.Color, Color.white, 0.55f);
                    for (int i = 0; i < T.GleamMotes; i++)
                    {
                        float u = T.GleamMotes > 1 ? i / (float)(T.GleamMotes - 1) : 0.5f;
                        // later motes live a little longer so the light reads as running hilt -> tip
                        AddMote(Vector3.Lerp(lo, hi, u), white, false, null, Mathf.Max(0.1f, L.EnhanceGleamLife) * (0.6f + 0.6f * u), Vector3.up * 0.02f);
                    }
                    GleamsShown++;
                }
            }
        }
    }
}
