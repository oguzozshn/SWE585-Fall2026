using UnityEngine;
using UnityEngine.UI;

namespace MazeEscape
{
    /// <summary>
    /// HUD updates: round timer and the fading control hint.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private Text timerLabel;
        [SerializeField] private Text hintLabel;
        [SerializeField] private float hintDuration = 9f;

        private float hintedAt;

        private void Start()
        {
            hintedAt = Time.time;
            if (hintLabel != null)
            {
                hintLabel.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (timerLabel != null && GameManager.Instance != null)
            {
                timerLabel.text = $"Time  {GameManager.Instance.ElapsedTime:0.0}s";
            }

            if (hintLabel != null && hintLabel.gameObject.activeSelf && Time.time - hintedAt > hintDuration)
            {
                hintLabel.gameObject.SetActive(false);
            }
        }
    }
}
