using UnityEngine;
using UnityEngine.UI;

namespace Karkas.Awakening
{
    /// <summary>
    /// Процедурные веки от первого лица, как в EyelidOverlay.java.
    /// openness=0 — сплошной чёрный экран (без миндальной щели), 1 — глаза открыты.
    /// Нижний край верхнего века и верхний край нижнего — квадратичные кривые:
    /// по бокам веки смыкаются раньше, в центре остаётся миндальный проём.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class EyelidGraphic : MaskableGraphic
    {
        public const float ClosedFillThreshold = 0.04f;
        public const float FullyOpenThreshold = 0.995f;
        public const float PrototypeCurveDepth = 0.09f;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("0 = закрыто, 1 = открыто. Двигает AwakeningSequence.")]
        float openness;

        [SerializeField, Range(0f, 64f)]
        [Tooltip("Мягкая кромка в пикселях холста. 0 — как в прототипе, жёсткий край.")]
        float feather;

        [SerializeField, Range(8, 64)]
        int curveSegments = 32;

        [SerializeField]
        [Tooltip("Насколько сетка вылезает за край экрана, чтобы не было щелей по бокам.")]
        float edgeOverflow;

        [SerializeField, Range(0f, 0.25f)]
        [Tooltip("Выпуклость дуги: доля min(ширина, высота), в прототипе 0,09.")]
        float curveDepthFactor = PrototypeCurveDepth;

        Vector2[] edgeBuffer;

        /// <summary>0 = глаза закрыты, 1 = открыты.</summary>
        public float Openness
        {
            get => openness;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(openness - value) < 0.00005f)
                    return;
                openness = value;
                SetVerticesDirty();
            }
        }

        protected void Reset()
        {
            color = Color.black;
            raycastTarget = false;
            openness = 0f;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (openness >= FullyOpenThreshold)
                return;

            Rect rect = GetPixelAdjustedRect();
            float overflow = Mathf.Max(0f, edgeOverflow);
            float x0 = rect.xMin - overflow;
            float x1 = rect.xMax + overflow;
            float y0 = rect.yMin - overflow;
            float y1 = rect.yMax + overflow;
            Color32 solid = color;

            // Как в прототипе: почти закрыто — сплошной прямоугольник, иначе по центру была бы щель.
            if (openness <= ClosedFillThreshold)
            {
                AddQuad(vh,
                    new Vector2(x0, y0), new Vector2(x0, y1),
                    new Vector2(x1, y1), new Vector2(x1, y0),
                    solid);
                return;
            }

            float closed = 1f - openness;
            float curveY = rect.height * 0.5f * closed;
            float curveDepth = Mathf.Min(rect.width, rect.height) * curveDepthFactor * closed;
            if (curveY < 0.5f)
                return;

            int segments = Mathf.Max(8, curveSegments);
            float midX = (x0 + x1) * 0.5f;

            // Верхнее веко: дуга выпуклая вверх (контрольная точка выше края).
            float topSideY = rect.yMax - curveY;
            AddLid(vh, segments, x0, x1, y1,
                new Vector2(x0, topSideY),
                new Vector2(midX, topSideY + curveDepth),
                new Vector2(x1, topSideY),
                upper: true, feather, solid);

            // Нижнее веко: зеркально, дуга выпуклая вниз.
            float bottomSideY = rect.yMin + curveY;
            AddLid(vh, segments, x0, x1, y0,
                new Vector2(x0, bottomSideY),
                new Vector2(midX, bottomSideY - curveDepth),
                new Vector2(x1, bottomSideY),
                upper: false, feather, solid);
        }

        void AddLid(
            VertexHelper vh, int segments,
            float x0, float x1, float outerY,
            Vector2 p0, Vector2 p1, Vector2 p2,
            bool upper, float featherPx, Color32 solid)
        {
            int count = segments + 1;
            Vector2[] edge = EdgeBuffer(count);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)segments;
                edge[i] = QuadBezier(p0, p1, p2, t);
            }

            for (int i = 0; i < segments; i++)
            {
                // v0..v3 против часовой: внешний край холста и кривая века.
                if (upper)
                {
                    AddQuad(vh,
                        new Vector2(edge[i].x, edge[i].y),
                        new Vector2(edge[i].x, outerY),
                        new Vector2(edge[i + 1].x, outerY),
                        new Vector2(edge[i + 1].x, edge[i + 1].y),
                        solid);
                }
                else
                {
                    AddQuad(vh,
                        new Vector2(edge[i].x, outerY),
                        new Vector2(edge[i].x, edge[i].y),
                        new Vector2(edge[i + 1].x, edge[i + 1].y),
                        new Vector2(edge[i + 1].x, outerY),
                        solid);
                }
            }

            if (featherPx <= 0.5f)
                return;

            // Полупрозрачная полоса от кривой в щель глаза.
            Color32 fade = solid;
            fade.a = 0;
            float sign = upper ? -1f : 1f;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = edge[i];
                Vector2 b = edge[i + 1];
                Vector2 aFade = new Vector2(a.x, a.y + sign * featherPx);
                Vector2 bFade = new Vector2(b.x, b.y + sign * featherPx);
                if (upper)
                    AddQuad(vh, aFade, a, b, bFade, fade, solid, solid, fade);
                else
                    AddQuad(vh, a, aFade, bFade, b, solid, fade, fade, solid);
            }
        }

        Vector2[] EdgeBuffer(int count)
        {
            if (edgeBuffer == null || edgeBuffer.Length < count)
                edgeBuffer = new Vector2[count];
            return edgeBuffer;
        }

        static Vector2 QuadBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            float u = 1f - t;
            return u * u * p0 + 2f * u * t * p1 + t * t * p2;
        }

        static void AddQuad(VertexHelper vh, Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3, Color32 c)
        {
            AddQuad(vh, v0, v1, v2, v3, c, c, c, c);
        }

        static void AddQuad(
            VertexHelper vh,
            Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3,
            Color32 c0, Color32 c1, Color32 c2, Color32 c3)
        {
            int start = vh.currentVertCount;
            vh.AddVert(v0, c0, Vector2.zero);
            vh.AddVert(v1, c1, Vector2.zero);
            vh.AddVert(v2, c2, Vector2.zero);
            vh.AddVert(v3, c3, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            openness = Mathf.Clamp01(openness);
            curveSegments = Mathf.Clamp(curveSegments, 8, 64);
            feather = Mathf.Max(0f, feather);
            edgeOverflow = Mathf.Max(0f, edgeOverflow);
            SetVerticesDirty();
        }
#endif
    }
}
