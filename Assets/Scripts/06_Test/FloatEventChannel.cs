using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(menuName = "Events/(Test)slider与light之间的通信")]
public class FloatEventChannel : ScriptableObject
{
    /// <summary>
    /// 调用这个属性接收通知
    /// </summary>
    public UnityAction<float> OnBroadcastReceived;

    /// <summary>
    /// 调用这个函数发出通知
    /// </summary>
    /// <param name="value"></param>
    public void BroadcastChannel(float value)
    {
        OnBroadcastReceived?.Invoke(value);
    }
}
