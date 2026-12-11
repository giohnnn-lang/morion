using UnityEngine;

namespace Morion.Combat
{
    // Floating damage text: pops in oversized, arcs up and sideways, then fades. Dark copy behind it keeps it readable.
    public class DamageNumber : MonoBehaviour
    {
        TextMesh _text, _shadow;
        Vector3 _velocity;
        float _age, _size;
        const float Life = 0.85f;

        public static void Spawn(Vector3 pos, string text)
        {
            bool crit = text.Contains("CRIT");
            var go = new GameObject("DmgNum");
            go.transform.position = pos + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.1f, 0.15f), 0f);
            var n = go.AddComponent<DamageNumber>();
            n._size = crit ? 1.45f : 1f;
            n._text = MakeText(go.transform, text, crit ? new Color(1f, 0.78f, 0.2f) : Color.white, Vector3.zero);
            n._shadow = MakeText(go.transform, text, new Color(0.12f, 0.06f, 0.02f, 0.85f), new Vector3(0.035f, -0.035f, 0.02f));
            n._velocity = new Vector3(Random.Range(-0.9f, 0.9f), 3.2f, 0f);
        }

        static TextMesh MakeText(Transform parent, string text, Color color, Vector3 offset)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text; tm.fontSize = 64; tm.characterSize = 0.036f; tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        void LateUpdate()
        {
            _age += Time.deltaTime;
            float k = _age / Life;
            if (k >= 1f) { Destroy(gameObject); return; }
            _velocity.y -= 7f * Time.deltaTime;
            var cam = UnityEngine.Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
            transform.position += (transform.right * _velocity.x + Vector3.up * Mathf.Max(0.25f, _velocity.y)) * Time.deltaTime;
            float pop = k < 0.12f ? Mathf.Lerp(1.9f, 1f, k / 0.12f) : 1f;
            transform.localScale = Vector3.one * _size * pop;
            float alpha = 1f - Mathf.InverseLerp(0.65f, 1f, k);
            var c = _text.color; c.a = alpha; _text.color = c;
            var s = _shadow.color; s.a = 0.85f * alpha; _shadow.color = s;
        }
    }
}
