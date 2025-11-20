using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Light))]
public class LightController : MonoBehaviour
{

    private Light _light;

    private ILightControlStrategy _currentStrategy;

    public GameObject sliderStrategyObject;
    public GameObject buttonStrategyObject;

    void Awake()
    {
        _light = GetComponent<Light>();

        UseSliderMode();
    }

    private void UseSliderMode()
    {
        _currentStrategy = sliderStrategyObject.GetComponent<ILightControlStrategy>();
    }

    private void UseButtonMode()
    {
        _currentStrategy = buttonStrategyObject.GetComponent<ILightControlStrategy>();
    }

    // Update is called once per frame
    void Update()
    {
        if (_currentStrategy == null) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            UseSliderMode();
        }

        if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            Debug.Log("UseButtonMode");
            UseButtonMode();
        }

        _currentStrategy.ApplyControl(_light);
    }
}
