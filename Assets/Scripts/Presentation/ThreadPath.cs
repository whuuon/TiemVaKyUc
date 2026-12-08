using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// A smooth anti-aliased thread drawn as one mesh along a curve: solid (with an optional ink casing) or dashed like
    /// running stitches. Points are in design pixels (top-left origin) of a full-screen 1600 × 900 rect.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ThreadPath : MaskableGraphic
    {
        public readonly List<Vector2> points = new List<Vector2>();
        public float width = 8, dash, gap, casing, feather = 1.2f;
        /// <summary>Dash offset along the curve (animate it to make the stitches march).</summary>
        public float phase;
        public Color casingColor = new Color(30 / 255f, 27 / 255f, 75 / 255f);
        static readonly List<Vector2> piece = new List<Vector2>();

        public static ThreadPath Create(Transform parent, string name, List<Vector2> pts, float width, Color color, float dash = 0, float gap = 0, float casing = 0)
        {
            var rt = UIFactory.Rect(parent, name, 0, 0, 1600, 900);
            rt.gameObject.AddComponent<CanvasRenderer>(); // custom Graphics need it added explicitly (Image/Text declare it themselves)
            var t = rt.gameObject.AddComponent<ThreadPath>();
            t.raycastTarget = false; t.color = color; t.width = width; t.dash = dash; t.gap = gap; t.casing = casing;
            t.points.AddRange(pts); t.SetVerticesDirty();
            return t;
        }

        /// <summary>Cubic Bézier sampled into design-pixel points (appends; skips the first point when continuing).</summary>
        public static void Bezier(List<Vector2> into, Vector2 a, Vector2 c1, Vector2 c2, Vector2 b, int samples = 24)
        {
            for (int i = into.Count == 0 ? 0 : 1; i <= samples; i++)
            {
                float t = i / (float)samples, u = 1 - t;
                into.Add(u * u * u * a + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * b);
            }
        }

        Vector2 Local(Vector2 p) => new Vector2(p.x - 800, 450 - p.y);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points.Count < 2) return;
            if (dash <= 0)
            {
                if (casing > 0) Strip(vh, points, width / 2 + casing, casingColor);
                Strip(vh, points, width / 2, color);
                return;
            }
            // Walk the curve and cut it into dash pieces.
            float period = dash + gap, along = ((phase % period) + period) % period;
            piece.Clear();
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Vector2 a = points[i], b = points[i + 1]; float len = Vector2.Distance(a, b), t = 0;
                while (t < len)
                {
                    float ph = along % period;
                    bool on = ph < dash;
                    float step = Mathf.Min(len - t, (on ? dash : period) - ph);
                    if (step < .001f) step = Mathf.Min(.001f, len - t);
                    var p0 = Vector2.Lerp(a, b, t / len); var p1 = Vector2.Lerp(a, b, (t + step) / len);
                    if (on) { if (piece.Count == 0) piece.Add(p0); piece.Add(p1); }
                    else if (piece.Count > 1) { if (casing > 0) Strip(vh, piece, width / 2 + casing, casingColor); Strip(vh, piece, width / 2, color); piece.Clear(); }
                    else piece.Clear();
                    t += step; along += step;
                }
            }
            if (piece.Count > 1) { if (casing > 0) Strip(vh, piece, width / 2 + casing, casingColor); Strip(vh, piece, width / 2, color); }
        }

        /// <summary>A ribbon of quads along pts with feathered (anti-aliased) sides and ends.</summary>
        void Strip(VertexHelper vh, List<Vector2> pts, float half, Color col)
        {
            int n = pts.Count; if (n < 2) return;
            Color32 c = col, clear = col; clear.a = 0;
            int start = vh.currentVertCount;
            // row -1 and row n are feathered end caps
            for (int i = -1; i <= n; i++)
            {
                int k = Mathf.Clamp(i, 0, n - 1);
                var dir = (pts[Mathf.Min(k + 1, n - 1)] - pts[Mathf.Max(k - 1, 0)]).normalized;
                var nrm = new Vector2(dir.y, -dir.x);
                var p = pts[k] + (i < 0 ? -dir * feather : i >= n ? dir * feather : Vector2.zero);
                bool cap = i < 0 || i >= n;
                var lp = Local(p);
                vh.AddVert(lp + nrm * (half + feather), clear, Vector2.zero);
                vh.AddVert(lp + nrm * half, cap ? clear : c, Vector2.zero);
                vh.AddVert(lp - nrm * half, cap ? clear : c, Vector2.zero);
                vh.AddVert(lp - nrm * (half + feather), clear, Vector2.zero);
            }
            for (int r = 0; r < n + 1; r++)
            {
                int b = start + r * 4, d = b + 4;
                for (int s = 0; s < 3; s++) { vh.AddTriangle(b + s, d + s, d + s + 1); vh.AddTriangle(b + s, d + s + 1, b + s + 1); }
            }
        }
    }
}
