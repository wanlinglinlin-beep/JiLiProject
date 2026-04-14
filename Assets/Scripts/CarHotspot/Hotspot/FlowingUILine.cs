using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarHotspot
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class FlowingUILine : MaskableGraphic
    {
        [Header("外观设置 (Appearance)")]
        [Tooltip("需要一张包含单段虚线的透明贴图，且在Unity中必须将该贴图的 Wrap Mode 设置为 Repeat")]
        public Texture lineTexture; 
        [Tooltip("线条的粗细")]
        public float thickness = 4f; 

        [Header("流动动画 (Flow Animation)")]
        [Tooltip("滚动的速度，正负决定方向，0停止不动")]
        public float flowSpeed = 2f; 
        [Tooltip("贴图沿线的平铺密集度，值越小虚线越长")]
        public float dashTiling = 0.05f; 

        [Header("路径点 (Path Points - 局部坐标)")]
        [Tooltip("定义线段走向的锚点（如 L形 可以配置3个点）")]
        public List<Vector2> points = new List<Vector2>() { 
            new Vector2(0, 0), 
            new Vector2(0, 100), 
            new Vector2(100, 100) 
        };

        [Header("圆角设置 (Corner Rounding)")]
        [Tooltip("拐角处的圆滑半径")]
        public float cornerRadius = 15f; 
        [Tooltip("圆角使用多少个线段来平滑过渡"), Range(1, 20)] 
        public int cornerSegments = 8; 

        private float _currentOffset = 0f;

        // 重写 mainTexture 使其使用我们指定的虚线贴图
        public override Texture mainTexture => lineTexture == null ? s_WhiteTexture : lineTexture;

        void Update()
        {
            // 通过修改 UV 偏移值配合贴图的 Repeat 模式来实现线条的“流动感”
            if (Mathf.Abs(flowSpeed) > 0.001f)
            {
                _currentOffset -= Time.deltaTime * flowSpeed;
                // 标记顶点变脏，UGUI在当前帧末尾会调用 OnPopulateMesh 重新生成Mesh
                SetVerticesDirty(); 
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points == null || points.Count < 2) return;

            // 1. 获取带有圆角平滑过渡的实际渲染路径点
            List<Vector2> path = GetRoundedPath(points, cornerRadius, cornerSegments);
            
            // 2. 计算每个点处的法向量，用于向左右两侧挤压生成宽度（Miter Join斜接处理确保转角线宽一致）
            Vector2[] pointNormals = new Vector2[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 dirIn = i > 0 ? (path[i] - path[i - 1]).normalized : Vector2.zero;
                Vector2 dirOut = i < path.Count - 1 ? (path[i + 1] - path[i]).normalized : Vector2.zero;

                Vector2 dir;
                if (i == 0) dir = dirOut;
                else if (i == path.Count - 1) dir = dirIn;
                else dir = (dirIn + dirOut).normalized;

                // 求垂线方向作为默认法线
                Vector2 normal = new Vector2(-dir.y, dir.x);
                
                float miter = 1f;
                if (i > 0 && i < path.Count - 1)
                {
                    float dot = Vector2.Dot(dirIn, dirOut);
                    // 根据夹角计算斜接延长系数
                    miter = 1f / Mathf.Sqrt(Mathf.Max(0.001f, (1 + dot) / 2f));
                    miter = Mathf.Min(miter, 3f); // 限制锐角时的异常拉伸
                }
                pointNormals[i] = normal * miter;
            }

            // 3. 开始构建 UGUI Mesh 网格
            float distance = 0f;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 p1 = path[i];
                Vector2 p2 = path[i + 1];

                Vector2 n1 = pointNormals[i] * (thickness / 2f);
                Vector2 n2 = pointNormals[i + 1] * (thickness / 2f);

                // 根据法线计算线段左右两侧的4个顶点
                Vector2 v0 = p1 - n1;
                Vector2 v1 = p1 + n1;
                Vector2 v2 = p2 - n2;
                Vector2 v3 = p2 + n2;

                float segmentLength = Vector2.Distance(p1, p2);

                // 设置UV的Y轴映射长度，这是实现虚线延展和流动的核心
                float uvStartY = (distance * dashTiling) + _currentOffset;
                float uvEndY = ((distance + segmentLength) * dashTiling) + _currentOffset;

                int startIndex = vh.currentVertCount;

                // X轴 0..1 控制纹理宽度，Y轴 控制纹理长度(配合_currentOffset流动)
                vh.AddVert(v0, color, new Vector2(0, uvStartY));
                vh.AddVert(v1, color, new Vector2(1, uvStartY));
                vh.AddVert(v2, color, new Vector2(0, uvEndY));
                vh.AddVert(v3, color, new Vector2(1, uvEndY));

                // 用两个三角形组成一个四边形线段
                vh.AddTriangle(startIndex + 0, startIndex + 1, startIndex + 2);
                vh.AddTriangle(startIndex + 2, startIndex + 1, startIndex + 3);

                distance += segmentLength;
            }
        }

        // 辅助算法：将离散的直角折线点自动生成平滑的圆角曲线
        private List<Vector2> GetRoundedPath(List<Vector2> basePoints, float radius, int segments)
        {
            if (radius <= 0 || segments <= 0 || basePoints.Count < 3) return basePoints;

            List<Vector2> roundedPath = new List<Vector2>();
            roundedPath.Add(basePoints[0]);

            for (int i = 1; i < basePoints.Count - 1; i++)
            {
                Vector2 p0 = basePoints[i - 1];
                Vector2 p1 = basePoints[i];
                Vector2 p2 = basePoints[i + 1];

                Vector2 dir1 = (p0 - p1).normalized;
                Vector2 dir2 = (p2 - p1).normalized;

                // 防止线段太短导致圆角交错，取半径和线段一半的最小值
                float actualRadius = Mathf.Min(radius, Vector2.Distance(p0, p1) / 2f, Vector2.Distance(p1, p2) / 2f);

                Vector2 curveStart = p1 + dir1 * actualRadius;
                Vector2 curveEnd = p1 + dir2 * actualRadius;

                roundedPath.Add(curveStart);

                // 二次贝塞尔曲线进行圆角平滑
                for (int j = 1; j <= segments; j++)
                {
                    float t = j / (float)(segments + 1);
                    Vector2 q0 = Vector2.Lerp(curveStart, p1, t);
                    Vector2 q1 = Vector2.Lerp(p1, curveEnd, t);
                    roundedPath.Add(Vector2.Lerp(q0, q1, t));
                }
                roundedPath.Add(curveEnd);
            }

            roundedPath.Add(basePoints[basePoints.Count - 1]);
            return roundedPath;
        }
    }
}
