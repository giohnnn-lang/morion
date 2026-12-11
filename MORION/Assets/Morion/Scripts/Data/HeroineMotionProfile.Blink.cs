using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Blink (HeroineMotion.Blink): eyelids close now and then, sometimes twice")]
        [Tooltip("Drives the face mesh's own eyelid blend shapes; if the model has none, nothing happens.")]
        public bool BlinkEnabled = true;
        [Tooltip("A blend shape whose name contains any of these (case ignored) is an eyelid-close shape.")]
        public string[] BlinkShapeKeys = { "blink", "eyeclose", "eye_close", "eyesclosed", "eyes_closed", "closeeye", "close_eye" };
        [Tooltip("Seconds between blinks, picked at random in this range.")]
        public float BlinkIntervalMin = 2.2f;
        public float BlinkIntervalMax = 5.5f;
        [Tooltip("Seconds to close, stay shut and open again (opening is slower than closing).")]
        public float BlinkClose = 0.06f;
        public float BlinkHold = 0.04f;
        public float BlinkOpen = 0.12f;
        [Tooltip("Chance a blink is followed by a second one after BlinkDoubleGap seconds.")]
        [Range(0f, 1f)] public float BlinkDoubleChance = 0.15f;
        public float BlinkDoubleGap = 0.12f;
        [Tooltip("Blend shape weight when fully shut (Unity's blend shapes go 0..100).")]
        public float BlinkMaxWeight = 100f;
    }
}
