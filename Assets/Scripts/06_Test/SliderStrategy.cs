using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class SliderStrategy : MonoBehaviour, ILightControlStrategy
{

    private Slider _slider;

    void Awake()
    {
        _slider = GetComponent<Slider>();
    }

    public void ApplyControl(Light light)
    {
        light.intensity = _slider.value * 20f;
    }

}
