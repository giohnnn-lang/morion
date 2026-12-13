using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // WEAPON_SLASHSTYLE: the sweep slash takes on the weapon in her hand. Each weapon has its own look
    // (LookProfile.WeaponSlashes): colour, band width, swept angle, reach, brightness and linger, so the wooden sword
    // swings a short warm arc, the steel longsword a long cold-white one, the moonlit blade a pale lingering arc with
    // silver glints and the star staff a broad golden sweep with star sparks. The finisher keeps its own colour,
    // tinted a little toward the weapon's. Rarity and enhancement add glints along the arc, and each enhancement
    // level brightens it. No weapon (or the look switched off): the plain slash. Numbers: LookProfile.WeaponSlash.
    public static partial class WeaponSlash
    {
        public static ItemInstance OverrideForTest;   // self-tests: swing as if holding this
        public static bool UseOverrideForTest;
        public static int Applied { get; private set; }
        public static string LastStyleId { get; private set; } = "";
        public static int LastGlints { get; private set; }
        public static float LastOuter { get; private set; }
        public static float LastSweep { get; private set; }
        public static float LastWidth { get; private set; }
        public static float LastBright { get; private set; }
        public static float LastLife { get; private set; }
        public static Color LastColor { get; private set; }
        public static float LastSwingTime { get; private set; } = -99f;
        internal static void NoteSwingForTest(string id, float at) { LastStyleId = id ?? ""; LastSwingTime = at; }

        // ---- pure rules -------------------------------------------------------------------------------------------
        public static WeaponSlashStyle Find(LookProfile L, string id)
        {
            if (L == null || L.WeaponSlashes == null || string.IsNullOrEmpty(id)) return null;
            foreach (var s in L.WeaponSlashes)
                if (s != null && s.WeaponId == id) return s;
            return null;
        }

        public static int GlintsFor(LookProfile L, WeaponSlashStyle s, Rarity r, int enhance)
        {
            int n = s != null ? Mathf.Max(0, s.Glints) : 0;
            int ri = (int)r;
            if (L != null && L.RarityGlints != null && ri >= 0 && ri < L.RarityGlints.Length) n += Mathf.Max(0, L.RarityGlints[ri]);
            if (L != null && enhance >= Mathf.Max(1, L.EnhanceGlintFrom)) n += Mathf.Max(0, L.EnhanceGlints);
            return Mathf.Clamp(n, 0, 24);
        }

        public static float BrightFor(LookProfile L, WeaponSlashStyle s, int enhance)
            => (s != null ? Mathf.Max(0f, s.BrightMul) : 1f) * (1f + Mathf.Max(0f, L != null ? L.EnhanceBrightPerLevel : 0f) * Mathf.Clamp(enhance, 0, GameState.MaxEnhance));

        // Reshape a swing's arc for the weapon `w` (null: unchanged, no glints).
        public static void Shape(LookProfile L, ItemInstance w, bool finisher, ref float sweep, ref float outer, ref float width,
                                 ref Color color, ref float bright, ref float life, out int glints, out Color glintColor)
        {
            glints = 0; glintColor = L != null ? L.DefaultGlintColor : Color.white;
            if (L == null || !L.WeaponSlashEnabled || w == null || w.Data == null) return;
            var s = Find(L, w.Data.Id);
            if (s != null)
            {
                sweep *= Mathf.Max(0.1f, s.SweepMul);
                outer *= Mathf.Max(0.1f, s.OuterMul);
                width *= Mathf.Max(0.1f, s.WidthMul);
                life *= Mathf.Max(0.1f, s.LifeMul);
                color = finisher ? Color.Lerp(color, s.Color, Mathf.Clamp01(s.FinisherTint)) : s.Color;
                if (s.Glints > 0) glintColor = s.GlintColor;
            }
            bright *= BrightFor(L, s, w.Enhance);
            glints = GlintsFor(L, s, w.Data.Rarity, w.Enhance);
        }

        // ---- running ----------------------------------------------------------------------------------------------
        public static ItemInstance WeaponOf(Transform owner)
        {
            if (UseOverrideForTest) return OverrideForTest;
            var pc = owner != null ? owner.GetComponent<Morion.Player.PlayerController>() : null;
            return pc != null && pc.State != null ? pc.State.EquippedWeapon : null;
        }

        internal static void Note(ItemInstance w, float sweep, float outer, float width, float bright, float life, Color color, int glints)
        {
            Applied++;
            LastStyleId = w != null && w.Data != null ? w.Data.Id : "";
            LastSwingTime = Time.time;   // HitImpact.Weapon: hits right after her swing take the weapon's spark look
            LastSweep = sweep; LastOuter = outer; LastWidth = width; LastBright = bright; LastLife = life; LastColor = color; LastGlints = glints;
        }

        // Glints along the arc just built under `root` (local arc in its XZ plane, angle sign `dir`).
        internal static void Sparkle(Transform root, float outer, float sweep, float dir, int n, Color c)
        {
            var hf = HitFeedback.Instance;
            if (hf == null || root == null || n <= 0) return;
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f) / n;
                float a = (-sweep * 0.5f + sweep * k) * dir * Mathf.Deg2Rad;
                Vector3 local = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * outer * 0.97f;
                hf.Burst(root.TransformPoint(local), 2, c);
            }
        }
    }
}
