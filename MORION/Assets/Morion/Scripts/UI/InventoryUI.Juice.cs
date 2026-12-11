using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // Inventory feel (LookProfile.Inv*): a soft tick when the cursor moves, the worn slot springs and glows when
    // something is put on (with a few sparkles on the heroine and an equip sound), a coin sound on selling, and
    // the selected cell shakes with the "can't" sound when an action is refused. Cells and worn slots scale
    // from their centre.
    public partial class InventoryUI
    {
        float[] _equipScale, _equipVel, _equipFlash;
        Image[] _equipGlow;
        Vector2[] _cellHome;
        float _shake = -1f;
        int _shakeCell = -1;

        // read-outs for the self-test
        public float EquipSlotScale(int i) => _equipSlots != null && i >= 0 && i < _equipSlots.Length ? _equipSlots[i].Root.localScale.x : 1f;
        public float EquipSlotGlow(int i) => _equipGlow != null && i >= 0 && i < _equipGlow.Length && _equipGlow[i] != null ? _equipGlow[i].color.a : 0f;
        public float SelectedCellOffset => _cells != null && _cellHome != null && _cursor >= 0 && _cursor < _cells.Length ? _cells[_cursor].Root.anchoredPosition.x - _cellHome[_cursor].x : 0f;
        public int Juices { get; private set; }

        static void CenterPivot(RectTransform rt)
        {
            var want = new Vector2(0.5f, 0.5f);
            var d = want - rt.pivot;
            rt.pivot = want;
            rt.anchoredPosition += new Vector2(d.x * rt.sizeDelta.x, d.y * rt.sizeDelta.y);
        }

        void JuiceLayout()
        {
            if (_cells == null || _equipSlots == null) return;
            foreach (var c in _cells) CenterPivot(c.Root);
            _cellHome = new Vector2[_cells.Length];
            for (int i = 0; i < _cells.Length; i++) _cellHome[i] = _cells[i].Root.anchoredPosition;
            int n = _equipSlots.Length;
            _equipScale = new float[n]; _equipVel = new float[n]; _equipFlash = new float[n];
            _equipGlow = new Image[n];
            for (int i = 0; i < n; i++)
            {
                CenterPivot(_equipSlots[i].Root);
                _equipScale[i] = 1f;
                var go = new GameObject("EquipGlow", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_equipSlots[i].Root, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(-6f, -6f); rt.offsetMax = new Vector2(6f, 6f);
                var img = go.GetComponent<Image>(); img.raycastTarget = false;
                img.sprite = UiSkin.Rounded(14f, 0f, true, 0f); img.type = Image.Type.Sliced;
                img.color = new Color(1f, 1f, 1f, 0f);
                go.transform.SetAsLastSibling();
                _equipGlow[i] = img;
            }
        }

        void JuiceCursorMoved()
        {
            if (!UiSkin.Look.InvJuice) return;
            Juices++;
            Sfx.PlayUiClick();
        }

        internal void JuiceEquipped(int slot)
        {
            var L = UiSkin.Look;
            if (!L.InvJuice) return;
            Juices++;
            Sfx.PlayEquip();
            EnsureLayout();
            if (_equipScale != null && slot >= 0 && slot < _equipScale.Length)
            {
                _equipScale[slot] = Mathf.Max(1f, L.InvEquipPop); _equipVel[slot] = 0f;
                _equipFlash[slot] = 1f;
            }
            if (_player != null && L.InvEquipSparkles > 0 && Morion.Combat.HitFeedback.Instance != null)
                Morion.Combat.HitFeedback.Instance.Burst(_player.transform.position + Vector3.up * 1f, L.InvEquipSparkles, L.InvEquipSparkleColor);
        }

        internal void JuiceDenied()
        {
            if (!UiSkin.Look.InvJuice) return;
            Juices++;
            Sfx.PlayUiDeny();
            _shake = 0f; _shakeCell = _cursor;
        }

        void JuiceSold()
        {
            if (!UiSkin.Look.InvJuice) return;
            Juices++;
            Sfx.PlayBuy();
        }

        void JuiceEnhanced()
        {
            if (!UiSkin.Look.InvJuice || _cellVel == null || _cursor < 0 || _cursor >= _cellVel.Length) return;
            Juices++;
            _cellVel[_cursor] += UiSkin.Look.InvEnhanceKick;
        }

        void AnimateJuice(float dt)
        {
            var L = UiSkin.Look;
            if (_equipScale != null)
            {
                for (int i = 0; i < _equipScale.Length; i++)
                {
                    _equipVel[i] += (-L.InvEquipSpring * (_equipScale[i] - 1f) - L.InvEquipDamping * _equipVel[i]) * dt;
                    _equipScale[i] += _equipVel[i] * dt;
                    _equipSlots[i].Root.localScale = new Vector3(_equipScale[i], _equipScale[i], 1f);
                    _equipFlash[i] = Mathf.Max(0f, _equipFlash[i] - dt / Mathf.Max(0.05f, L.InvEquipFlashTime));
                    var c = L.InvEquipFlash; c.a *= _equipFlash[i] * _equipFlash[i];
                    if (_equipGlow[i] != null) _equipGlow[i].color = c;
                }
            }
            if (_cellHome != null && _cells != null)
            {
                for (int i = 0; i < _cells.Length; i++)
                {
                    float dx = 0f;
                    if (_shake >= 0f && i == _shakeCell)
                    {
                        float k = _shake / Mathf.Max(0.05f, L.InvDenyTime);
                        dx = Mathf.Sin(_shake * 70f) * L.InvDenyShake * (1f - k);
                    }
                    _cells[i].Root.anchoredPosition = _cellHome[i] + new Vector2(dx, 0f);
                }
                if (_shake >= 0f) { _shake += dt; if (_shake >= Mathf.Max(0.05f, L.InvDenyTime)) { _shake = -1f; _shakeCell = -1; } }
            }
        }

        // Self-test: run the animation without the keyboard.
        internal void StepJuiceForTest(float dt) => AnimateJuice(dt);
    }
}
