using System.Collections.Generic;
using UnityEngine;

// Meshes made in code. The floor is the XY plane and up is -Z, so SlidingGrid's 2D positions work unchanged.
// Every method here takes heights as positive numbers going up.
public static class Kit
{
    // Outlines run counter-clockwise seen from above.
    public static Vector2[] Rect(float sx, float sy) => new[]
    {
        new Vector2(-sx, -sy) / 2, new Vector2(sx, -sy) / 2, new Vector2(sx, sy) / 2, new Vector2(-sx, sy) / 2
    };

    public static Vector2[] Circle(float radius, int sides)
    {
        var points = new Vector2[sides];
        for (int i = 0; i < sides; i++) points[i] = Polar(radius, 2 * Mathf.PI * i / sides);
        return points;
    }

    public static Vector2[] RoundedSquare(float size, float radius)
    {
        const int steps = 6;
        var points = new List<Vector2>();
        for (int corner = 0; corner < 4; corner++)
            for (int i = 0; i <= steps; i++)
            {
                float angle = (corner + (float)i / steps) * Mathf.PI / 2;
                Vector2 centre = Polar((size / 2 - radius) * Mathf.Sqrt(2), (corner + 0.5f) * Mathf.PI / 2);
                points.Add(centre + Polar(radius, angle));
            }
        return points.ToArray();
    }

    static Vector2 Polar(float radius, float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

    // A convex outline pulled up from `bottom` to `top`. A pit is the same thing seen from inside: open top, visible floor.
    public static Mesh Prism(Vector2[] outline, float bottom, float top, bool pit = false)
    {
        var b = new Builder();
        b.Cap(outline, pit ? bottom : top, pit ? 1 : 0);
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 p = outline[i], q = outline[(i + 1) % outline.Length];
            if (pit) b.Side(q, p, bottom, top); else b.Side(p, q, bottom, top);
        }
        return b.ToMesh();
    }

    // One smooth raised shape around all given cells: its top, or only its sides.
    public static Mesh Blob(ICollection<Vector2Int> cells, float height, bool top)
    {
        const float step = 0.1f, blur = 1.1f, edge = 0.42f;
        float Cover(float d) => Mathf.Clamp(0.5f + blur / 2 - Mathf.Abs(d), 0, Mathf.Min(1, blur));
        float Field(Vector2 p)
        {
            float sum = 0;
            foreach (var c in cells) sum += Cover(p.x - c.x) * Cover(p.y - c.y);
            return sum / (blur * blur) - edge;
        }

        Vector2Int min = Vector2Int.one * int.MaxValue, max = Vector2Int.one * int.MinValue;
        foreach (var c in cells) { min = Vector2Int.Min(min, c); max = Vector2Int.Max(max, c); }
        Vector2 origin = min - Vector2.one * 1.5f;
        int w = Mathf.CeilToInt((max.x - min.x + 3) / step), h = Mathf.CeilToInt((max.y - min.y + 3) / step);
        var field = new float[w + 1, h + 1];
        for (int x = 0; x <= w; x++) for (int y = 0; y <= h; y++) field[x, y] = Field(origin + new Vector2(x, y) * step);

        // Marching squares: walk each small square and keep the part inside the shape.
        var b = new Builder();
        var corners = new[] { Vector2Int.zero, Vector2Int.right, Vector2Int.one, Vector2Int.up };
        var part = new List<Vector2>();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                part.Clear();
                var square = new Vector2Int(x, y);
                int leave = -1, enter = -1;
                for (int k = 0; k < 4; k++)
                {
                    Vector2Int p = square + corners[k], q = square + corners[(k + 1) % 4];
                    float fp = field[p.x, p.y], fq = field[q.x, q.y];
                    if (fp > 0) part.Add(origin + (Vector2)p * step);
                    if (fp > 0 == fq > 0) continue;
                    if (fp > 0) leave = part.Count; else enter = part.Count;
                    part.Add(origin + Vector2.Lerp(p, q, fp / (fp - fq)) * step);
                }
                if (part.Count < 3) continue;
                if (top) b.Cap(part, height, 0);
                else if (leave >= 0) b.Side(part[leave], part[enter], 0, height);
            }
        return b.ToMesh();
    }

    public static Transform Add(Transform parent, Mesh mesh, Material material, Vector3 localPosition = default)
    {
        var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
        part.SetParent(parent, false);
        part.localPosition = localPosition;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        return part;
    }

    // Box standing on `bottom` (x, y, height), size (x, y, height).
    public static Transform Box(Transform parent, Material material, Vector3 bottom, Vector3 size) =>
        Add(parent, Prism(Rect(size.x, size.y), 0, size.z), material, new Vector3(bottom.x, bottom.y, -bottom.z));

    // Round bar between two points given as (x, y, height).
    public static Transform Tube(Transform parent, Material material, Vector3 from, Vector3 to, float radius)
    {
        from.z = -from.z;
        to.z = -to.z;
        var tube = Add(parent, Prism(Circle(radius, 8), 0, (to - from).magnitude), material, from);
        tube.localRotation = Quaternion.FromToRotation(Vector3.back, to - from);
        return tube;
    }

    class Builder
    {
        readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector2> shade = new List<Vector2>();   // x: 0 = light, 1 = in the dark
        readonly List<int> triangles = new List<int>();

        void Vertex(Vector2 p, float height, Vector3 normal, float dark)
        {
            vertices.Add(new Vector3(p.x, p.y, -height));
            normals.Add(normal);
            shade.Add(new Vector2(dark, 0));
        }

        public void Cap(IList<Vector2> outline, float height, float dark)
        {
            int first = vertices.Count;
            foreach (var p in outline) Vertex(p, height, Vector3.back, dark);
            for (int i = 1; i < outline.Count - 1; i++) triangles.AddRange(new[] { first, first + i + 1, first + i });
        }

        public void Side(Vector2 p, Vector2 q, float bottom, float top)
        {
            int first = vertices.Count;
            Vector3 normal = new Vector2(q.y - p.y, p.x - q.x).normalized;
            Vertex(p, top, normal, 0);
            Vertex(q, top, normal, 0);
            Vertex(q, bottom, normal, 1);
            Vertex(p, bottom, normal, 1);
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh { name = "Part" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, shade);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
