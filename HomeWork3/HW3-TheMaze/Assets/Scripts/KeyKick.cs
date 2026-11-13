using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player kick a stuck key out of a corner with the E key
public class KeyKick : MonoBehaviour
{
    [SerializeField] private Rigidbody key;
    [SerializeField] private float kickRange = 2f;
    [SerializeField] private float upForce = 4f;
    [SerializeField] private float pullForce = 3f;
    [SerializeField] private float cooldown = 0.5f;
    [SerializeField] private PlayerAnimator playerAnimator;

    private float nextKickTime;

    private void Update()
    {
        if (key == null || Keyboard.current == null) return;
        if (!Keyboard.current.eKey.wasPressedThisFrame) return;
        if (Time.time < nextKickTime) return;

        // Play the kick animation on every press, even when the key is out of range
        nextKickTime = Time.time + cooldown;
        if (playerAnimator != null) playerAnimator.PlayKick();

        Vector3 toPlayer = transform.position - key.position;
        toPlayer.y = 0f;
        if (toPlayer.magnitude > kickRange) return;

        // Pop the key up and back toward the player so it can leave a corner
        Vector3 impulse = Vector3.up * upForce + toPlayer.normalized * pullForce;
        key.AddForce(impulse, ForceMode.Impulse);
    }
}
