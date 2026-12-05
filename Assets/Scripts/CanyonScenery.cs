using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Builds tall cliff walls on both sides of the path, in three rows: a near wall that meets the
// ledges, a taller middle wall, and far mountains. Put this on the same object as WorldGenerator.
// It watches for each new section of track and adds a stretch of wall to it. The walls are built
// a little at a time, so the game never freezes while it does it.
public class CanyonScenery : MonoBehaviour
{
    [Header("Must match the WorldGenerator")]
    [SerializeField] private float segmentLength = 30f;
    [SerializeField] private float trackWidth = 6f;

    [Header("Replace the old flat cliffs")]
    [SerializeField] private bool replaceOldCliffs = true;

    [Header("Phones")]
    [SerializeField] private float mobileDetailMultiplier = 1.6f;

    [Header("Near wall (meets the ledges)")]
    [SerializeField] private float nearDistance = 2.8f;
    [SerializeField] private float nearTop = 26f;
    [SerializeField] private float nearTopVariation = 8f;
    [SerializeField] private float nearDetail = 1f;
    [SerializeField] private float nearBulge = 4f;
    [SerializeField] private float nearSetback = 1.3f;

    [Header("Middle wall")]
    [SerializeField] private bool useMiddleWall = true;
    [SerializeField] private float middleDistance = 20f;
    [SerializeField] private float middleTop = 46f;
    [SerializeField] private float middleTopVariation = 12f;
    [SerializeField] private float middleDetail = 1.6f;
    [SerializeField] private float middleBulge = 8f;
    [SerializeField] private float middleSetback = 2f;

    [Header("Far mountains")]
    [SerializeField] private bool useFarWall = true;
    [SerializeField] private float farDistance = 48f;
    [SerializeField] private float farTop = 72f;
    [SerializeField] private float farTopVariation = 20f;
    [SerializeField] private float farDetail = 3f;
    [SerializeField] private float farBulge = 14f;
    [SerializeField] private float farSetback = 3f;

    // Sections that have already been decorated
    private readonly HashSet<Transform> seen = new HashSet<Transform>();

    private readonly List<CliffWallFactory.Row> rightRows = new List<CliffWallFactory.Row>();
    private readonly List<CliffWallFactory.Row> leftRows = new List<CliffWallFactory.Row>();

    private Material wallMaterial;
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

        wallMaterial = new Material(template);
        wallMaterial.color = new Color(1f, 0.95f, 0.9f);
        wallMaterial.mainTexture = RockFormationFactory.GetStrataTexture();

        if (wallMaterial.HasProperty("_Smoothness")) wallMaterial.SetFloat("_Smoothness", 0.05f);
        if (wallMaterial.HasProperty("_Metallic")) wallMaterial.SetFloat("_Metallic", 0f);

        // Phones get bigger squares, which means far fewer triangles
        float detailScale = Application.isMobilePlatform ? mobileDetailMultiplier : 1f;

        AddRow(nearDistance, nearTop, nearTopVariation, nearDetail * detailScale, nearBulge, nearSetback, 11);

        if (useMiddleWall)
        {
            AddRow(middleDistance, middleTop, middleTopVariation, middleDetail * detailScale, middleBulge, middleSetback, 23);
        }

        if (useFarWall)
        {
            AddRow(farDistance, farTop, farTopVariation, farDetail * detailScale, farBulge, farSetback, 37);
        }

        ready = true;
    }

    // The left and right walls use different seeds, so they are not mirror images
    private void AddRow(float distance, float top, float variation, float detail, float bulge, float setback, int seed)
    {
        rightRows.Add(MakeRow(distance, top, variation, detail, bulge, setback, seed));
        leftRows.Add(MakeRow(distance, top, variation, detail, bulge, setback, seed + 200));
    }

    private static CliffWallFactory.Row MakeRow(float distance, float top, float variation, float detail,
        float bulge, float setback, int seed)
    {
        CliffWallFactory.Row row = new CliffWallFactory.Row();
        row.Distance = distance;
        row.BaseTop = top;
        row.TopVariation = variation;
        row.Step = Mathf.Max(0.5f, detail);
        row.Bulge = bulge;
        row.Setback = setback;
        row.Seed = seed;
        return row;
    }

    void OnDestroy()
    {
        if (wallMaterial != null) Destroy(wallMaterial);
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

    private void Decorate(Transform segment)
    {
        if (replaceOldCliffs) HideOldCliffs(segment);

        float halfTrack = trackWidth / 2f;
        float startZ = segment.position.z;

        // Each wall is built in its own job, so a frame never has to build them all
        for (int r = 0; r < rightRows.Count; r++)
        {
            CliffWallFactory.Row rightRow = rightRows[r];
            CliffWallFactory.Row leftRow = leftRows[r];

            WorkQueue.Add(() => BuildWall(segment, 1, halfTrack, startZ, rightRow));
            WorkQueue.Add(() => BuildWall(segment, -1, halfTrack, startZ, leftRow));
        }
    }

    private void BuildWall(Transform segment, int side, float halfTrack, float startZ, CliffWallFactory.Row row)
    {
        // The section may have been removed while it waited in line
        if (segment == null) return;

        Mesh mesh = CliffWallFactory.Build(side, halfTrack, startZ, segmentLength, row);

        GameObject piece = new GameObject("Cliff Wall");
        piece.transform.SetParent(segment, false);

        piece.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer pieceRenderer = piece.AddComponent<MeshRenderer>();
        pieceRenderer.sharedMaterial = wallMaterial;
        pieceRenderer.shadowCastingMode = ShadowCastingMode.Off;
        pieceRenderer.receiveShadows = false;

        // Frees the mesh when this section of track is removed
        piece.AddComponent<OwnedMesh>().Mesh = mesh;
    }

    // The old flat cliffs have a mesh called "Cliff"
    private static void HideOldCliffs(Transform segment)
    {
        foreach (MeshFilter filter in segment.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;

            if (mesh != null && mesh.name == "Cliff")
            {
                filter.gameObject.SetActive(false);
            }
        }
    }
}