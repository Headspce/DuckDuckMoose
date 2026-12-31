using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Level 1: a block of foamy sea with a pitted rock arch, a turtle, and a deck chair in the shade of an umbrella.</summary>
    public class CozyCove : World
    {
        const float Depth = 2.1f;
        const float WaveSize = 0.08f;

        /// <summary>The rock, from the shelf with the chair, up over the arch and down to the headland. The last number is how thick it is.</summary>
        static readonly Vector4[] Spine =
        {
            new Vector4(-4.5f, -0.75f, 2.75f, 0.35f), new Vector4(-3.5f, -0.4f, 2.8f, 0.85f), new Vector4(-2.5f, -0.2f, 2.8f, 0.95f), new Vector4(-1.65f, 0.55f, 2.9f, 0.8f),
            new Vector4(-1.05f, 1.75f, 2.8f, 0.68f), new Vector4(-0.05f, 2.75f, 2.45f, 0.58f), new Vector4(1.1f, 2.5f, 1.9f, 0.62f), new Vector4(1.75f, 1.35f, 1.2f, 0.85f),
            new Vector4(2f, 0.35f, 0.4f, 1.25f), new Vector4(1.95f, -0.35f, -0.6f, 1.45f), new Vector4(1.6f, -0.95f, -1.6f, 1.1f), new Vector4(1.2f, -1.3f, -2.3f, 0.4f)
        };

        static readonly Vector2 Perch = new Vector2(1.9f, -1.15f);
        float perch;
        readonly List<Vector2> waterline = new List<Vector2>();
        Transform ball, turtle, leftFlipper, rightFlipper, leftFoot, rightFoot, canopy;
        Transform[] fish, stars;
        Flyer[] gulls;
        Material water;

        protected override void Setup()
        {
            SkyName = "SkyCove";
            Light.SunDirection = new Vector3(0.5f, -0.78f, 0.36f);
            Light.Sun = new Color(0.66f, 0.6f, 0.47f);
            Light.Above = new Color(0.64f, 0.7f, 0.76f);
            Light.Below = new Color(0.36f, 0.42f, 0.46f);
        }

        protected override void Build()
        {
            var dice = new Dice(11);
            BuildSeabed(dice);
            BuildRock(dice);
            BuildUmbrella();
            BuildChair();
            BuildBall();
            BuildTurtle();
            BuildStarfish();
            BuildFish();
            BuildWater();
            gulls = new Flyer[3];
            Material feathers = Light.Plants(Vector3.zero, 0f);
            for (int i = 0; i < gulls.Length; i++) gulls[i] = Flyer.Bird(Root, feathers, 1.15f - i * 0.12f, Look.Hex(0xFFFFFF), Look.Hex(0xD5DEE6), Look.Hex(0x4A5560), Look.Hex(0xF5A63A));
            Skirt(dice, new Color(1f, 1f, 1f), new Color(0.72f, 0.82f, 0.93f), Depth).renderQueue = 2990;
        }

        float Seabed(float x, float z)
        {
            return -Depth + 0.05f + Inside(x, z) * 0.16f * (0.5f + Sculpt.Fbm(new Vector3(x, 0f, z) * 0.9f, 3));
        }

        void BuildSeabed(Dice dice)
        {
            var kit = new MeshKit();
            Color sand = Look.Hex(0xF3E2BE), wet = Look.Hex(0xB9A582);
            Ground(kit, 60, 46, Seabed, (x, z) => Color.Lerp(wet, sand, 0.7f + Sculpt.Fbm(new Vector3(x, 5f, z), 3)));
            kit.Spawn("Sand", Root, Light.Covered("SandPhoto", 0.22f, 0.22f));

            var reef = new MeshKit { Surface = Surface.Soil };
            Color[] coral = { Look.Hex(0xFF7F6E), Look.Hex(0xFFB05C), Look.Hex(0xE86FA8), Look.Hex(0xB57BE0) };
            Vector3[] spots = { new Vector3(-4.2f, 0f, -3.3f), new Vector3(-1.2f, 0f, -3.5f), new Vector3(2.4f, 0f, -3.4f), new Vector3(4.7f, 0f, 0.6f), new Vector3(4.6f, 0f, 2.4f) };
            foreach (Vector3 spot in spots)
            {
                Color c = dice.Pick(coral);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 foot = spot + new Vector3(dice.Range(-0.3f, 0.3f), -Depth, dice.Range(-0.25f, 0.25f));
                    Vector3 tip = foot + new Vector3(dice.Range(-0.4f, 0.4f), dice.Range(0.6f, 1.2f), dice.Range(-0.3f, 0.3f));
                    reef.Tube(foot, tip, 0.1f, 0.06f, 7, Look.Tone(c, 0.8f), c);
                    reef.Ball(tip, 0.1f, Look.Tone(c, 1.15f), 8);
                }
            }
            reef.Spawn("Coral", Root, Solid);

            var weed = new MeshKit();
            for (int i = 0; i < 110; i++)
            {
                float x = dice.Range(-4.9f, 4.9f), z = dice.Chance(0.75f) ? dice.Range(-3.8f, -3f) : dice.Range(-3f, 3.5f);
                Vector3 root = new Vector3(x, -Depth, z);
                weed.Blade(root, new Vector3(0.05f, 0f, 0.02f), root + new Vector3(dice.Range(-0.1f, 0.1f), dice.Range(0.5f, 1.3f), 0f), Look.Hex(0x1E7A4C), Look.Hex(0x7CDC7A), 1f);
            }
            weed.Spawn("Seaweed", Root, Light.Plants(new Vector3(0.16f, 0f, 0.05f), 1.2f));
        }

        /// <summary>A smooth curve through the spine.</summary>
        static Vector4 Along(float t)
        {
            float s = Mathf.Clamp01(t) * (Spine.Length - 1);
            int i = Mathf.Min((int)s, Spine.Length - 2);
            float f = s - i;
            Vector4 a = Spine[Mathf.Max(i - 1, 0)], b = Spine[i], c = Spine[i + 1], d = Spine[Mathf.Min(i + 2, Spine.Length - 1)];
            return (b * 2f + (c - a) * f + (a * 2f - b * 5f + c * 4f - d) * (f * f) + (b * 3f - a - c * 3f + d) * (f * f * f)) * 0.5f;
        }

        void BuildRock(Dice dice)
        {
            const int around = 130, along = 260;
            var p = new Vector3[around + 1, along + 1];
            var c = new Color[around + 1, along + 1];
            Color pale = Look.Hex(0xF4E6C2), ochre = Look.Hex(0xCBA564), pit = Look.Hex(0x4E3F2C), weed = Look.Hex(0x5F6A3A), wet = Look.Hex(0x6B5B45);
            Vector3 flat = new Vector3(0.63f, 0f, 0.78f);
            for (int k = 0; k <= along; k++)
            {
                float t = (float)k / along;
                Vector4 here = Along(t);
                Vector3 middle = here, heading = ((Vector3)(Along(t + 0.004f) - Along(t - 0.004f))).normalized;
                Vector3 u = (flat - heading * Vector3.Dot(flat, heading)).normalized, v = Vector3.Cross(heading, u);
                // Closes to a point at both ends, under water.
                float girth = here.w * Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1f - t) * 12f) + 0.03f;
                for (int i = 0; i <= around; i++)
                {
                    float a = (i % around) * Mathf.PI * 2f / around;
                    Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a), at = middle + d * here.w;
                    float lumps = Sculpt.Fbm(at * 0.95f, 3), crags = Sculpt.Ridge(at * 1.5f + Vector3.one * 7f, 4), holes = Sculpt.Fbm(at * 3.6f, 3);
                    float push = 1f + 0.55f * lumps + 0.55f * (crags - 0.45f) + 0.14f * holes;
                    p[i, k] = middle + d * (girth * push);
                    float y = p[i, k].y;
                    Color rock = Color.Lerp(ochre, pale, Mathf.Clamp01(0.45f + lumps * 1.1f + d.y * 0.4f));
                    rock = Color.Lerp(rock, pit, Mathf.Clamp01((0.36f - crags) * 3.4f - holes * 1.3f));
                    // Green and damp where the sea reaches it.
                    rock = Color.Lerp(rock, weed, 0.75f * Mathf.Clamp01(1.4f - Mathf.Abs(y - 0.34f) * 5f + holes * 1.5f));
                    rock = Color.Lerp(rock, wet, 0.8f * Mathf.Clamp01((0.2f - y) * 6f));
                    c[i, k] = rock;
                    if (y > perch && new Vector2(p[i, k].x - Perch.x, p[i, k].z - Perch.y).magnitude < 0.2f) perch = y;
                    if (Mathf.Abs(y) < 0.12f && i % 3 == 0) waterline.Add(new Vector2(p[i, k].x, p[i, k].z));
                }
            }
            var kit = new MeshKit();
            kit.Sheet(p, c, flat);
            // Boulders broken off the headland, and what holds it all up below the water.
            Vector4[] loose = { new Vector4(3.3f, -0.12f, -1.5f, 0.42f), new Vector4(0.35f, -0.15f, -1.4f, 0.36f), new Vector4(-1f, -0.15f, 1.75f, 0.38f), new Vector4(0.65f, -0.12f, 1.35f, 0.34f), new Vector4(2.7f, -0.2f, -2.1f, 0.3f) };
            foreach (Vector4 l in loose)
            {
                kit.Rock(l, new Vector3(1.25f, 0.95f, 1.05f) * l.w, Look.Tone(ochre, 1.05f), dice, 26);
                for (int i = 0; i < 14; i++)
                {
                    float a = i * Mathf.PI / 7f;
                    waterline.Add(new Vector2(l.x + Mathf.Cos(a) * l.w * 1.05f, l.z + Mathf.Sin(a) * l.w * 0.95f));
                }
            }
            kit.Spawn("Rock arch", Root, Light.Covered("RockPhoto", 0.42f, 0.42f, 0.85f, 1.3f), Shadow);
            kit = new MeshKit();
            kit.Rock(new Vector3(1.9f, -1.6f, -0.6f), new Vector3(1.4f, 0.55f, 1.2f), wet, dice, 24);
            kit.Rock(new Vector3(-3f, -1.6f, 2.8f), new Vector3(1f, 0.55f, 0.7f), wet, dice, 24);
            kit.Spawn("Rock under water", Root, Light.Covered("RockPhoto", 0.42f, 0.42f));
        }

        void BuildUmbrella()
        {
            Color[] rainbow = { Look.Hex(0xF05A9C), Look.Hex(0xF4F6FA), Look.Hex(0xF2574C), Look.Hex(0x3FB650), Look.Hex(0x2F62D9), Look.Hex(0xFFD23E), Look.Hex(0xA95BE0), Look.Hex(0xFF9A3C) };
            var kit = new MeshKit();
            const float r = 1.05f, tall = 1.75f;
            for (int s = 0; s < 8; s++)
            {
                for (int i = 0; i < 6; i++)
                {
                    float f0 = (s + i / 6f) * Mathf.PI / 4f, f1 = (s + (i + 1) / 6f) * Mathf.PI / 4f;
                    // Cloth sags a little between the ribs.
                    float sag0 = Mathf.Sin(i / 6f * Mathf.PI) * 0.05f, sag1 = Mathf.Sin((i + 1) / 6f * Mathf.PI) * 0.05f;
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k / 7f, b = (k + 1) / 7f;
                        kit.Quad(Cloth(f0, a, sag0), Cloth(f1, a, sag1), Cloth(f1, b, sag1), Cloth(f0, b, sag0), Cloth(f0, b, 0f) - new Vector3(0f, tall - 1f, 0f), Look.Tone(rainbow[s], 1.05f - 0.12f * b));
                    }
                    Vector3 e0 = Cloth(f0, 1f, sag0), e1 = Cloth(f1, 1f, sag1);
                    kit.Quad(e0, e1, e1 + Vector3.down * (0.09f + sag1), e0 + Vector3.down * (0.09f + sag0), new Vector3(e0.x, 0f, e0.z), Look.Tone(rainbow[s], 0.86f));
                }
                Vector3 rib = Cloth(s * Mathf.PI / 4f, 1f, 0f);
                kit.Tube(new Vector3(0f, tall - 0.42f, 0f), Vector3.Lerp(new Vector3(0f, tall, 0f), rib, 0.6f) + Vector3.down * 0.04f, 0.012f, Look.Hex(0xD9DDE2), 4);
            }
            kit.Tube(new Vector3(0f, -0.4f, 0f), new Vector3(0f, tall + 0.06f, 0f), 0.035f, Look.Hex(0xF2F2EE), 10);
            kit.Ball(new Vector3(0f, tall + 0.08f, 0f), 0.06f, Look.Hex(0xFFD23E), 10);
            canopy = kit.Spawn("Umbrella", Root, Light.Plants(Vector3.zero, 0f), Shadow);
            canopy.localPosition = new Vector3(-3.75f, 0.35f, 2.95f);

            Vector3 Cloth(float angle, float reach, float sag)
            {
                return new Vector3(Mathf.Cos(angle) * r * reach, tall - 0.42f * reach * reach - sag * reach, Mathf.Sin(angle) * r * reach);
            }
        }

        void BuildChair()
        {
            var kit = new MeshKit();
            Color wood = Look.Hex(0xC79A66), cream = Look.Hex(0xFFFAF0), stripe = Look.Hex(0x4C8FD6);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.33f;
                kit.Tube(new Vector3(x, 0f, 0.42f), new Vector3(x, 1.02f, -0.42f) + Vector3.forward * 0.95f, 0.028f, wood, 7);
                kit.Tube(new Vector3(x * 0.92f, 0f, 0.5f), new Vector3(x * 0.92f, 0.42f, -0.42f), 0.028f, wood, 7);
                kit.Tube(new Vector3(x * 1.06f, 0f, -0.32f), new Vector3(x * 1.06f, 0.6f, 0.5f), 0.022f, wood, 7);
            }
            Vector3 front = new Vector3(0f, 0.42f, -0.42f), top = new Vector3(0f, 1.02f, 0.53f);
            foreach (Vector3 bar in new[] { front, top, new Vector3(0f, 0.02f, 0.44f), new Vector3(0f, 0.02f, -0.32f) })
                kit.Tube(bar + Vector3.left * 0.36f, bar + Vector3.right * 0.36f, 0.026f, wood, 7);
            for (int k = 0; k < 14; k++)
            {
                Vector3 a = Seat(k / 14f), b = Seat((k + 1) / 14f);
                for (int i = 0; i < 9; i++)
                {
                    Vector3 l = Vector3.right * Mathf.Lerp(-0.3f, 0.3f, i / 9f), m = Vector3.right * Mathf.Lerp(-0.3f, 0.3f, (i + 1) / 9f);
                    kit.Quad(a + l, a + m, b + m, b + l, Vector3.up + Vector3.back, i % 2 == 0 ? cream : stripe);
                }
            }
            Transform chair = kit.Spawn("Deck chair", Root, Light.Plants(Vector3.zero, 0f), Shadow);
            chair.localPosition = new Vector3(-2.7f, 0.5f, 2.55f);
            chair.localRotation = Quaternion.Euler(0f, 24f, 0f);
            chair.localScale = Vector3.one * 1.15f;

            Vector3 Seat(float t)
            {
                return Vector3.Lerp(front, top, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.27f);
            }
        }

        void BuildBall()
        {
            Color[] stripes = { Look.Hex(0xFFFFFF), Look.Hex(0xFF5A4F), Look.Hex(0xFFFFFF), Look.Hex(0xFFCE3A), Look.Hex(0xFFFFFF), Look.Hex(0x2E9BE6) };
            var kit = new MeshKit();
            const float r = 0.5f;
            // Each stripe is its own slice so the edges stay crisp.
            for (int s = 0; s < 6; s++)
            {
                for (int i = 0; i < 5; i++)
                {
                    for (int k = 0; k < 16; k++)
                    {
                        float a0 = (s + i / 5f) * Mathf.PI / 3f, a1 = (s + (i + 1) / 5f) * Mathf.PI / 3f;
                        float b0 = (k / 16f - 0.5f) * Mathf.PI, b1 = ((k + 1) / 16f - 0.5f) * Mathf.PI;
                        Vector3 p = Around(a0, b0), q = Around(a1, b0), u = Around(a1, b1), v = Around(a0, b1);
                        Color c = k < 1 || k > 14 ? Color.white : stripes[s];
                        kit.Quad(p * r, q * r, u * r, v * r, p + q + u + v, c);
                    }
                }
            }
            ball = kit.Spawn("Beach ball", Root, Solid, Shadow);
        }

        static Vector3 Around(float a, float b)
        {
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
        }

        /// <summary>A sea turtle about a unit and a half long, facing forward. Its limbs come back right, left, back right, back left.</summary>
        public static Transform MakeTurtle(Transform parent, Look light, Material solid, Transform[] limbs)
        {
            var kit = new MeshKit();
            Color skin = Look.Hex(0xC9B27A), scale = Look.Hex(0x6E5B36), amber = Look.Hex(0xE09A3C), umber = Look.Hex(0x7A3F1E), cream = Look.Hex(0xF3DFA8), belly = Look.Hex(0xF0E2B8);
            // Plates across the shell: each spot takes the colour of its nearest plate, dark along the joins.
            var plates = new List<Vector2>();
            for (int i = -2; i <= 2; i++) plates.Add(new Vector2(0f, i * 0.24f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++) plates.Add(new Vector2(s * 0.27f, -0.36f + i * 0.24f));
                for (int i = 0; i < 6; i++) plates.Add(new Vector2(s * (0.5f - Mathf.Abs(i - 2.5f) * 0.05f), -0.5f + i * 0.2f));
            }
            kit.Ball(new Vector3(0f, 0.02f, 0f), new Vector3(0.52f, 0.27f, 0.64f), 64, 32, (u, v) =>
            {
                float b = (v - 0.5f) * Mathf.PI, a = u * Mathf.PI * 2f;
                if (v < 0.45f) return belly;
                var at = new Vector2(Mathf.Cos(a) * Mathf.Cos(b) * 0.52f, Mathf.Sin(a) * Mathf.Cos(b) * 0.64f);
                float first = 9f, second = 9f;
                int plate = 0;
                for (int i = 0; i < plates.Count; i++)
                {
                    float d = (plates[i] - at).magnitude;
                    if (d < first) { second = first; first = d; plate = i; }
                    else if (d < second) second = d;
                }
                float ray = Mathf.Sin(Mathf.Atan2(at.y - plates[plate].y, at.x - plates[plate].x) * 5f + plate);
                Color c = Color.Lerp(umber, amber, Mathf.Clamp01(0.55f + ray * 0.4f - first * 1.2f));
                return Color.Lerp(cream, c, Mathf.Clamp01((second - first) * 22f - 0.15f));
            });
            kit.Ball(new Vector3(0f, 0.04f, 0.84f), new Vector3(0.14f, 0.12f, 0.2f), 18, 12, (u, v) => Sculpt.Noise(new Vector3(u * 14f, v * 9f, 3f)) > 0.05f ? scale : skin);
            kit.Tube(new Vector3(0f, 0.01f, 0.5f), new Vector3(0f, 0.04f, 0.8f), 0.13f, 0.1f, 12, skin, skin);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Ball(new Vector3(s * 0.1f, 0.09f, 0.93f), 0.032f, Look.Hex(0x14110F), 8);
                kit.Ball(new Vector3(s * 0.115f, 0.1f, 0.945f), 0.01f, Color.white, 6);
            }
            kit.Tube(new Vector3(0f, 0f, -0.58f), new Vector3(0f, -0.02f, -0.78f), 0.05f, 0.01f, 8, skin, skin);
            Transform turtle = kit.Spawn("Turtle", parent, solid);

            Mesh Flipper(float length, float width)
            {
                var f = new MeshKit();
                const int n = 10;
                var p = new Vector3[n + 1, 5];
                var c = new Color[n + 1, 5];
                for (int i = 0; i <= n; i++)
                {
                    float t = (float)i / n, w = width * Mathf.Sin(Mathf.Pow(t * 0.93f + 0.07f, 0.7f) * Mathf.PI);
                    Vector3 m = new Vector3(length * t, 0f, -0.55f * length * t * t);
                    for (int k = 0; k < 5; k++)
                    {
                        p[i, k] = m + new Vector3(0.3f, 0f, 1f).normalized * (w * (k / 2f - 1f)) + Vector3.up * (0.03f * (1f - Mathf.Abs(k - 2f) / 2f));
                        c[i, k] = Sculpt.Noise(p[i, k] * 11f) > 0f ? scale : k == 0 || k == 4 ? cream : skin;
                    }
                }
                f.Sheet(p, c, Vector3.up);
                return f.Build("Flipper");
            }
            Mesh big = Flipper(0.78f, 0.14f), small = Flipper(0.36f, 0.11f);
            Material both = light.Plants(Vector3.zero, 0f);
            limbs[0] = Limb(turtle, big, both, new Vector3(0.36f, 0f, 0.42f), 1f);
            limbs[1] = Limb(turtle, big, both, new Vector3(-0.36f, 0f, 0.42f), -1f);
            limbs[2] = Limb(turtle, small, both, new Vector3(0.3f, -0.02f, -0.5f), 1f);
            limbs[3] = Limb(turtle, small, both, new Vector3(-0.3f, -0.02f, -0.5f), -1f);
            return turtle;
        }

        void BuildTurtle()
        {
            var limbs = new Transform[4];
            turtle = MakeTurtle(Root, Light, Solid, limbs);
            rightFlipper = limbs[0];
            leftFlipper = limbs[1];
            rightFoot = limbs[2];
            leftFoot = limbs[3];
        }

        static Transform Limb(Transform turtle, Mesh mesh, Material skin, Vector3 at, float side)
        {
            var go = new GameObject("Flipper");
            go.transform.SetParent(turtle, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(side, 1f, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return go.transform;
        }

        void BuildStarfish()
        {
            Color[] bright = { Look.Hex(0xFFB55A), Look.Hex(0xF7E3B0), Look.Hex(0xFF7E63) };
            stars = new Transform[bright.Length];
            for (int s = 0; s < stars.Length; s++)
            {
                var kit = new MeshKit { Surface = Surface.Sand };
                Color c = bright[s];
                for (int arm = 0; arm < 5; arm++)
                {
                    float a = arm * Mathf.PI * 0.4f;
                    Vector3 last = Vector3.up * 0.02f;
                    for (int i = 1; i <= 6; i++)
                    {
                        float t = i / 6f, bend = a + t * t * 0.35f * (arm % 2 == 0 ? 1f : -1f);
                        Vector3 p = new Vector3(Mathf.Cos(bend), 0f, Mathf.Sin(bend)) * (0.42f * t) + Vector3.up * (0.02f - 0.03f * t);
                        kit.Tube(last, p, 0.1f * (1f - (i - 1) / 7.5f), 0.1f * (1f - i / 7.5f), 9, Look.Tone(c, 0.96f), Look.Tone(c, 1f - 0.1f * t));
                        kit.Ball(Vector3.Lerp(last, p, 0.5f) + Vector3.up * (0.1f * (1f - i / 8f)), 0.018f, Look.Tone(c, 1.2f), 5);
                        last = p;
                    }
                }
                stars[s] = kit.Spawn("Starfish", Root, Solid);
            }
            // One has climbed onto the headland to dry in the sun.
            stars[2].localPosition = new Vector3(Perch.x, perch + 0.02f, Perch.y);
            stars[2].localRotation = Quaternion.Euler(-38f, 20f, 0f);
        }

        void BuildFish()
        {
            Color[] colors = { Look.Hex(0xFF8A2B), Look.Hex(0xFFD23E), Look.Hex(0xF45D8C), Look.Hex(0xFF8A2B), Look.Hex(0xB9F1FF), Look.Hex(0xFFD23E) };
            fish = new Transform[colors.Length];
            for (int i = 0; i < fish.Length; i++)
            {
                var kit = new MeshKit();
                Color c = colors[i];
                kit.Ball(Vector3.zero, new Vector3(0.07f, 0.13f, 0.22f), 12, 8, (u, v) => v > 0.6f ? Look.Tone(c, 0.85f) : c);
                kit.Tube(new Vector3(0f, 0f, -0.18f), new Vector3(0f, 0f, -0.36f), 0.02f, 0.12f, 4, c, Look.Tone(c, 0.85f));
                kit.Box(new Vector3(0f, 0.04f, 0.13f), new Vector3(0.14f, 0.04f, 0.04f), Look.Hex(0x1B1F3B));
                fish[i] = kit.Spawn("Fish", Root, Solid);
            }
        }

        void BuildWater()
        {
            float x = Size.x / 2f, z = Size.y / 2f;
            Color shallow = Look.Hex(0x3CC4CC), open = Look.Hex(0x2A9FBE), side = Look.Hex(0x35B9BF), floor = Look.Hex(0x12708E);
            var kit = new MeshKit { Glow = 1f };
            Vector3[] corners = { new Vector3(-x, 0f, z), new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z) };
            Vector3[] outward = { Vector3.left, Vector3.back, Vector3.right };
            for (int s = 0; s < 3; s++)
            {
                for (int i = 0; i < 48; i++)
                {
                    Vector3 a = Vector3.Lerp(corners[s], corners[s + 1], i / 48f), b = Vector3.Lerp(corners[s], corners[s + 1], (i + 1) / 48f);
                    Vector3 down = Vector3.down * Depth;
                    kit.Quad(a + down, b + down, b, a, outward[s], floor, floor, side, side, 0f, 0f, 1f, 1f);
                }
            }
            kit.Glow = 0f;
            kit.Bend = 1f;
            Ground(kit, 104, 80, (px, pz) => 0f, (px, pz) =>
            {
                float near = 9f;
                foreach (Vector2 w in waterline)
                {
                    float dx = w.x - px, dz = w.y - pz;
                    near = Mathf.Min(near, dx * dx + dz * dz);
                }
                Color c = Color.Lerp(open, shallow, Mathf.Clamp01(0.5f + Sculpt.Fbm(new Vector3(px, 8f, pz) * 0.5f, 3) * 1.4f));
                c.a = Mathf.Clamp01(1f - Mathf.Sqrt(near) / 1.1f);
                return c;
            });
            // The inside of the far walls, so the block stays deep blue instead of showing the clouds behind it.
            var lining = new MeshKit { Glow = 1f };
            Color deep = Look.Hex(0x1B86A0), high = Look.Hex(0x5CCBCF);
            Vector3[] around = { corners[0], corners[1], corners[2], corners[3], corners[0] };
            Vector3[] inward = { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            Vector3 bottom = Vector3.down * Depth, top = Vector3.down * (WaveSize + 0.03f);
            for (int s = 0; s < 4; s++)
                lining.Quad(around[s] + bottom, around[s + 1] + bottom, around[s + 1] + top, around[s] + top, inward[s], deep, deep, high, high, 0f, 0f, 0f, 0f);
            lining.Spawn("Far walls", Root, Solid);
            water = new Material(Resources.Load<Shader>("DDM_Water"));
            Light.Apply(water);
            water.SetTexture("_Photo", Look.Photo("WaterPhoto"));
            water.SetTexture("_Foam", Look.Photo("FoamPhoto"));
            water.SetVector("_Look", new Vector4(0f, WaveSize, 0f, 1f));
            water.SetVector("_Size", new Vector4(x, z, -Depth, 0f));
            for (int i = 0; i < 3 && i < Pucks.Length; i++) water.SetVector("_Ring" + i, new Vector4(Pucks[i].x, Pucks[i].z, 0.95f, 1f));
            kit.Spawn("Ocean", Root, water);
            // Shadows fall on the surface, so they have to come after it.
            water.renderQueue = 2980;
            Shadow.renderQueue = 2985;
            Shadow.SetVector("_Tint", new Vector4(0.01f, 0.2f, 0.32f, 0.26f));
            Shadow.SetVector("_Look", new Vector4(0f, Root.position.y + WaveSize + 0.02f, 0f, 1f));
        }

        float Swell(Vector3 p, float time)
        {
            return Look.Wave(Root.position.x + p.x, Root.position.z + p.z, time) * WaveSize;
        }

        public override void Tick(float time, float dt)
        {
            Vector3 p = new Vector3(-4.1f + Mathf.Sin(time * 0.3f) * 0.25f, 0f, 0.5f + Mathf.Cos(time * 0.23f) * 0.3f);
            p.y = 0.26f + Swell(p, time);
            ball.localPosition = p;
            ball.localRotation = Quaternion.Euler(24f + Mathf.Sin(time * 1.1f) * 9f, time * 9f, Mathf.Cos(time * 0.9f) * 9f - 20f);

            // The turtle paddles in a slow loop in front of the rock.
            float a = time * 0.16f + 1f;
            Vector3 at = TurtlePath(a), heading = TurtlePath(a + 0.03f) - at;
            at.y = -0.03f + Swell(at, time);
            turtle.localPosition = at;
            float stroke = Mathf.Sin(time * 1.5f);
            turtle.localRotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(-4f + Mathf.Cos(time * 1.5f) * 4f, 0f, -5f);
            rightFlipper.localRotation = Quaternion.Euler(0f, stroke * 26f, stroke * 22f);
            leftFlipper.localRotation = Quaternion.Euler(0f, -stroke * 26f, -stroke * 22f);
            rightFoot.localRotation = Quaternion.Euler(0f, 30f + Mathf.Sin(time * 1.5f + 2f) * 18f, 0f);
            leftFoot.localRotation = Quaternion.Euler(0f, -30f + Mathf.Sin(time * 1.5f + 2f) * 18f, 0f);
            water.SetVector("_Ring3", new Vector4(at.x, at.z, 0.85f, 0.8f));

            for (int i = 0; i < 2; i++)
            {
                Vector3 s = i == 0 ? new Vector3(-1.9f, 0f, -2.9f) : new Vector3(1.9f, 0f, -3.3f);
                s += new Vector3(Mathf.Sin(time * 0.31f + i * 2f), 0f, Mathf.Cos(time * 0.27f + i)) * 0.12f;
                s.y = 0.05f + Swell(s, time);
                stars[i].localPosition = s;
                stars[i].localRotation = Quaternion.Euler(Mathf.Sin(time * 0.9f + i) * 5f, time * 4f + i * 50f, Mathf.Cos(time * 0.8f + i) * 5f);
            }
            canopy.localRotation = Quaternion.Euler(-9f + Mathf.Sin(time * 0.9f) * 1.6f, time * 1.2f, 13f + Mathf.Sin(time * 0.7f) * 1.6f);

            for (int i = 0; i < fish.Length; i++)
            {
                float f = time * (0.28f + i * 0.035f) * (i % 2 == 0 ? 1f : -1f) + i * 1.9f;
                Vector3 spot = SwimPath(f, i);
                Vector3 ahead = SwimPath(f + (i % 2 == 0 ? 0.05f : -0.05f), i) - spot;
                fish[i].localPosition = spot;
                fish[i].localRotation = Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(0f, Mathf.Sin(time * 9f + i) * 14f, 0f);
            }
            for (int i = 0; i < gulls.Length; i++) gulls[i].Circle(new Vector3(0.6f, 3.6f + i * 0.35f, 1.4f), 3.6f - i * 0.5f, 1.7f, 0.42f + i * 0.05f, time, i * 1.3f);
        }

        static Vector3 TurtlePath(float a)
        {
            return new Vector3(-1.75f + Mathf.Cos(a) * 1.35f, 0f, -0.25f + Mathf.Sin(a) * 1.1f);
        }

        static Vector3 SwimPath(float a, int i)
        {
            return new Vector3(Mathf.Cos(a) * (4.9f - i * 0.1f), -0.65f - (i % 4) * 0.28f + Mathf.Sin(a * 3f) * 0.1f, Mathf.Sin(a) * (3.75f - i * 0.05f));
        }
    }
}
