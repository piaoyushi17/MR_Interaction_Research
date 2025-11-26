using Unity.VisualScripting;
using UnityEngine;

public class Create_Light_Handler : MonoBehaviour
{
    public GameObject lightHandlerPrefab;

    public Transform spawnTransform;

    public void OnButtonClick()
    {
        Debug.Log("Create Light Handler");

        // 实例化 Light_handler prefab
        if (lightHandlerPrefab != null)
        {
            GameObject lightHandlerInstance = Instantiate(lightHandlerPrefab, spawnTransform.position, spawnTransform.rotation);

            // 找到场景中 tag 为 LightAnchor 的物体
            GameObject lightAnchor = GameObject.FindGameObjectWithTag("LightAnchor");

            if (lightAnchor != null)
            {
                // 获取实例化物体上可能有 anchorTransform 字段的组件
                MonoBehaviour[] components = lightHandlerInstance.GetComponents<MonoBehaviour>();

                foreach (var component in components)
                {
                    // 使用反射查找 anchorTransform 字段
                    var field = component.GetType().GetField("anchorTransform");
                    if (field != null && field.FieldType == typeof(Transform))
                    {
                        field.SetValue(component, lightAnchor.transform);
                        Debug.Log($"已将 LightAnchor 的 transform 赋值给 {component.GetType().Name}.anchorTransform");
                        break;
                    }
                }
            }
            else
            {
                Debug.LogWarning("未找到 tag 为 LightAnchor 的物体！");
            }

            // 将创建的 handler 注册到 LightHandlerManager
            if (lightHandlerInstance.TryGetComponent<LightHandlerSnapToAnchor>(out var snapComponent))
            {
                LightHandlerManager manager = FindFirstObjectByType<LightHandlerManager>();
                if (manager != null)
                {
                    manager.RegisterHandler(snapComponent);
                }
                else
                {
                    Debug.LogWarning("场景中未找到 LightHandlerManager！");
                }
            }
            else
            {
                Debug.LogWarning("Light Handler Prefab 上没有 LightHandlerSnapToAnchor 组件！");
            }
        }
        else
        {
            Debug.LogWarning("lightHandlerPrefab 未赋值！");
        }
    }
}
