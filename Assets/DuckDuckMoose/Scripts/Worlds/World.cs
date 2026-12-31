using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>One floating block on the level select screen. The block's top is at height 0.</summary>
    public abstract class World
    {
        public Transform Root { get; private set; }
        public Vector3 Center { get; private set; }
        public Look Light = new Look();
        /// <summary>The painted clouds behind this world: their file in Resources, and a colour laid over them.</summary>
        public string SkyName;
        public Color SkyTint = Color.white;
        public Texture2D Sky;

        protected Vector2 Size = new Vector2(10.4f, 8f);
        protected string Title;
        protected Vector3[] Pucks;
        protected Material Solid, Shadow;

        public void Create(Transform parent, string title, Vector3 center, Vector3[] pucks)
        {
            Title = title;
            Center = center;
            Pucks = pucks;
            Root = new GameObject(title).transform;
            Root.SetParent(parent, false);
            Root.localPosition = center;
            Setup();
            Solid = Light.Solid();
            Shadow = Light.Shadow(Root.position, Size, 0.3f);
            Build();
        }

        /// <summary>Colours, light and size.</summary>
        protected abstract void Setup();
        protected abstract void Build();
        public abstract void Tick(float time, float dt);

        /// <summary>One band of a block's sides: its colour, and how deep its lower edge is.</summary>
        protected struct Layer
        {
            public Color Color;
            public float Depth;
            public float Wobble;

            public Layer(int color, float depth, float wobble)
            {
                Color = Look.Hex(color);
                Depth = depth;
                Wobble = wobble;
            }
        }

        /// <summary>
        /// The block's sides, carved like a real cutaway: uneven bands, with some standing proud of the others.
        /// </summary>
        protected void SculptedSides(MeshKit kit, Surface surface, float carve, params Layer[] layers)
        {
            SculptedSides(kit, surface, carve, (px, pz) => 0f, layers);
        }

        /// <param name="rim">How high the top is at the edge.</param>
        protected void SculptedSides(MeshKit kit, Surface surface, float carve, Func<float, float, float> rim, params Layer[] layers)
        {
            float x = Size.x / 2f, z = Size.y / 2f, depth = layers[layers.Length - 1].Depth;
            Vector3[] corners = { new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z) };
            Vector3[] outward = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            kit.Surface = surface;
            float walked = 0f;
            for (int side = 0; side < 4; side++)
            {
                Vector3 a = corners[side], b = corners[(side + 1) % 4];
                float length = Vector3.Distance(a, b);
                int across = Mathf.RoundToInt(length * 13f), down = Mathf.RoundToInt(depth * 17f);
                var p = new Vector3[across + 1, down + 1];
                var c = new Color[across + 1, down + 1];
                for (int i = 0; i <= across; i++)
                {
                    float along = length * i / across, s = walked + along;
                    float corner = Mathf.Clamp01(Mathf.Min(along, length - along) * 4f);
                    for (int k = 0; k <= down; k++)
                    {
                        float d = depth * k / down;
                        int n = 0;
                        while (n < layers.Length - 1 && d > Edge(layers[n], n, s)) n++;
                        float top = n == 0 ? 0f : Edge(layers[n - 1], n - 1, s);
                        Vector3 flat = Vector3.Lerp(a, b, (float)i / across) + Vector3.down * d;
                        float ledge = (n % 2 == 0 ? 0.75f : 0.1f) * Mathf.Clamp01((d - top) * 9f + 0.25f);
                        float rough = Sculpt.Ridge(flat * 0.9f, 4) * 0.7f + Sculpt.Fbm(flat * 2.6f, 3) * 0.5f;
                        float push = carve * corner * Mathf.Clamp01(d * 2.6f) * Mathf.Max(0f, ledge + rough);
                        p[i, k] = flat + outward[side] * push + Vector3.up * (rim(flat.x, flat.z) * (1f - d / depth));
                        // Darker under each ledge and in the hollows.
                        float shade = 0.72f + 0.2f * Mathf.Clamp01((d - top) * 7f) + 0.22f * Mathf.Clamp01(ledge + rough);
                        c[i, k] = Look.Tone(layers[n].Color, shade * (1f + 0.12f * Sculpt.Fbm(flat * 1.3f + Vector3.up * 9f, 2)));
                        // Soft at the very top, so the rim runs into the ground without a hard line.
                        c[i, k].a = Mathf.Clamp01(0.2f + d * 5f);
                    }
                }
                kit.Sheet(p, c, outward[side]);
                walked += length;
            }
            kit.Surface = Surface.Plain;
        }

        static float Edge(Layer layer, int index, float s)
        {
            return layer.Depth + layer.Wobble * (Mathf.Sin(s * 0.9f + index * 2.1f) * 0.6f + Mathf.Sin(s * 2.3f + index * 4.7f) * 0.4f);
        }

        /// <summary>The block's top, sculpted from a height and a colour for every point.</summary>
        protected void Ground(MeshKit kit, int across, int deep, Func<float, float, float> height, Func<float, float, Color> color)
        {
            var p = new Vector3[across + 1, deep + 1];
            var c = new Color[across + 1, deep + 1];
            for (int i = 0; i <= across; i++)
            {
                for (int k = 0; k <= deep; k++)
                {
                    float x = Size.x * ((float)i / across - 0.5f), z = Size.y * ((float)k / deep - 0.5f);
                    p[i, k] = new Vector3(x, height(x, z), z);
                    c[i, k] = color(x, z);
                }
            }
            kit.Sheet(p, c, Vector3.up);
        }

        /// <summary>0 at the block's rim and 1 inside, so the top always meets the sides.</summary>
        protected float Inside(float x, float z, float reach = 0.5f)
        {
            return Mathf.Clamp01(Mathf.Min(Size.x / 2f - Mathf.Abs(x), Size.y / 2f - Mathf.Abs(z)) / reach);
        }

        static Texture2D puffs;

        /// <summary>Drifting cloud made of soft photo cut-outs. Each entry is a place and, last, how wide the piece is.</summary>
        protected Material Mist(string name, List<Vector4> pieces, Dice dice, Color tint, Color shade, float solid)
        {
            return Mist(Root, name, pieces, dice, tint, shade, solid);
        }

        public static Material Mist(Transform parent, string name, List<Vector4> pieces, Dice dice, Color tint, Color shade, float solid)
        {
            if (puffs == null) puffs = Look.Picture("CloudPuffs", TextureWrapMode.Clamp);
            var skin = new Material(Resources.Load<Shader>("DDM_Mist"));
            skin.SetTexture("_Puffs", puffs);
            skin.SetVector("_Tint", tint);
            skin.SetVector("_Shade", shade);
            skin.SetVector("_Look", new Vector4(0f, 0f, 0f, 1f));
            skin.renderQueue = 2900;

            // Far pieces first. The camera looks down from the front, so far means back and low.
            pieces.Sort((a, b) => (b.z - b.y).CompareTo(a.z - a.y));
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector4 piece in pieces)
            {
                low = Mathf.Min(low, piece.y);
                high = Mathf.Max(high, piece.y);
            }
            var kit = new PictureKit();
            foreach (Vector4 piece in pieces)
            {
                var cut = new Rect(dice.Chance(0.5f) ? 0f : 0.5f, dice.Chance(0.5f) ? 0f : 0.5f, 0.5f, 0.5f);
                if (dice.Chance(0.5f)) cut = new Rect(cut.x + cut.width, cut.y, -cut.width, cut.height); // mirrored
                // The bottom of a cloud is in its own shade.
                float light = dice.Range(0.94f, 1f) * Mathf.Lerp(0.74f, 1.04f, (piece.y - low) / Mathf.Max(0.01f, high - low));
                kit.Facing(piece, new Vector2(piece.w, piece.w * dice.Range(0.72f, 0.9f)), cut, new Color(light, Mathf.Pow(light, 0.7f), Mathf.Pow(light, 0.4f), solid), dice.Range(0f, 6.28f));
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = kit.Build(name, 8f);
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return skin;
        }

        /// <summary>
        /// A pointed rock with ribs running down it. <paramref name="cut"/> below 1 breaks its top off flat, for a ledge.
        /// </summary>
        protected static void Spire(MeshKit kit, Vector3 middle, float foot, float height, float cut, int seed, Color groove, Color rib, float snowLine = 100f)
        {
            const int around = 150, up = 56, cap = 5;
            const float below = 0.2f;
            var p = new Vector3[around + 1, up + cap + 1];
            var c = new Color[around + 1, up + cap + 1];
            Color snow = Look.Hex(0xF6F9FF);
            Vector3 shift = new Vector3(seed * 7.3f, seed * 3.1f, seed * 5.7f);
            for (int i = 0; i <= around; i++)
            {
                float a = (i % around) * Mathf.PI * 2f / around + Mathf.PI / 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k <= up + cap; k++)
                {
                    float t = cut * Mathf.Min(1f, (float)k / up);
                    float y = -below + (height + below) * t;
                    // Straight ribs run down from the top. Between them the rock is split into narrower and narrower blades.
                    float wander = Sculpt.Noise(shift + new Vector3(d.x, t * 0.7f, d.z) * 1.2f) * 0.9f;
                    float broad = 1f - Mathf.Abs(Mathf.Sin(a * 2.5f + seed + wander));
                    float fine = 1f - Mathf.Abs(Mathf.Sin(a * 7f + seed * 2f + wander * 2f));
                    float blade = Sculpt.Ridge(shift + new Vector3(d.x * 3.2f, y * 0.35f, d.z * 3.2f), 3);
                    float crag = Sculpt.Fbm(shift + new Vector3(d.x * 2f, y * 2.6f, d.z * 2f), 4);
                    float relief = 0.55f * broad + 0.22f * fine + 0.4f * blade;
                    // Each rib ends at its own height, which leaves the outline jagged.
                    float tall = 0.8f + 0.2f * Mathf.Clamp01(relief * 1.3f);
                    float r = foot * Mathf.Pow(Mathf.Clamp01(1f - t / Mathf.Lerp(1f, tall, 0.8f)), 0.92f) * (0.55f + 0.5f * relief + 0.16f * crag) + 0.015f;
                    if (cut < 1f)
                    {
                        // Keep the ledge round and wide enough for its puck.
                        float near = Mathf.Clamp01((t / cut - 0.75f) * 4f);
                        r = Mathf.Lerp(r, 0.86f + 0.16f * relief, near);
                    }
                    if (k > up)
                    {
                        float inward = (float)(k - up) / cap;
                        r *= 1f - inward;
                        y += 0.05f * Sculpt.Noise(shift + d * r * 3f) * (1f - inward);
                    }
                    // The top wanders to one side, so no two look alike.
                    Vector3 lean = new Vector3(Sculpt.Noise(shift + Vector3.up * y * 0.8f), 0f, Sculpt.Noise(shift - Vector3.up * y * 0.8f)) * (0.22f * t);
                    p[i, k] = middle + (cut < 1f ? Vector3.zero : lean) + d * r + Vector3.up * y;
                    float white = Mathf.Clamp01((y + middle.y - snowLine + crag * 0.9f + (relief - 0.6f) * 0.8f) * 2.5f);
                    c[i, k] = Color.Lerp(Color.Lerp(groove, rib, Mathf.Clamp01(k > up ? 0.75f : relief * 1.15f - 0.12f)), snow, white);
                }
            }
            kit.Sheet(p, c, Vector3.forward);
        }

        /// <summary>A soft bank of cloud under the block, so it looks as if it rests on the sky.</summary>
        protected Material Skirt(Dice dice, Color tint, Color shade, float depth, float solid = 0.85f)
        {
            var pieces = new List<Vector4>();
            float x = Size.x / 2f, z = Size.y / 2f;
            const int around = 58;
            for (int i = 0; i < around; i++)
            {
                // Evenly along the four edges, starting at the front left corner.
                float walk = (i + 0.5f) / around * (4f * x + 4f * z), px, pz;
                bool front = walk < 2f * x;
                if (front) { px = walk - x; pz = -z - 0.8f; }
                else if (walk < 2f * x + 2f * z) { px = x + 0.6f; pz = walk - 2f * x - z; }
                else if (walk < 4f * x + 2f * z) { px = 3f * x + 2f * z - walk; pz = z; }
                else { px = -x - 0.25f; pz = 4f * x + 3f * z - walk; }
                float size = dice.Range(1.7f, 2.7f);
                // Pieces in front of the block face the camera, so they hang lower to leave its sides clear.
                float drop = depth + dice.Range(0.1f, 0.6f) + (front || pz < z * 0.5f ? size * 0.24f : 0f);
                pieces.Add(new Vector4(px + dice.Range(-0.2f, 0.2f), -drop, pz + dice.Range(-0.15f, 0.15f), size));
            }
            for (int i = 0; i < 16; i++) pieces.Add(new Vector4(dice.Range(-x, x) * 0.8f, -depth - dice.Range(0.6f, 1.3f), dice.Range(-z, 0f), dice.Range(2.6f, 3.8f)));
            return Mist("Cloud bank", pieces, dice, tint, shade, solid);
        }

        /// <summary>A round patch of light, brightest in the middle. Use it with Glass.</summary>
        protected static MeshKit Glimmer(float radius, Color color)
        {
            var kit = new MeshKit { Glow = 1f };
            const int rings = 6, around = 28;
            for (int k = 0; k < rings; k++)
            {
                float r0 = (float)k / rings, r1 = (k + 1f) / rings;
                Color near = color, far = color;
                near.a = color.a * (1f - r0) * (1f - r0);
                far.a = color.a * (1f - r1) * (1f - r1);
                for (int i = 0; i < around; i++)
                {
                    float a0 = i * Mathf.PI * 2f / around, a1 = (i + 1) * Mathf.PI * 2f / around;
                    Vector3 p = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius, q = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                    if (k == 0) kit.Quad(Vector3.zero, p * r1, q * r1, Vector3.zero, Vector3.up, near, far, far, near, 0f, 0f, 0f, 0f);
                    else kit.Quad(p * r0, p * r1, q * r1, q * r0, Vector3.up, near, far, far, near, 0f, 0f, 0f, 0f);
                }
            }
            return kit;
        }

        /// <summary>A handful of grass.</summary>
        protected static void Tuft(MeshKit kit, Vector3 at, float size, Dice dice, Color low, Color high, int blades = 16)
        {
            for (int i = 0; i < blades; i++)
            {
                float a = dice.Range(0f, Mathf.PI * 2f), out1 = dice.Range(0f, 0.16f) * size, tall = dice.Range(0.35f, 0.75f) * size;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                kit.Blade(at + d * out1, new Vector3(0.028f, 0f, dice.Range(-0.015f, 0.015f)) * size, at + d * (out1 + tall * dice.Range(0.15f, 0.55f)) + Vector3.up * tall, low, high, tall);
            }
        }

        protected bool NearPuck(float x, float z, float distance)
        {
            foreach (Vector3 p in Pucks)
            {
                if (new Vector2(p.x - x, p.z - z).magnitude < distance) return true;
            }
            return false;
        }
    }
}
