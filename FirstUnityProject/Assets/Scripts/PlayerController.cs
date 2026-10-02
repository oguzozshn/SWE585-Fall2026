using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float force = 20f;
    [SerializeField] private float turnSpeed = 120f;

    private void FixedUpdate()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float move = 0f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move -= 1f;

        float turn = 0f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turn += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turn -= 1f;

        // Rotate around the Y axis, turnSpeed is in degrees per second
        Quaternion delta = Quaternion.Euler(0f, turn * turnSpeed * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * delta);

        // Push along the direction the player is facing
        rb.AddForce(transform.forward * move * force);
    }
}