using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// CSS skewX for uGUI: every vertex slides sideways by its height above the reference rect's centre.
    /// Applied to all graphics under one root with the same reference, the whole group leans as one shape.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SkewEffect : BaseMeshEffect
    {
        public RectTransform reference;
        public float degrees;
        static readonly List<UIVertex> verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Mathf.Approximately(degrees, 0)) return;
            var self = (RectTransform)transform;
            var refT = reference != null ? reference : self;
            Matrix4x4 toRef = refT.worldToLocalMatrix * self.localToWorldMatrix, fromRef = toRef.inverse;
            Vector2 c = refT.rect.center;
            float tan = Mathf.Tan(-degrees * Mathf.Deg2Rad);
            verts.Clear(); vh.GetUIVertexStream(verts);
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                var p = toRef.MultiplyPoint3x4(v.position);
                p.x += (p.y - c.y) * tan;
                v.position = fromRef.MultiplyPoint3x4(p);
                verts[i] = v;
            }
            vh.Clear(); vh.AddUIVertexTriangleStream(verts);
        }

        /// <summary>Skew every graphic under root (CSS skewX(deg), positive leans the top to the left like skewX(-deg)).</summary>
        public static void Apply(RectTransform root, float degrees, params string[] skipNames)
        {
            foreach (var g in root.GetComponentsInChildren<Graphic>(true))
            {
                if (System.Array.IndexOf(skipNames, g.name) >= 0) continue;
                var e = g.GetComponent<SkewEffect>() ?? g.gameObject.AddComponent<SkewEffect>();
                e.reference = root; e.degrees = degrees;
                g.SetVerticesDirty();
            }
        }
    }
}
