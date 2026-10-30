using UnityEngine;
using UnityEngine.UI;

namespace MazeEscape
{
    /// <summary>
    /// Looping background music with a toggle on the M key and on the HUD button.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private Text statusLabel;
        [SerializeField] private KeyCode toggleKey = KeyCode.M;

        private void Start()
        {
            if (source != null && source.clip != null)
            {
                source.loop = true;
                source.Play();
            }

            UpdateLabel();
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                Toggle();
            }
        }

        public void Toggle()
        {
            if (source == null)
            {
                return;
            }

            source.mute = !source.mute;
            UpdateLabel();
        }

        private void UpdateLabel()
        {
            if (statusLabel == null)
            {
                return;
            }

            bool on = source != null && !source.mute;
            statusLabel.text = on ? "Music: ON  [M]" : "Music: OFF  [M]";
        }
    }
}
