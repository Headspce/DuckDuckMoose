using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// A cave under the lagoon, far off to the side of the bay where nobody can see it. It is dark until its gems wake.
    /// Small ones light up when someone comes near, and the moose has to crack the big ones open.
    /// </summary>
    public class GemCave
    {
        /// <summary>Where the pool you come up in lies.</summary>
        public static readonly Vector2 Pool = new Vector2(400f, 0f);
        const float West = 384f, East = 476f, South = -36f, North = 28f;

        public class Gem
        {
            public Vector3 At;
            public Color Color;
            public bool Big, Awake, Heart;
            public float Light;
            public Transform Dark, Bright, Shell, Halo;
            public Material HaloSkin;
        }

        public readonly List<Gem> Gems = new List<Gem>();
        public Gem Heart;
        public int Awake;
        public float Glow;

        readonly Transform root, heads;
        readonly Look light;
        readonly Stage stage;
        readonly Dice dice = new Dice(41);
        readonly Material crystal;

        // ---------------------------------------------------------------- Shape

        static readonly Vector3[] halls = { new Vector3(4f, 0f, 10f), new Vector3(27f, 8f, 11f), new Vector3(24f, -18f, 9f), new Vector3(53f, 0f, 16f) };
        static readonly int[,] tunnels = { { 0, 1 }, { 1, 2 }, { 1, 3 }, { 2, 3 } };

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>How far inside the walls a place is, in metres. Below 0 is rock.</summary>
        public static float Inside(float x, float z)
        {
            var p = new Vector2(x - Pool.x, z - Pool.y);
            float best = -99f;
            foreach (Vector3 h in halls) best = Mathf.Max(best, h.z - new Vector2(p.x - h.x, p.y - h.y).magnitude);
            for (int i = 0; i < tunnels.GetLength(0); i++)
            {
                Vector3 a = halls[tunnels[i, 0]], b = halls[tunnels[i, 1]];
                var along = new Vector2(b.x - a.x, b.y - a.y);
                float t = Mathf.Clamp01(((p.x - a.x) * along.x + (p.y - a.y) * along.y) / (along.x * along.x + along.y * along.y));
                best = Mathf.Max(best, 3.7f - new Vector2(p.x - a.x - along.x * t, p.y - a.y - along.y * t).magnitude);
            }
            return best + 1.1f * Sculpt.Fbm(new Vector3(x * 0.21f, 3f, z * 0.21f), 2);
        }

        public static float Floor(float x, float z)
        {
            float into = Inside(x, z), pool = new Vector2(x - Pool.x, z - Pool.y).magnitude;
            float h = 0.5f + 0.4f * Smooth((x - Pool.x - 10f) / 25f) + 0.22f * Sculpt.Fbm(new Vector3(x * 0.3f, 8f, z * 0.3f), 2);
            h = Mathf.Lerp(h, -1.9f, Smooth((4.2f - pool) / 2.4f));
            return h + 13f * Smooth((1.1f - into) / 2.4f);
        }

        public static float Roof(float x, float z)
        {
            float into = Inside(x, z);
            float teeth = Mathf.Max(0f, Sculpt.Ridge(new Vector3(x * 0.34f, 2f, z * 0.34f), 2) - 0.62f);
            return 4.6f + 1.9f * Sculpt.Fbm(new Vector3(x * 0.13f, 6f, z * 0.13f), 2) + 7.5f * Smooth(into / 10f) - teeth * 7f * Smooth(into / 5f);
        }

        public static bool Holds(float x) { return x > 300f; }

        /// <summary>Whether a place is in the rock, for the camera.</summary>
        public static bool Rock(Vector3 p) { return p.y < Floor(p.x, p.z) + 0.35f || p.y > Roof(p.x, p.z) - 0.3f; }

        /// <summary>Sets the edges people are kept inside.</summary>
        public static void Bound(Stage stage)
        {
            stage.Left = West;
            stage.Right = East;
            stage.Front = South;
            stage.Back = North;
        }

        static Vector3 At(float x, float z) { return new Vector3(Pool.x + x, Floor(Pool.x + x, Pool.y + z), Pool.y + z); }

        // ---------------------------------------------------------------- Building

        public GemCave(Transform parent, Look light, Stage stage)
        {
            this.light = light;
            this.stage = stage;
            root = new GameObject("Gem cave").transform;
            root.SetParent(parent, false);
            heads = new GameObject("Glows").transform;
            heads.SetParent(root, false);
            crystal = light.Solid();
            Walls();
            Water();

            Color cyan = Look.Hex(0x4FE8FF), pink = Look.Hex(0xFF5FB8), gold = Look.Hex(0xFFC347), green = Look.Hex(0x5BF29A), violet = Look.Hex(0xA77BFF);
            Small(8f, 5.4f, cyan);
            Small(7f, -5.6f, pink);
            Small(22f, 14.4f, green);
            Small(33f, 13f, violet);
            Small(18.4f, -21.6f, gold);
            Small(43f, 9.4f, cyan);
            Small(45.6f, -9.6f, pink);
            Big(30f, 1.4f, gold);
            Big(27.6f, -22.6f, cyan);
            Big(56f, 11.4f, violet);
            // Two that take some hopping.
            Pillar(48.2f, -3.6f, 1.1f, 1.95f);
            Pillar(50.4f, -5f, 1.25f, 2.95f);
            Small(50.4f, -5f, green, 2.95f);
            Pillar(20.4f, 4.6f, 1.15f, 1.75f);
            Small(20.4f, 4.6f, pink, 1.75f);
            Heart = Make(At(62.4f, 0f), Look.Hex(0x74E4FF), 3.4f, 13);
            Heart.Heart = true;
            stage.Solids.Add(Solid.Round(Heart.At.x, Heart.At.z, 1.9f, 99f));
            Sleepers();
            Show(false);
        }

        void Walls()
        {
            Material rock = light.Covered("RockPhoto", 0.14f, 0.14f, 0.75f, 0.7f);
            const float fine = 0.9f;
            for (float x0 = West - 3f; x0 < East; x0 += 31.5f)
            {
                int across = 35, deep = Mathf.RoundToInt((North - South + 6f) / fine);
                Vector3[,] low = new Vector3[across + 1, deep + 1], high = new Vector3[across + 1, deep + 1], up = new Vector3[across + 1, deep + 1], down = new Vector3[across + 1, deep + 1];
                Color[,] under = new Color[across + 1, deep + 1], over = new Color[across + 1, deep + 1];
                for (int i = 0; i <= across; i++)
                {
                    for (int k = 0; k <= deep; k++)
                    {
                        float x = x0 + i * fine, z = South - 3f + k * fine, f = Floor(x, z), r = Roof(x, z);
                        low[i, k] = new Vector3(x, f, z);
                        high[i, k] = new Vector3(x, r, z);
                        up[i, k] = new Vector3(Floor(x - 0.4f, z) - Floor(x + 0.4f, z), 0.8f, Floor(x, z - 0.4f) - Floor(x, z + 0.4f)).normalized;
                        down[i, k] = new Vector3(Roof(x + 0.4f, z) - Roof(x - 0.4f, z), -0.8f, Roof(x, z + 0.4f) - Roof(x, z - 0.4f)).normalized;
                        float grain = Sculpt.Fbm(new Vector3(x * 0.25f, 5f, z * 0.25f), 2);
                        Color wall = Look.Tone(Look.Hex(0x9A90C0), 0.95f + 0.35f * grain), sand = Look.Tone(Look.Hex(0xA79DB8), 0.95f + 0.2f * grain);
                        under[i, k] = Color.Lerp(Color.Lerp(sand, wall, Smooth((f - 1.1f) * 0.8f)), Look.Hex(0x3E7F96), Smooth((0.1f - f) * 1.2f));
                        over[i, k] = Look.Tone(Look.Hex(0x8E84BC), 0.85f + 0.4f * grain);
                    }
                }
                var kit = new MeshKit();
                kit.Sheet(low, up, under);
                kit.Sheet(high, down, over);
                kit.Spawn("Cave rock", root, rock);
            }
        }

        void Water()
        {
            Material skin = light.Sea();
            var kit = new MeshKit();
            var c = new Color(0f, 0.12f, 0.7f, 0.6f);
            for (int i = 0; i < 20; i++)
            {
                Vector3 a = Dir(i * Mathf.PI / 10f) * 5f, b = Dir((i + 1) * Mathf.PI / 10f) * 5f, middle = new Vector3(Pool.x, -0.02f, Pool.y);
                kit.Quad(middle, middle, middle + b, middle + a, Vector3.up, c, c, c, c, 9f, 9f, 9f, 9f);
            }
            kit.Spawn("Cave pool", root, skin);
        }

        static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        void Pillar(float x, float z, float radius, float top)
        {
            Vector3 at = At(x, z);
            var kit = new MeshKit();
            CrashBeach.FlatRock(kit, at.x, at.z, radius, top, at.y - 0.6f, Look.Hex(0xB4ABCB), dice);
            kit.Spawn("Pillar", root, light.Solid(), light.Ink());
            stage.Solids.Add(Solid.Round(at.x, at.z, radius, top));
        }

        void Small(float x, float z, Color color, float top = -1f)
        {
            Vector3 at = At(x, z);
            if (top > 0f) at.y = top;
            Gems.Add(Make(at, color, 1f, 6));
        }

        void Big(float x, float z, Color color)
        {
            Gem g = Make(At(x, z), color, 1.7f, 9);
            g.Big = true;
            var kit = new MeshKit { Surface = Surface.Rock };
            kit.Rock(g.At + Vector3.up * 0.55f, new Vector3(1.35f, 1.35f, 1.25f), Look.Hex(0x8E86A8), dice, 12);
            g.Shell = kit.Spawn("Shell", root, light.Solid(), light.Ink());
            stage.Solids.Add(Solid.Round(g.At.x, g.At.z, 1.05f, 99f));
            Gems.Add(g);
        }

        Gem Make(Vector3 at, Color color, float size, int points)
        {
            var g = new Gem { At = at, Color = color };
            int seed = dice.Range(0f, 1f) > 0.5f ? 3 : 7;
            Color asleep = Color.Lerp(Look.Tone(color, 0.6f), Look.Hex(0x6C6890), 0.55f);
            g.Dark = Cluster(at, size, points, asleep, Look.Tone(asleep, 1.35f), 0.06f, seed).Spawn("Sleeping gem", root, crystal, light.Ink());
            g.Bright = Cluster(at, size, points, color, Color.Lerp(color, Color.white, 0.45f), 0.9f, seed).Spawn("Gem", root, crystal, light.Ink());
            g.Bright.gameObject.SetActive(false);
            g.HaloSkin = light.Glass(false, 0f, 0f, 0f);
            var glow = new MeshKit { Glow = 1f };
            Color middle = Color.Lerp(color, Color.white, 0.35f), edge = color;
            middle.a = 0.5f;
            edge.a = 0f;
            for (int i = 0; i < 24; i++)
            {
                float a0 = i * Mathf.PI / 12f, a1 = (i + 1) * Mathf.PI / 12f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Color ring = edge;
                ring.a = 0.16f;
                glow.Quad(p0 * 0.02f, p1 * 0.02f, p1 * 0.4f, p0 * 0.4f, Vector3.back, middle, middle, ring, ring, 0f, 0f, 0f, 0f);
                glow.Quad(p0 * 0.4f, p1 * 0.4f, p1, p0, Vector3.back, ring, ring, edge, edge, 0f, 0f, 0f, 0f);
            }
            g.Halo = glow.Spawn("Glow", heads, g.HaloSkin);
            g.Halo.localPosition = at + Vector3.up * 0.55f * size;
            g.Halo.localScale = Vector3.one * (1.9f * size);
            g.Halo.gameObject.SetActive(false);
            return g;
        }

        static MeshKit Cluster(Vector3 at, float size, int points, Color low, Color high, float glow, int seed)
        {
            var kit = new MeshKit { Glow = glow };
            var toss = new Dice(seed);
            for (int i = 0; i < points; i++)
            {
                float a = i * 2.4f + seed, out1 = i == 0 ? 0f : toss.Range(0.12f, 0.34f), tall = i == 0 ? 1.15f : toss.Range(0.45f, 0.9f);
                Vector3 up = (Vector3.up + Dir(a) * (i == 0 ? 0.08f : toss.Range(0.3f, 0.85f))).normalized;
                Point(kit, at + (Dir(a) * out1 + Vector3.down * 0.08f) * size, up, tall * size, toss.Range(0.11f, 0.17f) * size * (i == 0 ? 1.25f : 1f), low, high);
            }
            return kit;
        }

        /// <summary>One six-sided crystal with flat faces, each a slightly different shade.</summary>
        static void Point(MeshKit kit, Vector3 foot, Vector3 up, float tall, float wide, Color low, Color high)
        {
            Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(up, side);
            Vector3 neck = foot + up * tall * 0.72f, tip = foot + up * tall;
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * Mathf.PI / 3f, a1 = (i + 1) * Mathf.PI / 3f;
                Vector3 d0 = side * Mathf.Cos(a0) + other * Mathf.Sin(a0), d1 = side * Mathf.Cos(a1) + other * Mathf.Sin(a1);
                float tone = i % 3 == 0 ? 1.12f : i % 3 == 1 ? 0.82f : 0.96f;
                Color bottom = Look.Tone(low, tone), top = Look.Tone(Color.Lerp(low, high, 0.6f), tone);
                kit.Quad(foot + d0 * wide * 0.8f, foot + d1 * wide * 0.8f, neck + d1 * wide, neck + d0 * wide, d0 + d1, bottom, bottom, top, top, 0f, 0f, 0f, 0f);
                kit.Triangle(neck + d0 * wide, neck + d1 * wide, tip, d0 + d1 + up, Look.Tone(high, tone));
            }
        }

        /// <summary>Hundreds of little crystals in the walls and roof, which catch the light of whatever is awake.</summary>
        void Sleepers()
        {
            Color[] tints = { Look.Hex(0xBFE9F5), Look.Hex(0xE3C4F0), Look.Hex(0xF3DFC0), Look.Hex(0xC9F0D6) };
            var kits = new[] { new MeshKit { Glow = 0.1f }, new MeshKit { Glow = 0.1f }, new MeshKit { Glow = 0.1f } };
            for (int i = 0; i < 1500; i++)
            {
                float x = dice.Range(West, East), z = dice.Range(South, North), into = Inside(x, z);
                if (into < -0.6f || into > 9f) continue;
                bool roof = i % 2 == 0;
                if (!roof && into > 0.7f) continue;
                Vector3 at = new Vector3(x, roof ? Roof(x, z) : Floor(x, z), z), up = roof ? Vector3.down : Vector3.up;
                if (!roof && at.y > Roof(x, z)) continue;
                up = (up + new Vector3(dice.Range(-0.6f, 0.6f), 0f, dice.Range(-0.6f, 0.6f))).normalized;
                Color c = dice.Pick(tints);
                Point(kits[Mathf.Clamp(Mathf.FloorToInt((x - West) / 31f), 0, 2)], at - up * 0.1f, up, dice.Range(0.3f, 0.95f), dice.Range(0.06f, 0.14f), Look.Tone(c, 0.7f), c);
            }
            foreach (MeshKit kit in kits) kit.Spawn("Little crystals", root, crystal);
        }

        // ---------------------------------------------------------------- Play

        public void Show(bool here)
        {
            root.gameObject.SetActive(here);
            if (!here) Shader.SetGlobalFloat("_DDMDark", 0f);
        }

        /// <summary>A sleeping gem beside someone, if there is one.</summary>
        public Gem Near(Vector3 p, float reach, bool big)
        {
            foreach (Gem g in Gems)
            {
                if (g.Awake || g.Big != big || Mathf.Abs(g.At.y - p.y) > 1.1f) continue;
                if (new Vector2(g.At.x - p.x, g.At.z - p.z).magnitude < reach) return g;
            }
            return null;
        }

        public void Wake(Gem g)
        {
            g.Awake = true;
            if (!g.Heart) Awake++;
            g.Light = 1.8f;
            g.Dark.gameObject.SetActive(false);
            g.Bright.gameObject.SetActive(true);
            g.Halo.gameObject.SetActive(true);
            if (g.Shell != null) g.Shell.gameObject.SetActive(false);
        }

        readonly List<Gem> nearest = new List<Gem>();

        /// <summary>Hands the lights to the shaders: a faint one around the player, and the seven nearest gems.</summary>
        public void Tick(float time, float dt, Vector3 player, Vector3 eye, Quaternion facing)
        {
            float goal = Heart.Awake ? 0.62f : 0.13f + 0.016f * Awake;
            Glow = Mathf.Lerp(Glow, goal, 1f - Mathf.Exp(-2f * dt));
            Shader.SetGlobalFloat("_DDMDark", 1f);
            Shader.SetGlobalVector("_DDMDim", new Vector4(Glow * 0.92f, Glow * 0.94f, Glow * 1.2f, 0f));
            Lamp(0, player + Vector3.up * 1.2f, 6.5f, new Color(0.62f, 0.6f, 0.56f), 1f);

            nearest.Clear();
            foreach (Gem g in Gems) if (g.Awake) nearest.Add(g);
            if (Heart.Awake) nearest.Add(Heart);
            nearest.Sort((a, b) => (a.At - player).sqrMagnitude.CompareTo((b.At - player).sqrMagnitude));
            for (int i = 0; i < 7; i++)
            {
                if (i >= nearest.Count)
                {
                    Lamp(i + 1, Vector3.zero, 1f, Color.white, 0f);
                    continue;
                }
                Gem g = nearest[i];
                // The furthest one fades, so that nothing goes out with a blink when another takes its place.
                float edge = i < 6 || nearest.Count <= 7 ? 1f : Mathf.Clamp01(((nearest[7].At - player).magnitude - (g.At - player).magnitude) * 0.4f);
                Lamp(i + 1, g.At + Vector3.up * (g.Heart ? 2.4f : g.Big ? 1.6f : 1f), g.Heart ? 24f : g.Big ? 15f : 11.5f, g.Color, 0.9f * g.Light * edge);
            }
            Tend(Heart, time, dt, facing);
            foreach (Gem g in Gems) Tend(g, time, dt, facing);
        }

        static void Tend(Gem g, float time, float dt, Quaternion facing)
        {
            if (!g.Awake) return;
            g.Light = Mathf.Lerp(g.Light, 1f + 0.08f * Mathf.Sin(time * 1.7f + g.At.x), 1f - Mathf.Exp(-3f * dt));
            g.Halo.localRotation = facing;
            Look.Fade(g.HaloSkin, 0.75f * g.Light);
        }

        static void Lamp(int i, Vector3 at, float reach, Color c, float strength)
        {
            Shader.SetGlobalVector("_DDMLamp" + i, new Vector4(at.x, at.y, at.z, reach));
            Shader.SetGlobalVector("_DDMShine" + i, new Vector4(c.r * strength, c.g * strength, c.b * strength, 0f));
        }
    }
}
