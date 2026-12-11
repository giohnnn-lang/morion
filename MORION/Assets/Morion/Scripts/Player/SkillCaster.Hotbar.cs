using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // Hotbar juice: the slot presses in when its skill goes off, pops with a warm glow the moment its
    // cooldown ends (so she knows it's back without reading numbers), and shakes when a cast is refused.
    // Springs run on unscaled time so hit-stop never freezes the bar. Numbers in LookProfile.Hotbar*.
    public partial class SkillCaster
    {
        float[] _hbScale, _hbVel, _hbFlash, _hbShake;
        bool[] _hbWasCd;
        Vector2[] _hbHome;
        Image[] _hbGlow;
        public int ReadyPops { get; private set; }

        static LookProfile HbLook => UiSkin.Look;

        bool HotbarJuiceReady()
        {
            if (_slots == null || !HbLook.HotbarJuice) return false;
            if (_hbScale != null && _hbScale.Length == _slots.Length) return true;
            int n = _slots.Length;
            _hbScale = new float[n]; _hbVel = new float[n]; _hbFlash = new float[n]; _hbShake = new float[n];
            _hbWasCd = new bool[n]; _hbHome = new Vector2[n]; _hbGlow = new Image[n];
            for (int i = 0; i < n; i++)
            {
                _hbScale[i] = 1f; _hbFlash[i] = -1f; _hbShake[i] = -1f;
                _hbHome[i] = _slots[i].Root.anchoredPosition;
                var go = new GameObject("ReadyGlow", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_slots[i].Root, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(-4f, -4f); rt.offsetMax = new Vector2(4f, 4f);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                if (UiSkin.On) { img.sprite = UiSkin.Rounded(HbLook.UiSlotRadius + 4f, 0f, true, 0f); img.type = Image.Type.Sliced; }
                img.color = new Color(0f, 0f, 0f, 0f);
                _hbGlow[i] = img;
            }
            return true;
        }

        int SlotIndexOf(SkillData s)
        {
            if (Skills == null || s == null) return -1;
            for (int i = 0; i < Skills.Length; i++) if (Skills[i] == s) return i;
            return -1;
        }

        public void HotbarPress(int i)
        {
            if (!HotbarJuiceReady() || i < 0 || i >= _hbScale.Length) return;
            _hbScale[i] = Mathf.Min(_hbScale[i], HbLook.HotbarPress); _hbVel[i] = 0f;
        }

        public void HotbarDeny(int i)
        {
            if (!HotbarJuiceReady() || i < 0 || i >= _hbShake.Length) return;
            _hbShake[i] = 0f;
        }

        void HotbarReady(int i)
        {
            _hbScale[i] = HbLook.HotbarReadyPop; _hbVel[i] = 0f; _hbFlash[i] = 0f;
            ReadyPops++;
        }

        public float HotbarScale(int i) => _hbScale != null && i >= 0 && i < _hbScale.Length ? _hbScale[i] : 1f;
        public bool HotbarGlowing(int i) => _hbFlash != null && i >= 0 && i < _hbFlash.Length && _hbFlash[i] >= 0f;
        public bool HotbarShaking(int i) => _hbShake != null && i >= 0 && i < _hbShake.Length && _hbShake[i] >= 0f;

        // Test hook: put a skill on a short cooldown without casting it.
        public void SetCooldownForTest(SkillData s, float seconds) { if (s != null) _cdEnd[s.Id] = Time.time + seconds; }

        // Called from UpdateHotbar per slot after its state is known.
        void JuiceSlot(int i, bool onCooldown, bool usable)
        {
            if (!HotbarJuiceReady()) return;
            if (_hbWasCd[i] && !onCooldown && usable) HotbarReady(i);
            _hbWasCd[i] = onCooldown;
        }

        void AnimateHotbar()
        {
            if (!HotbarJuiceReady()) return;
            var L = HbLook;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < _slots.Length; i++)
            {
                _hbVel[i] += (-L.HotbarSpring * (_hbScale[i] - 1f) - L.HotbarDamping * _hbVel[i]) * dt;
                _hbScale[i] += _hbVel[i] * dt;
                if (Mathf.Abs(_hbScale[i] - 1f) < 0.002f && Mathf.Abs(_hbVel[i]) < 0.01f) { _hbScale[i] = 1f; _hbVel[i] = 0f; }
                _slots[i].Root.localScale = new Vector3(_hbScale[i], _hbScale[i], 1f);

                float dx = 0f;
                if (_hbShake[i] >= 0f)
                {
                    _hbShake[i] += dt;
                    float k = _hbShake[i] / Mathf.Max(0.01f, L.HotbarDenyTime);
                    if (k >= 1f) _hbShake[i] = -1f;
                    else dx = Mathf.Sin(_hbShake[i] * 60f) * L.HotbarDenyShake * (1f - k);
                }
                _slots[i].Root.anchoredPosition = _hbHome[i] + new Vector2(dx, 0f);

                var glow = _hbGlow[i];
                if (_hbFlash[i] >= 0f)
                {
                    _hbFlash[i] += dt;
                    float k = _hbFlash[i] / Mathf.Max(0.01f, L.HotbarReadyTime);
                    if (k >= 1f) { _hbFlash[i] = -1f; glow.color = new Color(0f, 0f, 0f, 0f); }
                    else { var c = L.HotbarReadyGlow; c.a *= (1f - k) * (1f - k); glow.color = c; }
                }
            }
        }
    }
}
