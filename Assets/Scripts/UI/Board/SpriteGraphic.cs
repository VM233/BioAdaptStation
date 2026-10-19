using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpriteGraphic : MaskableGraphic
    {
        [SerializeField] Sprite sprite;
        Vector4 state;

        public Sprite Sprite => sprite;
        public override Texture mainTexture => sprite == null ? Texture2D.whiteTexture : sprite.texture;

        public void SetSprite(Sprite value)
        {
            if (sprite == value) return;
            sprite = value;
            SetVerticesDirty();
            SetMaterialDirty();
        }

        public void SetState(Vector4 value)
        {
            if (state == value) return;
            state = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            if (sprite == null) return;
            var rect = GetPixelAdjustedRect();
            var uv = DataUtility.GetOuterUV(sprite);
            var vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.uv1 = state;
            vertex.position = new Vector3(rect.xMin, rect.yMin);
            vertex.uv0 = new Vector2(uv.x, uv.y);
            helper.AddVert(vertex);
            vertex.position = new Vector3(rect.xMin, rect.yMax);
            vertex.uv0 = new Vector2(uv.x, uv.w);
            helper.AddVert(vertex);
            vertex.position = new Vector3(rect.xMax, rect.yMax);
            vertex.uv0 = new Vector2(uv.z, uv.w);
            helper.AddVert(vertex);
            vertex.position = new Vector3(rect.xMax, rect.yMin);
            vertex.uv0 = new Vector2(uv.z, uv.y);
            helper.AddVert(vertex);
            helper.AddTriangle(0, 1, 2);
            helper.AddTriangle(2, 3, 0);
        }
    }
}
