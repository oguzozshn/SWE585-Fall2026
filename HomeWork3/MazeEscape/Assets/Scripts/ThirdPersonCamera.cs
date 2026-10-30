using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Orbit camera that follows the player. Hold the right mouse button to turn,
    /// use the scroll wheel to zoom, and walls pull the camera in to avoid clipping.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.7f, 0f);
        [SerializeField] private float followLerp = 14f;

        [Header("Orbit")]
        [SerializeField] private float yaw = 0f;
        [SerializeField] private float pitch = 30f;
        [SerializeField] private float minPitch = 8f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float sensitivity = 3.2f;
        [SerializeField] private float distance = 8f;
        [SerializeField] private float minDistance = 3.5f;
        [SerializeField] private float maxDistance = 14f;
        [SerializeField] private float zoomSpeed = 2.4f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.3f;
        [SerializeField] private LayerMask collisionMask = ~(1 << 2);

        private Vector3 smoothPivot;
        private float currentDistance;

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            smoothPivot = PivotPoint();
            currentDistance = distance;
            ApplyTransform();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);
            }

            smoothPivot = Vector3.Lerp(smoothPivot, PivotPoint(), 1f - Mathf.Exp(-followLerp * Time.deltaTime));

            float desiredDistance = distance;
            Vector3 orbitDirection = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
            if (Physics.SphereCast(smoothPivot, collisionRadius, orbitDirection, out RaycastHit hit,
                    distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                desiredDistance = Mathf.Max(minDistance * 0.5f, hit.distance - 0.1f);
            }

            currentDistance = Mathf.Lerp(currentDistance, desiredDistance, 1f - Mathf.Exp(-18f * Time.deltaTime));
            ApplyTransform();
        }

        private Vector3 PivotPoint()
        {
            return target.position + targetOffset;
        }

        private void ApplyTransform()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 orbitDirection = rotation * Vector3.back;
            transform.position = smoothPivot + orbitDirection * currentDistance;
            transform.rotation = rotation;
        }

        private void OnValidate()
        {
            minDistance = Mathf.Max(1f, minDistance);
            maxDistance = Mathf.Max(minDistance, maxDistance);
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }
}
