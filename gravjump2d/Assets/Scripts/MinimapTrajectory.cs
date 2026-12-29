using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GravJump
{
    /// <summary>
    /// Draws a polyline in UI space (used for the predicted trajectory on the minimap).
    /// Points are local coordinates relative to the RectTransform's center.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MinimapTrajectory : MaskableGraphic
    {
        [Tooltip("Line thickness in UI units.")]
        [Min(0.1f)]
        public float width = 2f;

        readonly List<Vector2> points = new List<Vector2>();
        static readonly List<Vector2> normals = new List<Vector2>();

        public int PointCount => points.Count;

        public void SetPoints(List<Vector2> newPoints)
        {
            points.Clear();
            if (newPoints != null)
                points.AddRange(newPoints);
            SetVerticesDirty();
        }

        public void Clear()
        {
            if (points.Count == 0) return;
            points.Clear();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int count = points.Count;
            if (count < 2) return;

            normals.Clear();
            for (int i = 0; i < count; i++)
            {
                Vector2 normal;
                if (i == 0)
                {
                    normal = SegmentNormal(points[0], points[1]);
                }
                else if (i == count - 1)
                {
                    normal = SegmentNormal(points[count - 2], points[count - 1]);
                }
                else
                {
                    Vector2 a = SegmentNormal(points[i - 1], points[i]);
                    Vector2 b = SegmentNormal(points[i], points[i + 1]);
                    normal = a + b;
                    if (normal.sqrMagnitude < 1e-4f) normal = a;
                    else normal.Normalize();
                }
                normals.Add(normal);
            }

            float half = Mathf.Max(width, 0.01f) * 0.5f;
            Color32 tint = color;

            for (int i = 0; i < count - 1; i++)
            {
                Vector2 p0 = points[i];
                Vector2 p1 = points[i + 1];
                if ((p1 - p0).sqrMagnitude < 1e-6f) continue;

                Vector2 n0 = normals[i] * half;
                Vector2 n1 = normals[i + 1] * half;

                int start = vh.currentVertCount;
                vh.AddVert(p0 - n0, tint, Vector2.zero);
                vh.AddVert(p0 + n0, tint, Vector2.zero);
                vh.AddVert(p1 + n1, tint, Vector2.zero);
                vh.AddVert(p1 - n1, tint, Vector2.zero);

                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }

        static Vector2 SegmentNormal(Vector2 from, Vector2 to)
        {
            Vector2 dir = to - from;
            if (dir.sqrMagnitude < 1e-8f) return Vector2.up;
            dir.Normalize();
            return new Vector2(-dir.y, dir.x);
        }
    }
}
