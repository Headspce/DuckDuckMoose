using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Level 4: rolling hills of thick grass blowing in a constant wind, and an old metal windmill.</summary>
    public class GaleGrasslands : World
    {
        const float Depth = 1.7f;
        public const float Tall = 3.1f; // height of the windmill's tower
        static readonly Vector3 Mill = new Vector3(2.7f, 0f, 2.2f);
        /// <summary>Middle x and z, how high, how wide.</summary>
        static readonly Vector4[] Hills =
        {
            new Vector4(3f, 2.6f, 0.95f, 1.9f), new Vector4(-3.4f, 2.7f, 1.05f, 2.1f), new Vector4(-4.2f, -1.2f, 0.75f, 1.6f), new Vector4(4.6f, -2.6f, 0.6f, 1.5f), new Vector4(-1.4f, -3.9f, 0.5f, 1.5f), new Vector4(0f, 3.9f, 0.5f, 1.2f)
        };

        Transform head, wheel;
        Transform[] gusts;
        Material[] gustSkin;
        Transform[] seeds;
        Flyer[] butterflies;

        protected override void Setup()
        {
            Size = new Vector2(11f, 8f);
            SkyName = "SkyGrasslands";
            Light.SunDirection = new Vector3(0.58f, -0.66f, 0.42f);
            Light.Sun = new Color(0.66f, 0.62f, 0.44f);
            Light.Above = new Color(0.58f, 0.64f, 0.66f);
        }

        protected override void Build()
        {
            var dice = new Dice(44);
            BuildBlock(dice);
            BuildGrass(dice);
            BuildFlowers(dice);
            BuildWindmill();
            BuildWind(dice);
            butterflies = new Flyer[4];
            Color[] wings = { Look.Hex(0xFFC93C), Look.Hex(0xFFFFFF), Look.Hex(0x6FB7FF), Look.Hex(0xFF8A4C) };
            Material skin = Light.Plants(Vector3.zero, 0f);
            for (int i = 0; i < butterflies.Length; i++) butterflies[i] = Flyer.Butterfly(Root, skin, 0.52f, wings[i], Look.Tone(wings[i], 0.62f));
            Skirt(dice, new Color(1f, 1f, 1f), new Color(0.72f, 0.82f, 0.92f), Depth);
        }

        float Rise(float x, float z)
        {
            float y = 0.12f + 0.12f * Sculpt.Fbm(new Vector3(x, 2f, z) * 0.7f, 3);
            foreach (Vector4 hill in Hills)
            {
                float dx = (x - hill.x) / hill.w, dz = (z - hill.y) / hill.w;
                y += hill.z * Mathf.Exp(-(dx * dx + dz * dz));
            }
            foreach (Vector3 p in Pucks) y = Mathf.Lerp(p.y, y, Mathf.Clamp01((new Vector2(p.x - x, p.z - z).magnitude - 0.7f) * 1.1f));
            return y;
        }

        /// <summary>1 where the grass is long, 0 in the mown-looking hollows between the hills.</summary>
        float Lush(float x, float z)
        {
            float edge = 1f - Inside(x, z, 0.9f);
            float patch = 0.5f + 1.7f * Sculpt.Fbm(new Vector3(x, 6f, z) * 0.62f, 3) + (Rise(x, z) - 0.3f) * 0.8f + edge * 0.5f;
            foreach (Vector3 p in Pucks) patch *= Mathf.Clamp01((new Vector2(p.x - x, p.z - z).magnitude - 0.55f) * 1.5f);
            return Mathf.SmoothStep(0f, 1f, patch);
        }

        void BuildBlock(Dice dice)
        {
            var kit = new MeshKit { Surface = Surface.Soil };
            Color hollow = Look.Hex(0x1C5A1E), bright = Look.Hex(0x3F9A2A);
            Ground(kit, 110, 80, Rise, (x, z) => Color.Lerp(hollow, bright, 0.25f + 0.5f * Lush(x, z) + 0.4f * Sculpt.Fbm(new Vector3(x, 0f, z) * 2f, 3)));
            kit.Spawn("Turf", Root, Solid);

            var sides = new MeshKit();
            SculptedSides(sides, Surface.Plain, 0.2f, Rise, new Layer(0x4F7A2C, 0.24f, 0.08f), new Layer(0x8A5C38, 0.72f, 0.1f), new Layer(0xA67448, 0.95f, 0.08f), new Layer(0x6F4629, Depth, 0f));
            Color[] stone = { Look.Hex(0xB0A390), Look.Hex(0x948A7C), Look.Hex(0xC4B8A4) };
            for (int i = 0; i < 46; i++)
            {
                bool front = dice.Chance(0.62f);
                float r = dice.Range(0.06f, 0.18f);
                Vector3 p = front ? new Vector3(dice.Range(-5.2f, 5.2f), 0f, -4.08f) : new Vector3(5.58f, 0f, dice.Range(-3.7f, 3.7f));
                p.y = dice.Range(-1.5f, -0.5f);
                sides.Rock(p, new Vector3(r * 1.3f, r, r * 1.1f), dice.Pick(stone), dice, 10);
            }
            Vector4[] boulders = { new Vector4(-4.5f, 0f, 1.1f, 0.55f), new Vector4(-3.85f, 0f, 0.75f, 0.32f), new Vector4(1.35f, 0f, -3f, 0.4f), new Vector4(4.75f, 0f, 1.1f, 0.42f) };
            foreach (Vector4 b in boulders) sides.Rock(new Vector3(b.x, Rise(b.x, b.z) + b.w * 0.25f, b.z), new Vector3(1.2f, 0.95f, 1f) * b.w, dice.Pick(stone), dice, 22);
            sides.Spawn("Earth and stones", Root, Light.Covered("RockPhoto", 0.5f, 0.4f, 0.8f, 1f));
        }

        void BuildGrass(Dice dice)
        {
            var kit = new MeshKit();
            Color[] low = { Look.Hex(0x155A18), Look.Hex(0x1E6B1C), Look.Hex(0x277A20) };
            Color[] high = { Look.Hex(0x55C62F), Look.Hex(0x3FB328), Look.Hex(0x86DB45), Look.Hex(0x2F9E27), Look.Hex(0xB4E85C) };
            for (int i = 0; i < 34000; i++)
            {
                float x = dice.Range(-5.48f, 5.48f), z = dice.Range(-3.98f, 3.98f), lush = Lush(x, z);
                if (lush < 0.15f && dice.Chance(0.45f)) continue;
                Vector3 root = new Vector3(x, Rise(x, z) - 0.02f, z);
                float tall = Mathf.Lerp(0.12f, 0.52f, lush) * dice.Range(0.7f, 1.2f);
                // Each clump is combed its own way.
                float comb = Sculpt.Noise(root * 1.1f) * 2.6f + 0.5f, a = dice.Range(-0.6f, 0.6f);
                Vector3 lean = new Vector3(Mathf.Cos(comb), 0f, Mathf.Sin(comb)) * (0.42f * tall) + new Vector3(dice.Range(-0.05f, 0.05f), 0f, dice.Range(-0.05f, 0.05f));
                Color foot = Look.Tone(dice.Pick(low), 0.8f + 0.35f * lush), tip = Look.Tone(dice.Pick(high), 0.72f + 0.33f * lush);
                kit.Blade(root, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Lerp(0.024f, 0.04f, lush), root + Vector3.up * tall + lean, foot, tip, tall * 1.7f);
            }
            // Long grass spilling over the edges.
            for (int i = 0; i < 5200; i++)
            {
                float pick = dice.Range(0f, 1f), x, z;
                Vector3 side, outward;
                if (pick < 0.44f) { x = dice.Range(-5.5f, 5.5f); z = -4f; side = Vector3.right; outward = Vector3.back; }
                else if (pick < 0.76f) { x = 5.5f; z = dice.Range(-4f, 4f); side = Vector3.forward; outward = Vector3.right; }
                else { x = -5.5f; z = dice.Range(-4f, 4f); side = Vector3.forward; outward = Vector3.left; }
                float reach = dice.Range(0.12f, 0.34f), drop = dice.Range(0.05f, 0.62f) * (0.75f + 0.8f * Sculpt.Noise(new Vector3(x, 1f, z) * 1.6f));
                Vector3 root = new Vector3(x, Rise(x, z) + dice.Range(-0.12f, 0.05f), z);
                kit.Blade(root, side * 0.05f, root + outward * reach + side * dice.Range(-0.14f, 0.14f) + Vector3.down * drop, dice.Pick(low), dice.Pick(high), 0.16f);
            }
            kit.Spawn("Grass", Root, Light.Plants(new Vector3(0.3f, 0f, 0.06f), 2.6f));
        }

        void BuildFlowers(Dice dice)
        {
            var kit = new MeshKit();
            Color[] petals = { Look.Hex(0xFFFFFF), Look.Hex(0xFFE14D), Look.Hex(0xFF8FB8), Look.Hex(0xFF6B4A) };
            for (int patch = 0; patch < 13; patch++)
            {
                float px = dice.Range(-4.9f, 4.9f), pz = dice.Range(-3.6f, 3f);
                Color c = dice.Pick(petals);
                for (int i = 0; i < 9; i++)
                {
                    float x = px + dice.Range(-0.6f, 0.6f), z = pz + dice.Range(-0.5f, 0.5f);
                    if (Inside(x, z) <= 0f || NearPuck(x, z, 0.95f)) continue;
                    float tall = Mathf.Lerp(0.2f, 0.56f, Lush(x, z)) + dice.Range(0f, 0.1f);
                    Vector3 foot = new Vector3(x, Rise(x, z), z), bloom = foot + Vector3.up * tall;
                    kit.Bend = 0f;
                    kit.Blade(foot, Vector3.right * 0.014f, bloom, Look.Hex(0x2F7A22), Look.Hex(0x5CB13A), tall * 1.7f);
                    kit.Bend = tall * 1.7f;
                    for (int leaf = 0; leaf < 6; leaf++)
                    {
                        float a = leaf * Mathf.PI / 3f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a)) * 0.075f, s = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.036f;
                        kit.Quad(bloom, bloom + d * 0.6f + s, bloom + d * 1.15f, bloom + d * 0.6f - s, Vector3.up, c);
                    }
                    kit.Ball(bloom + Vector3.up * 0.014f, 0.03f, c.b < 0.5f ? Look.Hex(0xB5651D) : Look.Hex(0xFFC52E), 6);
                }
            }
            kit.Spawn("Flowers", Root, Light.Plants(new Vector3(0.3f, 0f, 0.06f), 2.6f));
        }

        /// <summary>The tower, the head that turns with the wind, and the wheel of blades.</summary>
        public static MeshKit[] WindmillParts()
        {
            Color rust = Look.Hex(0xB4714A), pale = Look.Hex(0xCC8E62), iron = Look.Hex(0x8A949C), dark = Look.Hex(0x59636D), red = Look.Hex(0xC8463A), white = Look.Hex(0xF2EEE4);

            var kit = new MeshKit();
            for (int side = 0; side < 4; side++)
            {
                kit.Tube(Leg(side, -0.3f), Leg(side, Tall), 0.05f, 0.035f, 6, rust, pale);
                float[] levels = { 0.12f, 0.95f, 1.75f, 2.45f, Tall };
                for (int k = 0; k < levels.Length; k++)
                {
                    kit.Tube(Leg(side, levels[k]), Leg(side + 1, levels[k]), 0.03f, pale, 5);
                    if (k + 1 == levels.Length) continue;
                    kit.Tube(Leg(side, levels[k]), Leg(side + 1, levels[k + 1]), 0.02f, rust, 5);
                    kit.Tube(Leg(side + 1, levels[k]), Leg(side, levels[k + 1]), 0.02f, rust, 5);
                }
                // The platform's boards and railing.
                Vector3 a = Leg(side, 1.75f) * 1f, b = Leg(side + 1, 1.75f);
                Vector3 outA = new Vector3(a.x * 1.75f, 1.77f, a.z * 1.75f), outB = new Vector3(b.x * 1.75f, 1.77f, b.z * 1.75f);
                kit.Tube(outA, outB, 0.035f, pale, 5);
                kit.Quad(a, b, outB, outA, Vector3.up, rust);
                kit.Quad(a, b, outB, outA, Vector3.down, Look.Tone(rust, 0.6f));
            }
            // A ladder up the front.
            for (int i = 0; i < 13; i++) kit.Tube(new Vector3(-0.1f, 0.1f + i * 0.22f, -0.6f + i * 0.029f), new Vector3(0.1f, 0.1f + i * 0.22f, -0.6f + i * 0.029f), 0.013f, iron, 4);
            for (int s = -1; s <= 1; s += 2) kit.Tube(new Vector3(s * 0.1f, -0.1f, -0.63f), new Vector3(s * 0.1f, 2.9f, -0.23f), 0.016f, iron, 5);
            kit.Tube(new Vector3(0f, -0.2f, 0f), new Vector3(0f, Tall, 0f), 0.025f, iron, 6);
            MeshKit tower = kit;

            // The head turns with the wind: gearbox, tail and vane.
            kit = new MeshKit();
            kit.Ball(new Vector3(0f, 0.12f, 0.02f), new Vector3(0.14f, 0.15f, 0.22f), 16, 10, (u, v) => iron);
            kit.Tube(new Vector3(0f, 0.12f, 0.1f), new Vector3(0f, 0.16f, 1.25f), 0.03f, 0.022f, 7, iron, iron);
            kit.Tube(new Vector3(0f, 0.12f, 0.1f), new Vector3(0f, 0.12f, -0.36f), 0.035f, dark, 8);
            Vector3 n0 = new Vector3(0f, 0.06f, 1.05f), n1 = new Vector3(0f, 0.3f, 1.05f), n2 = new Vector3(0f, 0.52f, 1.75f), n3 = new Vector3(0f, -0.16f, 1.75f);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Quad(n0, n1, n2, n3, Vector3.right * s, red);
                kit.Quad(Vector3.Lerp(n0, n3, 0.62f) + Vector3.right * s * 0.004f, Vector3.Lerp(n1, n2, 0.62f) + Vector3.right * s * 0.004f, Vector3.Lerp(n1, n2, 0.84f) + Vector3.right * s * 0.004f, Vector3.Lerp(n0, n3, 0.84f) + Vector3.right * s * 0.004f, Vector3.right * s, white);
            }
            MeshKit head = kit;

            kit = new MeshKit();
            const int blades = 10;
            for (int i = 0; i < blades; i++)
            {
                kit.Place(Vector3.zero, Quaternion.Euler(0f, 0f, i * 360f / blades) * Quaternion.Euler(0f, 26f, 0f));
                // Each blade is a bent sheet, wider toward the end.
                Vector3 a = new Vector3(-0.06f, 0.2f, 0f), b = new Vector3(0.06f, 0.2f, 0f), c = new Vector3(0.17f, 1.12f, 0f), d = new Vector3(-0.17f, 1.12f, 0f), m0 = new Vector3(0f, 0.2f, 0.03f), m1 = new Vector3(0f, 1.15f, 0.06f);
                Color skin = i % 5 == 0 ? red : iron;
                foreach (Vector3 face in new[] { Vector3.back, Vector3.forward })
                {
                    kit.Quad(a, m0, m1, d, face, Look.Tone(skin, 1.12f));
                    kit.Quad(m0, b, c, m1, face, Look.Tone(skin, 0.92f));
                }
            }
            kit.At = Matrix4x4.identity;
            foreach (float r in new[] { 0.48f, 0.86f })
                for (int i = 0; i < 40; i++)
                {
                    float a0 = i * Mathf.PI / 20f, a1 = (i + 1) * Mathf.PI / 20f;
                    kit.Tube(new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0.06f) * r, new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0.06f) * r, 0.016f, dark, 5);
                }
            kit.Ball(Vector3.back * 0.05f, 0.14f, dark, 16);
            return new[] { tower, head, kit };
        }

        void BuildWindmill()
        {
            Transform mill = new GameObject("Windmill").transform;
            mill.SetParent(Root, false);
            mill.localPosition = new Vector3(Mill.x, Rise(Mill.x, Mill.z) - 0.1f, Mill.z);
            mill.localRotation = Quaternion.Euler(0f, 18f, 0f);
            mill.localScale = Vector3.one * 1.12f;
            MeshKit[] parts = WindmillParts();
            Material steel = Light.Covered("SteelPhoto", 0.8f, 0.5f, 0.9f, 0.7f);
            parts[0].Spawn("Tower", mill, steel);
            head = parts[1].Spawn("Head", mill, steel);
            head.localPosition = new Vector3(0f, Tall, 0f);
            wheel = parts[2].Spawn("Wheel", head, steel);
            wheel.localPosition = new Vector3(0f, 0.12f, -0.4f);
        }

        static Vector3 Leg(int side, float y)
        {
            float w = Mathf.Lerp(0.62f, 0.15f, y / Tall);
            side %= 4;
            return new Vector3(side == 0 || side == 3 ? -w : w, y, side < 2 ? -w : w);
        }

        /// <summary>A long stroke of wind that swells in the middle, with specks flying ahead of it and behind.</summary>
        static Mesh Gust(float length, float curl, float width, int seed)
        {
            var kit = new MeshKit { Glow = 1f };
            var dice = new Dice(seed);
            for (int stroke = 0; stroke < 2; stroke++)
            {
                const int steps = 44;
                float from = stroke == 0 ? 0f : 0.34f, to = stroke == 0 ? 0.9f : 1f, below = stroke * 0.15f, thin = stroke == 0 ? 1f : 0.55f;
                Vector3 last = Vector3.zero;
                float lastWide = 0f;
                for (int i = 0; i <= steps; i++)
                {
                    float t = Mathf.Lerp(from, to, (float)i / steps), swell = Mathf.Sin((float)i / steps * Mathf.PI);
                    Vector3 p = new Vector3((t - 0.5f) * length, Wave(t, curl) - below, 0f);
                    float wide = width * thin * swell;
                    if (i > 0)
                    {
                        Color c = new Color(1f, 1f, 1f, 0.95f), clear = new Color(1f, 1f, 1f, 0f);
                        // Solid in the middle of the stroke and soft at both edges.
                        Vector3 u = Vector3.up * wide, v = Vector3.up * lastWide;
                        kit.Quad(last, p, p + u, last + v, Vector3.back, c, c, clear, clear, 0f, 0f, 0f, 0f);
                        kit.Quad(last, p, p - u, last - v, Vector3.back, c, c, clear, clear, 0f, 0f, 0f, 0f);
                    }
                    last = p;
                    lastWide = wide;
                }
            }
            for (int i = 0; i < 26; i++)
            {
                float t = dice.Chance(0.5f) ? dice.Range(-0.18f, 0.25f) : dice.Range(0.72f, 1.12f);
                Vector3 at = new Vector3((t - 0.5f) * length, Wave(t, curl) + dice.Range(-0.16f, 0.16f), dice.Range(-0.1f, 0.1f));
                float r = dice.Range(0.022f, 0.045f);
                kit.Ball(at, new Vector3(r * 1.8f, r, r), 7, 5, (u, v) => new Color(1f, 1f, 1f, 0.9f));
            }
            return kit.Build("Wind");
        }

        static float Wave(float t, float curl)
        {
            return curl * (Mathf.Sin(t * 5.2f - 0.6f) * 0.7f + Mathf.Sin(t * 9.4f) * 0.2f);
        }

        void BuildWind(Dice dice)
        {
            gusts = new Transform[6];
            gustSkin = new Material[gusts.Length];
            for (int i = 0; i < gusts.Length; i++)
            {
                gustSkin[i] = Light.Glass();
                gusts[i] = Spawn("Wind", Gust(3.4f + i % 3 * 0.5f, 0.3f, 0.15f, 60 + i), gustSkin[i]);
            }
            // Dandelion seeds on the breeze.
            var kit = new MeshKit { Glow = 1f };
            Color down = Look.Hex(0xFFFFFF);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                kit.Tube(Vector3.zero, new Vector3(Mathf.Cos(a) * 0.06f, 0.055f, Mathf.Sin(a) * 0.06f), 0.008f, down, 3);
            }
            kit.Tube(Vector3.zero, Vector3.down * 0.08f, 0.005f, Look.Hex(0xCDB98F), 3);
            Mesh seed = kit.Build("Seed");
            seeds = new Transform[24];
            for (int i = 0; i < seeds.Length; i++) seeds[i] = Spawn("Seed", seed, Solid);
        }

        Transform Spawn(string name, Mesh mesh, Material skin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return go.transform;
        }

        public override void Tick(float time, float dt)
        {
            wheel.localRotation = Quaternion.Euler(0f, 0f, -time * 95f - Mathf.Sin(time * 0.7f) * 22f);
            // The tail keeps the wheel facing the wind, which comes from the left and the front.
            head.localRotation = Quaternion.Euler(0f, 30f + Mathf.Sin(time * 0.5f) * 7f, 0f);

            for (int i = 0; i < gusts.Length; i++)
            {
                float t = Mathf.Repeat(time * (0.15f + i * 0.013f) + i * 0.37f, 1f);
                float x = Mathf.Lerp(-4.6f, 4.8f, t), z = -3.2f + i * 1.2f;
                gusts[i].localPosition = new Vector3(x, 0.75f + Rise(Mathf.Clamp(x, -5f, 5f), z) * 0.8f + (i * 5 % 3) * 0.35f + Mathf.Sin(t * 7f + i) * 0.12f, z);
                gusts[i].localScale = new Vector3(0.6f + 0.4f * Mathf.Sin(t * Mathf.PI), 1f, 1f);
                Look.Fade(gustSkin[i], Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.5f));
            }
            for (int i = 0; i < seeds.Length; i++)
            {
                float t = Mathf.Repeat(time * (0.06f + i % 7 * 0.008f) + i * 0.29f, 1f), z = -3.8f + i * 7.6f / seeds.Length;
                seeds[i].localPosition = new Vector3(Mathf.Lerp(-5.4f, 6.4f, t), 0.9f + (i * 7 % 11) * 0.17f + Mathf.Sin(time * 0.9f + i) * 0.18f, z);
                seeds[i].localRotation = Quaternion.Euler(Mathf.Sin(time + i) * 18f, i * 40f, -16f);
                seeds[i].localScale = Vector3.one * (1.5f * Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 5f));
            }
            for (int i = 0; i < butterflies.Length; i++)
            {
                float a = time * (0.5f + i * 0.07f) + i * 1.9f;
                Vector3 middle = new Vector3(-3.2f + i * 2.1f, 1f, i % 2 == 0 ? -2.2f : 0.7f);
                Vector3 at = middle + new Vector3(Mathf.Sin(a) * 1.1f, 0.28f * Mathf.Sin(a * 3.3f), Mathf.Sin(a * 2f) * 0.7f);
                butterflies[i].Place(at, new Vector3(Mathf.Cos(a) * 1.1f, 0f, Mathf.Cos(a * 2f) * 1.4f) + Vector3.right * 0.01f, 0f, time, i);
            }
        }
    }
}
