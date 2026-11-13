using System.Collections;
using UnityEngine;

// Wall-mounted brazier that spits fireballs down the corridor.
// The flame and the light swell up for a moment before every shot, so the
// incoming fireball can be seen coming and timed.
public class FireTrap : MonoBehaviour
{
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Transform flame;
    [SerializeField] private Light glow;

    [SerializeField] private float interval = 2.6f;
    [SerializeField] private float chargeTime = 0.75f;
    [SerializeField] private float activationRange = 15f;
    [SerializeField] private float idleIntensity = 1.7f;
    [SerializeField] private float chargeIntensity = 6f;

    private Transform player;
    private float timer;
    private bool charging;
    private Vector3 flameScale;

    private void Awake()
    {
        if (flame != null) flameScale = flame.localScale;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
        }

        if (CanSeePlayer())
        {
            timer += Time.deltaTime;
            if (!charging && timer >= interval) StartCoroutine(Charge());
        }
        else
        {
            timer = Mathf.Max(0f, timer - Time.deltaTime * 2f);
        }

        AnimateFire();
    }

    // The trap only wakes up when the player is close and in the open
    private bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 origin = muzzle != null ? muzzle.position : transform.position;
        if ((player.position - origin).sqrMagnitude > activationRange * activationRange) return false;

        return Physics.Linecast(origin, player.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
               && hit.collider.CompareTag("Player");
    }

    private void AnimateFire()
    {
        float pulse = 1f + (Mathf.PerlinNoise(Time.time * 6f, 0.37f) - 0.5f) * 0.4f;
        float target = (charging ? 1.9f : 1f) * pulse;

        if (flame != null)
        {
            flame.localScale = new Vector3(
                Mathf.Lerp(flame.localScale.x, flameScale.x * target * 0.85f, 10f * Time.deltaTime),
                Mathf.Lerp(flame.localScale.y, flameScale.y * target, 10f * Time.deltaTime),
                Mathf.Lerp(flame.localScale.z, flameScale.z * target * 0.85f, 10f * Time.deltaTime));
        }

        if (glow != null)
        {
            float targetIntensity = charging
                ? chargeIntensity
                : idleIntensity * (0.85f + Mathf.PerlinNoise(Time.time * 4f, 1.7f) * 0.3f);
            glow.intensity = Mathf.Lerp(glow.intensity, targetIntensity, 10f * Time.deltaTime);
        }
    }

    private IEnumerator Charge()
    {
        charging = true;
        yield return new WaitForSeconds(chargeTime);
        charging = false;
        timer = 0f;

        if (fireballPrefab == null || muzzle == null)
        {
            Debug.LogWarning("FireTrap has no fireball prefab or muzzle assigned.", this);
            yield break;
        }

        Instantiate(fireballPrefab, muzzle.position, muzzle.rotation);
    }
}
