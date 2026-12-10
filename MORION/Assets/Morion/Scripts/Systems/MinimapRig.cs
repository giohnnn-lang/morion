using UnityEngine;

namespace Morion.Systems
{
    // Minimap camera rig: top-down orthographic camera following the player (north-up),
    // rendering into the HUD RawImage texture. Scene-wired by FieldSetup.AddMinimap.
    public class MinimapRig : MonoBehaviour
    {
        static readonly Vector3 Up = new Vector3(0f, 0f, -1f); // screen-up = world -Z (north)

        Transform _target;
        float _height = 40f;

        void Start()
        {
            var player = GameObject.Find("Player");
            if (player != null) _target = player.transform;
            Snap();
        }

        void LateUpdate() => Snap();

        void Snap()
        {
            if (_target == null) return;
            var p = _target.position;
            transform.position = new Vector3(p.x, _height, p.z);
            transform.rotation = Quaternion.LookRotation(Vector3.down, Up);
        }
    }
}
