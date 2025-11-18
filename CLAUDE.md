# CLAUDE.md

本文件为 Claude Code (claude.ai/code) 在此代码库中工作时提供指导。

## 项目概述

这是一个 Unity 6 (6000.2.2f1) VR 项目，目标平台为 PICO 头显。该项目使用 PICO 动作追踪器和 XR Interaction Toolkit 实现了 VR 交互的动态绑定/调整系统。

**目标平台**：Android (PICO VR 头显)
**构建输出**：APK 文件（参见 `TestBuild.apk`）

## 核心架构

### 状态管理模式

项目使用基于单例的事件驱动架构，包含两个主要的状态管理器：

1. **InteractionStateManager** - 控制"调整模式"状态
   - 单例模式用于全局访问
   - 管理调整期间抓取手柄的可见性
   - 通过 `OnAdjustmentModeChanged` 事件广播状态变化
   - 延迟一帧隐藏对象以避免 XR 交互冲突

2. **ProgressManager** - 跟踪全局进度（0.0 到 1.0）
   - 单例模式用于全局访问
   - 通过 `OnProgressChanged` 事件广播进度更新
   - 钳制和舍入进度值以防止浮点漂移
   - 进度由追踪器旋转计算（720° 旋转 = 100% 进度）

### 动作追踪系统

**ObjectTrackerManager** 是 PICO 动作追踪器集成的核心组件：
- 与 `Unity.XR.PXR` SDK 接口进行动作追踪
- 在运行时动态实例化追踪器的可视化表示
- 使用 `TrackerVisualConfig` 定义每个追踪器的预制体及其位置/旋转偏移
- 实现缩放行为：追踪器从 `Vector3.zero` 缩放开始，首次检测到时扩展到预制体的 `InitialScale`
- 追踪器对象标记为 `"TrackerObject"` 用于碰撞检测
- 仅在 Android 构建中激活（`#if UNITY_ANDROID`）
- 第一个追踪器（索引 0）在调整模式下通过 Y 轴旋转驱动进度

### 交互流程

1. **抓取阶段**：用户抓取手柄对象（`GrabHandlerFeedback`）
   - 画布子对象通过平滑动画缩小到 `grabScale`
   - Rigidbody 在抓取期间维持物理特性

2. **在追踪器上释放**：用户在接触追踪器时释放手柄
   - `OnTriggerEnter/Exit` 检测与标记为 `"TrackerObject"` 的碰撞
   - 通过 `InteractionStateManager` 激活调整模式
   - 手柄 GameObject 被隐藏（延迟一帧以防止 XR 冲突）

3. **调整模式**：用户旋转追踪器以调整进度
   - `ObjectTrackerManager.ProcessTrackerRotation()` 计算累积的 Y 轴旋转
   - 总共 720° 旋转 = 100% 进度
   - 进度广播给所有 `UIProgressSync` 监听器

4. **退出调整**：用户用手双击 `TripwireManager` 绊线
   - 绊线在追踪器锚点和 UI 锚点之间延伸（使用 `LateUpdate` 进行定位）
   - 检测标记为 `"HandInteractor"` 的手部碰撞器
   - 双击阈值：0.5 秒（可配置）
   - 停用调整模式，重新启用手柄

### UI 同步

**UIProgressSync** 订阅 `ProgressManager.OnProgressChanged`：
- 更新 Slider、Image fillAmount 和 TextMeshProUGUI 组件
- 进度显示为带一位小数的百分比（`"F1"` 格式）

### 视觉反馈

**StatefulRendererToggler** 根据调整模式控制渲染器可见性：
- 在 Start() 期间收集所有子 Renderer（延迟一帧）
- 模式激活时启用渲染器，停用时禁用
- 防止重新启用时重新初始化

**CylinderBorderRenderer**（未详细检查，但可能处理视觉边界）

## 开发命令

### 为 PICO 构建

在 Unity 编辑器中打开项目：
- File → Build Settings → Android
- 确保在 Project Settings → XR Plug-in Management 中配置了 PICO XR 设置
- 构建到 APK

### 测试

项目似乎没有配置自动化测试。测试通过编辑器中的 PICO Live Preview 或设备上的 APK 构建进行。

### 关键 Unity 设置

- **项目设置**：位于 `ProjectSettings/`
- **包管理**：参见 `Packages/manifest.json`
- **PICO SDK**：位于 `C:/Users/41145/Downloads/PICO Unity Integration SDK-3.3.0-20250917` 的自定义本地包
- **XR Interaction Toolkit**：已导入示例（Hands、Starter Assets）

## 重要实现说明

### 碰撞检测要求

- 追踪器可视化预制体必须具有：
  - `Collider` 组件，`isTrigger = true`
  - 标签：`"TrackerObject"`
  - 名为 `"TrackerAnchor"` 的子 Transform，用于绊线附着

- 手部交互器必须标记为：`"HandInteractor"`

- 手柄对象必须具有：
  - `XRGrabInteractable` 组件
  - `GrabHandlerFeedback` 脚本
  - `Collider` 组件，`isTrigger = true`

### 常见陷阱

1. **重新启用时的手柄定位**：`GrabHandlerFeedback.OnEnable()` 重置位置/旋转/缩放以防止模式停用后的漂移

2. **一帧延迟模式**：在 `InteractionStateManager.HideObjectAfterFrame()` 和 `StatefulRendererToggler.Start()` 中使用，以确保 Unity 的初始化顺序完成

3. **旋转累积**：`ObjectTrackerManager.ProcessTrackerRotation()` 使用 `Mathf.DeltaAngle()` 正确处理角度环绕

4. **PICO SDK 条件**：`#if PICO_OPENXR_SDK` 块中包装的代码已禁用（替代 SDK 路径）

### 脚本位置

所有自定义脚本位于：`Assets/Scripts/`
- 无嵌套目录
- 附带 `.meta` 文件（Unity 生成）

## 平台特定说明

**Windows 开发**：此代码库在 Windows 上开发（文件路径使用反斜杠，可能存在 Windows 样式的行结束符）

**PICO SDK 集成**：项目引用本地 PICO SDK 安装。克隆此仓库时，您可能需要：
1. 下载 PICO Unity Integration SDK 3.3.0 或更高版本
2. 更新 `Packages/manifest.json` 第 16 行中的路径
3. 在 Unity 中重新导入包

## 解决方案结构

`.sln` 文件包含多个项目：
- **Assembly-CSharp**：主游戏代码
- **Assembly-CSharp-Editor**：编辑器脚本
- **Unity.XR.PICO**：PICO SDK 运行时
- **Unity.XR.PICO.Editor**：PICO SDK 编辑器工具
- 各种 XR Toolkit 示例项目
- Spatializer 和平台 SDK

大多数自定义开发发生在 Assembly-CSharp 项目中。
