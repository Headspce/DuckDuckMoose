using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>The slices of SurfaceDetail.bytes, counted from 1.</summary>
    public enum Surface { Plain, Rock, Sand, Soil, Wood, Snow, Water, Bark, WoodSideways, Boards }

    /// <summary>
    /// Builds meshes from simple shapes, with colour stored on the vertices.
    /// Set <see cref="At"/> to place the next shapes, and Bend or Glow to change how they are drawn.
    /// </summary>
    public class MeshKit
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> data = new List<Vector2>();
        readonly List<float> surfaces = new List<float>();
        readonly List<int> triangles = new List<int>();

        public Matrix4x4 At = Matrix4x4.identity;
        /// <summary>How far wind or waves move the next vertices.</summary>
        public float Bend;
        /// <summary>1 ignores lighting, so the shape shows its exact colour.</summary>
        public float Glow;
        /// <summary>Which realistic detail covers the next shapes.</summary>
        public Surface Surface;

        public void Place(Vector3 position, Quaternion rotation, float scale = 1f)
        {
            At = Matrix4x4.TRS(position, rotation, Vector3.one * scale);
        }

        public void Place(Vector3 position)
        {
            Place(position, Quaternion.identity);
        }

        int Add(Vector3 p, Vector3 n, Color c, float bend)
        {
            points.Add(At.MultiplyPoint3x4(p));
            normals.Add(At.MultiplyVector(n).normalized);
            colors.Add(c);
            data.Add(new Vector2(bend, Glow));
            surfaces.Add((float)Surface);
            return points.Count - 1;
        }

        void Link(int a, int b, int c, Vector3 pa, Vector3 pb, Vector3 pc, Vector3 outward)
        {
            triangles.Add(a);
            bool flip = Vector3.Dot(Vector3.Cross(pb - pa, pc - pa), outward) < 0f;
            triangles.Add(flip ? c : b);
            triangles.Add(flip ? b : c);
        }

        /// <summary>One flat triangle facing the side that <paramref name="outward"/> points to.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, outward) < 0f) n = -n;
            int i = Add(a, n, color, Bend);
            Add(b, n, color, Bend);
            Add(c, n, color, Bend);
            Link(i, i + 1, i + 2, a, b, c, outward);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color)
        {
            Quad(a, b, c, d, outward, color, color, color, color, Bend, Bend, Bend, Bend);
        }

        /// <summary>A flat quad with its own colour and bend at each corner.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward,
            Color ca, Color cb, Color cc, Color cd, float ba, float bb, float bc, float bd)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
            n = n.normalized;
            if (Vector3.Dot(n, outward) < 0f) n = -n;
            int i = Add(a, n, ca, ba);
            Add(b, n, cb, bb);
            Add(c, n, cc, bc);
            Add(d, n, cd, bd);
            Link(i, i + 1, i + 2, a, b, c, n);
            Link(i, i + 2, i + 3, a, c, d, n);
        }

        /// <summary>A flat piece seen from both sides, with a hair's breadth between them so its edge line never shows through.</summary>
        public void Thin(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color, Color under)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
            n = n.normalized * (Vector3.Dot(n, outward) < 0f ? -0.022f : 0.022f);
            Quad(a, b, c, d, outward, color);
            Quad(a - n, b - n, c - n, d - n, -n, under);
        }

        /// <summary>One blade of grass: a thin triangle lit from above whose tip bends in the wind.</summary>
        public void Blade(Vector3 root, Vector3 side, Vector3 tip, Color low, Color high, float bend)
        {
            int i = Add(root - side, Vector3.up, low, 0f);
            Add(root + side, Vector3.up, low, 0f);
            Add(tip, Vector3.up, high, bend);
            triangles.Add(i);
            triangles.Add(i + 1);
            triangles.Add(i + 2);
        }

        /// <summary>Loose leaves over a rounded clump. Use it with Look.Plants, which shows both sides.</summary>
        public void Leaves(Vector3 center, Vector3 radius, Color color, Dice dice, int count, float size)
        {
            for (int n = 0; n < count; n++)
            {
                Vector3 out1 = new Vector3(dice.Range(-1f, 1f), dice.Range(-1f, 1f), dice.Range(-1f, 1f)).normalized;
                Vector3 at = center + Vector3.Scale(out1, radius) * dice.Range(0.8f, 1.08f);
                Vector3 along = (new Vector3(dice.Range(-1f, 1f), dice.Range(-1f, 0.5f), dice.Range(-1f, 1f)) + out1 * 0.3f).normalized * size * dice.Range(0.7f, 1.2f);
                Vector3 across = Vector3.Cross(along, out1).normalized * size * 0.36f;
                // Leaves low on the clump sit in its shade.
                Color c = Look.Tone(color, dice.Range(0.78f, 1.16f) * Mathf.Lerp(0.62f, 1.08f, out1.y * 0.5f + 0.5f));
                Quad(at, at + along * 0.5f + across, at + along, at + along * 0.5f - across, out1, c, c, c, c, 0.25f, 0.4f, 0.55f, 0.4f);
            }
        }

        public void Box(Vector3 center, Vector3 size, Color color)
        {
            Vector3 h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = sign * h[axis];
                    u[(axis + 1) % 3] = h[(axis + 1) % 3];
                    v[(axis + 2) % 3] = h[(axis + 2) % 3];
                    Vector3 m = center + n;
                    Quad(m - u - v, m + u - v, m + u + v, m - u + v, n, color);
                }
            }
        }

        /// <summary>A smooth ball or egg. Pick a colour from its angle around and its height.</summary>
        public void Ball(Vector3 center, Vector3 radius, int around, int up, System.Func<float, float, Color> paint)
        {
            int start = points.Count;
            for (int y = 0; y <= up; y++)
            {
                float v = (float)y / up;
                float pitch = (v - 0.5f) * Mathf.PI;
                for (int x = 0; x <= around; x++)
                {
                    float u = (float)x / around;
                    float yaw = u * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Sin(yaw) * Mathf.Cos(pitch));
                    Vector3 n = new Vector3(d.x / radius.x, d.y / radius.y, d.z / radius.z).normalized;
                    Add(center + Vector3.Scale(d, radius), n, paint(u, v), Bend);
                }
            }
            for (int y = 0; y < up; y++)
            {
                for (int x = 0; x < around; x++)
                {
                    int a = start + y * (around + 1) + x;
                    int b = a + around + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
            }
        }

        public void Ball(Vector3 center, float radius, Color color, int detail = 12)
        {
            Ball(center, Vector3.one * radius, detail, detail / 2 + 1, (u, v) => color);
        }

        /// <summary>A tube or cone between two points. Smooth around, with flat ends.</summary>
        public void Tube(Vector3 from, Vector3 to, float fromRadius, float toRadius, int sides, Color fromColor, Color toColor)
        {
            Vector3 along = (to - from).normalized;
            Vector3 u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(along, u);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0);
                Vector3 d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                Vector3 a = from + d0 * fromRadius, b = from + d1 * fromRadius;
                Vector3 c = to + d1 * toRadius, d = to + d0 * toRadius;
                int k = Add(a, d0, fromColor, Bend);
                Add(b, d1, fromColor, Bend);
                Add(c, d1, toColor, Bend);
                Add(d, d0, toColor, Bend);
                if (fromRadius > 0f) Link(k, k + 1, k + 2, a, b, c, d0 + d1);
                if (toRadius > 0f) Link(k, k + 2, k + 3, a, c, d, d0 + d1);
                if (fromRadius > 0f) Triangle(from, a, b, -along, fromColor);
                if (toRadius > 0f) Triangle(to, d, c, along, toColor);
            }
        }

        public void Tube(Vector3 from, Vector3 to, float radius, Color color, int sides = 8)
        {
            Tube(from, to, radius, radius, sides, color, color);
        }

        /// <summary>
        /// Little cubes, skipping hidden faces. <paramref name="colorAt"/> returns alpha 0 for empty space.
        /// </summary>
        public void Voxels(Vector3Int min, Vector3Int max, float size, Vector3 origin, System.Func<int, int, int, Color> colorAt)
        {
            Vector3Int span = max - min + Vector3Int.one * 3;
            var filled = new Color[span.x, span.y, span.z];
            for (int x = min.x; x <= max.x; x++)
                for (int y = min.y; y <= max.y; y++)
                    for (int z = min.z; z <= max.z; z++)
                        filled[x - min.x + 1, y - min.y + 1, z - min.z + 1] = colorAt(x, y, z);

            for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
            for (int z = min.z; z <= max.z; z++)
            {
                int i = x - min.x + 1, j = y - min.y + 1, k = z - min.z + 1;
                Color c = filled[i, j, k];
                if (c.a <= 0f) continue;
                Vector3 m = (new Vector3(x, y, z) - origin) * size;
                for (int axis = 0; axis < 3; axis++)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        int ni = i + (axis == 0 ? sign : 0), nj = j + (axis == 1 ? sign : 0), nk = k + (axis == 2 ? sign : 0);
                        if (filled[ni, nj, nk].a > 0f) continue;
                        Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                        n[axis] = sign * size * 0.5f;
                        u[(axis + 1) % 3] = size * 0.5f;
                        v[(axis + 2) % 3] = size * 0.5f;
                        Quad(m + n - u - v, m + n + u - v, m + n + u + v, m + n - u + v, n, c);
                    }
                }
            }
        }

        /// <summary>
        /// A sculpted sheet with smooth shading. Give points in rows and say which way is out.
        /// </summary>
        public void Sheet(Vector3[,] p, Color[,] c, Vector3 outward)
        {
            int w = p.GetLength(0), h = p.GetLength(1), start = points.Count;
            float side = 0f;
            for (int i = 0; i < w; i++)
            {
                for (int k = 0; k < h; k++)
                {
                    Vector3 across = p[Mathf.Min(i + 1, w - 1), k] - p[Mathf.Max(i - 1, 0), k];
                    Vector3 along = p[i, Mathf.Min(k + 1, h - 1)] - p[i, Mathf.Max(k - 1, 0)];
                    // Where a row is pinched to a point, the next row says which way it faces.
                    if (across.sqrMagnitude < 1e-9f)
                    {
                        int next = k == 0 ? 1 : k - 1;
                        across = p[Mathf.Min(i + 1, w - 1), next] - p[Mathf.Max(i - 1, 0), next];
                    }
                    Vector3 n = Vector3.Cross(along, across).normalized;
                    if (n.sqrMagnitude < 0.5f) n = outward * (side == 0f ? 1f : side);
                    // The first corner can be pinched to a point, which says nothing about which way is out.
                    float facing = Vector3.Dot(n, outward);
                    if (side == 0f && Mathf.Abs(facing) > 0.0001f) side = facing < 0f ? -1f : 1f;
                    Add(p[i, k], n * side, c[i, k], Bend);
                }
            }
            for (int i = 0; i < w - 1; i++)
            {
                for (int k = 0; k < h - 1; k++)
                {
                    int a = start + i * h + k, b = a + h;
                    if (side > 0f)
                    {
                        triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                        triangles.Add(b); triangles.Add(a + 1); triangles.Add(b + 1);
                    }
                    else
                    {
                        triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                        triangles.Add(b); triangles.Add(b + 1); triangles.Add(a + 1);
                    }
                }
            }
        }

        /// <summary>A sheet whose normals are already known, so neighbouring pieces of land meet without a seam.</summary>
        public void Sheet(Vector3[,] p, Vector3[,] n, Color[,] c)
        {
            int w = p.GetLength(0), h = p.GetLength(1), start = points.Count;
            for (int i = 0; i < w; i++)
                for (int k = 0; k < h; k++) Add(p[i, k], n[i, k], c[i, k], Bend);
            for (int i = 0; i < w - 1; i++)
            {
                for (int k = 0; k < h - 1; k++)
                {
                    int a = start + i * h + k, b = a + h;
                    Link(a, a + 1, b, p[i, k], p[i, k + 1], p[i + 1, k], n[i, k] + n[i + 1, k]);
                    Link(b, a + 1, b + 1, p[i + 1, k], p[i, k + 1], p[i + 1, k + 1], n[i + 1, k] + n[i, k + 1]);
                }
            }
        }

        public bool Empty { get { return triangles.Count == 0; } }

        /// <summary>A stone that looks chiselled: a ball with random flat cuts.</summary>
        public void Rock(Vector3 center, Vector3 radius, Color color, Dice dice, int detail = 12)
        {
            var cuts = new Vector4[11];
            for (int i = 0; i < cuts.Length; i++)
            {
                Vector3 d = new Vector3(dice.Range(-1f, 1f), dice.Range(-1f, 1f), dice.Range(-1f, 1f)).normalized;
                cuts[i] = new Vector4(d.x, d.y, d.z, dice.Range(0.6f, 0.88f));
            }
            int rows = detail / 2 + 1;
            var p = new Vector3[detail + 1, rows + 1];
            for (int x = 0; x <= detail; x++)
            {
                for (int y = 0; y <= rows; y++)
                {
                    float a = (x % detail) * Mathf.PI * 2f / detail, b = ((float)y / rows - 0.5f) * Mathf.PI;
                    Vector3 v = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    foreach (Vector4 cut in cuts)
                    {
                        Vector3 n = new Vector3(cut.x, cut.y, cut.z);
                        v -= n * Mathf.Max(0f, Vector3.Dot(v, n) - cut.w);
                    }
                    p[x, y] = v;
                }
            }
            for (int x = 0; x < detail; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    Vector3 a = p[x, y], b = p[x + 1, y], c = p[x + 1, y + 1], d = p[x, y + 1], outward = a + b + c + d;
                    a = center + Vector3.Scale(a, radius); b = center + Vector3.Scale(b, radius);
                    c = center + Vector3.Scale(c, radius); d = center + Vector3.Scale(d, radius);
                    if (y > 0) Triangle(a, b, c, outward, color);
                    if (y < rows - 1) Triangle(a, c, d, outward, color);
                }
            }
        }

        /// <summary>
        /// Outlines need one shared direction wherever corners meet, or the line would split at hard edges.
        /// </summary>
        List<Vector4> Shapes()
        {
            var sums = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < points.Count; i++)
            {
                Vector3Int key = Key(points[i]);
                Vector3 sum;
                sums.TryGetValue(key, out sum);
                sums[key] = sum + normals[i];
            }
            var shapes = new List<Vector4>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 n = sums[Key(points[i])].normalized;
                shapes.Add(new Vector4(n.x, n.y, n.z, surfaces[i]));
            }
            return shapes;
        }

        static Vector3Int Key(Vector3 p)
        {
            return new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, data);
            mesh.SetUVs(1, Shapes());
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Builds the mesh and puts it in the scene.</summary>
        public Transform Spawn(string name, Transform parent, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }
    }
}
