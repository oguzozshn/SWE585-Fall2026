using System.Collections;
using UnityEngine;
public class RisingTrap : MonoBehaviour
{
    [SerializeField] private float hiddenDepth = 2.2f;
    [SerializeField] private float moveTime = 0.4f;
    [SerializeField] private float upTime = 2f;
    [SerializeField] private float downTime = 2f;
    [SerializeField] private float startDelay = 0f;
    private Vector3 upPosition;
    private Vector3 downPosition;
    private void Start()
    {
        upPosition = transform.position;
        downPosition = upPosition + Vector3.down * hiddenDepth;
        transform.position = downPosition;
        StartCoroutine(Cycle());
    }
    private IEnumerator Cycle()
    {
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            yield return new WaitForSeconds(downTime);
            yield return Move(downPosition, upPosition);
            yield return new WaitForSeconds(upTime);
            yield return Move(upPosition, downPosition);
        }
    }
    private IEnumerator Move(Vector3 from, Vector3 to)
    {
        float elapsed = 0f;
        while (elapsed < moveTime)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(from, to, elapsed / moveTime);
            yield return null;
        }
        transform.position = to;
    }
}