using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class Slider_Controller : MonoBehaviour
{



    private Slider _slider;
    public Slider_Light_Channel sliderLightChannel;
    public Slider_Light_Channel.LightParameterType parameterType;




    private void SendSliderValueChanged(float value)
    {
        sliderLightChannel.SendChannelMessage(parameterType, value);
    }



    private void Awake()
    {
        _slider = GetComponent<Slider>();
        if (_slider != null)
        {
            _slider.onValueChanged.AddListener(SendSliderValueChanged);
        }
    }

    private void OnDestroy()
    {
        if (_slider != null)
        {
            _slider.onValueChanged.RemoveListener(SendSliderValueChanged);
        }
    }
}
