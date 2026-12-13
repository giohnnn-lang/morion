using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // UI_ROUTALERT: a creature that turns tail because an elite fell beside it (MonsterAI.LeaderFall) shows a pale blue
    // '!?' over its head that rises with the lost-her wobble, so the rout reads at a glance. Numbers: LookProfile.RoutAlert*.
    public partial class MonsterAlerts
    {
        public int Routs { get; private set; }

        public void ShowRout(MonsterAI m)
        {
            var L = Look;
            if (m == null || L == null || !L.RoutAlertEnabled) return;
            Pop p = null;
            foreach (var q in _pops) if (q.M == m && q.T >= 0f) { p = q; break; }
            if (p == null) foreach (var q in _pops) if (q.T < 0f) { p = q; break; }
            if (p == null) { p = Build(); _pops.Add(p); }
            p.M = m; p.T = 0f; p.Alert = false; p.Head = SpeechBubble.HeadHeight(m.transform);
            p.Life = Mathf.Max(0.2f, L.RoutAlertSeconds);
            p.Glyph.text = L.RoutAlertGlyph;
            p.Glyph.fontSize = L.AlertSize;
            p.Glyph.color = L.RoutAlertColor;
            var o = p.Glyph.GetComponent<UnityEngine.UI.Outline>(); if (o != null) o.effectColor = L.AlertOutline;
            Routs++;
        }
    }
}
