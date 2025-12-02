using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 配置文件：存储不同模式下的Slider参数配置
/// </summary>
[CreateAssetMenu(menuName = "Config/Slider Parameter Config", fileName = "SliderParameterConfig")]
public class SliderParameterConfig : ScriptableObject
{
    /// <summary>
    /// 训练/输入模式
    /// </summary>
    public enum InteractionMode
    {
        /// <summary>
        /// 训练模式
        /// </summary>
        Training,
        /// <summary>
        /// 手势输入
        /// </summary>
        GestureInput,
        /// <summary>
        /// 控制器输入
        /// </summary>
        ControllerInput,
        /// <summary>
        /// 动态绑定输入
        /// </summary>
        DynamicBindingInput
    }

    /// <summary>
    /// 单个参数的配置
    /// </summary>
    [Serializable]
    public class ParameterSettings
    {
        [Tooltip("参数类型")]
        public Slider_Light_Channel.LightParameterType parameterType;

        [Tooltip("推荐数值 (0-1)")]
        [Range(0f, 1f)]
        public float optimalValue = 0.5f;

        [Tooltip("推荐范围 (0-1)")]
        [Range(0f, 1f)]
        public float rangeValue = 0.1f;

        public ParameterSettings(Slider_Light_Channel.LightParameterType type, float optimal, float range)
        {
            parameterType = type;
            optimalValue = optimal;
            rangeValue = range;
        }
    }

    /// <summary>
    /// 参数组：包含2个参数的数组
    /// </summary>
    [Serializable]
    public class ParameterGroup
    {
        [Tooltip("参数组中的2个参数")]
        public List<ParameterSettings> parameters = new List<ParameterSettings>();

        public ParameterGroup()
        {
        }
    }

    /// <summary>
    /// 单个模式的完整配置
    /// </summary>
    [Serializable]
    public class ModeConfig
    {
        [Tooltip("当前模式")]
        public InteractionMode mode;

        [Tooltip("该模式下的所有参数组配置")]
        public List<ParameterGroup> parameterGroups = new List<ParameterGroup>();

        public ModeConfig(InteractionMode m)
        {
            mode = m;
        }
    }

    [Header("所有模式的配置")]
    [Tooltip("不同模式下的参数配置列表")]
    public List<ModeConfig> modeConfigs = new List<ModeConfig>();

    /// <summary>
    /// 获取指定模式的配置
    /// </summary>
    public ModeConfig GetModeConfig(InteractionMode mode)
    {
        foreach (var config in modeConfigs)
        {
            if (config.mode == mode)
            {
                Debug.Log($"[SliderParameterConfig] Found config for mode: {mode}");
                return config;
            }
        }

        Debug.LogWarning($"[SliderParameterConfig] No config found for mode: {mode}");
        return null;
    }

    /// <summary>
    /// 获取指定模式下某个参数的配置
    /// </summary>
    public ParameterSettings GetParameterSettings(InteractionMode mode, Slider_Light_Channel.LightParameterType paramType)
    {
        ModeConfig modeConfig = GetModeConfig(mode);
        if (modeConfig == null) return null;

        // 遍历所有参数组
        foreach (var group in modeConfig.parameterGroups)
        {
            // 遍历组内的参数
            foreach (var param in group.parameters)
            {
                if (param.parameterType == paramType)
                {
                    Debug.Log($"[SliderParameterConfig] Found parameter settings for {paramType} in mode {mode}");
                    return param;
                }
            }
        }

        Debug.LogWarning($"[SliderParameterConfig] No parameter settings found for {paramType} in mode {mode}");
        return null;
    }

    /// <summary>
    /// 在编辑器中创建默认配置
    /// </summary>
    [ContextMenu("Create Default Configs")]
    private void CreateDefaultConfigs()
    {
        modeConfigs.Clear();

        // Training模式默认配置 - 3个参数组，每组2个参数
        ModeConfig training = new ModeConfig(InteractionMode.Training);

        ParameterGroup trainingGroup1 = new ParameterGroup();
        trainingGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.7f, 0.15f));
        trainingGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.6f, 0.2f));
        training.parameterGroups.Add(trainingGroup1);

        ParameterGroup trainingGroup2 = new ParameterGroup();
        trainingGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.4f, 0.15f));
        trainingGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.65f, 0.1f));
        training.parameterGroups.Add(trainingGroup2);

        ParameterGroup trainingGroup3 = new ParameterGroup();
        trainingGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.55f, 0.18f));
        trainingGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.35f, 0.12f));
        training.parameterGroups.Add(trainingGroup3);

        modeConfigs.Add(training);

        // GestureInput模式默认配置 - 3个参数组，每组2个参数
        ModeConfig gesture = new ModeConfig(InteractionMode.GestureInput);

        ParameterGroup gestureGroup1 = new ParameterGroup();
        gestureGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.8f, 0.1f));
        gestureGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.7f, 0.15f));
        gesture.parameterGroups.Add(gestureGroup1);

        ParameterGroup gestureGroup2 = new ParameterGroup();
        gestureGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.5f, 0.15f));
        gestureGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.75f, 0.12f));
        gesture.parameterGroups.Add(gestureGroup2);

        ParameterGroup gestureGroup3 = new ParameterGroup();
        gestureGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.65f, 0.18f));
        gestureGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.45f, 0.13f));
        gesture.parameterGroups.Add(gestureGroup3);

        modeConfigs.Add(gesture);

        // ControllerInput模式默认配置 - 3个参数组，每组2个参数
        ModeConfig controller = new ModeConfig(InteractionMode.ControllerInput);

        ParameterGroup controllerGroup1 = new ParameterGroup();
        controllerGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.75f, 0.12f));
        controllerGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.65f, 0.18f));
        controller.parameterGroups.Add(controllerGroup1);

        ParameterGroup controllerGroup2 = new ParameterGroup();
        controllerGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.45f, 0.12f));
        controllerGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.7f, 0.15f));
        controller.parameterGroups.Add(controllerGroup2);

        ParameterGroup controllerGroup3 = new ParameterGroup();
        controllerGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.6f, 0.2f));
        controllerGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.4f, 0.15f));
        controller.parameterGroups.Add(controllerGroup3);

        modeConfigs.Add(controller);

        // DynamicBindingInput模式默认配置 - 3个参数组，每组2个参数
        ModeConfig dynamicBinding = new ModeConfig(InteractionMode.DynamicBindingInput);

        ParameterGroup dynamicGroup1 = new ParameterGroup();
        dynamicGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.65f, 0.2f));
        dynamicGroup1.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.55f, 0.25f));
        dynamicBinding.parameterGroups.Add(dynamicGroup1);

        ParameterGroup dynamicGroup2 = new ParameterGroup();
        dynamicGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.35f, 0.2f));
        dynamicGroup2.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.Intensity, 0.6f, 0.18f));
        dynamicBinding.parameterGroups.Add(dynamicGroup2);

        ParameterGroup dynamicGroup3 = new ParameterGroup();
        dynamicGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.OutterAngle, 0.5f, 0.22f));
        dynamicGroup3.parameters.Add(new ParameterSettings(Slider_Light_Channel.LightParameterType.InnerAngle, 0.3f, 0.18f));
        dynamicBinding.parameterGroups.Add(dynamicGroup3);

        modeConfigs.Add(dynamicBinding);

        Debug.Log("[SliderParameterConfig] Default configs created for all 4 modes, each with 3 parameter groups (2 parameters per group)");

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
