using UnityEngine;
using UnityEngine.InputSystem;
public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 6f;
    [SerializeField] private float height = 1.5f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = 5f;
    [SerializeField] private float maxPitch = 60f;
    private float yaw;
    private float pitch = 25f;
    private void Start()
    {
        yaw = target.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    private void LateUpdate()
    {
        if (target == null) return;

        if (Mouse.current != null && Time.timeScale > 0f)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch -= delta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        Vector3 offset = rotation * Vector3.back * distance;
        
        float actualDistance = distance;
        if (Physics.SphereCast(focus, 0.3f, offset.normalized, out RaycastHit hit, distance, ~0,
        QueryTriggerInteraction.Ignore))
        {
            actualDistance = hit.distance;
        }
        transform.SetPositionAndRotation(focus + offset.normalized * actualDistance, rotation);
    }
}