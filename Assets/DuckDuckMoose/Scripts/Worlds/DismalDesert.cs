using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Level 2: pale sand over banded rock, a railroad on a bank of rubble with an old west train, telegraph poles, crows and bones.</summary>
    public class DismalDesert : World
    {
        const float Depth = 2.1f;
        const float RailX = -2.7f;
        const float Bank = 0.34f; // how high the rails sit
        const float TrainSpeed = 3f;
        const float FirstTrain = 4f;

        public float TrainEvery = 30f;

        Transform[] weeds;
        float[] weedLane;
        Transform[] cars;
        Transform[] smoke;
        Material[] smokeSkin;
        float[] smokeAge;
        int nextSmoke;
        Flyer[] crows;
        Transform[] dust;
        Material[] dustSkin;
        float untilSmoke;

        protected override void Setup()
        {
            Size = new Vector2(11f, 8f);
            SkyName = "SkyDesert";
            Light.SunDirection = new Vector3(0.62f, -0.62f, 0.3f);
            Light.Sun = new Color(0.6f, 0.53f, 0.43f);
            Light.Above = new Color(0.62f, 0.6f, 0.64f);
            Light.Below = new Color(0.42f, 0.36f, 0.38f);
        }

        protected override void Build()
        {
            var dice = new Dice(22);
            Shadow.SetVector("_Tint", new Vector4(0.2f, 0.1f, 0.12f, 0.22f));
            Shadow.SetVector("_Look", new Vector4(0f, Root.position.y + 0.24f, 0f, 1f));
            BuildBlock(dice);
            BuildRailroad(dice);
            BuildPoles();
            BuildSkull();
            BuildPlants(dice);
            BuildTumbleweeds(dice);
            BuildTrain();
            BuildSky(dice);
        }

        /// <summary>0 on open sand and 1 where the wind has worn it down to jagged rock.</summary>
        static float Bare(float x, float z)
        {
            float ridge = Mathf.Exp(-(Square((x - 4.1f) / 1.5f) + Square((z - 0.9f) / 1.3f)));
            float corner = Mathf.Exp(-(Square((x - 4.7f) / 1.5f) + Square((z + 3.1f) / 0.9f)));
            float gully = 0.7f * Mathf.Exp(-(Square((x + 0.6f) / 0.9f) + Square((z + 3f) / 0.8f)));
            float at = Mathf.Max(ridge, Mathf.Max(corner, gully)) + 0.45f * Sculpt.Fbm(new Vector3(x, 1f, z) * 1.1f, 3);
            return Mathf.Clamp01((at - 0.32f) * 2.6f);
        }

        static float Square(float v) { return v * v; }

        float Dune(float x, float z)
        {
            float flat = Mathf.Clamp01(Mathf.Abs(x - RailX) - 0.7f);
            foreach (Vector3 p in Pucks) flat *= Mathf.Clamp01((new Vector2(p.x - x, p.z - z).magnitude - 0.7f) * 1.6f);
            Vector3 at = new Vector3(x, 3f, z);
            float drift = 0.16f + 0.3f * Sculpt.Fbm(at * 0.55f, 3);
            float crags = Bare(x, z) * (0.95f * Sculpt.Ridge(new Vector3(x * 1.5f, 5f, z * 0.8f), 4) - 0.18f);
            return Inside(x, z, 0.35f) * flat * Mathf.Max(0.02f, drift + crags);
        }

        void BuildBlock(Dice dice)
        {
            var kit = new MeshKit();
            Color pale = Look.Hex(0xF6EADA), warm = Look.Hex(0xE6CFB0), rock = Look.Hex(0xB98A66), deep = Look.Hex(0x77543F);
            Ground(kit, 230, 168, Dune, (x, z) =>
            {
                float y = Dune(x, z), bare = Bare(x, z);
                float steep = new Vector2(Dune(x + 0.05f, z) - Dune(x - 0.05f, z), Dune(x, z + 0.05f) - Dune(x, z - 0.05f)).magnitude * 10f;
                Color sand = Color.Lerp(warm, pale, Mathf.Clamp01(0.6f + 1.2f * Sculpt.Fbm(new Vector3(x, 7f, z) * 0.6f, 3)));
                Color stone = Color.Lerp(deep, rock, Mathf.Clamp01(y * 1.7f + 0.15f));
                return Color.Lerp(sand, stone, Mathf.Clamp01(bare * 0.5f + (steep - 0.45f) * 1.2f) * Mathf.Clamp01(bare * 3f));
            });
            kit.Spawn("Sand", Root, Light.Covered("SandPhoto", 0.26f, 0.26f, 0.95f, 1.1f));

            // Bands of old seabed, pale at the top.
            var sides = new MeshKit();
            SculptedSides(sides, Surface.Plain, 0.13f, Dune,
                new Layer(0xF6DFC6, 0.36f, 0.09f), new Layer(0xE3BCA4, 0.74f, 0.14f), new Layer(0xF0D3B8, 1f, 0.09f),
                new Layer(0xC9937A, 1.42f, 0.13f), new Layer(0xDDB193, 1.66f, 0.08f), new Layer(0x9C6B5A, Depth, 0f));
            sides.Spawn("Bands of rock", Root, Light.Covered("RockPhoto", 0.3f, 0.16f, 0.5f, 0.6f));
            var bones = new MeshKit();
            BuildBones(bones);
            bones.Spawn("Bones", Root, Solid);

            var kit2 = new MeshKit();
            Color[] stones = { Look.Hex(0xD79A6C), Look.Hex(0xE8B286), Look.Hex(0xB97B56) };
            for (int i = 0; i < 60; i++)
            {
                float x = dice.Range(-5.2f, 5.2f), z = dice.Range(-3.7f, 3.7f), r = dice.Range(0.05f, 0.16f) * (1f + Bare(x, z));
                if (Mathf.Abs(x - RailX) < 1.15f || NearPuck(x, z, 1.05f)) continue;
                kit2.Rock(new Vector3(x, Dune(x, z) + r * 0.2f, z), new Vector3(r * 1.3f, r, r * 1.1f), dice.Pick(stones), dice, 10);
            }
            kit2.Spawn("Stones", Root, Light.Covered("RockPhoto", 0.9f, 0.9f), Shadow);
        }

        void BuildBones(MeshKit kit)
        {
            kit.Surface = Surface.Soil;
            Color bone = Look.Hex(0xF4EAD2), hollow = Look.Hex(0x4A2A22);
            float front = -Size.y / 2f - 0.1f;

            // A skull on the left, as drawn.
            kit.Place(new Vector3(-0.9f, -1.02f, front), Quaternion.Euler(0f, 0f, 9f));
            kit.Ball(Vector3.zero, new Vector3(0.42f, 0.38f, 0.16f), 16, 9, (u, v) => bone);
            kit.Box(new Vector3(0f, -0.42f, -0.02f), new Vector3(0.36f, 0.28f, 0.2f), bone);
            kit.Ball(new Vector3(-0.16f, -0.03f, -0.13f), new Vector3(0.1f, 0.12f, 0.06f), 10, 6, (u, v) => hollow);
            kit.Ball(new Vector3(0.16f, -0.03f, -0.13f), new Vector3(0.1f, 0.12f, 0.06f), 10, 6, (u, v) => hollow);
            kit.Box(new Vector3(0f, -0.22f, -0.14f), new Vector3(0.06f, 0.09f, 0.05f), hollow);
            for (int i = -1; i <= 1; i++) kit.Box(new Vector3(i * 0.1f, -0.47f, -0.12f), new Vector3(0.025f, 0.18f, 0.03f), hollow);

            // A bird skull on the right: round, one eye, long beak.
            kit.Place(new Vector3(3f, -0.95f, front), Quaternion.Euler(0f, 0f, -7f));
            kit.Ball(Vector3.zero, new Vector3(0.44f, 0.4f, 0.16f), 16, 9, (u, v) => bone);
            kit.Tube(new Vector3(0.3f, -0.02f, 0f), new Vector3(1.05f, -0.12f, -0.02f), 0.15f, 0.05f, 8, bone, Look.Hex(0xE3C58E));
            kit.Tube(new Vector3(0.25f, -0.2f, 0f), new Vector3(0.9f, -0.25f, -0.02f), 0.09f, 0.03f, 8, Look.Tone(bone, 0.92f), Look.Hex(0xD9B87E));
            kit.Ball(new Vector3(0.1f, 0.08f, -0.12f), new Vector3(0.13f, 0.13f, 0.07f), 10, 6, (u, v) => hollow);
            kit.At = Matrix4x4.identity;
        }

        void BuildRailroad(Dice dice)
        {
            var kit = new MeshKit();
            float end = Size.y / 2f;
            // Orange rubble heaped up under the track, big at the edges and small between the ties.
            var bank = new MeshKit();
            Color[] stone = { Look.Hex(0xE79A5C), Look.Hex(0xD9824A), Look.Hex(0xF2B57C), Look.Hex(0xC46F42), Look.Hex(0xEBA96F) };
            for (int i = 0; i < 520; i++)
            {
                float side = dice.Range(-1f, 1f), size = dice.Range(0.13f, 0.27f) * (0.75f + 0.45f * Mathf.Abs(side));
                float z = dice.Range(-end + 0.02f, end - 0.1f), y = Bank * (1f - side * side * 0.75f) - size * 0.75f;
                bank.Rock(new Vector3(RailX + side * 0.98f, y, z), new Vector3(size * 1.15f, size * 0.9f, size), dice.Pick(stone), dice, 11);
            }
            // Some has tumbled off the front.
            for (int i = 0; i < 16; i++) bank.Rock(new Vector3(RailX + dice.Range(-0.75f, 0.75f), dice.Range(-0.35f, 0.12f), -end - dice.Range(0f, 0.12f)), Vector3.one * dice.Range(0.13f, 0.24f), dice.Pick(stone), dice, 11);
            bank.Spawn("Rubble", Root, Light.Covered("RockPhoto", 0.75f, 0.75f, 0.9f, 1f));
            kit.Place(Vector3.up * Bank);
            Color[] wood = { Look.Hex(0x6B4630), Look.Hex(0x7A5239), Look.Hex(0x5C3B29) };
            const int ties = 17;
            kit.Surface = Surface.WoodSideways;
            for (int i = 0; i < ties; i++)
            {
                float z = Mathf.Lerp(-end + 0.2f, end - 0.2f, i / (ties - 1f));
                kit.Place(new Vector3(RailX, 0.06f + Bank, z), Quaternion.Euler(0f, dice.Range(-2.5f, 2.5f), 0f));
                kit.Box(Vector3.zero, new Vector3(1.3f, 0.09f, 0.22f), dice.Pick(wood));
            }
            kit.Place(Vector3.up * (Bank - 0.05f));
            kit.Surface = Surface.Plain;
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Box(new Vector3(RailX + s * 0.4f, 0.2f, 0f), new Vector3(0.08f, 0.1f, Size.y), Look.Hex(0x9AA0AA));
                kit.Box(new Vector3(RailX + s * 0.4f, 0.255f, 0f), new Vector3(0.05f, 0.02f, Size.y), Look.Hex(0xDDE3EA));
            }
            kit.Spawn("Railroad", Root, Solid, Shadow);
        }

        static readonly Vector3[] Poles = { new Vector3(-4.75f, 0f, 3.3f), new Vector3(-4.65f, 0f, 0.5f), new Vector3(-4.75f, 0f, -2.5f) };
        static readonly Vector3[] Leaning = { new Vector3(2f, 6f, -3f), new Vector3(-5f, -4f, 8f), new Vector3(4f, 3f, 6f) };

        /// <summary>Old telegraph poles, none quite straight, with the wires still up.</summary>
        void BuildPoles()
        {
            var kit = new MeshKit { Surface = Surface.Bark };
            var wires = new MeshKit();
            Color wood = Look.Hex(0xA8623A), light = Look.Hex(0xC98552), glass = Look.Hex(0x7FD0C0), wire = Look.Hex(0x4B4038);
            const float tall = 2.5f;
            var hooks = new Vector3[Poles.Length, 4];
            for (int i = 0; i < Poles.Length; i++)
            {
                kit.Place(Poles[i] + Vector3.up * Dune(Poles[i].x, Poles[i].z), Quaternion.Euler(Leaning[i]));
                kit.Surface = Surface.Bark;
                kit.Tube(new Vector3(0f, -0.2f, 0f), new Vector3(0f, tall, 0f), 0.085f, 0.06f, 10, wood, light);
                kit.Surface = Surface.WoodSideways;
                kit.Box(new Vector3(0f, tall - 0.22f, -0.07f), new Vector3(1.25f, 0.09f, 0.07f), light);
                kit.Tube(new Vector3(-0.34f, tall - 0.24f, -0.07f), new Vector3(0f, tall - 0.62f, -0.05f), 0.02f, wood, 5);
                kit.Tube(new Vector3(0.34f, tall - 0.24f, -0.07f), new Vector3(0f, tall - 0.62f, -0.05f), 0.02f, wood, 5);
                kit.Surface = Surface.Plain;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 at = new Vector3(-0.55f + k * 0.367f, tall - 0.13f, -0.07f);
                    kit.Tube(at + Vector3.down * 0.05f, at + Vector3.up * 0.05f, 0.04f, 0.028f, 8, glass, Look.Tone(glass, 1.2f));
                    hooks[i, k] = kit.At.MultiplyPoint3x4(at);
                }
            }
            for (int i = 0; i + 1 < Poles.Length; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    Vector3 last = hooks[i, k];
                    for (int n = 1; n <= 14; n++)
                    {
                        float t = n / 14f;
                        Vector3 p = Vector3.Lerp(hooks[i, k], hooks[i + 1, k], t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * (0.26f + 0.05f * k));
                        wires.Tube(last, p, 0.011f, wire, 4);
                        last = p;
                    }
                }
            }
            kit.At = Matrix4x4.identity;
            kit.Spawn("Telegraph poles", Root, Solid, Shadow);
            wires.Spawn("Wires", Root, Solid);
        }

        void BuildSkull()
        {
            var kit = new MeshKit { Surface = Surface.Soil };
            Color bone = Look.Hex(0xFBF3E0), old = Look.Hex(0xD8C3A0), hollow = Look.Hex(0x4A2F27), horn = Look.Hex(0x8C735C), tip = Look.Hex(0x3A2E2A);
            // Lies on its chin, nose toward the camera.
            kit.Place(new Vector3(-0.55f, 0.36f + Dune(-0.55f, 1.1f), 1.1f), Quaternion.Euler(-34f, 8f, 9f), 1.2f);
            kit.Ball(new Vector3(0f, 0.22f, 0f), new Vector3(0.24f, 0.2f, 0.13f), 18, 12, (u, v) => bone);
            kit.Tube(new Vector3(0f, 0.18f, 0f), new Vector3(0f, -0.38f, -0.03f), 0.19f, 0.085f, 14, bone, old);
            kit.Ball(new Vector3(0f, -0.38f, -0.03f), new Vector3(0.1f, 0.07f, 0.08f), 10, 7, (u, v) => old);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Ball(new Vector3(s * 0.145f, 0.1f, -0.1f), new Vector3(0.06f, 0.07f, 0.06f), 10, 7, (u, v) => hollow);
                kit.Ball(new Vector3(s * 0.035f, -0.33f, -0.11f), new Vector3(0.022f, 0.06f, 0.03f), 8, 6, (u, v) => hollow);
                Vector3 last = new Vector3(s * 0.18f, 0.3f, 0f);
                for (int i = 1; i <= 10; i++)
                {
                    float t = i / 10f;
                    Vector3 p = new Vector3(s * (0.18f + 0.62f * Mathf.Sin(t * 1.75f)), 0.3f + 0.05f * t + 0.42f * t * t * t, -0.12f * t * t);
                    kit.Tube(last, p, 0.07f * (1f - 0.09f * (i - 1)), 0.07f * (1f - 0.09f * i), 9, Color.Lerp(horn, tip, t - 0.1f), Color.Lerp(horn, tip, t));
                    last = p;
                }
            }
            kit.At = Matrix4x4.identity;
            kit.Spawn("Longhorn skull", Root, Solid, Shadow);
        }

        void BuildPlants(Dice dice)
        {
            var kit = new MeshKit();
            Cactus(kit, new Vector3(0.1f, 0f, 3.3f), 1.05f);
            Cactus(kit, new Vector3(4.7f, 0.1f, -1.3f), 0.62f);
            kit.At = Matrix4x4.identity;
            kit.Spawn("Cacti", Root, Solid, Shadow);

            // Green tufts at the poles and along the front, where the dew collects.
            var grass = new MeshKit();
            Color[] low = { Look.Hex(0x6E8A2E), Look.Hex(0x7F963A) }, high = { Look.Hex(0xB7D45A), Look.Hex(0x9CC24A), Look.Hex(0xD3DF7C) };
            foreach (Vector3 pole in Poles)
                for (int i = 0; i < 4; i++)
                {
                    float x = pole.x + dice.Range(-0.2f, 0.3f), z = pole.z + dice.Range(-0.3f, 0.2f);
                    Tuft(grass, new Vector3(x, Dune(x, z), z), dice.Range(0.6f, 0.9f), dice, dice.Pick(low), dice.Pick(high), 22);
                }
            for (int i = 0; i < 52; i++)
            {
                float x = i < 40 ? dice.Range(-1.6f, 5.2f) : RailX + dice.Range(1.05f, 1.3f), z = i < 40 ? dice.Range(-3.9f, -3.35f) : dice.Range(-3.5f, -0.5f);
                Tuft(grass, new Vector3(x, Dune(x, z), z), dice.Range(0.4f, 0.8f), dice, dice.Pick(low), dice.Pick(high));
            }
            grass.Spawn("Tufts", Root, Light.Plants(new Vector3(0.12f, 0f, 0.03f), 2.2f));
        }

        void BuildSky(Dice dice)
        {
            crows = new Flyer[4];
            Material feathers = Light.Plants(Vector3.zero, 0f);
            for (int i = 0; i < crows.Length; i++) crows[i] = Flyer.Bird(Root, feathers, 1f - i * 0.08f, Look.Hex(0x23212B), Look.Hex(0x34323F), Look.Hex(0x15141B), Look.Hex(0x4A4650));

            // Sand blowing low across the ground.
            dust = new Transform[5];
            dustSkin = new Material[dust.Length];
            for (int i = 0; i < dust.Length; i++)
            {
                var pieces = new System.Collections.Generic.List<Vector4>();
                for (int k = 0; k < 4; k++) pieces.Add(new Vector4(dice.Range(-0.9f, 0.9f), dice.Range(-0.05f, 0.15f), dice.Range(-0.3f, 0.3f), dice.Range(1.3f, 2.1f)));
                dustSkin[i] = Mist("Dust " + i, pieces, dice, new Color(1f, 0.93f, 0.8f), new Color(0.93f, 0.8f, 0.63f), 0.34f);
                dust[i] = Root.Find("Dust " + i);
            }
            Skirt(dice, new Color(1f, 0.92f, 0.88f), new Color(0.94f, 0.75f, 0.7f), Depth, 0.95f);
        }

        public static void Cactus(MeshKit kit, Vector3 foot, float size)
        {
            kit.Place(foot, Quaternion.identity, size);
            Color c = Look.Hex(0x4F8A55), tip = Look.Hex(0x74AE66);
            Limb(kit, Vector3.zero, new Vector3(0f, 2f, 0f), 0.24f, c, tip);
            Limb(kit, new Vector3(0f, 0.75f, 0f), new Vector3(-0.58f, 0.75f, 0f), 0.15f, c, c);
            Limb(kit, new Vector3(-0.58f, 0.75f, 0f), new Vector3(-0.58f, 1.35f, 0f), 0.15f, c, tip);
            Limb(kit, new Vector3(0f, 0.6f, 0f), new Vector3(0.58f, 0.6f, 0f), 0.15f, c, c);
            Limb(kit, new Vector3(0.58f, 0.6f, 0f), new Vector3(0.58f, 1.1f, 0f), 0.15f, c, tip);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                kit.Tube(new Vector3(Mathf.Cos(a) * 0.235f, 0f, Mathf.Sin(a) * 0.235f), new Vector3(Mathf.Cos(a) * 0.235f, 1.95f, Mathf.Sin(a) * 0.235f), 0.025f, Look.Hex(0x3B6E46), 4);
            }
            kit.Ball(new Vector3(0f, 2.24f, 0f), 0.1f, Look.Hex(0xF07BA0), 8);
            kit.At = Matrix4x4.identity;
        }

        static void Limb(MeshKit kit, Vector3 a, Vector3 b, float r, Color from, Color to)
        {
            kit.Tube(a, b, r, r, 12, from, to);
            kit.Ball(b, r, to, 12);
        }

        /// <summary>A loose ball of dry twigs, about one unit wide.</summary>
        public static Mesh Tumbleweed(Dice dice)
        {
            var kit = new MeshKit();
            Color[] twigs = { Look.Hex(0xA87B47), Look.Hex(0x8C6238), Look.Hex(0xC39A5F), Look.Hex(0x74502F) };
            for (int i = 0; i < 26; i++)
            {
                Quaternion tilt = Quaternion.Euler(dice.Range(0f, 360f), dice.Range(0f, 360f), 0f);
                float r = dice.Range(0.24f, 0.5f), start = dice.Range(0f, 6f), wobble = dice.Range(0.02f, 0.08f);
                Color c = dice.Pick(twigs);
                Vector3 last = Vector3.zero;
                for (int k = 0; k <= 11; k++)
                {
                    float a = start + k * 0.42f;
                    Vector3 p = tilt * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(k * 1.9f) * wobble, Mathf.Sin(a) * r);
                    if (k > 0) kit.Tube(last, p, 0.017f, c, 4);
                    last = p;
                }
            }
            return kit.Build("Tumbleweed");
        }

        void BuildTumbleweeds(Dice dice)
        {
            Mesh mesh = Tumbleweed(dice);
            weeds = new Transform[4];
            weedLane = new[] { 1.6f, -0.2f, -2.7f, 0.7f };
            for (int i = 0; i < weeds.Length; i++) weeds[i] = Copy("Tumbleweed", mesh, Root);
        }

        Transform Copy(string name, Mesh mesh, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Solid, Shadow };
            return go.transform;
        }

        /// <summary>The engine, the coal tender and two passenger cars, each facing forward and about two units long.</summary>
        public static MeshKit[] TrainCars()
        {
            Color black = Look.Hex(0x2B2D36), red = Look.Hex(0xB3322B), gold = Look.Hex(0xE8B647), green = Look.Hex(0x2E6B57), wood = Look.Hex(0x9A6237);
            var cars = new MeshKit[4];

            var kit = new MeshKit(); // engine, facing forward
            kit.Box(new Vector3(0f, 0.36f, 0f), new Vector3(0.72f, 0.14f, 1.9f), red);
            kit.Tube(new Vector3(0f, 0.74f, -0.35f), new Vector3(0f, 0.74f, 0.85f), 0.33f, black, 18);
            kit.Tube(new Vector3(0f, 0.74f, 0.85f), new Vector3(0f, 0.74f, 0.93f), 0.35f, gold, 18);
            kit.Tube(new Vector3(0f, 0.74f, 0.92f), new Vector3(0f, 0.74f, 0.96f), 0.26f, black, 18);
            kit.Tube(new Vector3(0f, 0.74f, 0.1f), new Vector3(0f, 0.74f, 0.16f), 0.345f, gold, 18);
            kit.Tube(new Vector3(0f, 1f, 0.62f), new Vector3(0f, 1.35f, 0.62f), 0.1f, 0.12f, 12, black, black);
            kit.Tube(new Vector3(0f, 1.35f, 0.62f), new Vector3(0f, 1.62f, 0.62f), 0.13f, 0.28f, 12, black, black);
            kit.Tube(new Vector3(0f, 1.62f, 0.62f), new Vector3(0f, 1.68f, 0.62f), 0.29f, red, 12);
            kit.Ball(new Vector3(0f, 1.08f, 0.1f), 0.15f, gold, 12);
            kit.Box(new Vector3(0f, 0.9f, -0.65f), new Vector3(0.8f, 0.95f, 0.62f), red);
            kit.Box(new Vector3(0f, 1.42f, -0.65f), new Vector3(0.95f, 0.09f, 0.82f), black);
            kit.Glow = 0.8f;
            kit.Box(new Vector3(0f, 1.12f, -0.65f), new Vector3(0.82f, 0.28f, 0.34f), Look.Hex(0xFFE08A));
            kit.Tube(new Vector3(0f, 1.2f, 0.85f), new Vector3(0f, 1.2f, 1f), 0.13f, Look.Hex(0xFFF2B0), 12);
            kit.Glow = 0f;
            for (int i = -3; i <= 3; i++) kit.Tube(new Vector3(i * 0.05f, 0.42f, 0.95f), new Vector3(i * 0.12f, 0.1f, 1.32f), 0.03f, i % 2 == 0 ? red : gold, 5);
            Wheels(kit, gold, 0.26f, -0.6f, 0f);
            Wheels(kit, gold, 0.18f, 0.5f, 0.85f);
            cars[0] = kit;

            kit = new MeshKit(); // coal tender
            kit.Box(new Vector3(0f, 0.62f, 0f), new Vector3(0.74f, 0.55f, 1f), green);
            kit.Box(new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.06f, 1.06f), gold);
            var dice = new Dice(5);
            for (int i = 0; i < 26; i++)
            {
                kit.Place(new Vector3(dice.Range(-0.3f, 0.3f), 0.95f, dice.Range(-0.42f, 0.42f)), Quaternion.Euler(dice.Range(0f, 90f), dice.Range(0f, 90f), 0f));
                kit.Box(Vector3.zero, Vector3.one * 0.18f, black);
            }
            kit.At = Matrix4x4.identity;
            Wheels(kit, gold, 0.18f, -0.3f, 0.3f);
            cars[1] = kit;

            for (int c = 2; c < 4; c++)
            {
                kit = new MeshKit(); // passenger cars
                Color paint = c == 2 ? wood : green;
                kit.Surface = Surface.Wood;
                kit.Box(new Vector3(0f, 0.78f, 0f), new Vector3(0.78f, 0.82f, 1.5f), paint);
                kit.Box(new Vector3(0f, 1.23f, 0f), new Vector3(0.9f, 0.09f, 1.64f), Look.Tone(paint, 0.6f));
                kit.Box(new Vector3(0f, 1.31f, 0f), new Vector3(0.5f, 0.1f, 1.5f), Look.Tone(paint, 0.75f));
                kit.Box(new Vector3(0f, 0.62f, 0f), new Vector3(0.8f, 0.05f, 1.52f), gold);
                kit.Surface = Surface.Plain;
                kit.Glow = 0.8f;
                for (int i = -1; i <= 1; i++) kit.Box(new Vector3(0f, 0.93f, i * 0.46f), new Vector3(0.8f, 0.28f, 0.27f), Look.Hex(0xFFE08A));
                kit.Glow = 0f;
                Wheels(kit, gold, 0.18f, -0.5f, 0.5f);
                cars[c] = kit;
            }
            return cars;
        }

        void BuildTrain()
        {
            string[] names = { "Engine", "Tender", "Passenger car", "Passenger car" };
            MeshKit[] shapes = TrainCars();
            cars = new Transform[shapes.Length];
            for (int i = 0; i < cars.Length; i++) cars[i] = shapes[i].Spawn(names[i], Root, Solid, Shadow);

            var kit = new MeshKit();
            kit.Ball(Vector3.zero, 0.3f, Look.Hex(0xF3ECE6, 0.75f), 12);
            Mesh puff = kit.Build("Smoke");
            smoke = new Transform[14];
            smokeSkin = new Material[smoke.Length];
            smokeAge = new float[smoke.Length];
            for (int i = 0; i < smoke.Length; i++)
            {
                smokeSkin[i] = Light.Glass();
                smoke[i] = Copy("Smoke", puff, Root);
                smoke[i].GetComponent<MeshRenderer>().sharedMaterials = new[] { smokeSkin[i] };
                smoke[i].gameObject.SetActive(false);
            }
        }

        static void Wheels(MeshKit kit, Color hub, float r, params float[] at)
        {
            foreach (float z in at)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    kit.Tube(new Vector3(s * 0.34f, r, z), new Vector3(s * 0.43f, r, z), r, Look.Hex(0x23242C), 14);
                    kit.Tube(new Vector3(s * 0.43f, r, z), new Vector3(s * 0.45f, r, z), r * 0.45f, hub, 10);
                }
            }
        }

        public override void Tick(float time, float dt)
        {
            MoveWeeds(time);
            MoveTrain(time, dt);
            for (int i = 0; i < crows.Length; i++) crows[i].Circle(new Vector3(3f, 2.1f + i * 0.28f, 0.9f), 1.9f - i * 0.22f, 1.3f - i * 0.12f, -0.62f - i * 0.05f, time, i * 1.6f);
            for (int i = 0; i < dust.Length; i++)
            {
                float t = Mathf.Repeat(time * (0.055f + i * 0.007f) + i * 0.23f, 1f);
                dust[i].localPosition = new Vector3(Mathf.Lerp(-4.6f, 5.2f, t), 0.3f, 2.9f - i * 1.45f);
                Look.Fade(dustSkin[i], Mathf.Sin(t * Mathf.PI));
            }
        }

        void MoveWeeds(float time)
        {
            float half = Size.x / 2f;
            for (int i = 0; i < weeds.Length; i++)
            {
                const float r = 0.36f;
                float speed = 1.25f + i * 0.22f;
                float x = Mathf.Repeat(time * speed + i * 3.1f, Size.x + 1.5f) - half;
                // Grow in at one edge and shrink away at the other. The gap keeps them from arriving together.
                float size = Mathf.Clamp01((x + half) * 2f) * Mathf.Clamp01((half - x) * 2f);
                float bounce = Mathf.Abs(Mathf.Sin(time * 2.6f + i * 1.3f)) * 0.28f;
                float overRails = Mathf.Clamp01(1.3f - Mathf.Abs(x - RailX)) * (0.3f + Bank) + Dune(x, weedLane[i]);
                weeds[i].localPosition = new Vector3(x, r * size + bounce + overRails, weedLane[i] + Mathf.Sin(time * 0.6f + i) * 0.25f);
                weeds[i].localScale = Vector3.one * (0.75f * size);
                weeds[i].localRotation = Quaternion.Euler(0f, 0f, -x / r * Mathf.Rad2Deg) * Quaternion.Euler(i * 40f, i * 70f, 0f);
                weeds[i].gameObject.SetActive(size > 0.01f);
            }
        }

        void MoveTrain(float time, float dt)
        {
            float half = Size.y / 2f;
            float since = Mathf.Repeat(time - FirstTrain, TrainEvery);
            bool running = time >= FirstTrain;
            float[] behind = { 0f, 1.62f, 3.05f, 4.8f };
            for (int i = 0; i < cars.Length; i++)
            {
                float z = half - 0.2f - (since * TrainSpeed - behind[i]);
                float size = Mathf.Clamp01((half - z) * 1.4f) * Mathf.Clamp01((z + half) * 1.4f);
                bool show = running && size > 0.01f;
                cars[i].gameObject.SetActive(show);
                if (!show) continue;
                float rattle = Mathf.Sin(time * 21f + i * 2f) * 0.012f;
                cars[i].localPosition = new Vector3(RailX, 0.19f + Bank + rattle, z);
                cars[i].localRotation = Quaternion.Euler(0f, 180f, rattle * 60f);
                cars[i].localScale = Vector3.one * size;
            }

            untilSmoke -= dt;
            if (cars[0].gameObject.activeSelf && untilSmoke <= 0f)
            {
                untilSmoke = 0.17f;
                smokeAge[nextSmoke] = 0.0001f;
                smoke[nextSmoke].localPosition = cars[0].localPosition + new Vector3(0f, 1.75f * cars[0].localScale.x, -0.62f * cars[0].localScale.x);
                smoke[nextSmoke].gameObject.SetActive(true);
                nextSmoke = (nextSmoke + 1) % smoke.Length;
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                if (smokeAge[i] <= 0f) continue;
                smokeAge[i] += dt / 2f;
                float age = smokeAge[i];
                smoke[i].localPosition += new Vector3(0.35f, 0.75f, 0.3f) * dt;
                smoke[i].localScale = Vector3.one * (0.55f + age * 1.6f);
                Look.Fade(smokeSkin[i], Mathf.Clamp01(1f - age));
                if (age < 1f) continue;
                smokeAge[i] = 0f;
                smoke[i].gameObject.SetActive(false);
            }
        }
    }
}
