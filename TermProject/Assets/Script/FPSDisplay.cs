using UnityEngine;

public class FpsDisplay : MonoBehaviour
{
    private float smoothedDeltaTime;

    private void Update()
    {
        smoothedDeltaTime += (Time.unscaledDeltaTime - smoothedDeltaTime) * 0.1f;
    }

    private void OnGUI()
    {
        float fps = 1f / smoothedDeltaTime;
        GUI.Label(new Rect(10, 10, 300, 30), $"FPS: {fps:F0}  ({smoothedDeltaTime * 1000f:F1} ms)");
    }
}