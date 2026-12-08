using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Round, thick sticker outline for big word-art (CSS -webkit-text-stroke + paint-order: stroke fill, plus an ink
    /// text-shadow drop). Unity's Outline only offsets four copies, which looks boxy and gappy past ~3 px; this one
    /// rings the glyphs with copies all the way round, so the stroke stays round at any width.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThickOutline : BaseMeshEffect
    {
        public Color color = new Color(30 / 255f, 27 / 255f, 75 / 255f);
        public float size = 6;
        public Vector2 drop = Vector2.zero;   // ink drop shadow under the stroke (design px, +y = up)
        public int steps = 16;
        static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || size <= 0) return;
            src.Clear(); dst.Clear();
            vh.GetUIVertexStream(src);
            if (drop != Vector2.zero) { Ring(drop, size); Copy(drop); }
            // two rings (full width and half width) fill the inside of the stroke with no gaps between copies
            Ring(Vector2.zero, size); Ring(Vector2.zero, size * .5f);
            dst.AddRange(src);
            vh.Clear(); vh.AddUIVertexTriangleStream(dst);
        }

        void Ring(Vector2 offset, float radius)
        {
            for (int s = 0; s < steps; s++)
            {
                float a = s * Mathf.PI * 2 / steps;
                Copy(offset + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

        void Copy(Vector2 offset)
        {
            for (int i = 0; i < src.Count; i++)
            {
                var v = src[i];
                v.position += (Vector3)offset;
                Color32 c = color; c.a = (byte)(color.a * v.color.a);
                v.color = c;
                dst.Add(v);
            }
        }

        public static ThickOutline Add(Graphic g, float size, float dropY = 0, Color? color = null)
        {
            foreach (var old in g.GetComponents<Shadow>()) Destroy(old);
            var o = g.gameObject.GetComponent<ThickOutline>();
            if (o == null) o = g.gameObject.AddComponent<ThickOutline>();
            o.size = size; o.drop = new Vector2(0, -dropY); if (color.HasValue) o.color = color.Value;
            g.SetVerticesDirty();
            return o;
        }
    }
}
