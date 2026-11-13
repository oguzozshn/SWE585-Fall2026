using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(AudioSource))]
public class MusicToggle : MonoBehaviour
{
    [SerializeField] private TMP_Text labelText;
    private static bool isMuted;
    private AudioSource source;
    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.mute = isMuted;
        UpdateLabel();
    }
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            Toggle();
        }
    }
    public void Toggle()
    {
        isMuted = !isMuted;
        source.mute = isMuted;
        UpdateLabel();
    }
    private void UpdateLabel()
    {
        if (labelText != null)
        {
            labelText.text = isMuted ? "Music: OFF (M)" : "Music: ON (M)";
        }
    }
}