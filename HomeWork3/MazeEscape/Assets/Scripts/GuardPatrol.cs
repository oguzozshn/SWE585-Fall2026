using System.Collections;
using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Guard that walks back and forth between waypoints using a coroutine and
    /// catches the player when they get too close.
    /// </summary>
    public class GuardPatrol : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private Vector3[] waypoints;
        [SerializeField] private float moveSpeed = 2.1f;
        [SerializeField] private float waitAtWaypoint = 0.8f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float turnSpeed = 8f;

        [Header("Detection")]
        [SerializeField] private float killRadius = 1f;
        [SerializeField] private Light alertLight;
        [SerializeField] private float idleLightIntensity = 0.9f;
        [SerializeField] private float alertLightIntensity = 3.2f;

        private Transform player;
        private int waypointIndex;
        private bool chasing;

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }

            if (waypoints != null && waypoints.Length > 0)
            {
                transform.position = waypoints[0];
            }

            StartCoroutine(PatrolRoutine());
        }

        private void Update()
        {
            if (player == null || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            float distanceToPlayer = Vector3.Distance(transform.position, player.position);
            chasing = distanceToPlayer <= killRadius;

            if (alertLight != null)
            {
                alertLight.intensity = Mathf.Lerp(alertLight.intensity,
                    chasing ? alertLightIntensity : idleLightIntensity, 10f * Time.deltaTime);
            }

            if (chasing)
            {
                GameManager.Instance.KillPlayer("a guard");
            }
        }

        private IEnumerator PatrolRoutine()
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                yield break;
            }

            while (true)
            {
                Vector3 target = waypoints[waypointIndex];
                while ((transform.position - target).sqrMagnitude > 0.01f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
                    FaceDirection(target - transform.position);
                    yield return null;
                }

                yield return new WaitForSeconds(waitAtWaypoint);
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
            }
        }

        private void FaceDirection(Vector3 direction)
        {
            if (visualRoot == null)
            {
                return;
            }

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }
}
