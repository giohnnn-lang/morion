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
        RectTransform _markerQuest, _markerShop, _markerDungeon;
        Transform _questTarget, _shopTarget;
        Vector3 _dungeonGate = new Vector3(22f, 0f, 6f);
        QuestGiver _giver;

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
            _markerQuest = FindMarker("MarkerQuest");
            _markerShop = FindMarker("MarkerShop");
            _markerDungeon = FindMarker("MarkerDungeon");
            var vil = GameObject.Find("Villager");
            if (vil != null) { _questTarget = vil.transform; _giver = vil.GetComponent<QuestGiver>(); }
            var shop = GameObject.Find("ShopStall");
            if (shop != null) _shopTarget = shop.transform;
            var dz = GameObject.Find("DungeonZone");
            if (dz != null) _dungeonGate = dz.transform.position + new Vector3(0f, 0f, -10f);
            Snap();
        }

        RectTransform FindMarker(string name)
        {
            var go = GameObject.Find("HUDCanvas/MinimapFrame/" + name);
            if (go == null) return null;
            var raw = go.GetComponent<UnityEngine.UI.RawImage>();
            if (raw != null && raw.texture == null) raw.texture = MakeDotTexture();
            return go.GetComponent<RectTransform>();
        }

        void PlaceMarker(RectTransform marker, Vector3 worldPos)
        {
            if (marker == null || _target == null) return;
            var rel = worldPos - _target.position;
            var off = new Vector2(rel.x / 28f, -rel.z / 28f) * 140f;
            float max = 62f;
            if (off.magnitude > max) off = off.normalized * max;
            marker.anchoredPosition = off;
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
            if (_questTarget != null) PlaceMarker(_markerQuest, _questTarget.position);
            if (_shopTarget != null) PlaceMarker(_markerShop, _shopTarget.position);
            PlaceMarker(_markerDungeon, _dungeonGate);
            if (_markerQuest != null && _giver != null)
            {
                var raw = _markerQuest.GetComponent<UnityEngine.UI.RawImage>();
                string s = _giver.QuestState;
                if (raw != null) raw.color = s == "Ready" ? new Color(1f, 0.8f, 0.15f, 1f)
                    : s == "Active" ? new Color(1f, 0.95f, 0.5f, 1f)
                    : s == "Done" ? new Color(0.6f, 0.6f, 0.6f, 1f)
                    : Color.white;
                float pulse = s == "Ready" ? 1f + 0.18f * Mathf.Sin(Time.time * 6f) : 1f;
                _markerQuest.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public static Texture2D MakeDotTexture()
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - S / 2f) / (S / 2f), dy = (y - S / 2f) / (S / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = d < 0.85f ? 1f : d < 1f ? 1f - (d - 0.85f) / 0.15f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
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
