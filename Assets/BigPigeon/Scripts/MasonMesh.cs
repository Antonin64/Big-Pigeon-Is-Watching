using UnityEngine;

namespace BigPigeon
{
    /// Frees a generated mesh together with the object that shows it.
    [ExecuteAlways]
    public sealed class MasonMesh : MonoBehaviour
    {
        Mesh mesh;

        void Awake()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter != null) mesh = filter.sharedMesh;
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
