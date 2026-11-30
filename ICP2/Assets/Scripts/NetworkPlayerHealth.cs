using System.Collections;
using Mirror;
using UnityEngine;

public sealed class NetworkPlayerHealth : NetworkBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float respawnDelay = 2f;

    [SyncVar]
    private int health;

    [SyncVar(hook = nameof(OnDefeatedChanged))]
    private bool isDefeated;

    public int Health => health;
    public bool IsDefeated => isDefeated;

    public override void OnStartServer()
    {
        health = maxHealth;
    }

    [Server]
    public void TakeDamage(int amount)
    {
        if (isDefeated || health <= 0)
            return;

        health = Mathf.Max(0, health - amount);

        if (health == 0)
            StartCoroutine(RespawnAfterDelay());
    }

    [Server]
    private IEnumerator RespawnAfterDelay()
    {
        SetDefeated(true);

        yield return new WaitForSeconds(respawnDelay);

        Transform startPosition = NetworkManager.singleton.GetStartPosition();

        Vector3 position = startPosition != null ? startPosition.position : Vector3.up;

        Quaternion rotation = startPosition != null ? startPosition.rotation : Quaternion.identity;

        transform.SetPositionAndRotation(position, rotation);

        GetComponent<NetworkTransformReliable>().ResetState();
        TargetApplyRespawn(connectionToClient, position, rotation);

        health = maxHealth;
        SetDefeated(false);
    }

    [TargetRpc]
    private void TargetApplyRespawn(NetworkConnectionToClient target, Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        GetComponent<NetworkTransformReliable>().ResetState();
    }

    [Server]
    private void SetDefeated(bool defeated)
    {
        isDefeated = defeated;
        ApplyDefeatedState(defeated);
    }

    private void OnDefeatedChanged(bool oldValue, bool newValue)
    {
        ApplyDefeatedState(newValue);
    }

    private void ApplyDefeatedState(bool defeated)
    {
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            renderer.enabled = !defeated;

        foreach (Collider collider in GetComponentsInChildren<Collider>())
            collider.enabled = !defeated;

        if (TryGetComponent(out NetworkPlayerController controller))
            controller.enabled = !defeated;
    }

    private void OnGUI()
    {
        if (isLocalPlayer)
        {
            string status = isDefeated ? "Respawning...": $"Health: {health}/{maxHealth}";

            GUI.Box(new Rect(Screen.width - 170, 10, 160, 25), status);
        }

        Camera camera = Camera.main;

        if (camera == null || isDefeated)
            return;

        Vector3 screenPosition = camera.WorldToScreenPoint(transform.position + Vector3.up * 1.4f);

        if (screenPosition.z > 0)
        {
            GUI.Label(new Rect(screenPosition.x - 25, Screen.height - screenPosition.y - 10, 50, 20), $"HP {health}");
        }
    }
}