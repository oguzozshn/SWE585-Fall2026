using UnityEngine;

// Trigger behind the exit door: the player wins by walking through the opened doorway
public class ExitZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.Instance.Win();
        }
    }
}
