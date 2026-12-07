using UnityEngine;
using UnityEngine.InputSystem;
// Moves a kinematic ground body along a fixed sine wave so every run gets the same shake.
[RequireComponent(typeof(Rigidbody))]
public class GroundShaker : MonoBehaviour
{
    [SerializeField] private Vector3 shakeAxis = Vector3.right;
    [SerializeField] private float amplitude = 0.5f; // metres
    [SerializeField] private float frequency = 3f; // Hz
    [SerializeField] private float duration = 15f; // seconds
    private Rigidbody body;
    private Vector3 startPosition;
    private float elapsed;
    private bool isShaking;
    private bool hasShaken;
    public bool IsShaking => isShaking;
    public bool HasShaken => hasShaken;
    // Set by the parameter sweep (ParameterOverrides) before the shake starts.
    public float Amplitude { get => amplitude; set => amplitude = value; }
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        startPosition = body.position;
    }
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            StartShake();
        }
    }
    public void StartShake()
    {
        if (isShaking)
        {
            return;
        }
        elapsed = 0f;
        isShaking = true;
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
            hasShaken = true;
            body.MovePosition(startPosition);
            return;
        }
        float offset = amplitude * Mathf.Sin(2f * Mathf.PI * frequency * elapsed);
        body.MovePosition(startPosition + shakeAxis.normalized * offset);
    }
}