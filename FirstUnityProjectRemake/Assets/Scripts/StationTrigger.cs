using UnityEngine;

public class StationTrigger : MonoBehaviour
{
    [SerializeField] private GameObject[] activateOnEnter;

    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player")) return;

        triggered = true;
        foreach (var obj in activateOnEnter)
        {
            obj.SetActive(true);
        }
    }
}