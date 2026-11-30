using Mirror;
using UnityEngine;

public sealed class LocalPlayerCameraFollow : NetworkBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -8f);

    private Transform cameraTransform;

    // Runs only for the player this window controls
    public override void OnStartLocalPlayer()
    {
        cameraTransform = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        // Rotate the offset with the player so the camera stays behind it
        cameraTransform.position = transform.position + transform.rotation * offset;
        cameraTransform.LookAt(transform.position + Vector3.up);
    }
}
