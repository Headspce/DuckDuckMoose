using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Scenery that several levels share, all light enough for a phone.</summary>
    public static class Props
    {
        static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        /// <summary>A ribbed peak, or a flat-topped mesa when <paramref name="cut"/> is below 1.</summary>
        public static void Crag(MeshKit kit, Vector3 foot, float radius, float height, int seed, Color groove, Color rib, float cut = 1f, float snowLine = 1000f, int around = 24, int up = 9, float straight = 0f)
        {
            int cap = cut < 1f ? 2 : 0;
            var p = new Vector3[around + 1, up + cap + 1];
            var c = new Color[around + 1, up + cap + 1];
            Color snow = Look.Hex(0xF4F7FF);
            Vector3 shift = new Vector3(seed * 7.3f, seed * 3.1f, seed * 5.7f);
            for (int i = 0; i <= around; i++)
            {
                float a = (i % around) * Mathf.PI * 2f / around + Mathf.PI / 2f;
                Vector3 d = Dir(a);
                for (int k = 0; k <= up + cap; k++)
                {
                    float t = cut * Mathf.Min(1f, (float)k / up);
                    float rough = Sculpt.Fbm(shift + new Vector3(d.x * 1.9f, t * 2.2f, d.z * 1.9f), 3), ribs = 1f - Mathf.Abs(Mathf.Sin(a * 3.5f + seed + rough * 2f));
                    float taper = Mathf.Lerp(Mathf.Pow(1f - t, 0.9f), 1f - 0.25f * t, straight);
                    float r = radius * (taper * (0.78f + 0.24f * ribs + 0.5f * rough) + 0.01f);
                    float y = height * t;
                    if (k > up) r *= 1f - (float)(k - up) / cap;
                    p[i, k] = foot + d * r + Vector3.up * y;
                    float white = Mathf.Clamp01((y + foot.y - snowLine + rough * height * 0.35f) * 6f / Mathf.Max(1f, height));
                    c[i, k] = Color.Lerp(Color.Lerp(groove, rib, Mathf.Clamp01(ribs * 0.8f + rough * 0.9f + (k > up ? 0.4f : 0.1f))), snow, white);
                }
            }
            kit.Surface = Surface.Rock;
            kit.Sheet(p, c, Vector3.forward);
            kit.Surface = Surface.Plain;
        }

        /// <summary>A shelf of rock: flat on top, rough everywhere else, and hanging in the air if you like.</summary>
        public static void Ledge(MeshKit kit, float left, float right, float front, float back, float top, float bottom, Color stone, Color lid, int seed, Surface cover = Surface.Rock, float step = 1.1f, bool under = false)
        {
            // Its outline wanders a little, so nothing looks sawn.
            Func<Vector3, Vector3> wander = q => new Vector3(Sculpt.Noise(q * 0.55f + new Vector3(seed, 3f, 1f)), 0f, Sculpt.Noise(q * 0.55f + new Vector3(2f, seed, 7f))) * 0.28f;
            bool hangs = bottom > -50f && under;
            Vector3 shift = new Vector3(seed * 3.7f, seed * 1.9f, seed * 5.3f);
            Vector3[] corners = { new Vector3(left, 0f, front), new Vector3(right, 0f, front), new Vector3(right, 0f, back), new Vector3(left, 0f, back) };
            Vector3[] outward = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            Vector3 middle = new Vector3((left + right) / 2f, 0f, (front + back) / 2f);
            kit.Surface = Surface.Rock;
            for (int side = 0; side < 4; side++)
            {
                if (side == 2) continue; // nobody sees the back
                Vector3 a = corners[side], b = corners[(side + 1) % 4];
                int across = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(a, b) / step)), down = Mathf.Clamp(Mathf.RoundToInt((top - bottom) / step), 2, 24);
                var p = new Vector3[across + 1, down + 1];
                var c = new Color[across + 1, down + 1];
                for (int i = 0; i <= across; i++)
                    for (int k = 0; k <= down; k++)
                    {
                        float t = (float)k / down;
                        Vector3 flat = Vector3.Lerp(a, b, (float)i / across) + Vector3.up * Mathf.Lerp(top, bottom, t);
                        float rough = Sculpt.Ridge(flat * 0.33f + shift, 3);
                        float corner = Mathf.Clamp01(Mathf.Min(i, across - i) * 0.6f);
                        // Undercut toward the bottom when it hangs free.
                        Vector3 inward = (middle - new Vector3(flat.x, 0f, flat.z)) * (hangs ? 0.3f * t * t : -0.05f * t);
                        p[i, k] = flat + wander(new Vector3(flat.x, 0f, flat.z)) + inward + outward[side] * ((rough - 0.35f) * 0.8f * corner * Mathf.Clamp01(t * 6f));
                        c[i, k] = Look.Tone(stone, 0.7f + 0.55f * rough - 0.12f * t);
                    }
                kit.Sheet(p, c, outward[side]);
            }
            kit.Surface = cover;
            int wide = Mathf.Max(2, Mathf.RoundToInt((right - left) / step)), deep = Mathf.Max(2, Mathf.RoundToInt((back - front) / step));
            var q = new Vector3[wide + 1, deep + 1];
            var e = new Color[wide + 1, deep + 1];
            for (int i = 0; i <= wide; i++)
                for (int k = 0; k <= deep; k++)
                {
                    q[i, k] = new Vector3(Mathf.Lerp(left, right, (float)i / wide), top, Mathf.Lerp(front, back, (float)k / deep));
                    q[i, k] += wander(new Vector3(q[i, k].x, 0f, q[i, k].z));
                    e[i, k] = Look.Tone(lid, 0.95f + 0.2f * Sculpt.Fbm(q[i, k] * 0.5f + shift, 2));
                }
            kit.Sheet(q, e, Vector3.up);
            kit.Surface = Surface.Plain;
        }

        public static void Boulder(Scenery land, Vector3 at, float size, Color color)
        {
            MeshKit kit = land.Near(at.x);
            kit.Surface = Surface.Rock;
            kit.Rock(at + Vector3.up * size * 0.25f, new Vector3(size * 1.3f, size, size * 1.05f), color, land.Dice, 12);
            land.Shade(at, size * 1.7f);
        }

        /// <summary>Loose stones over a stretch of ground.</summary>
        public static void Pebbles(Scenery land, Func<float, float, float> ground, float left, float right, float front, float back, int count, float size, params Color[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                float x = land.Dice.Range(left, right), z = land.Dice.Range(front, back), r = land.Dice.Range(0.35f, 1f) * size;
                if (!land.Free(x, z)) continue;
                MeshKit kit = land.Near(x);
                kit.Surface = Surface.Rock;
                kit.Rock(new Vector3(x, ground(x, z) + r * 0.15f, z), new Vector3(r * 1.4f, r * 0.8f, r * 1.1f), land.Dice.Pick(colors), land.Dice, 7);
            }
        }

        /// <summary>Blades of grass in tufts.</summary>
        public static void Grass(Scenery land, Func<float, float, float> ground, float left, float right, float front, float back, int tufts, int blades, float tall, Color low, Color high)
        {
            Dice dice = land.Dice;
            for (int i = 0; i < tufts; i++)
            {
                float x = dice.Range(left, right), z = dice.Range(front, back);
                if (!land.Free(x, z, -0.6f)) continue;
                MeshKit kit = land.Leaves(x);
                for (int b = 0; b < blades; b++)
                {
                    float px = x + dice.Range(-0.35f, 0.35f), pz = z + dice.Range(-0.3f, 0.3f), high1 = tall * dice.Range(0.5f, 1.15f);
                    Vector3 foot = new Vector3(px, ground(px, pz) - 0.03f, pz);
                    kit.Blade(foot, new Vector3(0.035f + 0.02f * tall, 0f, 0.01f), foot + new Vector3(dice.Range(-0.3f, 0.3f) * high1, high1, dice.Range(-0.15f, 0.15f) * high1), low, Look.Tone(high, dice.Range(0.85f, 1.12f)), high1);
                }
            }
        }

        public static void Pine(MeshKit kit, Vector3 at, float tall, float snow, int seed, int sides = 9)
        {
            kit.Surface = Surface.Bark;
            kit.Tube(at + Vector3.down * 0.2f, at + Vector3.up * tall * 0.3f, tall * 0.035f, tall * 0.03f, 6, Look.Hex(0x4E3B2C), Look.Hex(0x6A513C));
            kit.Surface = Surface.Bark;
            Color low = Look.Hex(0x1F4A38), high = Look.Hex(0x3D7A55), white = Look.Hex(0xEEF4FB);
            const int tiers = 5;
            for (int t = 0; t < tiers; t++)
            {
                float y0 = tall * (0.16f + 0.165f * t), y1 = y0 + tall * 0.27f, r = tall * 0.21f * (1f - t * 0.17f);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i + t * 0.5f + seed) * Mathf.PI * 2f / sides, a1 = a0 + Mathf.PI * 2f / sides, am = (a0 + a1) / 2f;
                    Vector3 top = at + Vector3.up * y1, p0 = at + Dir(a0) * r + Vector3.up * y0, p1 = at + Dir(a1) * r + Vector3.up * y0, tip = at + Dir(am) * r * 0.72f + Vector3.up * (y0 + tall * 0.05f);
                    Color c = Color.Lerp(low, high, (i * 7 + seed) % 5 / 5f);
                    Color lit = Color.Lerp(c, white, snow * ((i + t) % 3 == 0 ? 0.95f : 0.45f));
                    kit.Triangle(top, p0, tip, Dir(a0) + Vector3.up * 0.5f, lit);
                    kit.Triangle(top, tip, p1, Dir(a1) + Vector3.up * 0.5f, c);
                }
            }
            kit.Surface = Surface.Plain;
        }

        /// <summary>A white-barked birch or a round-headed tree, with loose leaves.</summary>
        public static void Tree(MeshKit kit, MeshKit leaves, Vector3 at, float tall, Color leaf, bool birch, Dice dice, int count = 90)
        {
            Color bark = birch ? Look.Hex(0xEDE9E0) : Look.Hex(0x7A5B42), dark = birch ? Look.Hex(0x4A4540) : Look.Hex(0x5E4532);
            Vector3 last = at + Vector3.down * 0.2f, lean = new Vector3(dice.Range(-0.12f, 0.12f), 0f, dice.Range(-0.05f, 0.05f)) * tall;
            kit.Surface = Surface.Bark;
            for (int i = 1; i <= 4; i++)
            {
                float t = i / 4f;
                Vector3 next = at + lean * t * t + Vector3.up * tall * 0.75f * t;
                float r = tall * 0.032f * (1.3f - t * 0.8f);
                kit.Tube(last, next, r * 1.15f, r, 7, bark, Look.Tone(bark, 1.05f));
                if (birch) kit.Tube(Vector3.Lerp(last, next, 0.45f), Vector3.Lerp(last, next, 0.53f), r * 1.13f, r * 1.12f, 7, dark, dark);
                last = next;
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + tall;
                Vector3 from = at + lean * 0.3f + Vector3.up * tall * (0.42f + 0.1f * i);
                kit.Tube(from, from + Dir(a) * tall * 0.17f + Vector3.up * tall * 0.17f, tall * 0.014f, tall * 0.006f, 5, bark, bark);
            }
            kit.Surface = Surface.Plain;
            leaves.Surface = Surface.Plain;
            Vector3 head = at + lean * 0.9f + Vector3.up * tall * 0.78f;
            leaves.Ball(head, new Vector3(0.2f, 0.19f, 0.18f) * tall, 9, 6, (u, v) => Look.Tone(leaf, 0.6f + 0.42f * v));
            leaves.Glow = 0.3f;
            leaves.Leaves(head, new Vector3(0.25f, 0.23f, 0.22f) * tall, Look.Tone(leaf, 1.12f), dice, count, tall * 0.105f);
            leaves.Glow = 0f;
        }

        /// <summary>A run of post and rail fence.</summary>
        public static void Fence(Scenery land, Func<float, float, float> ground, float left, float right, float z, Color wood, float tall = 1f)
        {
            float gap = 2.2f;
            for (float x = left; x < right - 0.1f; x += gap)
            {
                MeshKit kit = land.Near(x);
                kit.Surface = Surface.Wood;
                Vector3 a = new Vector3(x, ground(x, z), z), b = new Vector3(Mathf.Min(x + gap, right), ground(Mathf.Min(x + gap, right), z), z);
                kit.Tube(a + Vector3.down * 0.2f, a + Vector3.up * (tall + land.Dice.Range(0f, 0.15f)), 0.08f, 0.07f, 6, wood, Look.Tone(wood, 1.1f));
                for (int r = 0; r < 2; r++)
                    kit.Tube(a + Vector3.up * tall * (0.42f + 0.38f * r + land.Dice.Range(-0.05f, 0.05f)), b + Vector3.up * tall * (0.42f + 0.38f * r + land.Dice.Range(-0.05f, 0.05f)), 0.045f, Look.Tone(wood, 0.95f + 0.1f * r), 5);
            }
        }

        public static MeshKit HayBale(float radius, float wide)
        {
            var kit = new MeshKit { Surface = Surface.Wood };
            Color straw = Look.Hex(0xD9B65C), dark = Look.Hex(0xA8843A);
            kit.Tube(new Vector3(0f, 0f, -wide / 2f), new Vector3(0f, 0f, wide / 2f), radius, radius, 20, straw, straw);
            for (int s = -1; s <= 1; s += 2)
                for (int r = 1; r <= 3; r++) kit.Tube(new Vector3(0f, 0f, s * (wide / 2f)), new Vector3(0f, 0f, s * (wide / 2f + 0.012f * (4 - r))), radius * r / 3.6f, radius * r / 3.7f, 16, r % 2 == 0 ? straw : dark, r % 2 == 0 ? straw : dark);
            for (int i = 0; i < 3; i++) kit.Tube(new Vector3(0f, 0f, (i - 1) * wide * 0.3f - 0.03f), new Vector3(0f, 0f, (i - 1) * wide * 0.3f + 0.03f), radius * 1.012f, radius * 1.012f, 20, dark, dark);
            return kit;
        }

        /// <summary>A red barn with a gambrel roof, seen from the front.</summary>
        public static void Barn(MeshKit kit, Vector3 at, float wide, float deep, float wall, float peak)
        {
            Color red = Look.Hex(0xA93A2C), white = Look.Hex(0xF1ECDF), roof = Look.Hex(0x59606A);
            kit.Surface = Surface.Boards;
            kit.Box(at + new Vector3(0f, wall / 2f, 0f), new Vector3(wide, wall, deep), red);
            float mid = wall + (peak - wall) * 0.62f, inner = wide * 0.27f, half = wide / 2f;
            Vector3[] line = { new Vector3(-half - 0.3f, wall - 0.12f, 0f), new Vector3(-inner, mid, 0f), new Vector3(0f, peak, 0f), new Vector3(inner, mid, 0f), new Vector3(half + 0.3f, wall - 0.12f, 0f) };
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 z = new Vector3(0f, 0f, s * deep / 2f);
                Vector3 l = at + z + new Vector3(-half, wall, 0f), r = at + z + new Vector3(half, wall, 0f), lm = at + z + new Vector3(-inner, mid, 0f), rm = at + z + new Vector3(inner, mid, 0f), top = at + z + new Vector3(0f, peak, 0f);
                kit.Quad(l, r, rm, lm, Vector3.forward * s, red);
                kit.Triangle(lm, rm, top, Vector3.forward * s, red);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = at + line[i], b = at + line[i + 1], f = new Vector3(0f, 0f, deep / 2f + 0.4f), n = Vector3.Cross(b - a, Vector3.forward);
                if (n.y < 0f) n = -n;
                kit.Quad(a - f, b - f, b + f, a + f, n, roof);
                kit.Quad(a - f, b - f, b + f, a + f, -n, Look.Tone(roof, 0.5f));
            }
            kit.Surface = Surface.Plain;
            float face = -deep / 2f - 0.03f;
            // The big doors, with their white crosses, and the hay door above.
            kit.Box(at + new Vector3(0f, wall * 0.42f, face), new Vector3(wide * 0.46f, wall * 0.84f, 0.06f), Look.Tone(red, 0.82f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * wide * 0.115f, w = wide * 0.1f, h = wall * 0.4f;
                Vector3 m = at + new Vector3(x, wall * 0.42f, face - 0.06f);
                kit.Tube(m + new Vector3(-w, -h, 0f), m + new Vector3(w, h, 0f), 0.05f, white, 4);
                kit.Tube(m + new Vector3(w, -h, 0f), m + new Vector3(-w, h, 0f), 0.05f, white, 4);
                kit.Box(m, new Vector3(0.09f, h * 2f, 0.05f), white);
            }
            kit.Box(at + new Vector3(0f, wall * 0.86f, face - 0.04f), new Vector3(wide * 0.5f, 0.12f, 0.06f), white);
            kit.Box(at + new Vector3(0f, mid * 0.98f, face), new Vector3(wide * 0.14f, wide * 0.14f, 0.08f), white);
            kit.Box(at + new Vector3(0f, mid * 0.98f, face - 0.03f), new Vector3(wide * 0.1f, wide * 0.1f, 0.08f), Look.Hex(0x3A2A26));
        }

        public static void Silo(MeshKit kit, Vector3 at, float radius, float tall)
        {
            Color c = Look.Hex(0xC9CED2);
            const int rings = 6;
            for (int i = 0; i < rings; i++) kit.Tube(at + Vector3.up * tall * i / rings, at + Vector3.up * tall * (i + 1) / rings, radius, radius, 14, Look.Tone(c, i % 2 == 0 ? 0.9f : 1f), Look.Tone(c, i % 2 == 0 ? 0.95f : 1.04f));
            kit.Ball(at + Vector3.up * tall, new Vector3(radius, radius * 0.7f, radius), 14, 7, (u, v) => Mathf.FloorToInt(u * 14f) % 2 == 0 ? Look.Hex(0xAEB6BC) : Look.Hex(0xE2E6E8));
        }

        public static void Pole(MeshKit kit, Vector3 at, float tall, float lean)
        {
            Color wood = Look.Hex(0x6E4C34);
            kit.Surface = Surface.Wood;
            Vector3 top = at + new Vector3(lean, tall, 0f);
            kit.Tube(at + Vector3.down * 0.3f, top, 0.13f, 0.1f, 7, wood, Look.Tone(wood, 1.15f));
            kit.Box(top + Vector3.down * 0.5f, new Vector3(0.14f, 0.14f, 1.9f), wood);
            kit.Surface = Surface.Plain;
            for (int i = -1; i <= 1; i++) kit.Tube(top + new Vector3(0f, -0.42f, i * 0.8f), top + new Vector3(0f, -0.2f, i * 0.8f), 0.05f, 0.035f, 6, Look.Hex(0x5CB59A), Look.Hex(0x8FE0C6));
        }

        /// <summary>Wires that sag between two poles.</summary>
        public static void Wires(MeshKit kit, Vector3 from, Vector3 to)
        {
            for (int w = -1; w <= 1; w++)
            {
                Vector3 last = from + new Vector3(0f, -0.2f, w * 0.8f);
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f;
                    Vector3 p = Vector3.Lerp(from, to, t) + new Vector3(0f, -0.2f - 1.1f * Mathf.Sin(t * Mathf.PI), w * 0.8f);
                    kit.Tube(last, p, 0.02f, Look.Hex(0x3C3230), 3);
                    last = p;
                }
            }
        }

        /// <summary>A bank of cloud solid enough for a duck, flat enough on top to land on.</summary>
        public static MeshKit Cloud(float wide, float deep, Dice dice, Color top, Color under)
        {
            var kit = new MeshKit { Glow = 0.24f };
            int puffs = Mathf.Clamp(Mathf.RoundToInt(wide * deep * 1.1f), 7, 20);
            for (int i = 0; i < puffs; i++)
            {
                float a = i * 2.39996f, r = Mathf.Sqrt((i + 0.3f) / puffs), size = Mathf.Lerp(0.95f, 0.55f, r) * dice.Range(0.85f, 1.15f) * Mathf.Min(1.25f, (wide + deep) * 0.25f);
                var at = new Vector3(Mathf.Cos(a) * r * wide * 0.82f, -size * 0.72f, Mathf.Sin(a) * r * deep * 0.82f);
                float seed = i * 3.7f;
                kit.Ball(at, new Vector3(size * 1.35f, size * 0.8f, size * 1.2f), 11, 7, (u, v) => Look.Tone(Color.Lerp(under, top, Mathf.Clamp01(v * 1.5f - 0.2f)), 1f + 0.05f * Sculpt.Noise(new Vector3(u * 9f + seed, v * 6f, 1f))));
            }
            return kit;
        }

        /// <summary>Soft photo cloud laid around something, so that hard edges disappear into it.</summary>
        public static Material Mist(Transform parent, string name, Dice dice, Color tint, Color shade, float solid, params Vector4[] pieces)
        {
            return global::DuckDuckMoose.World.Mist(parent, name, new List<Vector4>(pieces), dice, tint, shade, solid);
        }
    
        /// <summary>
        /// A sheet of sea that can rise and fall by moving it. The ground hides whatever lies below it.
        /// </summary>
        /// <param name="ground">How high the seabed is, which sets the colour.</param>
        /// <param name="calm">Where the breakers begin, measured from the front.</param>
        public static Transform SeaSheet(Transform parent, Material skin, Func<float, float, float> ground, float left, float right, float front, float calm, float still = 0f)
        {
            var kit = new MeshKit();
            Func<float, float, Color> paint = (x, z) =>
            {
                float open = Mathf.Clamp01((z - calm) / 5f), deep = Mathf.Clamp01((-0.4f - ground(x, z)) / 5f);
                deep = Mathf.Lerp(0.08f + deep * 0.75f, 0.8f, Mathf.Clamp01((z - calm - 8f) / 22f));
                return new Color(open, deep, still, Mathf.Lerp(0.42f + 0.25f * still, 0.94f, Mathf.Clamp01(deep * 1.7f - 0.1f)));
            };
            float z = front, size = 1f;
            while (z < 110f)
            {
                float next = z + size, spread = Mathf.Max(0f, z - calm) * 0.55f, wide = Mathf.Max(1.5f, size * 1.2f);
                for (float x = left - spread; x < right + spread; x += wide)
                    kit.Quad(new Vector3(x, 0f, z), new Vector3(x + wide, 0f, z), new Vector3(x + wide, 0f, next), new Vector3(x, 0f, next), Vector3.up,
                        paint(x, z), paint(x + wide, z), paint(x + wide, next), paint(x, next), z - calm, z - calm, next - calm, next - calm);
                z = next;
                if (z > calm + 8f) size *= 1.16f;
            }
            Color under = new Color(0f, 0f, 0f, 0.5f);
            for (float x = left; x < right; x += 3f)
            {
                Color a = paint(x, front), b = paint(x + 3f, front);
                a.a = b.a = 0.4f;
                a.r = b.r = 0f;
                kit.Quad(new Vector3(x, -6f, front), new Vector3(x + 3f, -6f, front), new Vector3(x + 3f, 0f, front), new Vector3(x, 0f, front), Vector3.back, under, under, b, a, 0f, 0f, 0f, 0f);
            }
            return kit.Spawn("Sea", parent, skin);
        }

        /// <summary>A striped lighthouse. Its lamp sits at the top, <paramref name="tall"/> above its foot.</summary>
        public static void Lighthouse(MeshKit kit, Vector3 at, float tall, float radius)
        {
            Color red = Look.Hex(0xD0402F), white = Look.Hex(0xF6F0E2), iron = Look.Hex(0x343A44);
            const int bands = 6;
            for (int i = 0; i < bands; i++)
            {
                float a = (float)i / bands, b = (i + 1f) / bands;
                kit.Tube(at + Vector3.up * tall * 0.84f * a, at + Vector3.up * tall * 0.84f * b, Mathf.Lerp(radius, radius * 0.62f, a), Mathf.Lerp(radius, radius * 0.62f, b), 18, i % 2 == 0 ? white : red, i % 2 == 0 ? white : red);
            }
            float top = tall * 0.84f;
            kit.Tube(at + Vector3.up * top, at + Vector3.up * (top + tall * 0.02f), radius * 0.95f, radius * 0.95f, 18, iron, iron);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f;
                Vector3 p = at + Dir(a) * radius * 0.88f + Vector3.up * top;
                kit.Tube(p, p + Vector3.up * tall * 0.055f, 0.03f, iron, 4);
            }
            kit.Glow = 1f;
            kit.Tube(at + Vector3.up * (top + tall * 0.02f), at + Vector3.up * (top + tall * 0.11f), radius * 0.45f, radius * 0.45f, 12, Look.Hex(0xFFE69A), Look.Hex(0xFFF6D0));
            kit.Glow = 0f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 p = at + Dir(a) * radius * 0.47f + Vector3.up * top;
                kit.Tube(p, p + Vector3.up * tall * 0.115f, 0.045f, iron, 4);
            }
            kit.Tube(at + Vector3.up * (top + tall * 0.11f), at + Vector3.up * (top + tall * 0.17f), radius * 0.62f, 0.05f, 14, red, Look.Tone(red, 1.2f));
            for (int i = 0; i < 3; i++) kit.Box(at + new Vector3(0f, tall * (0.2f + 0.22f * i), -radius * (0.95f - 0.09f * i)), new Vector3(0.4f, 0.65f, 0.3f), iron);
        }

        /// <summary>Long ribbons of seaweed that sway together.</summary>
        public static void Seaweed(MeshKit kit, Vector3 at, float tall, int blades, Dice dice, Color low, Color high)
        {
            for (int i = 0; i < blades; i++)
            {
                Vector3 foot = at + new Vector3(dice.Range(-0.35f, 0.35f), 0f, dice.Range(-0.3f, 0.3f)), last = foot;
                float h = tall * dice.Range(0.55f, 1.1f), lean = dice.Range(-0.3f, 0.3f), phase = dice.Range(0f, 6f);
                for (int k = 1; k <= 4; k++)
                {
                    float t = k / 4f, w0 = 0.09f * (1.1f - (t - 0.25f)), w1 = 0.09f * (1.1f - t);
                    Vector3 p = foot + new Vector3(lean * t + Mathf.Sin(phase + t * 5f) * 0.1f, h * t, 0f);
                    Color a = Color.Lerp(low, high, t - 0.25f), b = Color.Lerp(low, high, t);
                    kit.Quad(last - Vector3.right * w0, last + Vector3.right * w0, p + Vector3.right * w1, p - Vector3.right * w1, Vector3.back, a, a, b, b, (t - 0.25f) * 1.6f, (t - 0.25f) * 1.6f, t * 1.6f, t * 1.6f);
                    last = p;
                }
            }
        }

        /// <summary>Treetops seen from far away: a heap of small rounded crowns.</summary>
        public static void Woods(MeshKit kit, Vector3 middle, float reach, float deep, float size, int count, Dice dice, params Color[] leaf)
        {
            count = count * 2;
            for (int k = 0; k < count; k++)
            {
                float a = k * 2.39996f, d = Mathf.Sqrt((k + 0.5f) / count), s = size * dice.Range(0.4f, 0.85f);
                Color c = dice.Pick(leaf);
                float seed = k * 3.1f;
                kit.Ball(middle + new Vector3(Mathf.Cos(a) * d * reach, s * 0.55f, Mathf.Sin(a) * d * deep), new Vector3(s, s * 1.05f, s * 0.9f), 7, 5, (u, v) => Look.Tone(c, 0.5f + 0.62f * v + 0.22f * Sculpt.Noise(new Vector3(u * 11f + seed, v * 9f, 2f))));
            }
        }
    }
}
