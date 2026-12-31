using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>A MeshKit with shapes for furniture: blocks with worn edges, panels, cushions and soft light.</summary>
    public class Carpentry : MeshKit
    {
        /// <summary>A box with its edges planed off, so they catch the light.</summary>
        public void Block(Vector3 center, Vector3 size, Color color, float bevel = 0.03f)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, 0.45f * Mathf.Min(size.x, Mathf.Min(size.y, size.z)));
            Color worn = Look.Tone(color, 1.12f);
            for (int axis = 0; axis < 3; axis++)
            {
                int i = (axis + 1) % 3, j = (axis + 2) % 3;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = s * h[axis];
                    u[i] = h[i] - b;
                    v[j] = h[j] - b;
                    Vector3 m = center + n;
                    Quad(m - u - v, m + u - v, m + u + v, m - u + v, n, color);
                    // The slanted strip between this face and the next one round.
                    for (int t = -1; t <= 1; t += 2)
                    {
                        Vector3 along = Vector3.zero, a = Vector3.zero, c = Vector3.zero;
                        along[j] = h[j] - b;
                        a[axis] = s * h[axis];
                        a[i] = t * (h[i] - b);
                        c[axis] = s * (h[axis] - b);
                        c[i] = t * h[i];
                        Quad(center + a - along, center + a + along, center + c + along, center + c - along, a + c, worn);
                    }
                }
            }
            for (int k = 0; k < 8; k++)
            {
                var d = new Vector3((k & 1) * 2 - 1, (k >> 1 & 1) * 2 - 1, (k >> 2) * 2 - 1);
                Triangle(center + new Vector3(d.x * h.x, d.y * (h.y - b), d.z * (h.z - b)), center + new Vector3(d.x * (h.x - b), d.y * h.y, d.z * (h.z - b)),
                    center + new Vector3(d.x * (h.x - b), d.y * (h.y - b), d.z * h.z), d, worn);
            }
        }

        /// <summary>A block given by its sides instead of its middle.</summary>
        public void Slab(float left, float right, float low, float high, float front, float back, Color color, float bevel = 0.03f)
        {
            Block(new Vector3((left + right) / 2f, (low + high) / 2f, (front + back) / 2f), new Vector3(right - left, high - low, back - front), color, bevel);
        }

        /// <summary>A flat picture on a wall that faces the camera, one letter per square.</summary>
        public void Picture(Vector3 center, float size, string[] rows, System.Func<char, Color> paint)
        {
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] == '.') continue;
                    float l = center.x + (x - rows[y].Length / 2f) * size, b = center.y + (rows.Length / 2f - y - 1f) * size;
                    Quad(new Vector3(l, b, center.z), new Vector3(l + size, b, center.z), new Vector3(l + size, b + size, center.z), new Vector3(l, b + size, center.z), Vector3.back, paint(rows[y][x]));
                }
            }
        }

        /// <summary>Four legs under something.</summary>
        public void Legs(Vector3 center, float wide, float deep, float high, float thick, Color color)
        {
            for (int k = 0; k < 4; k++)
            {
                Vector3 at = center + new Vector3(((k & 1) - 0.5f) * wide, 0f, ((k >> 1) - 0.5f) * deep);
                Tube(at, at + Vector3.up * high, thick * 0.7f, thick, 8, Look.Tone(color, 0.85f), color);
            }
        }

        /// <summary>A soft pool of colour facing the camera. Use it with Glass.</summary>
        public void Halo(Vector3 center, float wide, float high, Color color, float strength)
        {
            Color full = new Color(color.r, color.g, color.b, strength), half = new Color(color.r, color.g, color.b, strength * 0.42f), none = new Color(color.r, color.g, color.b, 0f);
            const int sides = 32;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0) * wide, Mathf.Sin(a0) * high, 0f), d1 = new Vector3(Mathf.Cos(a1) * wide, Mathf.Sin(a1) * high, 0f);
                Quad(center, center, center + d1 * 0.4f, center + d0 * 0.4f, Vector3.back, full, full, half, half, 0f, 0f, 0f, 0f);
                Quad(center + d0 * 0.4f, center + d1 * 0.4f, center + d1, center + d0, Vector3.back, half, half, none, none, 0f, 0f, 0f, 0f);
            }
        }

        /// <summary>Shade that is dark along one edge and fades toward the other. Use it with Glass.</summary>
        public void Shade(Vector3 a, Vector3 b, Vector3 toward, Vector3 outward, float strength)
        {
            Color dark = Look.Hex(0x170C1C, strength), clear = Look.Hex(0x170C1C, 0f);
            Quad(a, b, b + toward, a + toward, outward, dark, dark, clear, clear, 0f, 0f, 0f, 0f);
        }
    }
}
