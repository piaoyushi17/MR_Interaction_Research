// 这个着色器会让物体完全隐形，但仍然会写入深度缓冲
// 这对于需要深度信息的后期处理效果（如描边）非常有用
Shader "Custom/Invisible"
{
    SubShader
    {
        // 使用透明渲染队列，确保它在不透明物体之后渲染
        Tags { "Queue"="Transparent" }

        Pass
        {
            // 关闭深度写入，如果你的描边效果不需要的话可以开启
            // 大多数描边效果需要深度信息，所以通常保持 ZWrite On
            ZWrite On 
            
            // --- 核心魔法 ---
            // ColorMask 0 告诉GPU不要写入任何颜色（R, G, B, A）到屏幕
            // 物体会被“渲染”，但结果是100%的不可见
            ColorMask 0
        }
    }
}