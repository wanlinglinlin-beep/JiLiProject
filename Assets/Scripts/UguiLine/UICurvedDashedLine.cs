using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public class UICurvedDashedLine : MaskableGraphic
{
    [Header("控制点 (RectTransform) 5点贝塞尔")]
    public RectTransform pointA;       // 起点
    [FormerlySerializedAs("controlPoint")]
    public RectTransform controlPoint1; // 控制点1
    public RectTransform controlPoint2; // 控制点2
    public RectTransform controlPoint3; // 控制点3
    public RectTransform pointB;       // 终点

    [Header("曲线与虚线设置")]
    public float thickness = 10f;      // 线的粗细
    [Range(1, 100)]
    public int segments = 30;          // 曲线的平滑度 (分段数) 

    [Tooltip("每一节虚线对应的物理长度，决定虚线密度")]
    public float dashSize = 20f;

    [Tooltip("虚线运动速度")]
    public float animationSpeed = 2f;

    public enum FlowDirection
    {
        Forward,  // 前进 (起点 -> 终点)
        Backward  // 后退 (终点 -> 起点)
    }

    [Header("虚线流动方向")]
    public FlowDirection flowDirection = FlowDirection.Backward;

    [Header("虚线贴图 (如果不填，会尝试读取材质球本身的贴图)")]
    public Texture lineTexture;

    // 【核心修复】：UGUI Graphic 机制默认给网格传输的是纯白贴图 (s_WhiteTexture)
    // 即便材质球上挂了贴图，如果没有重写 mainTexture 属性，CanvasRenderer 依然会用强行用白图覆盖你的材质贴图。
    public override Texture mainTexture
    {
        get
        {
            if (lineTexture != null) return lineTexture;
            if (material != null && material.mainTexture != null) return material.mainTexture;
            return s_WhiteTexture;
        }
    }

    private float currentOffset = 0f;
    private Texture2D generatedTexture;

#if UNITY_EDITOR
    private double lastEditorTime;
#endif

    protected override void Start()
    {
        base.Start();
        // 如果外部没有赋予贴图，且材质也没有贴图，则自动生成一张纯正的虚线贴图
        if (lineTexture == null && (material == null || material.mainTexture == null))
        {
            GenerateDefaultDashedTexture();
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorApplication.update += EditorUpdate;
            lastEditorTime = EditorApplication.timeSinceStartup;
        }
#endif
    }

    protected override void OnDisable()
    {
        base.OnDisable();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorApplication.update -= EditorUpdate;
        }
#endif
    }

#if UNITY_EDITOR
    private void EditorUpdate()
    {
        if (!Application.isPlaying && this != null && gameObject.activeInHierarchy)
        {
            double currentTime = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(currentTime - lastEditorTime);
            lastEditorTime = currentTime;

            currentOffset += deltaTime * animationSpeed;
            SetVerticesDirty();

            // 强制重绘 Scene 和 Game 视图以预览动画效果
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
#endif

    private void GenerateDefaultDashedTexture()
    {
        generatedTexture = new Texture2D(64, 16);
        Color[] pixels = new Color[64 * 16];
        
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                // 每 32 像素为一段：前 16 白，后 16 透明
                bool isWhite = (x % 32) < 16;
                pixels[y * 64 + x] = isWhite ? Color.white : Color.clear;
            }
        }
        
        generatedTexture.SetPixels(pixels);
        generatedTexture.wrapMode = TextureWrapMode.Repeat;
        // 如果你希望边缘极其锐利没有羽化，可以将 Bilinear 改为 Point
        generatedTexture.filterMode = FilterMode.Point;
        generatedTexture.Apply();

        lineTexture = generatedTexture;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        // 记得销毁动态生成的贴图防止内存泄漏
        if (generatedTexture != null)
        {
            if (Application.isPlaying)
                Destroy(generatedTexture);
            else
                DestroyImmediate(generatedTexture);
        }
    }

    void Update()
    {
        if (Application.isPlaying)
        {
            currentOffset += Time.deltaTime * animationSpeed;
            SetVerticesDirty();
        }
    }

    // 核心：重写 UI 网格生成逻辑
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); // 清空默认的矩形网格

        if (pointA == null || controlPoint1 == null || controlPoint2 == null || controlPoint3 == null || pointB == null)
            return;

        // 1. 将五个点的世界坐标转换到当前 UI 控件的局部坐标系中
        Vector2 p0 = GetLocalPoint(pointA.position);
        Vector2 p1 = GetLocalPoint(controlPoint1.position);
        Vector2 p2 = GetLocalPoint(controlPoint2.position);
        Vector2 p3 = GetLocalPoint(controlPoint3.position);
        Vector2 p4 = GetLocalPoint(pointB.position);

        if (segments < 1) segments = 1;
        Vector2[] pathPoints = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            pathPoints[i] = CalculateQuarticBezierPoint(t, p0, p1, p2, p3, p4);
        }

        float totalDistance = 0f;

        // 2. 沿着真实线段生成顶点
        for (int i = 0; i <= segments; i++)
        {
            Vector2 currentPoint = pathPoints[i];

            if (i > 0)
            {
                totalDistance += Vector2.Distance(pathPoints[i - 1], currentPoint);
            }

            // 获取入边方向和出边方向
            Vector2 dirIn, dirOut;
            if (i == 0)
            {
                dirIn = (pathPoints[1] - pathPoints[0]).normalized;
                dirOut = dirIn;
            }
            else if (i == segments)
            {
                dirIn = (pathPoints[segments] - pathPoints[segments - 1]).normalized;
                dirOut = dirIn;
            }
            else
            {
                dirIn = (pathPoints[i] - pathPoints[i - 1]).normalized;
                dirOut = (pathPoints[i + 1] - pathPoints[i]).normalized;
            }

            // 计算平分角切线 (Miter Tangent)，保证截面对称
            Vector2 tangent = (dirIn + dirOut).normalized;
            if (tangent == Vector2.zero) tangent = dirIn;

            // 向量旋转 90 度得到平分角法线
            Vector2 normal = new Vector2(-tangent.y, tangent.x);

            // 计算 Miter 厚度补偿参数，使其在任何角度弯折时线条视觉厚度不变
            Vector2 perpIn = new Vector2(-dirIn.y, dirIn.x);
            float miterDot = Vector2.Dot(normal, perpIn);
            float miterFactor = 1f;
            if (miterDot > 0.1f) // 限制极小夹角导致尖角无限突出
            {
                miterFactor = 1f / miterDot;
            }
            miterFactor = Mathf.Min(miterFactor, 3f); // 最高补偿倍数设为3倍

            // 根据线宽计算出上、下两个顶点的位置
            Vector2 topVertex = currentPoint + normal * (thickness / 2f * miterFactor);
            Vector2 bottomVertex = currentPoint - normal * (thickness / 2f * miterFactor);

            // 【重点】计算 UV 的 X 值：用当前走过的总长度除以 dashSize
            float uvX = totalDistance / dashSize;

            // 根据流动方向应用 Offset，而不是修改 Material 的 offset属性
            // 这样无论在编辑器还是在运行状态都不会产生材质实例的泄漏和干扰
            float animatedUvX = uvX;
            if (flowDirection == FlowDirection.Forward) {
                animatedUvX -= currentOffset;
            } else {
                animatedUvX += currentOffset;
            }

            // 添加底部顶点
            UIVertex vertBottom = UIVertex.simpleVert;
            vertBottom.color = color; // 支持 UGUI 的 Color 属性
            vertBottom.position = bottomVertex;
            vertBottom.uv0 = new Vector2(animatedUvX, 0);
            vh.AddVert(vertBottom);

            // 添加顶部顶点
            UIVertex vertTop = UIVertex.simpleVert;
            vertTop.color = color;
            vertTop.position = topVertex;
            vertTop.uv0 = new Vector2(animatedUvX, 1);
            vh.AddVert(vertTop);
        }

        // 3. 将顶点连接成三角形 (Triangles)
        for (int i = 0; i < segments; i++)
        {
            int startIndex = i * 2;
            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex + 1, startIndex + 3, startIndex + 2);
        }
    }

    // 辅助方法：世界坐标转局部坐标
    private Vector2 GetLocalPoint(Vector3 worldPosition)
    {
        return rectTransform.InverseTransformPoint(worldPosition);
    }

    // 辅助方法：四次贝塞尔曲线 (Quartic Bezier Curve) 数学公式 (5个点)
    private Vector2 CalculateQuarticBezierPoint(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4)
    {
        float u = 1 - t;
        float uu = u * u;
        float uuu = uu * u;
        float uuuu = uuu * u;
        
        float tt = t * t;
        float ttt = tt * t;
        float tttt = ttt * t;

        Vector2 p = uuuu * p0; 
        p += 4 * uuu * t * p1; 
        p += 6 * uu * tt * p2; 
        p += 4 * u * ttt * p3; 
        p += tttt * p4; 

        return p;
    }
}