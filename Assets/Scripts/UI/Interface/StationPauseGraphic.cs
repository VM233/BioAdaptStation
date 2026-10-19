using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StationPauseGraphic : MaskableGraphic
    {
        bool paused;
        public void SetPaused(bool value) { if (paused == value) return; paused = value; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            var rect = GetPixelAdjustedRect();
            float size = Mathf.Min(rect.width, rect.height);
            Star(helper, rect.center, size * .49f, new Color(.62f, .84f, .18f));
            Star(helper, rect.center, size * .37f, Color.white);
            var ink = new Color(.08f, .13f, .05f);
            if (paused)
            {
                Add(helper, rect.center + new Vector2(-.11f, -.2f) * size, ink);
                Add(helper, rect.center + new Vector2(-.11f, .2f) * size, ink);
                Add(helper, rect.center + new Vector2(.2f, 0) * size, ink);
                helper.AddTriangle(22, 23, 24);
            }
            else
            {
                Bar(helper, rect.center + Vector2.left * size * .105f, new Vector2(.075f, .4f) * size, ink);
                Bar(helper, rect.center + Vector2.right * size * .105f, new Vector2(.075f, .4f) * size, ink);
            }
        }

        static void Star(VertexHelper helper, Vector2 center, float radius, Color tint)
        {
            int first = helper.currentVertCount;
            Add(helper, center, tint);
            for (int i = 0; i < 10; i++)
            {
                float angle = (90 + i * 36) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? radius : radius * .49f;
                Add(helper, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, tint);
            }
            for (int i = 0; i < 10; i++) helper.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % 10);
        }

        static void Bar(VertexHelper helper, Vector2 center, Vector2 size, Color tint)
        {
            int first = helper.currentVertCount;
            Add(helper, center - size * .5f, tint);
            Add(helper, center + new Vector2(-size.x, size.y) * .5f, tint);
            Add(helper, center + size * .5f, tint);
            Add(helper, center + new Vector2(size.x, -size.y) * .5f, tint);
            helper.AddTriangle(first, first + 1, first + 2);
            helper.AddTriangle(first + 2, first + 3, first);
        }

        static void Add(VertexHelper helper, Vector2 point, Color tint)
        {
            var vertex = UIVertex.simpleVert; vertex.position = point; vertex.color = tint; helper.AddVert(vertex);
        }
    }
}
