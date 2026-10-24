using UnityEngine;

public class CollisionEffect : MonoBehaviour
{
    [SerializeField]
    private GameObject explosionPrefab;

    private bool hasHit;

    void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;

        if (collision.gameObject.CompareTag("Barrier"))
        {
            hasHit = true;

            int roll = Random.Range(0, 3);

            switch (roll)
            {
                case 0:
                    transform.localScale *= 3f;
                    break;
                case 1:
                    if (explosionPrefab != null)
                    {
                        Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                    }
                    Destroy(gameObject);
                    break;
                case 2:
                    GetComponent<Renderer>().material.color = Color.green;
                    break;
            }
        }
    }
}