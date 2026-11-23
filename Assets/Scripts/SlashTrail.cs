using System.Collections.Generic;
using UnityEngine;

// Builds a ribbon between the blade's base and tip as it sweeps. The mesh is kept in local
// space so the slash stays attached to the camera instead of smearing as the player moves.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SlashTrail : MonoBehaviour
{
    [SerializeField] Transform bladeBase;
    [SerializeField] Transform bladeTip;
    [SerializeField] float fadeTime = .14f;
    [SerializeField] int stepsBetweenSamples = 4;
    [SerializeField] Gradient colorOverAge;

    struct Sample
    {
        public Vector3 bladeBase;
        public Vector3 tip;
        public float time;
    }

    readonly List<Sample> samples = new List<Sample>();
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> triangles = new List<int>();

    // Across the blade: transparent at the base, brightest near the tip, soft at the very edge.
    static readonly float[] rowPositions = { 0f, .8f, 1f };
    static readonly float[] rowAlphas = { 0f, 1f, .25f };

    Mesh mesh;
    MeshRenderer meshRenderer;
    bool isEmitting;

    private void Awake()
    {
        mesh = new Mesh();
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        Destroy(mesh);
    }

    public void StartTrail()
    {
        samples.Clear();
        isEmitting = true;
    }

    public void StopTrail()
    {
        isEmitting = false;
    }

    // LateUpdate so the blade has already been posed by the Animator this frame.
    private void LateUpdate()
    {
        if (isEmitting)
        {
            AddSample();
        }

        while (samples.Count > 0 && Time.time - samples[0].time > fadeTime)
        {
            samples.RemoveAt(0);
        }

        meshRenderer.enabled = samples.Count >= 2;
        if (meshRenderer.enabled)
        {
            BuildMesh();
        }
    }

    void AddSample()
    {
        samples.Add(new Sample
        {
            bladeBase = transform.InverseTransformPoint(bladeBase.position),
            tip = transform.InverseTransformPoint(bladeTip.position),
            time = Time.time
        });
    }

    void BuildMesh()
    {
        vertices.Clear();
        colors.Clear();
        triangles.Clear();

        for (int i = 0; i < samples.Count - 1; i++)
        {
            for (int step = 0; step < stepsBetweenSamples; step++)
            {
                AddColumn(i, step / (float)stepsBetweenSamples);
            }
        }
        AddColumn(samples.Count - 2, 1f);

        int rows = rowPositions.Length;
        int columns = vertices.Count / rows;
        for (int column = 0; column < columns - 1; column++)
        {
            for (int row = 0; row < rows - 1; row++)
            {
                int current = column * rows + row;
                int next = current + rows;
                triangles.Add(current);
                triangles.Add(next);
                triangles.Add(current + 1);
                triangles.Add(current + 1);
                triangles.Add(next);
                triangles.Add(next + 1);
            }
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    // Curves between samples so a fast swing doesn't look faceted at low frame rates.
    void AddColumn(int index, float t)
    {
        Sample before = samples[Mathf.Max(index - 1, 0)];
        Sample from = samples[index];
        Sample to = samples[index + 1];
        Sample after = samples[Mathf.Min(index + 2, samples.Count - 1)];

        Vector3 columnBase = CatmullRom(before.bladeBase, from.bladeBase, to.bladeBase, after.bladeBase, t);
        Vector3 columnTip = CatmullRom(before.tip, from.tip, to.tip, after.tip, t);
        float age = (Time.time - Mathf.Lerp(from.time, to.time, t)) / fadeTime;
        Color color = colorOverAge.Evaluate(Mathf.Clamp01(age));

        for (int row = 0; row < rowPositions.Length; row++)
        {
            vertices.Add(Vector3.Lerp(columnBase, columnTip, rowPositions[row]));
            Color rowColor = color;
            rowColor.a *= rowAlphas[row];
            colors.Add(rowColor);
        }
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return .5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
    }
}
