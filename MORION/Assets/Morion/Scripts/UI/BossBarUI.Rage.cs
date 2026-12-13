using UnityEngine;
using Morion.Combat;

namespace Morion
{
    // UI_BOSSRAGE: once the boss has enraged (MonsterAI.Enrage), its bar burns orange and pulses gently, and the name
    // line becomes "{name} · 분노", so she knows its moves have changed (shockwaves, rockfall). Calm again (a new
    // life), the bar and name go back. Tunables: LookProfile.BossRage*.
    public partial class BossBarUI
    {
        Color _rgPlain;
        bool _rgKept, _rgOn;
        string _rgName;
        public bool RageShown => _rgOn;
        public string NameShown => _name != null ? _name.text : "";
        public Color FillColorShown => _fill != null ? _fill.color : Color.clear;
        public Color PlainFillForTest => _rgKept ? _rgPlain : FillColorShown;

        // The bar colour at pulse position k (0 = full rage colour, 1 = eased back by `pulse` toward the plain one).
        public static Color RageColorAt(Color plain, Color rage, float pulse, float k)
            => Color.Lerp(rage, plain, Mathf.Clamp01(pulse) * Mathf.Clamp01(k));

        public static string RageName(string fmt, string name)
        {
            if (string.IsNullOrEmpty(fmt)) return name;
            try { return string.Format(fmt, name); } catch (System.FormatException) { return name; }
        }

        partial void StepRage()
        {
            if (_fill == null || _name == null || _boss == null) return;
            var L = UiSkin.Look;
            if (!_rgKept) { _rgPlain = _fill.color; _rgName = _name.text; _rgKept = true; }
            bool on = L.BossRageEnabled && _boss.Enraged;
            if (on)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Max(0.1f, L.BossRagePulseHz) * Mathf.PI * 2f);
                _fill.color = RageColorAt(_rgPlain, L.BossRageColor, L.BossRagePulse, k);
                string n = RageName(L.BossRageLabel, _rgName);
                if (_name.text != n) _name.text = n;
            }
            else if (_rgOn)
            {
                _fill.color = _rgPlain;
                _name.text = _rgName;
            }
            _rgOn = on;
        }
    }
}
