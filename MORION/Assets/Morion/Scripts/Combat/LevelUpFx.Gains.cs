using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Morion.Core;
using Morion.Data;

namespace Morion.Combat
{
    // Level-up gains: under "LEVEL UP!" and the new level, a line lists what she gained (HP, MP, attack, defence,
    // critical chance), coming in one stat at a time with a small pop, so a level reads as getting stronger and
    // not only as a number. The gains are her job's growth per level (or the default growth) times the levels
    // gained, so they match what the stats screen shows. Names, colours, timing and sizes: LookProfile.LevelUpGain*.
    public partial class LevelUpFx
    {
        public int GainsPlays { get; private set; }
        public int GainsShown { get; private set; }
        public int GainsTotal { get; private set; }
        public string GainsText => _gains != null ? _gains.text : "";
        public bool GainsActive => _gains != null && _gains.gameObject.activeInHierarchy && GainsShown > 0;

        Text _gains;
        Coroutine _gainsRun;

        public struct GainEntry { public string Name; public string Value; }

        // Rule: the entries to list for this growth over this many levels: the stats that went up, in the fixed
        // order HP, MP, attack, defence, critical, at most max of them. Critical chance shows as percent points.
        public static GainEntry[] GainEntries(StatBlock growth, int levels, string labelsCsv, int max, float wholeFrom)
        {
            levels = Mathf.Max(1, levels);
            var names = (labelsCsv ?? "").Split(',');
            float[] v = { growth.MaxHP * levels, growth.MaxMP * levels, growth.Attack * levels, growth.Defense * levels, growth.CritChance * levels * 100f };
            var list = new System.Collections.Generic.List<GainEntry>();
            for (int i = 0; i < v.Length && list.Count < Mathf.Max(0, max); i++)
            {
                if (v[i] < 0.05f) continue;
                string name = i < names.Length && names[i].Trim().Length > 0 ? names[i].Trim() : DefaultName(i);
                string num = v[i] >= wholeFrom ? Mathf.RoundToInt(v[i]).ToString() : v[i].ToString("0.0");
                list.Add(new GainEntry { Name = name, Value = "+" + num + (i == 4 ? "%" : "") });
            }
            return list.ToArray();
        }

        static string DefaultName(int i) => i switch { 0 => "HP", 1 => "MP", 2 => "ATK", 3 => "DEF", _ => "CRIT" };

        // Rule: how many entries show at time t (s) after the banner pops.
        public static int GainsShownAt(float t, float delay, float stagger, int total)
        {
            if (total <= 0 || t < delay) return 0;
            if (stagger <= 0f) return total;
            return Mathf.Min(total, 1 + Mathf.FloorToInt((t - delay) / stagger));
        }


        partial void ShowGains(int level, int fromLevel)
        {
            var L = Look;
            if (_gainsRun != null) { StopCoroutine(_gainsRun); _gainsRun = null; }
            EnsureGainsLabel();
            if (_gains == null) return;
            _gains.text = ""; GainsShown = 0; GainsTotal = 0;
            if (!L.LevelUpGainsEnabled) { _gains.gameObject.SetActive(false); return; }
            var st = _player != null ? _player.State : null;
            StatBlock growth = st != null && st.CurrentJob != null ? st.CurrentJob.GrowthPerLevel : LevelCurve.GrowthPerLevel();
            var entries = GainEntries(growth, level - fromLevel, L.LevelUpGainLabels, L.LevelUpGainMax, L.LevelUpGainWholeFrom);
            GainsTotal = entries.Length;
            _gains.gameObject.SetActive(entries.Length > 0);
            if (entries.Length == 0) return;
            GainsPlays++;
            _gainsRun = StartCoroutine(GainsRun(entries));
        }

        IEnumerator GainsRun(GainEntry[] entries)
        {
            var L = Look;
            string nameHex = ColorUtility.ToHtmlStringRGB(L.LevelUpGainNameColor), valHex = ColorUtility.ToHtmlStringRGB(L.LevelUpGainValueColor);
            var rt = (RectTransform)_gains.transform;
            float popT = 99f;
            for (float t = 0f; t < 30f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                int n = GainsShownAt(t, L.LevelUpGainsDelay, L.LevelUpGainsStagger, entries.Length);
                if (n != GainsShown)
                {
                    GainsShown = n;
                    var sb = new StringBuilder();
                    for (int i = 0; i < n; i++)
                    {
                        if (i > 0) sb.Append("   ");
                        sb.Append("<color=#").Append(nameHex).Append('>').Append(entries[i].Name).Append("</color> ");
                        sb.Append("<color=#").Append(valHex).Append('>').Append(entries[i].Value).Append("</color>");
                    }
                    _gains.text = sb.ToString();
                    popT = 0f;
                }
                // the line swells a little each time a stat joins it, then settles
                float pk = Mathf.Clamp01(popT / Mathf.Max(0.01f, L.LevelUpGainPopSeconds));
                float sc = Mathf.Lerp(Mathf.Max(1f, L.LevelUpGainPop), 1f, 1f - (1f - pk) * (1f - pk));
                rt.localScale = new Vector3(sc, sc, 1f);
                popT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (n >= entries.Length && pk >= 1f) break;
                yield return null;
            }
            rt.localScale = Vector3.one;
            _gainsRun = null;
        }

        void EnsureGainsLabel()
        {
            if (_gains != null || _banner == null || _sub == null) return;
            var L = Look;
            _gains = Label("Gains", _sub.font, Mathf.Max(8, L.LevelUpGainsFontSize), new Vector2(0f, L.LevelUpGainsY), L.LevelUpGainNameColor);
            _gains.supportRichText = true;
            _gains.gameObject.SetActive(false);
        }

        // Test hooks: list gains as if she rose from one level to another, and reset the line.
        internal void GainsForTest(int level, int fromLevel) => ShowGains(level, fromLevel);
        internal void GainsClearForTest()
        {
            if (_gainsRun != null) { StopCoroutine(_gainsRun); _gainsRun = null; }
            if (_gains != null) { _gains.text = ""; _gains.gameObject.SetActive(false); _gains.transform.localScale = Vector3.one; }
            GainsShown = 0; GainsTotal = 0;
        }
    }
}
