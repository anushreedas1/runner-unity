using UnityEngine;

// Frees a mesh that was built for one object when that object is destroyed.
public class OwnedMesh : MonoBehaviour
{
    public Mesh Mesh;

    void OnDestroy()
    {
        if (Mesh != null) Destroy(Mesh);
    }
}