using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Dynamic resolution (Systems/DynamicResolution): keep the frame rate steady on the target PC")]
        [Tooltip("When frames run slower than the target for a while, draw the 3D scene at a slightly lower resolution " +
                 "(the HUD stays sharp) and raise it again once there is headroom. Stops hitches in busy fights.")]
        public bool DynResEnabled = true;
        [Tooltip("Also run it in the editor's play mode. Off by default: the editor is slower than a build, and the " +
                 "render scale lives on the pipeline asset (it is put back when play stops).")]
        public bool DynResInEditor = false;
        public float DynResTargetFps = 60f;
        [Tooltip("Lowest and highest render scale it may use.")]
        [Range(0.5f, 1f)] public float DynResMinScale = 0.75f;
        [Range(0.5f, 1.5f)] public float DynResMaxScale = 1f;
        [Tooltip("Render scale change per step.")]
        [Range(0.01f, 0.25f)] public float DynResStep = 0.05f;
        [Tooltip("Seconds of frames slower than the target (by DynResOverBy) before one step down.")]
        public float DynResDownAfter = 1f;
        [Tooltip("A frame counts as slow when it takes this many times the target frame time.")]
        public float DynResOverBy = 1.08f;
        [Tooltip("Seconds of frames faster than DynResHeadroom x the target before one step up.")]
        public float DynResUpAfter = 4f;
        [Range(0.3f, 1f)] public float DynResHeadroom = 0.8f;
        [Tooltip("How fast the averaged frame time follows the real one (1/s).")]
        public float DynResSmoothing = 4f;
        [Tooltip("Frames longer than this (s) are loading hitches and are ignored.")]
        public float DynResIgnoreAbove = 0.25f;
    }
}
