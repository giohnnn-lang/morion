using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Rout alert (MonsterAlerts.Rout): a creature that loses heart when an elite falls shows a wobbling '!?'")]
        public bool RoutAlertEnabled = true;
        public string RoutAlertGlyph = "!?";
        public Color RoutAlertColor = new Color(0.55f, 0.86f, 1f, 1f);
        [Tooltip("How long the glyph stays (s).")]
        public float RoutAlertSeconds = 1.2f;
    }
}
