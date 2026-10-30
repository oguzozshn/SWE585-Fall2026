using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Camera-relative third person movement on a physics body so the player can
    /// shove the golden key around the maze.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float acceleration = 55f;
        [SerializeField] private float turnSpeed = 14f;
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float bobFrequency = 9f;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform visualRoot;

        private Rigidbody body;
        private Vector3 moveDirection;
        private Vector3 visualBasePosition;
        private bool inputEnabled = true;
        private bool isDead;
        private float bobTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = true;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (visualRoot != null)
            {
                visualBasePosition = visualRoot.localPosition;
            }
        }

        private void Update()
        {
            if (!inputEnabled || !CanControl())
            {
                moveDirection = Vector3.zero;
                AnimateVisual(0f);
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            Vector3 forward = cameraTransform != null
                ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized
                : Vector3.forward;
            Vector3 right = cameraTransform != null
                ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized
                : Vector3.right;

            Vector3 wish = forward * vertical + right * horizontal;
            moveDirection = wish.sqrMagnitude > 1f ? wish.normalized : wish;

            AnimateVisual(moveDirection.magnitude);
        }

        private void FixedUpdate()
        {
            Vector3 velocity = body.linearVelocity;
            float speedScale = inputEnabled && CanControl() ? 1f : 0f;
            Vector3 target = moveDirection * (moveSpeed * speedScale);
            float rate = acceleration * Time.fixedDeltaTime;

            velocity.x = Mathf.MoveTowards(velocity.x, target.x, rate);
            velocity.z = Mathf.MoveTowards(velocity.z, target.z, rate);
            body.linearVelocity = velocity;
        }

        private void AnimateVisual(float speed)
        {
            if (visualRoot == null)
            {
                return;
            }

            if (speed > 0.05f)
            {
                Quaternion lookRotation = Quaternion.LookRotation(moveDirection);
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, lookRotation, turnSpeed * Time.deltaTime);
                bobTime += Time.deltaTime * bobFrequency;
            }
            else
            {
                bobTime = Mathf.Lerp(bobTime, 0f, Time.deltaTime * 6f);
            }

            Vector3 position = visualBasePosition;
            position.y += Mathf.Abs(Mathf.Sin(bobTime)) * bobHeight;
            visualRoot.localPosition = position;

            if (isDead)
            {
                visualRoot.localRotation = Quaternion.Euler(90f, visualRoot.localRotation.eulerAngles.y, 0f);
            }
        }

        private bool CanControl()
        {
            return GameManager.Instance == null || GameManager.Instance.IsPlaying;
        }

        public void DisableInput()
        {
            inputEnabled = false;
            moveDirection = Vector3.zero;
        }

        public void Die()
        {
            isDead = true;
            DisableInput();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.constraints = RigidbodyConstraints.FreezeAll;
        }
    }
}
