using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Decorates the world with models from the environment pack.
// Put this on the same object as WorldGenerator. It watches for each new section of track
// and adds stone ledges beside it, with ruins and props standing on them, plus the
// occasional arch over the path. Nothing here touches the path or the obstacles.
//
// The work is done a little at a time, so the game never freezes while it builds the scenery.
//
// Every piece keeps the turn its file gives it, is resized so its longest side is the wanted
// size, and is stood on the ledge, so it does not matter how big the pieces are in the pack,
// or where their centre point is.
//
// Arches and gates stand on stone piers that go down into the mist, so they never hang in the air.
public class ModelScenery : MonoBehaviour
{
    [Header("Pieces from the pack (drag them in)")]
    [SerializeField] private GameObject[] tallProps;
    [SerializeField] private GameObject[] smallProps;
    [SerializeField] private GameObject[] treePieces;
    [SerializeField] private GameObject[] structurePieces;
    [SerializeField] private GameObject[] archPieces;

    [Header("Must match the WorldGenerator")]
    [SerializeField] private float segmentLength = 30f;
    [SerializeField] private float trackWidth = 6f;

    [Header("Ledges beside the path")]
    [SerializeField] private float ledgeChance = 0.5f;
    [SerializeField] private float ledgeWidth = 5f;
    [SerializeField] private float ledgeLength = 10f;
    [SerializeField] private int tallPerLedge = 1;
    [SerializeField] private int smallPerLedge = 2;
    [SerializeField] private int treesPerLedge = 1;
    [SerializeField] private int structuresPerLedge = 1;

    [Header("Longest side of each piece, smallest and largest (the hero is about 2 tall)")]
    [SerializeField] private Vector2 tallSize = new Vector2(4f, 7f);
    [SerializeField] private Vector2 smallSize = new Vector2(0.9f, 1.6f);
    [SerializeField] private Vector2 treeSize = new Vector2(5f, 8f);
    [SerializeField] private Vector2 structureSize = new Vector2(2.5f, 4.5f);
    [SerializeField] private float propYOffset = 0f;

    [Header("Arches over the path")]
    [SerializeField] private int archEvery = 4;
    [SerializeField] private int archOffset = 1;
    [SerializeField] private float archWidth = 9.6f;
    [SerializeField] private float archMinHeight = 10f;
    [SerializeField] private float archMaxHeight = 16f;
    [SerializeField] private float archYOffset = 0f;

    [Header("Stone piers under the gates (untick if you turned Gates off)")]
    [SerializeField] private bool gatePiers = true;

    // Sections that have already been decorated
    private readonly HashSet<Transform> seen = new HashSet<Transform>();

    private Material ledgeMaterial;
    private Material ledgeBaseMaterial;
    private bool ready;

    void Start()
    {
        // Copy the player's material, because that one is guaranteed to work in a phone build
        Material template = null;

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.PlayerTransform != null)
        {
            Renderer playerRenderer = gm.PlayerTransform.GetComponent<Renderer>();
            if (playerRenderer != null) template = playerRenderer.sharedMaterial;
        }

        if (template == null) return;

        ledgeMaterial = MakeMaterial(template, TextureFactory.Kind.StoneSlabs, new Color(0.55f, 0.55f, 0.60f), 0.1f);
        ledgeBaseMaterial = MakeMaterial(template, TextureFactory.Kind.Cliff, new Color(0.45f, 0.40f, 0.40f), 0.05f);
        ready = true;
    }

    void OnDestroy()
    {
        if (ledgeMaterial != null) Destroy(ledgeMaterial);
        if (ledgeBaseMaterial != null) Destroy(ledgeBaseMaterial);
    }

    void Update()
    {
        if (!ready) return;

        // Each new section of track is a child of this object
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform segment = transform.GetChild(i);

            if (!seen.Add(segment)) continue;
            Decorate(segment);
        }

        // Forget sections that no longer exist
        if (seen.Count > 100)
        {
            seen.RemoveWhere(section => section == null);
        }
    }

    private static bool Has(GameObject[] pieces)
    {
        return pieces != null && pieces.Length > 0;
    }

    private bool HasLedgePieces()
    {
        return Has(tallProps) || Has(smallProps) || Has(treePieces) || Has(structurePieces);
    }

    // Decides what this section gets, and puts each job in line to be done a little at a time
    private void Decorate(Transform segment)
    {
        float halfTrack = trackWidth / 2f;

        // Sections are named "Segment 0", "Segment 1" and so on
        int index = 0;
        bool hasIndex = segment.name.Length > 8 && int.TryParse(segment.name.Substring(8), out index);

        // Two ledge spots on each side of the path
        if (HasLedgePieces())
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int slot = 0; slot < 2; slot++)
                {
                    if (Random.value > ledgeChance) continue;

                    int ledgeSide = side;
                    float ledgeZ = segmentLength * (slot == 0 ? 0.25f : 0.75f);

                    WorkQueue.Add(() => SpawnLedge(segment, ledgeSide, ledgeZ));
                }
            }
        }

        // A ruined arch over the path
        if (hasIndex && Has(archPieces) && archEvery > 0 && index % archEvery == archOffset)
        {
            WorkQueue.Add(() => SpawnArch(segment));
        }

        // The stone gates are built by the WorldGenerator on every fourth section.
        // Give their pillars piers to stand on.
        if (gatePiers && hasIndex && index % 4 == 3)
        {
            WorkQueue.Add(() => SpawnPiers(segment, 0f, halfTrack + 1.4f, 2.6f, segmentLength * 0.5f));
        }
    }

    private void SpawnLedge(Transform segment, int side, float z)
    {
        // The section may have been removed while it waited in line
        if (segment == null) return;

        float halfTrack = trackWidth / 2f;
        float x = side * (halfTrack + 0.6f + ledgeWidth / 2f);

        GameObject ledge = new GameObject("Ledge");
        ledge.transform.SetParent(segment, false);
        ledge.transform.localPosition = new Vector3(x, 0f, z);
        Transform t = ledge.transform;

        // Stone slab, with a deep mass of rock beneath it, so it looks like part of the cliff
        Piece(t, MeshFactory.GetBox(new Vector3(ledgeWidth, 1f, ledgeLength), 6f),
            new Vector3(0f, -0.5f, 0f), ledgeMaterial);

        Piece(t, MeshFactory.GetBox(new Vector3(ledgeWidth * 0.9f, 24f, ledgeLength * 0.9f), 6f),
            new Vector3(0f, -13f, 0f), ledgeBaseMaterial);

        PlaceSome(t, side, structurePieces, structuresPerLedge, structureSize);
        PlaceSome(t, side, tallProps, tallPerLedge, tallSize);
        PlaceSome(t, side, treePieces, treesPerLedge, treeSize);
        PlaceSome(t, side, smallProps, smallPerLedge, smallSize);
    }

    private void PlaceSome(Transform ledge, int side, GameObject[] pieces, int count, Vector2 sizeRange)
    {
        if (!Has(pieces)) return;

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = pieces[Random.Range(0, pieces.Length)];
            if (prefab == null) continue;

            // Keep pieces near the edge that faces the path, so they are close and easy to see
            float innerEdge = -side * ledgeWidth / 2f;
            float offset = Random.Range(0.8f, Mathf.Max(1.2f, ledgeWidth * 0.65f));

            Vector3 spot = new Vector3(
                innerEdge + side * offset,
                propYOffset,
                Random.Range(-ledgeLength / 2f + 1f, ledgeLength / 2f - 1f));

            float yaw = Random.Range(0, 4) * 90f + Random.Range(-10f, 10f);

            PlaceFitted(ledge, prefab, sizeRange, spot, yaw);
        }
    }

    // Stands a piece on the ledge, with its longest side at the wanted size
    // and its centre over the wanted spot
    private static void PlaceFitted(Transform parent, GameObject prefab, Vector2 sizeRange, Vector3 localSpot, float yaw)
    {
        GameObject piece = Instantiate(prefab, parent);
        piece.transform.localPosition = Vector3.zero;

        // Keep the turn and size that the pack's own file carries, and only add our own turn
        Quaternion baseRotation = prefab.transform.localRotation;
        Vector3 baseScale = prefab.transform.localScale;

        piece.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;
        piece.transform.localScale = baseScale;

        Bounds bounds;
        if (!TryGetBounds(piece, out bounds))
        {
            Destroy(piece);
            return;
        }

        // Resize so the longest side is the wanted size (flat pieces stay sensible this way)
        float longest = Mathf.Max(0.01f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
        float factor = Random.Range(sizeRange.x, sizeRange.y) / longest;
        piece.transform.localScale = baseScale * factor;

        // Then slide it so its bottom rests on the ledge
        TryGetBounds(piece, out bounds);
        Vector3 target = parent.TransformPoint(localSpot);

        piece.transform.position += new Vector3(
            target.x - bounds.center.x,
            target.y - bounds.min.y,
            target.z - bounds.center.z);

        Tidy(piece);
    }

    private void SpawnArch(Transform segment)
    {
        if (segment == null || !Has(archPieces)) return;

        GameObject prefab = archPieces[Random.Range(0, archPieces.Length)];
        if (prefab == null) return;

        GameObject arch = Instantiate(prefab, segment);
        arch.transform.localPosition = Vector3.zero;

        Quaternion baseRotation = prefab.transform.localRotation;
        Vector3 baseScale = prefab.transform.localScale;

        arch.transform.localRotation = baseRotation;
        arch.transform.localScale = baseScale;

        Bounds bounds;
        if (!TryGetBounds(arch, out bounds))
        {
            Destroy(arch);
            return;
        }

        // An arch is wide one way and thin the other. Turn it so the wide side crosses the path.
        if (bounds.size.z > bounds.size.x)
        {
            arch.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * baseRotation;
            TryGetBounds(arch, out bounds);
        }

        // Make it as wide as the wanted width, but not taller than the maximum
        float factor = archWidth / Mathf.Max(0.01f, bounds.size.x);
        float archHeight = bounds.size.y * factor;

        if (archHeight > archMaxHeight) factor *= archMaxHeight / archHeight;

        arch.transform.localScale = baseScale * factor;
        TryGetBounds(arch, out bounds);

        // If it is not tall enough for the camera to pass under, lift it, and the piers lift with it
        float lift = Mathf.Max(0f, archMinHeight - bounds.size.y);
        float bottom = archYOffset + lift;

        Vector3 target = segment.TransformPoint(new Vector3(0f, bottom, segmentLength * 0.5f));

        arch.transform.position += new Vector3(
            target.x - bounds.center.x,
            target.y - bounds.min.y,
            target.z - bounds.center.z);

        Tidy(arch);

        // Stone piers under both legs, going down into the mist
        SpawnPiers(segment, bottom, trackWidth / 2f + 1.5f, 2.4f, segmentLength * 0.5f);
    }

    // Two stone piers, one each side of the path, from deep in the mist up to topY
    private void SpawnPiers(Transform segment, float topY, float x, float size, float z)
    {
        if (segment == null) return;

        const float depth = 40f;
        float height = topY + depth;

        for (int side = -1; side <= 1; side += 2)
        {
            Piece(segment, MeshFactory.GetBox(new Vector3(size, height, size), 6f),
                new Vector3(side * x, topY - height / 2f, z), ledgeBaseMaterial);
        }
    }

    // The combined size of everything drawn by a piece
    private static bool TryGetBounds(GameObject piece, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;

        foreach (Renderer r in piece.GetComponentsInChildren<Renderer>())
        {
            if (!found)
            {
                bounds = r.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        return found;
    }

    // No colliders (nothing here should ever block the player) and no shadows (cheaper on phones)
    private static void Tidy(GameObject piece)
    {
        foreach (Collider c in piece.GetComponentsInChildren<Collider>())
        {
            Destroy(c);
        }

        foreach (Renderer r in piece.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static void Piece(Transform parent, Mesh mesh, Vector3 localPosition, Material material)
    {
        GameObject piece = new GameObject("Piece");
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = localPosition;

        piece.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer pieceRenderer = piece.AddComponent<MeshRenderer>();
        pieceRenderer.sharedMaterial = material;
        pieceRenderer.shadowCastingMode = ShadowCastingMode.Off;
        pieceRenderer.receiveShadows = false;
    }

    private static Material MakeMaterial(Material template, TextureFactory.Kind kind, Color tint, float smoothness)
    {
        Material material = new Material(template);
        material.color = tint;
        material.mainTexture = TextureFactory.Get(kind);

        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);

        return material;
    }
}