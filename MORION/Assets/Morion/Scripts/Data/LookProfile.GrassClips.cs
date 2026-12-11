using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Grass clippings from swings (GrassField.Clips)")]
        [Tooltip("A swing whose blade point is over the grass field throws a little spray of cut grass.")]
        public bool GrassClipsEnabled = true;
        [Tooltip("Bits per normal swing, per finisher, and per spin skill.")]
        public int GrassClips = 4;
        public int GrassClipsFinisher = 7;
        public int GrassClipsSkill = 10;
        [Tooltip("Two greens, mixed half and half (fresh tips and darker stems).")]
        public Color GrassClipColor = new Color(0.58f, 0.82f, 0.34f, 1f);
        public Color GrassClipColorDark = new Color(0.36f, 0.6f, 0.22f, 1f);
        [Tooltip("Height above the ground where the bits start (m).")]
        public float GrassClipLift = 0.15f;
    }
}
