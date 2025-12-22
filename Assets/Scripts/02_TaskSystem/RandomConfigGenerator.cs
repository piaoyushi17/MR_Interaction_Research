using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 随机配置生成器：在程序启动时生成随机的 SliderParameterConfig
/// 执行顺序：-100（确保在 GameManager 之前执行）
/// </summary>
[DefaultExecutionOrder(-100)]
public class RandomConfigGenerator : MonoBehaviour
{
    [Header("Fixed Parameter Groups")]
    [SerializeField]
    [Tooltip("固定的3组参数配置（将被随机分配给各个模式）")]
    private ParameterGroupData[] fixedParameterGroups = new ParameterGroupData[3];

    [Header("Generated Config")]
    [SerializeField]
    [Tooltip("生成的配置文件（运行时创建）")]
    private SliderParameterConfig generatedConfig;

    [Header("Debug")]
    [SerializeField]
    [Tooltip("是否在编辑器中显示生成的配置")]
    private bool debugLogConfig = true;

    /// <summary>
    /// 单个参数组的数据（用于 Inspector 配置）
    /// </summary>
    [System.Serializable]
    public class ParameterGroupData
    {
        public ParameterData[] parameters = new ParameterData[4];
    }

    /// <summary>
    /// 单个参数的数据
    /// </summary>
    [System.Serializable]
    public class ParameterData
    {
        public Slider_Light_Channel.LightParameterType parameterType;
        [Range(0f, 1f)]
        public float optimalValue;
        [Range(0f, 1f)]
        public float rangeValue;
    }

    private void Awake()
    {
        Debug.LogWarning("[RandomConfigGenerator] ========== AWAKE CALLED ==========");
        Debug.LogWarning($"[RandomConfigGenerator] GameObject: {gameObject.name}, Active: {gameObject.activeInHierarchy}");
        Debug.LogWarning($"[RandomConfigGenerator] Script enabled: {enabled}");

        try
        {
            // 检查 fixedParameterGroups 是否已初始化
            if (fixedParameterGroups == null || fixedParameterGroups.Length == 0)
            {
                Debug.LogError("[RandomConfigGenerator] ERROR: fixedParameterGroups is null or empty! Please initialize it in the Inspector.");
                return;
            }

            Debug.LogWarning($"[RandomConfigGenerator] fixedParameterGroups count: {fixedParameterGroups.Length}");

            // 在 Awake 阶段生成配置，确保在 GameManager 初始化之前完成
            GenerateRandomConfig();

            // 等待 GameManager 初始化后再次设置配置（确保设置成功）
            StartCoroutine(AssignConfigAfterGameManagerInit());
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RandomConfigGenerator] EXCEPTION in Awake: {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// 等待 GameManager 初始化后设置配置
    /// </summary>
    private System.Collections.IEnumerator AssignConfigAfterGameManagerInit()
    {
        // 等待一帧，确保所有 Awake 都执行完毕以及日志UI初始化完成
        yield return null;

        // 输出生成的模式序列（在日志UI初始化之后）
        if (generatedConfig != null && generatedConfig.modeConfigs != null && generatedConfig.modeConfigs.Count > 0)
        {
            string modeSequence = string.Join(" -> ", generatedConfig.modeConfigs.ConvertAll(m => m.mode.ToString()));
            Debug.LogWarning($"[RandomConfigGenerator] ========== GENERATED MODE SEQUENCE ==========");
            Debug.LogWarning($"[RandomConfigGenerator] Mode Sequence: {modeSequence}");
            Debug.LogWarning($"[RandomConfigGenerator] First Mode: {generatedConfig.modeConfigs[0].mode}");

            // 输出每个mode的每组参数的第二个参数类型（验证参数组被随机打乱）
            Debug.LogWarning($"[RandomConfigGenerator] --- Parameter Details ---");
            for (int i = 0; i < generatedConfig.modeConfigs.Count; i++)
            {
                var modeConfig = generatedConfig.modeConfigs[i];
                Debug.LogWarning($"[RandomConfigGenerator] Mode {i + 1} ({modeConfig.mode}):");
                for (int groupIndex = 0; groupIndex < modeConfig.parameterGroups.Count; groupIndex++)
                {
                    var group = modeConfig.parameterGroups[groupIndex];
                    if (group.parameters.Count >= 2)
                    {
                        var param1 = group.parameters[1]; // 第二个参数（index 1）
                        Debug.LogWarning($"[RandomConfigGenerator]   Group {groupIndex + 1} - Param[1] = {param1.parameterType}");
                    }
                }
            }
            Debug.LogWarning($"[RandomConfigGenerator] ================================================");
        }
        else
        {
            Debug.LogError("[RandomConfigGenerator] ERROR: Generated config is null or empty!");
        }

        if (generatedConfig != null && GameManager.Instance != null)
        {
            GameManager.Instance.SetParameterConfig(generatedConfig);
            Debug.LogWarning("[RandomConfigGenerator] Config re-assigned to GameManager after initialization");
        }
        else
        {
            Debug.LogError("[RandomConfigGenerator] ERROR: Cannot assign config - generatedConfig or GameManager is null!");
        }
    }

    /// <summary>
    /// 生成随机配置（可在运行时通过右键菜单调用）
    /// </summary>
    [ContextMenu("Generate Random Config")]
    public void GenerateRandomConfig()
    {
        try
        {
            // 使用当前时间初始化随机种子，确保每次运行时都能生成不同的随机序列
            Random.InitState((int)(System.DateTime.Now.Ticks & 0x7FFFFFFF));

            Debug.LogWarning($"[RandomConfigGenerator] Starting config generation at {System.DateTime.Now:HH:mm:ss.fff} with seed: {(int)(System.DateTime.Now.Ticks & 0x7FFFFFFF)}");

            // 创建新的配置实例
            generatedConfig = ScriptableObject.CreateInstance<SliderParameterConfig>();

            Debug.LogWarning("[RandomConfigGenerator] ScriptableObject created successfully");

            // 1. 定义3个模式（不包含 Training）
            SliderParameterConfig.InteractionMode[] modes = new SliderParameterConfig.InteractionMode[]
            {
                SliderParameterConfig.InteractionMode.GestureInput,
                SliderParameterConfig.InteractionMode.ControllerInput,
                SliderParameterConfig.InteractionMode.DynamicBindingInput
            };

            // 2. 随机打乱模式顺序
            SliderParameterConfig.InteractionMode[] shuffledModes = ShuffleArray(modes);

            // 3. 生成一个初始的任务索引随机排列 (比如 1, 0, 2)
            int[] baseTaskOrder = { 0, 1, 2 };
            baseTaskOrder = ShuffleArray(baseTaskOrder);

            Debug.LogWarning($"[RandomConfigGenerator] Generated mode sequence: {string.Join(" -> ", shuffledModes)}");
            Debug.LogWarning($"[RandomConfigGenerator] Base task order: [{string.Join(", ", baseTaskOrder)}]");

            // 4. 遍历模式，并应用循环位移 (Offset)
            for (int i = 0; i < shuffledModes.Length; i++)
            {
                var mode = shuffledModes[i];
                SliderParameterConfig.ModeConfig modeConfig = new SliderParameterConfig.ModeConfig(mode);

                Debug.LogWarning($"[RandomConfigGenerator] Mode {mode} is at position {i}.");

                // 计算当前模式的任务顺序：通过 baseTaskOrder 循环位移 i 位
                for (int j = 0; j < baseTaskOrder.Length; j++)
                {
                    // 关键逻辑：(j + i) % length 确保了每个模式的任务顺序都是 base 的不同位移版本
                    int taskIndex = baseTaskOrder[(j + i) % baseTaskOrder.Length];

                    ParameterGroupData sourceGroup = fixedParameterGroups[taskIndex];
                    SliderParameterConfig.ParameterGroup paramGroup = new SliderParameterConfig.ParameterGroup();

                    // 复制4个参数
                    for (int paramIndex = 0; paramIndex < 4; paramIndex++)
                    {
                        ParameterData sourceParam = sourceGroup.parameters[paramIndex];
                        SliderParameterConfig.ParameterSettings newParam = new SliderParameterConfig.ParameterSettings(
                            sourceParam.parameterType,
                            sourceParam.optimalValue,
                            sourceParam.rangeValue
                        );
                        paramGroup.parameters.Add(newParam);
                    }

                    modeConfig.parameterGroups.Add(paramGroup);
                    Debug.Log($"[RandomConfigGenerator] --- Task {taskIndex} added to {mode} at position {j}");
                }

                generatedConfig.modeConfigs.Add(modeConfig);
            }

            // 将生成的配置设置到 GameManager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetParameterConfig(generatedConfig);
                Debug.Log("[RandomConfigGenerator] Generated config assigned to GameManager");
            }
            else
            {
                Debug.LogWarning("[RandomConfigGenerator] GameManager instance not found!");
            }

            // 调试日志
            if (debugLogConfig)
            {
                LogGeneratedConfig();
            }

            Debug.LogWarning("[RandomConfigGenerator] Config generation completed successfully");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RandomConfigGenerator] EXCEPTION in GenerateRandomConfig: {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// 随机打乱数组顺序（Fisher-Yates shuffle）
    /// </summary>
    private T[] ShuffleArray<T>(T[] array)
    {
        T[] result = new T[array.Length];
        System.Array.Copy(array, result, array.Length);

        for (int i = result.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T temp = result[i];
            result[i] = result[j];
            result[j] = temp;
        }

        return result;
    }

    /// <summary>
    /// 输出生成的配置到日志
    /// </summary>
    private void LogGeneratedConfig()
    {
        if (generatedConfig == null)
        {
            Debug.LogWarning("[RandomConfigGenerator] No config generated yet!");
            return;
        }

        Debug.Log("=== Generated Config ===");
        foreach (var modeConfig in generatedConfig.modeConfigs)
        {
            Debug.Log($"Mode: {modeConfig.mode}");
            for (int groupIndex = 0; groupIndex < modeConfig.parameterGroups.Count; groupIndex++)
            {
                var paramGroup = modeConfig.parameterGroups[groupIndex];
                Debug.Log($"  Group {groupIndex}:");
                for (int paramIndex = 0; paramIndex < paramGroup.parameters.Count; paramIndex++)
                {
                    var param = paramGroup.parameters[paramIndex];
                    Debug.Log($"    Param {paramIndex}: {param.parameterType}, Optimal={param.optimalValue}, Range={param.rangeValue}");
                }
            }
        }
        Debug.Log("========================");
    }

    /// <summary>
    /// 获取生成的配置
    /// </summary>
    public SliderParameterConfig GetGeneratedConfig()
    {
        return generatedConfig;
    }

    /// <summary>
    /// 初始化默认的固定参数组（可在编辑器中调用）
    /// </summary>
    [ContextMenu("Initialize Default Parameter Groups")]
    private void InitializeDefaultParameterGroups()
    {
        // Group 0
        fixedParameterGroups[0] = new ParameterGroupData();
        fixedParameterGroups[0].parameters[0] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.Intensity,
            optimalValue = 0.66f,
            rangeValue = 0.05f
        };
        fixedParameterGroups[0].parameters[1] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.OutterAngle,
            optimalValue = 0.81f,
            rangeValue = 0.05f
        };
        fixedParameterGroups[0].parameters[2] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.InnerAngle,
            optimalValue = 0.265f,
            rangeValue = 0f
        };
        fixedParameterGroups[0].parameters[3] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.ShadowStrength,
            optimalValue = 1f,
            rangeValue = 0f
        };

        // Group 1
        fixedParameterGroups[1] = new ParameterGroupData();
        fixedParameterGroups[1].parameters[0] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.Intensity,
            optimalValue = 0.4f,
            rangeValue = 0.05f
        };
        fixedParameterGroups[1].parameters[1] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.InnerAngle,
            optimalValue = 0.783f,
            rangeValue = 0.05f
        };
        fixedParameterGroups[1].parameters[2] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.OutterAngle,
            optimalValue = 0.892f,
            rangeValue = 0f
        };
        fixedParameterGroups[1].parameters[3] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.ShadowStrength,
            optimalValue = 0f,
            rangeValue = 0f
        };

        // Group 2
        fixedParameterGroups[2] = new ParameterGroupData();
        fixedParameterGroups[2].parameters[0] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.Intensity,
            optimalValue = 0.533f,
            rangeValue = 0.05f
        };
        fixedParameterGroups[2].parameters[1] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.ShadowStrength,
            optimalValue = 0.7f,
            rangeValue = 0.05f
        };
        fixedParameterGroups[2].parameters[2] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.OutterAngle,
            optimalValue = 0.75f,
            rangeValue = 0f
        };
        fixedParameterGroups[2].parameters[3] = new ParameterData
        {
            parameterType = Slider_Light_Channel.LightParameterType.InnerAngle,
            optimalValue = 0.458f,
            rangeValue = 0f
        };

        Debug.Log("[RandomConfigGenerator] Default parameter groups initialized");

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
