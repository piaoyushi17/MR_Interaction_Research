using UnityEngine;

// 确保这个物体上有一个MeshFilter，以便我们能获取到尺寸信息（虽然我们会用标准尺寸）
[RequireComponent(typeof(MeshFilter))]
public class CylinderBorderRenderer : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("用于绘制圆环边框的材质。推荐使用简单的Unlit或URP/Lit材质。")]
    public Material borderMaterial;

    [Tooltip("圆环线条的粗细")]
    public float borderWidth = 0.01f;

    [Tooltip("构成圆环的线段数量。数值越高，圆环越平滑。")]
    [Range(12, 128)]
    public int circleSegments = 64;

    // 在游戏开始时执行
    void Start()
    {
        // 1. 安全检查：确保用户在Inspector中设置了材质
        if (borderMaterial == null)
        {
            Debug.LogError("请在CylinderBorderRenderer组件中指定一个Border Material!", this);
            return;
        }

        // 2. 绘制圆环
        // 一个标准的Unity Cylinder高度为2个单位，半径为0.5个单位。
        // 它的局部坐标系中，顶部在y=1，底部在y=-1。
        CreateRing("TopBorder", 1.0f);  // 在局部Y轴=1的位置创建顶部圆环
        CreateRing("BottomBorder", -1.0f); // 在局部Y轴=-1的位置创建底部圆环
    }

    /// <summary>
    /// 创建一个圆环的辅助方法
    /// </summary>
    /// <param name="objectName">新创建的圆环物体的名字</param>
    /// <param name="yPosition">圆环在Cylinder局部坐标系中的Y轴位置</param>
    private void CreateRing(string objectName, float yPosition)
    {
        // 1. 创建一个新的子物体来承载LineRenderer，保持层级整洁
        GameObject ringObject = new GameObject(objectName);
        // 将其设置为当前物体的子物体，并确保它的局部变换是干净的
        ringObject.transform.SetParent(this.transform, false);
        ringObject.transform.localPosition = Vector3.zero;
        ringObject.transform.localRotation = Quaternion.identity;

        // 2. 添加并配置LineRenderer
        LineRenderer lineRenderer = ringObject.AddComponent<LineRenderer>();
        lineRenderer.material = borderMaterial;

        // 关键：设置为使用局部坐标系，这样圆环就会跟随父物体（Cylinder）移动、旋转和缩放
        lineRenderer.useWorldSpace = false;

        // 设置线条样式
        lineRenderer.startWidth = borderWidth;
        lineRenderer.endWidth = borderWidth;
        lineRenderer.loop = true; // 让线条闭合，形成一个完整的环

        // 关闭阴影以优化性能
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        // 3. 计算圆环上的所有点
        lineRenderer.positionCount = circleSegments;
        Vector3[] points = new Vector3[circleSegments];
        float radius = 0.5f; // 标准Cylinder的半径

        for (int i = 0; i < circleSegments; i++)
        {
            // 使用三角函数计算圆周上的点
            float angle = i * (2f * Mathf.PI) / circleSegments; // 计算当前点的角度（弧度）
            float x = radius * Mathf.Cos(angle);
            float z = radius * Mathf.Sin(angle);

            points[i] = new Vector3(x, yPosition, z);
        }

        // 4. 将计算好的点应用到LineRenderer
        lineRenderer.SetPositions(points);
    }
}