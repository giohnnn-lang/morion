using UnityEngine;

namespace Morion.Systems
{
    // Minimap camera rig: top-down orthographic camera following the player (north-up),
    // rendering into the HUD RawImage texture. Scene-wired by FieldSetup.AddMinimap.
    public class MinimapRig : MonoBehaviour
    {
        static readonly Vector3 Up = new Vector3(0f, 0f, -1f); // screen-up = world -Z (north)

        Transform _target;
        RectTransform _arrow;
        float _height = 40f;

        void Start()
        {
            var player = GameObject.Find("Player");
            if (player != null) _target = player.transform;
            var arrowGo = GameObject.Find("HUDCanvas/MinimapFrame/PlayerArrow");
            if (arrowGo != null)
            {
                _arrow = arrowGo.GetComponent<RectTransform>();
                var raw = arrowGo.GetComponent<UnityEngine.UI.RawImage>();
                if (raw != null && raw.texture == null) raw.texture = MakeArrowTexture();
            }
            Snap();
        }

        void LateUpdate()
        {
            Snap();
            if (_target != null && _arrow != null)
            {
                var f = _target.forward;
                float deg = Mathf.Atan2(f.x, -f.z) * Mathf.Rad2Deg; // clockwise from north
                _arrow.rotation = Quaternion.Euler(0f, 0f, -deg);
            }
        }

        public static Texture2D MakeArrowTexture()
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)(S - 1), v = y / (float)(S - 1);
                bool head = v > 0.42f && Mathf.Abs(u - 0.5f) < 0.42f * (v - 0.42f) / 0.58f + 0.02f;
                bool shaft = Mathf.Abs(u - 0.5f) < 0.13f && v <= 0.5f;
                tex.SetPixel(x, y, (head || shaft) ? Color.white : Color.clear);
            }
            tex.Apply();
            return tex;
        }

        void Snap()
        {
            if (_target == null) return;
            var p = _target.position;
            transform.position = new Vector3(p.x, _height, p.z);
            transform.rotation = Quaternion.LookRotation(Vector3.down, Up);
        }
    }
}
