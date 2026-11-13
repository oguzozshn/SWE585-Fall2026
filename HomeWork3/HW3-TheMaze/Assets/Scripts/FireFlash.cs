using UnityEngine;

// Short burst that appears where a fireball hits a wall or the floor
[RequireComponent(typeof(Light))]
public class FireFlash : MonoBehaviour
{
    [SerializeField] private float lifeTime = 0.28f;
    [SerializeField] private float startScale = 0.4f;
    [SerializeField] private float endScale = 1.4f;

    private Light glow;
    private float startIntensity;
    private float elapsed;

    private void Awake()
    {
        glow = GetComponent<Light>();
        startIntensity = glow.intensity;
        transform.localScale = Vector3.one * startScale;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifeTime);

        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
        glow.intensity = Mathf.Lerp(startIntensity, 0f, t);

        if (elapsed >= lifeTime) Destroy(gameObject);
    }
}
