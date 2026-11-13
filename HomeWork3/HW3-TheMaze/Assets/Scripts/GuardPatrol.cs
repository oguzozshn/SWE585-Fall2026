using System.Collections;
using UnityEngine;
public class GuardPatrol : MonoBehaviour
{
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private float speed = 2.5f;
    [SerializeField] private float waitTime = 1f;
    [SerializeField] private float turnTime = 0.4f;
    private void Start()
    {
        transform.position = pointA.position;
        StartCoroutine(Patrol());
    }
    private IEnumerator Patrol()
    {
        Transform target = pointB;
        while (true)
        {
            yield return TurnTowards(target.position);
            while (Vector3.Distance(transform.position, target.position) > 0.05f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target.position, speed
                * Time.deltaTime);
                yield return null; // continue next frame
            }
            yield return new WaitForSeconds(waitTime);
            target = target == pointA ? pointB : pointA;
        }
    }
    private IEnumerator TurnTowards(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) yield break;
        Quaternion from = transform.rotation;
        Quaternion to = Quaternion.LookRotation(direction);
        float elapsed = 0f;
        while (elapsed < turnTime)
        {
            elapsed += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(from, to, elapsed / turnTime);
            yield return null;
        }
        transform.rotation = to;
    }
}