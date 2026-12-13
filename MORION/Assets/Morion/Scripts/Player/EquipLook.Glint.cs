using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_EQUIPGLINT: a beat after she takes a new weapon in hand, a bright point runs up the blade from the hilt to
    // the tip, shedding sparkles in the weapon's rarity colour, and flashes as a star at the tip. Without a blade in
    // hand (another job's weapon) only the usual equip burst plays. Numbers: LookProfile.EquipGlint*.
    public partial class EquipLook
    {
        float _glT = -1f, _glWait;
        int _glSteps;
        Color _glColor = Color.white;
        public int GlintRuns { get; private set; }
        public int GlintTips { get; private set; }
        public float GlintProgress { get; private set; } = -1f;   // 0..1 while the shine runs, -1 otherwise

        // ---- pure rules ---------------------------------------------------------------------------------------
        // The shine's place along the blade at u (eased: quick start, slowing as it reaches the tip).
        public static Vector3 GlintPoint(float u, Vector3 hilt, Vector3 tip)
        {
            float k = Mathf.Clamp01(u);
            return Vector3.Lerp(hilt, tip, 1f - (1f - k) * (1f - k));
        }

        // How many of `steps` sparkle bursts are due by u.
        public static int GlintStepsBy(float u, int steps) => steps <= 0 ? 0 : Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(u) * steps + 1e-4f), 0, steps);

        // The blade's hilt and tip in world space: the ends of its longest side, the hilt being the end nearer the hand.
        public static bool BladeEnds(Renderer blade, Vector3 hand, out Vector3 hilt, out Vector3 tip)
        {
            hilt = tip = hand;
            if (blade == null) return false;
            var b = blade.localBounds;
            // the longest side as it stands in the world (the renderer's scale counts, not just its mesh)
            var tr = blade.transform;
            Vector3 s = new Vector3(tr.TransformVector(new Vector3(b.size.x, 0f, 0f)).magnitude,
                                    tr.TransformVector(new Vector3(0f, b.size.y, 0f)).magnitude,
                                    tr.TransformVector(new Vector3(0f, 0f, b.size.z)).magnitude);
            int ax = s.x >= s.y && s.x >= s.z ? 0 : (s.y >= s.z ? 1 : 2);
            Vector3 a = b.center, c = b.center;
            a[ax] = b.min[ax]; c[ax] = b.max[ax];
            Vector3 wa = blade.transform.TransformPoint(a), wc = blade.transform.TransformPoint(c);
            if ((wa - hand).sqrMagnitude <= (wc - hand).sqrMagnitude) { hilt = wa; tip = wc; } else { hilt = wc; tip = wa; }
            return (tip - hilt).sqrMagnitude > 1e-6f;
        }

        // ---- running ------------------------------------------------------------------------------------------
        public void GlintNowForTest(Color c) { BeginGlint(c, 0f); }
        internal bool HasBladeForTest => Blade() != null;

        partial void StartGlint(ItemSlot slot, ItemData d, LookProfile L)
        {
            if (slot != ItemSlot.Weapon || d == null || !L.EquipGlintEnabled) return;
            BeginGlint(IconLibrary.RarityColor(d.Rarity), Mathf.Max(0f, L.EquipGlintDelay));
        }

        void BeginGlint(Color rarity, float delay)
        {
            var L = Look;
            _glColor = Color.Lerp(rarity, Color.white, Mathf.Clamp01(L.EquipGlintWhite));
            _glColor.a = 1f;
            _glT = 0f; _glWait = delay; _glSteps = 0;
            GlintProgress = 0f;
            GlintRuns++;
        }

        partial void StepGlint(float dt, LookProfile L)
        {
            if (_glT < 0f) return;
            if (_glWait > 0f) { _glWait -= dt; return; }
            var blade = Blade();
            if (blade == null || _handR == null || !BladeEnds(blade, _handR.position, out var hilt, out var tip)) { _glT = -1f; GlintProgress = -1f; return; }
            _glT += dt;
            float u = _glT / Mathf.Max(0.05f, L.EquipGlintSeconds);
            GlintProgress = Mathf.Clamp01(u);
            var hf = HitFeedback.Instance;
            int due = GlintStepsBy(u, L.EquipGlintSteps);
            while (_glSteps < due)
            {
                _glSteps++;
                float su = (float)_glSteps / Mathf.Max(1, L.EquipGlintSteps);
                if (hf != null && L.EquipGlintStepSparks > 0) hf.Burst(GlintPoint(su, hilt, tip), L.EquipGlintStepSparks, _glColor);
            }
            if (u < 1f) return;
            if (hf != null && L.EquipGlintTipSparks > 0) hf.Burst(tip, L.EquipGlintTipSparks, _glColor);
            if (L.EquipGlintLight > 0f) CombatFx.ImpactLight(tip, _glColor, L.EquipGlintLight);
            GlintTips++;
            _glT = -1f; GlintProgress = -1f;
        }
    }
}
