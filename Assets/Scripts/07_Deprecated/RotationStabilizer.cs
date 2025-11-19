using UnityEngine;

public class RotationStabilizer : MonoBehaviour
{
    // 用于存储在预制体中设置的、相对于父物体中心的初始局部位置
    private Vector3 initialLocalPosition;

    // Start 在对象生命周期的第一帧被调用
    void Start()
    {
        // 在游戏开始时，立即记录下我们在预制体中的局部位置。
        // 这个值是“纯粹”的，不受父物体后续任何变换的影响。
        initialLocalPosition = transform.localPosition;
    }

    // LateUpdate 在所有 Update 函数执行完毕后调用
    void LateUpdate()
    {
        Transform parentTransform = transform.parent;
        if (parentTransform == null)
        {
            return; // 如果没有父物体，则不执行任何操作
        }

        // --- 核心修复 ---

        // 1. 计算考虑了父物体缩放的偏移量：
        // 我们获取初始的局部位置，并将其与父物体当前的缩放进行逐分量相乘。
        // 这能确保即使Cylinder被拉长或压扁，锚点也能正确地停留在其表面上。
        Vector3 scaledOffset = Vector3.Scale(initialLocalPosition, parentTransform.localScale);

        // 2. 稳定位置：
        // 将我们的世界位置设置为 = 父物体的世界位置 + 我们刚刚计算出的、不受旋转影响的缩放后偏移量。
        transform.position = parentTransform.position + scaledOffset;

        // 3. 稳定旋转：
        // 像以前一样，将我们的世界旋转重置为“无旋转”。
        transform.rotation = Quaternion.identity;
    }
}