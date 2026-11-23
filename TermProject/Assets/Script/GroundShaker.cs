using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class GroundShaker : MonoBehaviour
{
    [SerializeField] private Vector3 shakeAxis = Vector3.right;
    [SerializeField] private float amplitude = 0.3f;
    [SerializeField] private float frequency = 2f;
    [SerializeField] private float duration = 10f;

    private Rigidbody body;
    private Vector3 startPosition;
    private float elapsed;
    private bool isShaking;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        startPosition = body.position;
    }

    private void Update()
    {
        if (!isShaking && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            elapsed = 0f;
            isShaking = true;
        }
    }

    private void FixedUpdate()
    {
        if (!isShaking)
        {
            return;
        }

        elapsed += Time.fixedDeltaTime;
        if (elapsed >= duration)
        {
            isShaking = false;
            body.MovePosition(startPosition);
            return;
        }

        float offset = amplitude * Mathf.Sin(2f * Mathf.PI * frequency * elapsed);
        body.MovePosition(startPosition + shakeAxis.normalized * offset);
    }
}