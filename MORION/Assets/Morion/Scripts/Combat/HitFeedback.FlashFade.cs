using UnityEngine;

namespace Morion.Combat
{
    // The hit flash overlay holds full for a beat, then fades out over the rest of its time instead of switching
    // off in one frame. Fades the overlay's _BaseColor through a per-material property block on the overlay's
    // slot only; when the flash ends the slot's block goes back to the overlay's own colour and is dropped, so
    // nothing faded is left for whatever goes in that slot next.
    // Tunables: HitFeelData.FlashFade*.
    public partial class HitFeedback
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _fadeMpb;

        public float LastFlashShare { get; private set; } = 1f;

        // Brightness share with `left` real seconds of a `dur` flash remaining: full while holding, then
        // falls to exactly 0 at the end.
        public static float FlashShareAt(float left, float dur, float holdShare, float power)
        {
            if (dur <= 0f || left <= 0f) return 0f;
            float k = Mathf.Clamp01(left / dur);                     // 1 at the start, 0 at the end
            float fadeSpan = 1f - Mathf.Clamp01(holdShare);
            if (fadeSpan <= 1e-4f || k >= fadeSpan) return 1f;
            return Mathf.Pow(k / fadeSpan, Mathf.Max(0.1f, power));
        }

        partial void FlashFadeStep(Flash f, float now)
        {
            if (Data == null || !Data.FlashFadeEnabled || f.R == null || f.Overlay == null) return;
            int at = f.Original.Length;
            var mats = f.R.sharedMaterials;
            if (at >= mats.Length || mats[at] != f.Overlay) return;   // someone else changed the list: leave it
            float share = FlashShareAt(f.EndRealtime - now, Data.FlashDuration, Data.FlashHoldShare, Data.FlashFadePower);
            LastFlashShare = share;
            if (!f.Overlay.HasProperty(BaseColorId)) return;   // nothing to fade (e.g. no graphics device): set no block
            if (_fadeMpb == null) _fadeMpb = new MaterialPropertyBlock();
            f.R.GetPropertyBlock(_fadeMpb, at);
            Color c = f.Overlay.GetColor(BaseColorId);
            _fadeMpb.SetColor(BaseColorId, new Color(c.r * share, c.g * share, c.b * share, c.a));
            f.R.SetPropertyBlock(_fadeMpb, at);
        }

        // At the end of a flash: put the overlay's full colour back in its slot's block (so nothing faded is left
        // behind even where the block cannot be dropped), then drop the block for that slot.
        partial void FlashFadeClear(Flash f)
        {
            if (f.R == null) return;
            int at = f.Original.Length;
            if (_fadeMpb == null) _fadeMpb = new MaterialPropertyBlock();
            f.R.GetPropertyBlock(_fadeMpb, at);
            if (!_fadeMpb.isEmpty)
            {
                Color full = f.Overlay != null && f.Overlay.HasProperty(BaseColorId) ? f.Overlay.GetColor(BaseColorId) : Color.white;
                _fadeMpb.SetColor(BaseColorId, full);
                f.R.SetPropertyBlock(_fadeMpb, at);
            }
            try { f.R.SetPropertyBlock(null, at); }   // null clears the slot's block
            catch (System.Exception) { }             // kept as the full colour above, which changes nothing
        }
    }
}
