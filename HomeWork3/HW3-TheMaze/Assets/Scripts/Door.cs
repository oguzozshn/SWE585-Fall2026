using System.Collections;
using UnityEngine;
public class Door : MonoBehaviour
{
    [SerializeField] private float openHeight = 3f;
    [SerializeField] private float openDuration = 1f;
    private bool isOpening;
    private void OnCollisionEnter(Collision collision)
    {
        if (isOpening || !collision.gameObject.CompareTag("Key")) return;
        isOpening = true;
        // The key is used up; walking through the open doorway wins the game (see ExitZone)
        collision.gameObject.SetActive(false);
        StartCoroutine(Open());
    }
    private IEnumerator Open()
    {
        Vector3 closedPosition = transform.position;
        Vector3 openPosition = closedPosition + Vector3.up * openHeight;
        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(closedPosition, openPosition, elapsed / openDuration);
            yield return null;
        }
        transform.position = openPosition;
    }
}
