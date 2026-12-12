using System.Collections.Generic;
using UnityEngine;

namespace Morion.Player
{
    // Blinking: every few seconds (random within the profile's range) the eyelid blend shapes of her face
    // close fast, stay shut a moment and open a little slower; now and then a quick second blink follows.
    // Shapes are found by name on her skinned meshes once; a model without eyelid shapes is left alone.
    // Numbers: HeroineMotionProfile.Blink.
    public partial class HeroineMotion
    {
        readonly List<SkinnedMeshRenderer> _blinkSmr = new List<SkinnedMeshRenderer>();
        readonly List<int> _blinkIdx = new List<int>();
        bool _blinkScanned, _blinkTwice, _blinkSecond;
        float _blinkNext = -1f, _blinkT = -1f, _blinkLastW;

        public int Blinks { get; private set; }
        public int BlinkShapes => _blinkIdx.Count;
        public float BlinkWeight01 { get; private set; }

        // Self-test: blink on the next frame (no double).
        public void BlinkNowForTest() { _blinkNext = 0f; _blinkSecond = true; }

        // A wide eye dart (HeroineMotion.Saccade) brings a blink unless one is already under way.
        partial void DartBlink() { if (_blinkT < 0f) { _blinkNext = 0f; _blinkSecond = true; } }

        public static bool BlinkShapeMatches(string shape, string[] keys)
        {
            if (string.IsNullOrEmpty(shape) || keys == null) return false;
            string s = shape.ToLowerInvariant();
            foreach (var k in keys)
                if (!string.IsNullOrEmpty(k) && s.Contains(k.ToLowerInvariant())) return true;
            return false;
        }

        // 0 open .. 1 shut, t seconds into one blink.
        public static float BlinkCurve(float t, float close, float hold, float open)
        {
            if (t <= 0f) return 0f;
            if (t < close) return Mathf.SmoothStep(0f, 1f, t / Mathf.Max(close, 1e-4f));
            t -= close;
            if (t < hold) return 1f;
            t -= hold;
            if (t < open) return 1f - Mathf.SmoothStep(0f, 1f, t / Mathf.Max(open, 1e-4f));
            return 0f;
        }

        void ScanBlink()
        {
            _blinkScanned = true;
            var names = new List<string>();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null) continue;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string n = mesh.GetBlendShapeName(i);
                    if (!BlinkShapeMatches(n, Profile.BlinkShapeKeys)) continue;
                    _blinkSmr.Add(smr); _blinkIdx.Add(i); names.Add(n);
                }
            }
            Debug.Log($"[MOTION] blink shapes={names.Count} {string.Join(",", names)}");
        }

        partial void StepBlink(float dt)
        {
            var P = Profile;
            if (!P.BlinkEnabled) return;
            if (!_blinkScanned) ScanBlink();
            if (_blinkIdx.Count == 0) return;
            float now = Time.time;
            float min = Mathf.Max(0.2f, P.BlinkIntervalMin), max = Mathf.Max(min, P.BlinkIntervalMax);
            if (_blinkNext < 0f) _blinkNext = now + Random.Range(min, max);
            if (_blinkT < 0f && now >= _blinkNext)
            {
                _blinkT = 0f;
                Blinks++;
                _blinkTwice = !_blinkSecond && Random.value < P.BlinkDoubleChance;
                _blinkSecond = false;
            }
            float w = 0f;
            if (_blinkT >= 0f)
            {
                _blinkT += dt;
                float hold = P.BlinkHold + _blinkExtraHold;   // HeroineMotion.HurtBlink holds a hit's blink longer
                w = BlinkCurve(_blinkT, P.BlinkClose, hold, P.BlinkOpen);
                if (_blinkT >= P.BlinkClose + hold + P.BlinkOpen)
                {
                    _blinkT = -1f; w = 0f; _blinkExtraHold = 0f;
                    if (_blinkTwice) { _blinkTwice = false; _blinkSecond = true; _blinkNext = now + Mathf.Max(0f, P.BlinkDoubleGap); }
                    else _blinkNext = now + Random.Range(min, max);
                }
            }
            BlinkFloor(dt, ref w);   // HeroineMotion.Squint
            BlinkWeight01 = w;
            if (w <= 0f && _blinkLastW <= 0f) return;   // leave the shapes alone between blinks
            _blinkLastW = w;
            for (int i = 0; i < _blinkIdx.Count; i++)
                if (_blinkSmr[i] != null) _blinkSmr[i].SetBlendShapeWeight(_blinkIdx[i], w * P.BlinkMaxWeight);
        }
    }
}
