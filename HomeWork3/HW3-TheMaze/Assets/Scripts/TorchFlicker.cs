using UnityEngine;

// Makes a torch light flicker like a real flame
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    [SerializeField] private float baseIntensity = 2.5f;
    [SerializeField] private float flickerAmount = 0.6f;
    [SerializeField] private float flickerSpeed = 6f;

    private Light torchLight;
    private float noiseOffset;

    private void Awake()
    {
        torchLight = GetComponent<Light>();
        noiseOffset = Random.value * 100f;
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(noiseOffset, Time.time * flickerSpeed);
        torchLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmount;
    }
}
