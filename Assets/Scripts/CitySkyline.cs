using System.Collections.Generic;
using UnityEngine;

// Fills the gap between the level and the skybox skyline with simple tower blocks.
// Towers get taller with distance so they still rise out of the smog far away.
public class CitySkyline : MonoBehaviour
{
    [SerializeField] Material facadeMaterial;
    [SerializeField] Material roofMaterial;
    [SerializeField] int towerCount = 140;
    [SerializeField] float innerRadius = 75f;
    [SerializeField] float outerRadius = 400f;
    [SerializeField] Vector2 widthRange = new Vector2(10f, 30f);
    [SerializeField] Vector2 topRange = new Vector2(-2f, 40f);
    [SerializeField] float bottom = -120f;
    [SerializeField, Range(0f, 1f)] float chimneyChance = 0.15f;
    [SerializeField, Range(0f, 1f)] float ruinChance = 0.75f;
    [SerializeField, Range(0f, 1f)] float leanChance = 0.25f;
    [SerializeField] float maxLean = 4f;
    [SerializeField] int seed = 1;

    const float FacadeTileSize = 16f; // T_Facade covers 16 x 16 m
    const float SmogTop = -4f;

    void Start()
    {
        if (transform.childCount == 0) Generate();
    }

    [ContextMenu("Generate")]
    public void Generate()
    {
        Clear();
        Random.State oldState = Random.state;
        Random.InitState(seed);

        for (int i = 0; i < towerCount; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            float t = Mathf.Sqrt(Random.value); // more towers further out, where the ring is larger
            float dist = Mathf.Lerp(innerRadius, outerRadius, t);
            float top = Random.Range(topRange.x, topRange.y) * Mathf.Lerp(0.6f, 1.6f, t);
            float width = Random.Range(widthRange.x, widthRange.y);
            float depth = Random.Range(widthRange.x, widthRange.y);

            // ruined towers lose up to ~half of what shows above the smog
            bool ruined = Random.value < ruinChance;
            float maxDrop = ruined ? Mathf.Max(3f, (top - SmogTop) * 0.45f) : 0f;
            Quaternion lean = Random.value < leanChance
                ? Quaternion.Euler(Random.Range(-maxLean, maxLean), 0f, Random.Range(-maxLean, maxLean))
                : Quaternion.identity;

            Vector3 basePos = new Vector3(dir.x * dist, bottom, dir.y * dist);
            CreateTower(basePos, lean, width, top - bottom, depth, maxDrop);

            if (!ruined && Random.value < chimneyChance)
                CreateChimney(basePos + lean * Vector3.up * (top - bottom), Mathf.Min(width, depth));
        }

        Random.state = oldState;
    }

    void CreateTower(Vector3 position, Quaternion rotation, float width, float height, float depth, float maxDrop)
    {
        GameObject tower = new GameObject("Tower");
        tower.transform.SetParent(transform, false);
        tower.transform.localPosition = position;
        tower.transform.localRotation = rotation;
        tower.AddComponent<MeshFilter>().sharedMesh = BuildTowerMesh(width, height, depth, maxDrop);
        MeshRenderer renderer = tower.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = new[] { facadeMaterial, roofMaterial };
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void CreateChimney(Vector3 roofCenter, float towerSize)
    {
        GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Discard(chimney.GetComponent<Collider>());
        chimney.name = "Chimney";
        float radius = Random.Range(0.1f, 0.2f) * towerSize;
        float height = Random.Range(12f, 30f);
        chimney.transform.SetParent(transform, false);
        chimney.transform.localPosition = roofCenter + Vector3.up * height / 2f;
        chimney.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
        chimney.GetComponent<MeshRenderer>().sharedMaterial = roofMaterial;
    }

    // maxDrop > 0 gives a ruined tower: each roof corner is knocked down by a random amount
    // (a slanted, broken top) and a few leftover wall fragments stick up along the edges.
    static Mesh BuildTowerMesh(float width, float height, float depth, float maxDrop)
    {
        float x = width / 2f, z = depth / 2f;
        List<Vector3> vertices = new();
        List<Vector2> uvs = new();
        List<int> walls = new();
        List<int> roof = new();
        // whole bays/floors so lit windows differ between towers
        Vector2 offset = new Vector2(Random.Range(0, 8) * 2f, Random.Range(0, 4) * 4f);

        void Quad(List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            uvs.Add((offset + ua) / FacadeTileSize);
            uvs.Add((offset + ub) / FacadeTileSize);
            uvs.Add((offset + uc) / FacadeTileSize);
            uvs.Add((offset + ud) / FacadeTileSize);
            tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        // wall from bottomLeft to bottomRight (as seen from outside), with its own top height at each end
        void Wall(Vector3 bottomLeft, Vector3 bottomRight, float topLeft, float topRight)
        {
            float w = Vector3.Distance(bottomLeft, bottomRight);
            Quad(walls,
                bottomLeft, new Vector3(bottomLeft.x, topLeft, bottomLeft.z),
                new Vector3(bottomRight.x, topRight, bottomRight.z), bottomRight,
                new Vector2(0f, bottomLeft.y), new Vector2(0f, topLeft), new Vector2(w, topRight), new Vector2(w, bottomRight.y));
        }

        void Box(float cx, float cz, float sx, float sz, float y0, float y1)
        {
            float ax = cx - sx / 2f, bx = cx + sx / 2f, az = cz - sz / 2f, bz = cz + sz / 2f;
            Wall(new(ax, y0, az), new(bx, y0, az), y1, y1);
            Wall(new(bx, y0, bz), new(ax, y0, bz), y1, y1);
            Wall(new(bx, y0, az), new(bx, y0, bz), y1, y1);
            Wall(new(ax, y0, bz), new(ax, y0, az), y1, y1);
            Quad(roof, new(ax, y1, az), new(ax, y1, bz), new(bx, y1, bz), new(bx, y1, az),
                new(ax, az), new(ax, bz), new(bx, bz), new(bx, az));
        }

        // corner heights: (-x,-z), (x,-z), (x,z), (-x,z)
        float[] h = new float[4];
        for (int i = 0; i < 4; i++) h[i] = height - Random.Range(0f, maxDrop);

        Wall(new(-x, 0, -z), new(x, 0, -z), h[0], h[1]);
        Wall(new(x, 0, z), new(-x, 0, z), h[2], h[3]);
        Wall(new(x, 0, -z), new(x, 0, z), h[1], h[2]);
        Wall(new(-x, 0, z), new(-x, 0, -z), h[3], h[0]);
        Quad(roof, new(-x, h[0], -z), new(-x, h[3], z), new(x, h[2], z), new(x, h[1], -z),
            new(-x, -z), new(-x, z), new(x, z), new(x, -z));

        if (maxDrop > 0f)
        {
            float low = Mathf.Min(h[0], Mathf.Min(h[1], Mathf.Min(h[2], h[3])));
            int fragments = Random.Range(1, 4);
            for (int i = 0; i < fragments; i++)
            {
                float thickness = Random.Range(0.6f, 1.2f);
                float fragTop = height - Random.Range(0f, maxDrop * 0.5f);
                bool alongX = Random.value < 0.5f;
                float side = Random.value < 0.5f ? -1f : 1f;
                float edge = alongX ? width : depth;
                float length = edge * Random.Range(0.2f, 0.5f);
                float along = Random.Range(-edge / 2f + length / 2f, edge / 2f - length / 2f);
                // pushed out a few cm so its face doesn't z-fight with the wall below
                const float proud = 0.03f;
                if (alongX) Box(along, side * (z - thickness / 2f + proud), length, thickness, low - 1f, fragTop);
                else Box(side * (x - thickness / 2f + proud), along, thickness, length, low - 1f, fragTop);
            }
        }

        Mesh mesh = new Mesh { name = "Tower" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(walls, 0);
        mesh.SetTriangles(roof, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    [ContextMenu("Clear")]
    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            Discard(transform.GetChild(i).gameObject);
    }

    static void Discard(Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}
