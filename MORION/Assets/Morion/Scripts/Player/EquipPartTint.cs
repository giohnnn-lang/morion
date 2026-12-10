using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // Heroine parts recolored by equipment: each part is a submesh of the game mesh. When its slot is worn
    // it uses the grayscale "tintable" material with the item's Tint (per-submesh property block); when the
    // slot is empty it keeps the original painted material.
    public class EquipPartTint : MonoBehaviour
    {
        [System.Serializable]
        public class Part
        {
            public string Name;
            public ItemSlot Slot;
            public int SubMesh;
            public float Gain = 1f; // normalizes the part's average gray so tints read at their own brightness
        }

        public Renderer Target;
        public Material Original;
        public Material Tintable;
        public Part[] Parts;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _mpb;

        public void Apply(GameState st)
        {
            if (Target == null || Original == null || Tintable == null || Parts == null) return;
            _mpb ??= new MaterialPropertyBlock();
            var mats = Target.sharedMaterials;
            if (mats.Length < 1 + Parts.Length) System.Array.Resize(ref mats, 1 + Parts.Length);
            mats[0] = Original;
            foreach (var p in Parts)
            {
                var item = st?.GetEquipped(p.Slot);
                _mpb.Clear();
                if (item?.Data != null)
                {
                    mats[p.SubMesh] = Tintable;
                    var c = item.Data.Tint * p.Gain; c.a = 1f;
                    _mpb.SetColor(BaseColor, c);
                }
                else mats[p.SubMesh] = Original;
                Target.SetPropertyBlock(_mpb, p.SubMesh);
            }
            Target.sharedMaterials = mats;
        }

        public bool IsTinted(int subMesh) => Target != null && subMesh < Target.sharedMaterials.Length && Target.sharedMaterials[subMesh] == Tintable;
    }
}
