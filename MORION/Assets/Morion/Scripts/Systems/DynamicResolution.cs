using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Morion.Data;

namespace Morion.Systems
{
    // Keeps the frame rate steady on the target PC (GTX 1050 Ti, 1080p 60): when the averaged frame time stays over
    // the budget, the 3D scene is drawn at a slightly lower render scale (UI is unaffected), one small step at a
    // time; with steady headroom it steps back up. The pipeline asset's own scale is put back when it stops.
    public class DynamicResolution : MonoBehaviour
    {
        public static DynamicResolution Instance { get; private set; }

        // The decision logic, kept apart from Unity so the self-test can drive it with made-up frame times.
        public struct Governor
        {
            public float Scale, AvgFrame, Over, Under;
            public bool Started;

            public void Reset(float scale) { Scale = scale; AvgFrame = 0f; Over = Under = 0f; Started = false; }

            // returns true when Scale changed
            public bool Step(LookProfile L, float frameSeconds)
            {
                if (frameSeconds <= 0f || frameSeconds > Mathf.Max(0.05f, L.DynResIgnoreAbove)) return false;
                if (!Started) { AvgFrame = frameSeconds; Started = true; }
                AvgFrame = Mathf.Lerp(AvgFrame, frameSeconds, 1f - Mathf.Exp(-Mathf.Max(0.1f, L.DynResSmoothing) * frameSeconds));
                float budget = 1f / Mathf.Max(10f, L.DynResTargetFps);
                float lo = Mathf.Min(L.DynResMinScale, L.DynResMaxScale), hi = Mathf.Max(L.DynResMinScale, L.DynResMaxScale);
                float before = Scale;
                Scale = Mathf.Clamp(Scale, lo, hi);
                if (AvgFrame > budget * Mathf.Max(1f, L.DynResOverBy)) { Over += frameSeconds; Under = 0f; }
                else if (AvgFrame < budget * L.DynResHeadroom) { Under += frameSeconds; Over = 0f; }
                else { Over = Mathf.Max(0f, Over - frameSeconds); Under = 0f; }
                if (Over >= L.DynResDownAfter) { Scale = Mathf.Max(lo, Scale - L.DynResStep); Over = 0f; }
                else if (Under >= L.DynResUpAfter) { Scale = Mathf.Min(hi, Scale + L.DynResStep); Under = 0f; }
                return !Mathf.Approximately(before, Scale);
            }
        }

        public Governor State;
        public float CurrentScale => State.Scale;
        public bool Active { get; private set; }
        public int Changes { get; private set; }

        UniversalRenderPipelineAsset _asset;
        float _assetOriginal = 1f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("DynamicResolution").AddComponent<DynamicResolution>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            State.Reset(1f);
        }

        void Update()
        {
            var L = Look;
            Active = L.DynResEnabled && (!Application.isEditor || L.DynResInEditor);
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset != _asset)
            {
                // quality level changed (other pipeline asset) or first frame: hand the old one back, adopt the new
                Restore();
                _asset = asset;
                if (_asset != null) { _assetOriginal = _asset.renderScale; State.Reset(Mathf.Clamp(_assetOriginal, L.DynResMinScale, L.DynResMaxScale)); }
            }
            if (_asset == null) return;
            if (!Active) { if (!Mathf.Approximately(_asset.renderScale, _assetOriginal)) _asset.renderScale = _assetOriginal; return; }
            if (State.Step(L, Time.unscaledDeltaTime)) Changes++;
            if (!Mathf.Approximately(_asset.renderScale, State.Scale)) _asset.renderScale = State.Scale;
        }

        void Restore()
        {
            if (_asset != null) _asset.renderScale = _assetOriginal;
        }

        void OnApplicationQuit() => Restore();

        void OnDestroy()
        {
            Restore();
            if (Instance == this) Instance = null;
        }
    }
}
