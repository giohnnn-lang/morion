using UnityEngine;
using Morion.Data;

namespace Morion.Camera
{
    // Framing A/B: LookProfile can start the follow camera a little higher and wider (the world reads bigger, the
    // heroine stays as she is). Applied once, at the camera's first frame; off by default so the PC can compare
    // captures before choosing. Tunables: LookProfile.Framing*.
    public partial class QuarterViewCamera
    {
        bool _framed;
        public bool FramingApplied { get; private set; }

        static LookProfile CurrentLook()
        {
            var d = Morion.Systems.LookDirector.Instance;
            return d != null && d.Data != null ? d.Data : LookProfile.LoadOrDefault();
        }

        public void ApplyFraming(LookProfile look)
        {
            _framed = true;
            if (look == null || !look.FramingEnabled) return;
            Distance = Mathf.Clamp(look.FramingDistance, 5f, 15f);
            if (_cam == null) _cam = GetComponent<UnityEngine.Camera>();
            if (_cam != null)
            {
                if (_baseFov <= 0f) _baseFov = _cam.fieldOfView;
                _baseFov = Mathf.Clamp(_baseFov + look.FramingFovOffset, 20f, 100f);
                _cam.fieldOfView = _baseFov;
            }
            FramingApplied = true;
        }
    }
}
