using UnityEngine;

[RequireComponent(typeof(Light))]
public class SpookyLightFlicker : MonoBehaviour
{
    [Tooltip("The lowest intensity the light will drop to.")]
    public float minIntensity = 100f; 
    
    [Tooltip("The highest intensity the light will reach.")]
    public float maxIntensity = 1000f; 
    
    [Tooltip("How fast the light flickers. Higher = more erratic.")]
    public float flickerSpeed = 5f;

    private Light targetLight;
    private float noiseOffset;

    void Start()
    {
        targetLight = GetComponent<Light>();
        
        // Pick a random starting point for the noise so multiple 
        // lights in the scene don't flicker in exact sync
        noiseOffset = Random.Range(0f, 100f); 
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, noiseOffset);
        
        // Lerp scales up to HDRP intensity units
        targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }
}