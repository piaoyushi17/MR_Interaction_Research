using Unity.VisualScripting;
using UnityEngine;

public class Create_Light_Handler : MonoBehaviour
{
    public GameObject lightHandlerPrefab;

    public Transform spawnTransform;

    public void OnButtonClick()
    {
        Debug.Log("Create Light Handler");

        // 查找 LightHandlerManager
        LightHandlerManager manager = FindFirstObjectByType<LightHandlerManager>();
        if (manager == null)
        {
            Debug.LogWarning("[Create_Light_Handler] Manager not found!");
            return;
        }

        // 在创建新handler之前，先销毁旧panel并保存数据
        manager.DestroyCurrentPanelAndSaveData();

        // 检查是否可以创建下一个 handler
        if (!manager.CanCreateNextHandler())
        {
            Debug.LogWarning("[Create_Light_Handler] Please snap current handler to anchor first!");
            return;
        }

        // 获取当前应该创建的 handler 信息
        var (index, anchorTag) = manager.GetNextHandlerInfo();
        if (index < 0)
        {
            Debug.LogWarning("[Create_Light_Handler] Cannot create more handlers!");
            return;
        }

        Debug.Log($"[Create_Light_Handler] Creating handler {index} for anchor tag: {anchorTag}");

        // 实例化 Light_handler prefab
        if (lightHandlerPrefab != null)
        {
            GameObject lightHandlerInstance = Instantiate(lightHandlerPrefab, spawnTransform.position, spawnTransform.rotation);

            // 找到对应的 LightAnchor
            GameObject lightAnchor = GameObject.FindGameObjectWithTag(anchorTag);

            if (lightAnchor != null)
            {
                Debug.Log($"[Create_Light_Handler] Found anchor: {lightAnchor.name}");

                // 获取 LightHandlerSnapToAnchor 组件并设置
                if (lightHandlerInstance.TryGetComponent<LightHandlerSnapToAnchor>(out var snapComponent))
                {
                    // 设置 anchorTransform
                    snapComponent.anchorTransform = lightAnchor.transform;
                    // 设置 anchorTag
                    snapComponent.anchorTag = anchorTag;

                    // 注册到 manager
                    manager.RegisterHandler(snapComponent);

                    Debug.Log($"[Create_Light_Handler] Handler configured for {anchorTag}");
                }
            }
            else
            {
                Debug.LogWarning($"[Create_Light_Handler] Anchor with tag {anchorTag} not found!");
            }
        }
        else
        {
            Debug.LogWarning("[Create_Light_Handler] lightHandlerPrefab not assigned!");
        }
    }
}
