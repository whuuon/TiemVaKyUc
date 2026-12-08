using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Cartoon "iris" wipe (the circle that closes on the hero at the end of an old cartoon): a full-screen ink sheet
    /// with an anti-aliased round hole. Radius 0 = the screen is covered; a big radius = fully open.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IrisGraphic : MaskableGraphic
    {
        public Vector2 center;          // in this rect's local space
        public float radius = 2000;
        public float feather = 2f;
        const int Segments = 120;
        const float Far = 5000;

        public void Set(float r) { radius = Mathf.Max(0, r); SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color32 solid = color, clear = color; clear.a = 0;
            float r1 = radius, r0 = Mathf.Max(0, radius - feather);
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2 / Segments;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(center + d * r0, r1 <= 0 ? solid : clear, Vector2.zero);
                vh.AddVert(center + d * r1, solid, Vector2.zero);
                vh.AddVert(center + d * Far, solid, Vector2.zero);
            }
            for (int i = 0; i < Segments; i++)
            {
                int a = i * 3, b = (i + 1) % Segments * 3;
                vh.AddTriangle(a, b, b + 1); vh.AddTriangle(a, b + 1, a + 1);
                vh.AddTriangle(a + 1, b + 1, b + 2); vh.AddTriangle(a + 1, b + 2, a + 2);
            }
            if (r1 <= 0)
            {
                // fully closed: also fill the tiny centre so no pixel peeks through
                int c = vh.currentVertCount; vh.AddVert(center, solid, Vector2.zero);
                for (int i = 0; i < Segments; i++) vh.AddTriangle(c, i * 3, (i + 1) % Segments * 3);
            }
        }
    }
}
