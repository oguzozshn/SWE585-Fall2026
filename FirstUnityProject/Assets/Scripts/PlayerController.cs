using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float force = 20f;

    private void FixedUpdate()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        Vector3 dir = Vector3.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) dir += Vector3.forward;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir += Vector3.back;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir += Vector3.left;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += Vector3.right;

        rb.AddForce(dir.normalized * force);
    }
}