using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OrganicGraphic : MaskableGraphic
    {
        [SerializeField] Vector4 shapeData;
        [SerializeField] Vector4 stateData;
        public void SetData(Vector4 shape, Vector4 state)
        {
            if (shapeData == shape && stateData == state) return;
            shapeData = shape; stateData = state; SetVerticesDirty();
        }
        public void SetTime(float elapsed)
        {
            if (stateData.w == elapsed) return;
            stateData.w = elapsed; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear(); var rect = GetPixelAdjustedRect(); var vertex = UIVertex.simpleVert; vertex.color = color;
            vertex.uv1 = shapeData; vertex.uv2 = stateData;
            vertex.position = new Vector3(rect.xMin, rect.yMin); vertex.uv0 = new Vector2(0, 0); helper.AddVert(vertex);
            vertex.position = new Vector3(rect.xMin, rect.yMax); vertex.uv0 = new Vector2(0, 1); helper.AddVert(vertex);
            vertex.position = new Vector3(rect.xMax, rect.yMax); vertex.uv0 = new Vector2(1, 1); helper.AddVert(vertex);
            vertex.position = new Vector3(rect.xMax, rect.yMin); vertex.uv0 = new Vector2(1, 0); helper.AddVert(vertex);
            helper.AddTriangle(0, 1, 2); helper.AddTriangle(2, 3, 0);
        }
    }
}
