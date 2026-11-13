using UnityEngine;

// Scales the material's texture to the object's size so bricks are not stretched on long walls
[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class TextureTiler : MonoBehaviour
{
    [SerializeField] private float tileSize = 2f;

    private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
    private MaterialPropertyBlock block;

    private void OnEnable()
    {
        Apply();
    }

    private void OnValidate()
    {
        Apply();
    }

    private void Apply()
    {
        Renderer target = GetComponent<Renderer>();
        if (target == null || tileSize <= 0f) return;

        block ??= new MaterialPropertyBlock();
        target.GetPropertyBlock(block);

        // Walls are long in one horizontal axis, so tile along the longer side and the height
        Vector3 size = transform.lossyScale;
        float length = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z));
        float height = Mathf.Abs(size.y);
        block.SetVector(BaseMapStId, new Vector4(length / tileSize, height / tileSize, 0f, 0f));
        target.SetPropertyBlock(block);
    }
}
