using UnityEngine;
public class KillZone : MonoBehaviour
{
    [SerializeField] private string deathMessage = "You were caught!";
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.Instance.Lose(deathMessage);
        }
    }
}