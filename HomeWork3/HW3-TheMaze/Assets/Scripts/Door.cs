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
        // The key is used up and the game ends as soon as the door has opened
        collision.gameObject.SetActive(false);
        StartCoroutine(OpenAndWin());
    }
    private IEnumerator OpenAndWin()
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
        GameManager.Instance.Win();
    }
}
