using UnityEngine;
using UnityEngine.SceneManagement;

public class FpsDisplay : MonoBehaviour
{
    private float smoothedDeltaTime;
    // Demo recordings only: a large label with the condition, the load and the phase.
    private GroundShaker shaker;
    private GUIStyle demoStyle;
    private GUIStyle demoShadow;

    private void Start()
    {
        if (DemoMode.Active)
        {
            shaker = FindAnyObjectByType<GroundShaker>();
        }
    }

    private void Update()
    {
        smoothedDeltaTime += (Time.unscaledDeltaTime - smoothedDeltaTime) * 0.1f;
    }

    private void OnGUI()
    {
        float fps = 1f / smoothedDeltaTime;
        if (!DemoMode.Active)
        {
            GUI.Label(new Rect(10, 10, 300, 30), $"FPS: {fps:F0}  ({smoothedDeltaTime * 1000f:F1} ms)");
            return;
        }

        // A scene photo shows the scene alone.
        if (DemoMode.PhotoPath != null)
        {
            return;
        }

        if (demoStyle == null)
        {
            demoStyle = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
            demoStyle.normal.textColor = Color.white;
            demoShadow = new GUIStyle(demoStyle);
            demoShadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        }

        string phase = shaker == null ? "" : shaker.IsShaking ? "Shake" : shaker.HasShaken ? "After" : "Intact";
        string text = $"{DemoMode.Condition} · {DemoMode.LoadLabel(SceneManager.GetActiveScene().name)} · {phase}\n" +
                      $"FPS {fps:F0}  ({smoothedDeltaTime * 1000f:F0} ms)";
        var area = new Rect(24, 20, 1200, 120);
        GUI.Label(new Rect(area.x + 2, area.y + 2, area.width, area.height), text, demoShadow);
        GUI.Label(area, text, demoStyle);
    }
}
