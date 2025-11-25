using UnityEngine;

public class Light_Controller : MonoBehaviour
{
    public Slider_Light_Channel sliderLightChannel;

    private Light _light;



    private void OnSliderLightChannelReceived(Slider_Light_Channel.LightParameterType type, float value)
    {
        switch (type)
        {
            case Slider_Light_Channel.LightParameterType.Intensity:
                _light.intensity = value * 20f;
                break;
            case Slider_Light_Channel.LightParameterType.Range:
                _light.range = value;
                break;
            case Slider_Light_Channel.LightParameterType.SpotAngle:
                _light.spotAngle = value;
                break;
            case Slider_Light_Channel.LightParameterType.Color:
                _light.color = Color.Lerp(Color.white, Color.red, value);
                break;
        }
    }

    void Awake()
    {
        _light = GetComponentInChildren<Light>();
        if (_light != null)
        {
            sliderLightChannel.OnChannelMessageReceived += OnSliderLightChannelReceived;
        }
    }



    void OnDestroy()
    {
        if (_light != null)
        {
            sliderLightChannel.OnChannelMessageReceived -= OnSliderLightChannelReceived;
        }
    }
}
