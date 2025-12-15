using UnityEngine;

public class EmissionPulse : MonoBehaviour
{
    [Header("Intensity Settings")]
    [Tooltip("Maximum emission intensity")]
    public float maxIntensity = 3f;

    [Tooltip("Duration for one complete cycle (max to 0) in seconds")]
    public float cycleDuration = 3f;

    [Header("Color Settings")]
    [Tooltip("Emission color")]
    public Color emissionColor = Color.white;

    private Material[] materials;
    private float currentIntensity;
    private static readonly int EmissionColorProperty = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning($"[EmissionPulse] {gameObject.name} has no child Renderers found");
            enabled = false;
            return;
        }

        // Collect material instances (use material instead of sharedMaterial to create instances)
        materials = new Material[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            materials[i] = renderers[i].material;

            // Ensure emission is enabled on the material
            materials[i].EnableKeyword("_EMISSION");
        }

        // Initialize intensity to max
        currentIntensity = maxIntensity;

        Debug.Log($"[EmissionPulse] Initialized with {materials.Length} materials");
    }

    void Update()
    {
        if (materials == null || materials.Length == 0)
            return;

        // Calculate fade speed based on cycle duration
        float fadeSpeed = maxIntensity / cycleDuration;

        // Decrease intensity
        currentIntensity -= fadeSpeed * Time.deltaTime;

        // Reset to max when reaching 0 or below
        if (currentIntensity <= 0f)
        {
            currentIntensity = maxIntensity;
        }

        // Update emission color for all materials
        Color finalColor = emissionColor * currentIntensity;

        foreach (Material mat in materials)
        {
            if (mat != null)
            {
                mat.SetColor(EmissionColorProperty, finalColor);
            }
        }
    }

    void OnDestroy()
    {
        // Clean up material instances to prevent memory leaks
        if (materials != null)
        {
            foreach (Material mat in materials)
            {
                if (mat != null)
                {
                    Destroy(mat);
                }
            }
        }
    }
}
