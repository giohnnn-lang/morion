using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // UI_ELITEBAR: over an elite's HP bar, its name with its trait ("정예 강철 슬라임") in its aura colour, and a
    // gold rim round the bar, so an elite reads at a glance in a crowd. A plain monster's bar is unchanged.
    // Numbers: LookProfile.EliteBar*.
    public partial class MonsterBars
    {
        partial class Bar
        {
            public Text Name;
            public Image Back;
            public Combatant AiOf;
            public MonsterAI Ai;
        }

        partial void MakeEliteTag(Bar b, Image back)
        {
            b.Back = back;
            var go = new GameObject("EliteName", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(b.Rt, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(240f, 24f);
            var t = go.GetComponent<Text>();
            t.font = IconSlot.UIFont; t.alignment = TextAnchor.LowerCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            UiSkin.Text(t);
            t.enabled = false;
            b.Name = t;
        }

        partial void StepEliteTag(Bar b, Combatant c)
        {
            if (b.Name == null) return;
            var L = Look;
            if (b.AiOf != c) { b.AiOf = c; b.Ai = c != null ? c.GetComponent<MonsterAI>() : null; }
            bool elite = L.EliteBarEnabled && b.Ai != null && b.Ai.IsElite;
            b.Name.enabled = elite;
            if (b.Back != null) b.Back.color = elite ? L.EliteBarRim : L.MonsterBarBack;
            if (!elite) return;
            float scale = Screen.height / 1080f;
            b.Name.fontSize = Mathf.Max(8, Mathf.RoundToInt(Mathf.Max(6, L.EliteBarNameSize) * scale));
            b.Name.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Max(0f, L.EliteBarNameGap) * scale);
            string n = b.Ai.ShownName;
            if (b.Name.text != n) b.Name.text = n;
            b.Name.color = b.Ai.AuraColor;
        }

        // for tests: the elite name over a monster's bar, if its bar is up and the name shows
        public bool EliteTag(Combatant c, out string text, out Color color, out Color rim)
        {
            var b = Find(c);
            bool on = b != null && b.Name != null && b.Name.enabled;
            text = on ? b.Name.text : ""; color = on ? b.Name.color : Color.clear;
            rim = b != null && b.Back != null ? b.Back.color : Color.clear;
            return on;
        }
    }
}
