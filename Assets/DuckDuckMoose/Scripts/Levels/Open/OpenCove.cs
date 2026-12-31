using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Cozy Cove as one open bay, to try out walking anywhere. The sea lies to the north. The duck wakes on the west
    /// side, the moose sunbathes under an umbrella, and the arch, the island, the dunes, the lagoon, the lighthouse
    /// and the dock can be visited in any order.
    /// </summary>
    public partial class OpenCove : OpenLevel
    {
        protected override int World { get { return 1; } }
        protected override int Level { get { return 1; } }
        protected override string Title { get { return "COZY COVE"; } }

        [Tooltip("Whether finishing this version also unlocks the next puck. Off while it is only a trial.")]
        public bool counts;

        static readonly Vector2 Islet = new Vector2(-20f, 45f), Lagoon = new Vector2(28f, -24f), Knoll = new Vector2(66f, 14f);
        static readonly Vector2 Towel = new Vector2(2f, -8f);
        const float Wide = 80f, Inland = -56f, DockX = 38f, DockTop = 0.5f, DockEnd = 46f;

        Birds gulls;
        Transform cloth;
        Vector3 towel;

        protected override void Setup()
        {
            Light.SunDirection = new Vector3(0.45f, -0.72f, -0.35f);
            Light.Sun = new Color(0.62f, 0.56f, 0.44f);
            Light.Above = new Color(0.66f, 0.72f, 0.78f);
            Light.Below = new Color(0.46f, 0.44f, 0.46f);
            SkyName = "SkyOpen";
            SkyTurn = 0.63f;
            Haze = Look.Hex(0xC9F3FB);
            HazeRange = new Vector2(80f, 330f);
            HazeStrength = 0.9f;
            Earth = Look.Hex(0xE3C99C);
            Dust = Look.Hex(0xF5E6CC);
            Stage.Left = -Wide;
            Stage.Right = Wide;
            Stage.Front = Inland;
            Stage.Back = 64f;
            Stage.Sea = 0f;
            Stage.Height = Everywhere;
            Pit = -9f;
            Together = false;
            Yaw = 90f;
            DuckStart = new Vector3(-26f, 0f, -6f);
            MooseStart = new Vector3(Towel.x, 0f, Towel.y);
            VistaAim = new Vector3(0f, 2f, 4f);
            VistaAway = new Vector3(-46f, 21f, -44f);
        }

        static float Everywhere(float x, float z) { return GemCave.Holds(x) ? GemCave.Floor(x, z) : Ground(x, z); }

        // ---------------------------------------------------------------- The shape of the land

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Where the sea meets the sand. The bay curves out to a headland on each side.</summary>
        static float Shore(float x) { return 2f + 30f * Mathf.Min(1.15f, x * x / 6084f) + 1.3f * Mathf.Sin(x * 0.11f) + 0.5f * Mathf.Sin(x * 0.31f + 1f); }

        static float Ground(float x, float z)
        {
            float inland = Shore(x) - z;
            float h = inland < 0f ? Mathf.Max(-5f, inland * 0.12f) : 0.95f * Smooth(inland / 15f) + Mathf.Min(inland, 2f) * 0.03f;
            // Long dunes, higher toward the back.
            float dune = Smooth((inland - 15f) / 26f);
            h += dune * (0.5f + 3.4f * Smooth(0.5f + 1.5f * Sculpt.Fbm(new Vector3(x * 0.045f, 2f, z * 0.07f), 2)));
            // Hills close the bay on three sides.
            float back = Smooth((-z - 51f) / 26f), side = Smooth((Mathf.Abs(x) - 77f) / 15f) * Smooth((inland + 7f) / 9f);
            float rough = Sculpt.Fbm(new Vector3(x * 0.09f, 5f, z * 0.09f), 3);
            h += Mathf.Max(back * (13f + 9f * rough), side * (15f + 10f * rough));
            float knoll = new Vector2(x - Knoll.x, z - Knoll.y).sqrMagnitude;
            h += 2.6f * Mathf.Exp(-knoll / 70f);
            float pond = new Vector2(x - Lagoon.x, z - Lagoon.y).magnitude;
            h = Mathf.Lerp(h, -1.1f, Smooth((10.5f - pond) / 7f));
            // A hole in the middle of it leads down to the cave.
            h -= 2.6f * Smooth((2.7f - pond) / 1.3f);
            float isle = new Vector2(x - Islet.x, z - Islet.y).magnitude;
            return Mathf.Max(h, 1.5f - 0.038f * isle * isle);
        }

        static Color Paint(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.4f, 7f, z * 0.4f), 2);
            Color sand = Look.Tone(Look.Hex(0xDACBB6), 0.97f + 0.1f * grain);
            Color c = Color.Lerp(sand, Look.Hex(0xC9A87C), Smooth((0.16f - y) * 4f));
            c = Color.Lerp(c, Look.Hex(0x4FA9B8), Smooth((-0.5f - y) / 2.6f));
            float hole = new Vector2(x - Lagoon.x, z - Lagoon.y).magnitude;
            c = Color.Lerp(c, Look.Hex(0x123A5C), Smooth((3f - hole) / 1.1f));
            float inland = Shore(x) - z;
            float green = Smooth((inland - 30f) / 24f) * Smooth(0.45f + 2.2f * Sculpt.Fbm(new Vector3(x * 0.1f, 9f, z * 0.1f), 2));
            c = Color.Lerp(c, Look.Tone(Look.Hex(0xA9B765), 0.95f + 0.2f * grain), green * Smooth((y - 0.9f) * 1.2f) * 0.8f);
            return c;
        }

        static Color PaintHill(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.3f, 3f, z * 0.3f), 2);
            Color grass = Look.Tone(Look.Hex(0x86A54B), 0.9f + 0.3f * grain), stone = Look.Tone(Look.Hex(0xD9C6A4), 0.88f + 0.3f * grain);
            Color c = Color.Lerp(grass, stone, Smooth((steep - 0.55f + grain * 0.5f) * 2f));
            return Color.Lerp(Paint(x, z, y, steep), c, Smooth((y - 1.8f) * 0.7f));
        }

        // ---------------------------------------------------------------- What stands on it

        protected override void Build()
        {
            Keepsake shells = Keepsake.Seashell(), caps = Keepsake.BottleCap(), dollars = Keepsake.SandDollar();
            towel = At(Towel.x, Towel.y);
            Patch(shells, At(-15f, -3.4f));
            Patch(shells, At(-51f, 7f));
            Patch(shells, new Vector3(57.6f, 4.6f, 3f), Needs.Duck);
            Patch(dollars, At(Islet.x, Islet.y), Needs.Duck);
            Patch(dollars, At(-26f, -36f));
            Patch(dollars, At(33f, -37f), Needs.Moose);
            Patch(caps, At(11f, -14f));
            Hotspot boat = Patch(caps, At(-50f, -18f), Needs.Moose, 1.1f), stone = Patch(caps, At(56f, -28f), Needs.Moose, 2.1f);
            Cover(boat, Heavy.Boat(Stage, Root, Light, At(-50f, -18f)));
            Cover(stone, Heavy.Boulder(Stage, Root, Light, At(56f, -28f)));
            Leave(new Vector3(DockX, DockTop, DockEnd - 2.4f));
            Land.KeepClear(DuckStart.x, DuckStart.z, 3f);
            Land.KeepClear(Towel.x, Towel.y, 5f);
            Land.KeepClear(Lagoon.x, Lagoon.y, 8f);

            Terrain();
            Water();
            Camp();
            Arch(new Vector2(-59f, 13f), new Vector2(-43f, 19f), 11.5f);
            Steps();
            Dock();
            Plants();
            Offing();
            gulls = new Birds(Root, Light, 9, new Vector3(0f, 14f, 22f), new Vector3(46f, 4f, 26f), 1.4f, Look.Hex(0xF7F8FA));
            Way();
            Landmarks.Add(new KeyValuePair<System.Func<Vector3?>, Color>(() => Together ? (Vector3?)null : towel, Look.Hex(0x7A4C2E)));
        }

        static Vector3 At(float x, float z) { return new Vector3(x, Ground(x, z), z); }

        void Terrain()
        {
            Material sand = Light.Covered("SandOpen", 0.15f, 0.15f, 1f, 0.8f), hill = Light.Solid();
            for (int k = -3; k <= 2; k++)
            {
                float z = k * 24f + 8f;
                for (int i = -2; i <= 1; i++)
                    Tile(Ground, Paint, Surface.Sand, sand, i * 48f, i * 48f + 48f, z, z + 24f, k == 2 ? 3f : k == 1 && i != -1 ? 1.5f : 1f);
            }
            // The rocky hills, laid just over the sand so that the join is lost in the slope. Coarser where nobody can go.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    float z = -64f + k * 48f;
                    Tile(Side, PaintHill, Surface.Rock, hill, s < 0 ? -97f : 79f, s < 0 ? -79f : 97f, z, z + 48f, 1.2f);
                    Tile(Side, PaintHill, Surface.Rock, hill, s < 0 ? -121f : 97f, s < 0 ? -97f : 121f, z, z + 48f, 3f);
                }
            }
            for (int i = -2; i <= 1; i++)
            {
                Tile(Rear, PaintHill, Surface.Rock, hill, i * 48f, i * 48f + 48f, -65f, -53f, 1.2f);
                Tile(Rear, PaintHill, Surface.Rock, hill, i * 48f, i * 48f + 48f, -89f, -65f, 3f);
            }
        }

        static float Side(float x, float z) { return Ground(x, z) + 0.06f * Smooth((Mathf.Abs(x) - 80f) / 2f) - 0.3f * Smooth((81f - Mathf.Abs(x)) / 2f); }
        static float Rear(float x, float z) { return Ground(x, z) + 0.06f * Smooth((-z - 54f) / 2f) - 0.3f * Smooth((z + 56f) / 2f); }

        // ---------------------------------------------------------------- Water

        static Color Sea(float x, float z)
        {
            float d = z - Shore(x), g = Ground(x, z), depth = Mathf.Clamp01(Mathf.Max(0.05f, -g / 5f) * 0.55f + Smooth((d - 14f) / 60f) * 0.5f);
            float isle = new Vector2(x - Islet.x, z - Islet.y).magnitude;
            return new Color(Smooth((isle - 9f) / 6f), depth, 0f, Mathf.Lerp(0.42f, 0.95f, Mathf.Clamp01(depth * 2.4f - 0.1f)));
        }

        static void SeaTile(MeshKit kit, float x0, float x1, float z0, float z1)
        {
            kit.Quad(new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1), Vector3.up,
                Sea(x0, z0), Sea(x1, z0), Sea(x1, z1), Sea(x0, z1), z0 - Shore(x0), z0 - Shore(x1), z1 - Shore(x1), z1 - Shore(x0));
        }

        /// <summary>One piece of the water near the beach. Its rows follow the shore, close together where the waves break.</summary>
        static void SeaTile(MeshKit kit, float x0, float x1, int k0, int k1, int rows)
        {
            Vector3 a = Row(x0, k0, rows), b = Row(x1, k0, rows), c = Row(x1, k1, rows), d = Row(x0, k1, rows);
            kit.Quad(a, b, c, d, Vector3.up, Sea(a.x, a.z), Sea(b.x, b.z), Sea(c.x, c.z), Sea(d.x, d.z), a.z - Shore(a.x), b.z - Shore(b.x), c.z - Shore(c.x), d.z - Shore(d.x));
        }

        static Vector3 Row(float x, int k, int rows)
        {
            float from = Shore(x) - 3f, near = 0.7f * k, t = Mathf.Max(0f, (k - 26f) / (rows - 26f)), start = from + 0.7f * Mathf.Min(k, 26f);
            return new Vector3(x, 0f, k <= 26 ? from + near : Mathf.Lerp(start, 72f, t * (0.45f + 0.55f * t)));
        }

        void Water()
        {
            Material skin = Light.Sea();
            skin.SetVector("_Bay", new Vector4(1f, 0f, 0f, 0f));
            skin.SetVector("_Shallow", new Vector4(0.45f, 0.9f, 0.88f, 1f));
            skin.SetVector("_Middle", new Vector4(0.14f, 0.64f, 0.9f, 1f));
            skin.SetVector("_Deep", new Vector4(0.06f, 0.42f, 0.82f, 1f));
            // Small tiles near the sand, where the waves have to bend, and big ones out to the horizon.
            for (float left = -96f; left < 96f; left += 48f)
            {
                var near = new MeshKit();
                const int columns = 24, rows = 44;
                for (int i = 0; i < columns; i++)
                    for (int k = 0; k < rows; k++) SeaTile(near, left + i * 2f, left + i * 2f + 2f, k, k + 1, rows);
                near.Spawn("Sea", Root, skin);
            }
            var far = new MeshKit();
            for (float z = 72f, size = 8f; z < 330f; z += size, size *= 1.35f)
                for (float x = -330f; x < 330f; x += 30f) SeaTile(far, x, x + 30f, z, z + size);
            for (float z = 24f; z < 72f; z += 12f)
                for (float x = 96f; x < 330f; x += 26f) { SeaTile(far, x, x + 26f, z, z + 12f); SeaTile(far, -x - 26f, -x, z, z + 12f); }
            far.Spawn("Open sea", Root, skin);

            // The sheet of water each wave sends up the beach.
            var wash = new MeshKit { Glow = 1f };
            for (float x = -78f; x < 78f; x += 0.8f)
            {
                if (Mathf.Abs(x - DockX) < 2.6f) continue;
                for (float d = -2f; d < 1.6f; d += 0.4f)
                    wash.Quad(Wash(x, d), Wash(x + 0.8f, d), Wash(x + 0.8f, d + 0.4f), Wash(x, d + 0.4f), Vector3.up, Color.white, Color.white, Color.white, Color.white, d, d, d + 0.4f, d + 0.4f);
            }
            wash.Spawn("Wash", Root, skin);

            // The lagoon is still.
            var pond = new MeshKit();
            for (float x = -10f; x < 10f; x += 2f)
                for (float z = -10f; z < 10f; z += 2f)
                {
                    Vector3 a = new Vector3(Lagoon.x + x, -0.02f, Lagoon.y + z);
                    float deep = 0.05f + 0.22f * Smooth(1f - new Vector2(x + 1f, z + 1f).magnitude / 7f);
                    var c = new Color(0f, deep, 0.6f, 0.62f);
                    pond.Quad(a, a + Vector3.right * 2f, a + new Vector3(2f, 0f, 2f), a + Vector3.forward * 2f, Vector3.up, c, c, c, c, 9f, 9f, 9f, 9f);
                }
            pond.Spawn("Lagoon", Root, skin);
        }

        static Vector3 Wash(float x, float d)
        {
            float z = Shore(x) + d;
            return new Vector3(x, Mathf.Max(Ground(x, z), -0.02f) + 0.045f, z);
        }

        // ---------------------------------------------------------------- Places

        void Camp()
        {
            MeshKit kit = Land.Near(towel.x);
            Vector3 foot = At(towel.x - 1.2f, towel.z + 2.4f), top = foot + new Vector3(0.7f, 5.2f, -0.6f);
            kit.Tube(foot + Vector3.down * 0.2f, top + Vector3.up * 0.25f, 0.075f, 0.06f, 8, Look.Hex(0xF4EAD2), Look.Hex(0xF4EAD2));
            // The rainbow umbrella from the first build of this beach.
            Color[] panels = { Look.Hex(0xE8463C), Look.Hex(0xF59A2F), Look.Hex(0xF9D84A), Look.Hex(0x35B558), Look.Hex(0x2FB9D8), Look.Hex(0x5B4FD0), Look.Hex(0xD94AA8), Look.Hex(0xFBF3E1) };
            for (int i = 0; i < 8; i++)
            {
                Vector3 d0 = Dir(i * Mathf.PI / 4f), d1 = Dir((i + 1) * Mathf.PI / 4f);
                Vector3 m0 = top + d0 * 1.5f + Vector3.down * 0.36f, m1 = top + d1 * 1.5f + Vector3.down * 0.36f, e0 = top + d0 * 2.5f + Vector3.down * 1.15f, e1 = top + d1 * 2.5f + Vector3.down * 1.15f;
                Vector3 under = Vector3.down * 0.04f;
                kit.Triangle(top, m0, m1, Vector3.up, panels[i]);
                kit.Quad(m0, m1, e1, e0, d0 + d1 + Vector3.up, panels[i]);
                kit.Triangle(top + under, m0 + under, m1 + under, Vector3.down, Look.Tone(panels[i], 0.7f));
                kit.Quad(m0 + under, m1 + under, e1 + under, e0 + under, Vector3.down - d0 - d1, Look.Tone(panels[i], 0.7f));
            }
            Stage.Solids.Add(Solid.Round(foot.x, foot.z, 0.12f, 99f));
            Land.Shade(At(foot.x + 1.6f, foot.z - 1.8f), 2.7f, 0.26f);
            Vector3 box = At(towel.x + 2.4f, towel.z + 1.4f);
            kit.Box(box + Vector3.up * 0.3f, new Vector3(0.95f, 0.6f, 0.6f), Look.Hex(0x3E9BD6));
            kit.Box(box + Vector3.up * 0.66f, new Vector3(1.02f, 0.16f, 0.66f), Look.Hex(0xF6F3EA));
            Stage.Solids.Add(Solid.Round(box.x, box.z, 0.5f, box.y + 0.75f));

            var weave = new MeshKit();
            Color[] stripes = { Look.Hex(0xF7D154), Look.Hex(0xFBF6E8), Look.Hex(0x47B5A6), Look.Hex(0xFBF6E8) };
            for (int i = 0; i < 14; i++) weave.Box(new Vector3(0f, 0.04f, -1.6f + i * 0.23f), new Vector3(1.6f, 0.06f, 0.23f), stripes[i % 4]);
            cloth = weave.Spawn("Towel", Root, Land.Solid, Light.Ink());
            cloth.localPosition = towel;
        }

        static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        /// <summary>A pitted arch of rock that stands with one foot in the sea. You can walk or swim through it.</summary>
        void Arch(Vector2 from, Vector2 to, float tall)
        {
            const int around = 30, along = 64;
            var p = new Vector3[around + 1, along + 1];
            var c = new Color[around + 1, along + 1];
            Vector3 a0 = new Vector3(from.x, 0f, from.y), a1 = new Vector3(to.x, 0f, to.y), across = (a1 - a0).normalized, deep = new Vector3(-across.z, 0f, across.x);
            for (int k = 0; k <= along; k++)
            {
                float t = (float)k / along, a = Mathf.PI * t;
                Vector3 middle = (a0 + a1) / 2f - across * (Mathf.Cos(a) * (a1 - a0).magnitude / 2f) + Vector3.up * (Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.75f) * tall - 2f);
                Vector3 outward = (-across * Mathf.Cos(a) * 0.8f + Vector3.up * Mathf.Sin(a)).normalized;
                float girth = 2f + 0.9f * Mathf.Abs(t - 0.45f) * 2f;
                for (int i = 0; i <= around; i++)
                {
                    float b = (i % around) * Mathf.PI * 2f / around;
                    Vector3 d = outward * Mathf.Cos(b) + deep * Mathf.Sin(b), at = middle + d * girth;
                    float lumps = Sculpt.Fbm(at * 0.33f, 3), crags = Sculpt.Ridge(at * 0.5f + Vector3.one * 7f, 3);
                    p[i, k] = middle + d * (girth * (1f + 0.6f * lumps + 0.5f * (crags - 0.45f)));
                    float y = p[i, k].y;
                    Color rock = Color.Lerp(Look.Hex(0xD2AE72), Look.Hex(0xF6E9C8), Mathf.Clamp01(0.5f + lumps + d.y * 0.4f));
                    rock = Color.Lerp(rock, Look.Hex(0x6E5A40), Mathf.Clamp01((0.36f - crags) * 3f));
                    c[i, k] = Color.Lerp(rock, Look.Hex(0x6B7040), 0.7f * Mathf.Clamp01(1.3f - Mathf.Abs(y - 0.5f) * 1.6f));
                }
            }
            var kit = new MeshKit();
            kit.Sheet(p, c, Vector3.up);
            kit.Spawn("Arch", Root, Light.Covered("RockPhoto", 0.16f, 0.16f));
            foreach (Vector2 foot in new[] { from, to })
            {
                Vector2 inward = ((from + to) / 2f - foot).normalized * 0.4f;
                Stage.Solids.Add(Solid.Round(foot.x + inward.x, foot.y + inward.y, 2.9f, 99f));
                Land.KeepClear(foot.x, foot.y, 4f);
                Land.Shade(At(foot.x, foot.y), 4.2f);
            }
        }

        /// <summary>Rocks beside the lighthouse that a hopping duck can climb, for the best view in the bay.</summary>
        void Steps()
        {
            Color warm = Look.Hex(0xD2BE9A), pale = Look.Hex(0xE3D3B2);
            Vector4[] steps = { new Vector4(51f, 1.1f, 1f, 0.85f), new Vector4(54f, 1.25f, 0.4f, 1.75f), new Vector4(55.4f, 1.15f, 3.6f, 0f), new Vector4(57.6f, 1.6f, 3f, 0f) };
            float low = Ground(51f, 1f);
            float[] tops = { low + 0.95f, low + 1.9f, low + 2.85f, 4.6f };
            Vector2[] at = { new Vector2(50.4f, 0f), new Vector2(52.8f, -0.6f), new Vector2(54.6f, 1.6f), new Vector2(57.6f, 3f) };
            for (int i = 0; i < 4; i++)
            {
                CrashBeach.FlatRock(Land.Near(at[i].x), at[i].x, at[i].y, steps[i].y, tops[i], -0.4f, i % 2 == 0 ? warm : pale, Land.Dice);
                Stage.Solids.Add(Solid.Round(at[i].x, at[i].y, steps[i].y, tops[i]));
                Land.KeepClear(at[i].x, at[i].y, steps[i].y + 1f);
                Land.Shade(At(at[i].x, at[i].y), steps[i].y * 1.6f);
            }
            Vector3 light = At(Knoll.x, Knoll.y);
            Props.Lighthouse(Land.Near(light.x), light + Vector3.down * 0.4f, 17f, 2.1f);
            Stage.Solids.Add(Solid.Round(light.x, light.z, 2.1f, 99f));
            Land.KeepClear(light.x, light.z, 3.4f);
            Land.Shade(light, 3.6f);
        }

        void Dock()
        {
            float from = Shore(DockX) - 7f, half = 1.7f;
            MeshKit kit = Land.Near(DockX);
            Color[] plank = { Look.Hex(0xC9A477), Look.Hex(0xB98F62), Look.Hex(0xD6B386), Look.Hex(0xAD8459) };
            kit.Surface = Surface.Wood;
            for (float z = from; z < DockEnd - 0.05f; z += 0.42f) kit.Box(new Vector3(DockX, DockTop - 0.06f, z + 0.19f), new Vector3(half * 2f + Land.Dice.Range(0f, 0.2f), 0.12f, 0.38f), Land.Dice.Pick(plank));
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Box(new Vector3(DockX + s * (half - 0.2f), DockTop - 0.22f, (from + DockEnd) / 2f), new Vector3(0.16f, 0.2f, DockEnd - from), Look.Hex(0x7D5C3C));
                for (float z = from + 2.6f; z < DockEnd; z += 3.6f)
                {
                    kit.Tube(new Vector3(DockX + s * half, -4f, z), new Vector3(DockX + s * half, DockTop + 0.75f, z), 0.16f, 0.14f, 8, Look.Hex(0x6B4F36), Look.Hex(0xA9845A));
                    Stage.Solids.Add(Solid.Round(DockX + s * half, z, 0.15f, 99f));
                }
            }
            kit.Surface = Surface.Plain;
            var deck = Solid.Box(DockX - half, DockX + half, from, DockEnd, DockTop);
            deck.Bottom = -1000f;
            Stage.Solids.Add(deck);
            Land.KeepClear(DockX, from, 5f);
        }

        void Plants()
        {
            Dice dice = Land.Dice;
            MeshKit bark = null;
            for (int i = 0; i < 46; i++)
            {
                float x = dice.Range(-76f, 76f), z = Shore(x) - dice.Range(17f, 48f);
                if (!Land.Free(x, z, 1.5f) || z < -52f || Mathf.Abs(x - DuckStart.x) < 5f && z > -20f) continue;
                bark = Land.Near(x);
                bark.Surface = Surface.Bark;
                CrashBeach.Palm(bark, Land.Leaves(x), At(x, z), i, dice);
                Stage.Solids.Add(Solid.Round(x, z, 0.3f, 99f));
                Land.KeepClear(x, z, 2.6f);
                Land.Shade(At(x + 0.4f, z - 0.3f), 2f, 0.24f);
            }
            for (int i = 0; i < 2; i++)
            {
                bark = Land.Near(Islet.x);
                bark.Surface = Surface.Bark;
                float x = Islet.x - 2.4f + i * 5f, z = Islet.y + 1.6f - i * 0.6f;
                CrashBeach.Palm(bark, Land.Leaves(Islet.x), At(x, z), i + 4, dice);
                Stage.Solids.Add(Solid.Round(x, z, 0.3f, 99f));
            }
            // Beach grass on the dunes, thicker inland.
            Color low = Look.Hex(0x7F9345), high = Look.Hex(0xDDE08E);
            for (int i = 0; i < 1100; i++)
            {
                float x = dice.Range(-80f, 80f), z = dice.Range(-58f, 20f), inland = Shore(x) - z;
                if (inland < 17f || !Land.Free(x, z, -0.4f) || dice.Range(0f, 1f) > Smooth((inland - 14f) / 34f) + 0.12f) continue;
                MeshKit kit = Land.Leaves(x);
                for (int b = 0; b < 8; b++)
                {
                    float px = x + dice.Range(-0.45f, 0.45f), pz = z + dice.Range(-0.45f, 0.45f), tall = dice.Range(0.45f, 1.15f), a = dice.Range(0f, Mathf.PI);
                    Vector3 foot = At(px, pz) + Vector3.down * 0.03f;
                    kit.Blade(foot, Dir(a) * 0.05f, foot + new Vector3(dice.Range(-0.3f, 0.3f), 1f, dice.Range(-0.3f, 0.3f)) * tall, low, Look.Tone(high, dice.Range(0.85f, 1.1f)), tall);
                }
            }
            // Woods along the tops of the hills.
            Color[] leaf = { Look.Hex(0x5E8F3C), Look.Hex(0x79A84A), Look.Hex(0x4C7C3A), Look.Hex(0x93B552) };
            for (int i = 0; i < 15; i++)
            {
                float x = -98f + i * 14f;
                Props.Woods(Land.Far(x), At(x, -72f) + Vector3.down * 0.8f, 8f, 5f, 3.4f, 8, dice, leaf);
            }
            for (int i = 0; i < 6; i++)
                for (int s = -1; s <= 1; s += 2) Props.Woods(Land.Far(s * 97f), At(s * 97f, -54f + i * 14f) + Vector3.down * 0.8f, 5f, 7f, 3.2f, 7, dice, leaf);
            Props.Pebbles(Land, Ground, -76f, 76f, -40f, 24f, 190, 0.17f, Look.Hex(0xCDB894), Look.Hex(0xA8977F), Look.Hex(0xE9DCC2));
            Color[] star = { Look.Hex(0xE8743B), Look.Hex(0xD9506B), Look.Hex(0xF0B04A) };
            for (int i = 0; i < 34; i++)
            {
                float x = dice.Range(-72f, 72f), z = Shore(x) - dice.Range(1.5f, 9f);
                if (!Land.Free(x, z)) continue;
                MeshKit kit = Land.Near(x);
                kit.Place(At(x, z) + Vector3.up * 0.03f, Quaternion.Euler(0f, i * 50f, 0f), 1.4f);
                Finds.Star(kit, 5, dice.Pick(star), Look.Hex(0xFFE2B0), 0f, 0.24f);
            }
        }

        /// <summary>Stacks of rock out in the bay, so there is always something on the horizon.</summary>
        void Offing()
        {
            float[,] rocks = { { -78f, 78f, 7f, 15f }, { -52f, 112f, 10f, 24f }, { 14f, 122f, 7f, 13f }, { 26f, 116f, 4.5f, 8f }, { 74f, 92f, 8f, 18f }, { 118f, 120f, 12f, 26f }, { -128f, 104f, 12f, 22f } };
            for (int i = 0; i < rocks.GetLength(0); i++)
            {
                float x = rocks[i, 0], z = rocks[i, 1], r = rocks[i, 2], tall = rocks[i, 3];
                Props.Crag(Land.Far(x), new Vector3(x, -4f, z), r * 1.2f, tall + 4f, i + 3, Look.Hex(0x9A8460), Look.Hex(0xEEDFBD), 0.84f, 1000f, 22, 8, 0.75f);
                Props.Woods(Land.Far(x), new Vector3(x, -4f + (tall + 4f) * 0.84f - 0.3f, z), r * 0.75f, r * 0.7f, 1.1f + r * 0.13f, 8, Land.Dice, Look.Hex(0x5E8F3C), Look.Hex(0x79A84A), Look.Hex(0x93B552));
            }
        }

        // ---------------------------------------------------------------- Play

        protected override bool OutOfBounds(Walker who, Vector3 to)
        {
            if (GemCave.Holds(to.x)) return GemCave.Inside(to.x, to.z) < 0.2f || (who == Moose && GemCave.Floor(to.x, to.z) < -0.95f);
            // The moose wades up to its chest and no further. The deck of the dock is dry.
            // The island is the duck's alone.
            if (who == Moose && new Vector2(to.x - Islet.x, to.z - Islet.y).magnitude < 13f) return true;
            if (who == Moose) return Ground(to.x, to.z) < -0.95f && !(Mathf.Abs(to.x - DockX) < 1.7f && to.y > DockTop - 0.3f && to.z < DockEnd);
            return to.z > 61f || Mathf.Max(Ground(to.x, to.z), 0f) > who.Position.y + 1.2f && who.Grounded;
        }

        protected override void Live(float dt, bool playing)
        {
            gulls.Tick(Clock);
            Below(dt, playing);
            if (Together) return;
            Moose.Show(true);
            if (!met)
            {
                Moose.Puppet = true;
                Moose.ForcedRow = MooseWalker.SunbatheRow;
            }
            Moose.Tick(Clock, dt, View.transform.eulerAngles.y);
            Vector3 d = Duck.Position - towel;
            if (playing && !met && new Vector2(d.x, d.z).magnitude < 4.4f)
            {
                met = true;
                Play(Meeting());
            }
        }

        bool met;

        IEnumerator Meeting()
        {
            Duck.WalkTo = towel + new Vector3(-2.7f, 0f, -0.6f);
            LookAt = towel + new Vector3(-0.8f, 1.2f, 0f);
            StandAt = new Vector3(-2.2f, 1.6f, -7.5f);
            for (float t = 0f; t < 2.5f && Duck.WalkTo.HasValue; t += Time.deltaTime) yield return null;
            Duck.WalkTo = null;
            Duck.Face(towel);
            yield return Say(Speaker.Moose, "YOU'RE IN MY SUN.");
            yield return Say(Speaker.Duck, "QUACK! THERE WAS A STORM! I LOST MY FLOCK, AND MY WING'S BENT, AND I HAVE TO GET SOUTH!");
            yield return Say(Speaker.Moose, "SOUTH'S THAT WAY.");
            yield return Say(Speaker.Duck, "...");
            yield return Say(Speaker.Moose, "HHHHH. LET ME GET MY TOWEL.");
            Sand.Burst(towel, 10, 1.6f, 1.4f, 0.2f, 4f);
            Moose.ForcedRow = null;
            Moose.Figure.Face(225f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 2.8f)
            {
                Moose.Position = OnGround(towel + new Vector3(0f, 0f, -0.9f * t)) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.45f);
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.4f)
            {
                cloth.localScale = new Vector3(Mathf.Lerp(1f, 0.4f, t), Mathf.Lerp(1f, 5f, t), Mathf.Lerp(1f, 0.12f, t));
                yield return null;
            }
            cloth.gameObject.SetActive(false);
            yield return Say(Speaker.Moose, "WELL? I'M NOT GETTING ANY YOUNGER.");
            Moose.Puppet = false;
            Together = true;
            LookAt = null;
            StandAt = null;
            Text.Banner("TAB: SWAP", 2.6f);
        }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "...QUACK. WHERE IS EVERYBODY?");
        }

        protected override void Arrive(Walker other)
        {
            // There is sea on both sides, so it can only come along the dock.
            Vector3 at = Exit.Ground;
            if ((other.Position - at).magnitude > 14f || Mathf.Abs(other.Position.x - DockX) > 1.4f) other.Place(at + Vector3.back * 9f, 0f);
            other.WalkTo = at + new Vector3(0f, 0f, -2.7f);
            LookAt = at + new Vector3(0f, 1.5f, -1.4f);
            StandAt = new Vector3(-6.6f, 2.2f, -5.8f);
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "THAT'S A LOT OF BEACH.");
            yield return Say(Speaker.Moose, "THERE'S MORE.");
        }

        protected override bool Advice()
        {
            if (CaveAdvice()) return true;
            if (Clock < 14f && !Together)
            {
                Text.Hint("Z AND C: LOOK AROUND");
                return true;
            }
            if (Together || Duck.Floating) return false;
            Text.Hint("SOMEBODY'S UNDER THAT UMBRELLA");
            return (Duck.Position - towel).magnitude < 24f && (Spots[0].Position - Duck.Position).magnitude > 4f;
        }

        protected override void Record() { if (counts) base.Record(); }
    }
}
