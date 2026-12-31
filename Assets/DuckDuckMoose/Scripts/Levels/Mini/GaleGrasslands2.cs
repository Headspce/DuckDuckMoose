using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The Windmill. Home, at last. The moose winds the big sails free, the duck rides them up, and somewhere behind
    /// the gears the last of the flock is still winning at hide and seek.
    /// </summary>
    public class GaleGrasslands2 : MiniLevel
    {
        protected override int World { get { return 5; } }
        protected override int Level { get { return 2; } }
        protected override string Title { get { return "THE WINDMILL"; } }

        /// <summary>The end of the story, if there is a scene for it. Otherwise back to the map.</summary>
        protected override string NextScene { get { return "Ending"; } }

        const float MillX = 48f, MillZ = 5.4f, Balcony = 9f, Attic = 13.6f, Reach = 8.5f, Door = 2.75f;
        static readonly Vector3 Hub = new Vector3(MillX, 11.2f, -0.9f), Capstan = new Vector3(39f, 0f, 1.2f);
        static readonly Vector2[] Ponds = { new Vector2(21f, 7f), new Vector2(71f, 7.6f) };

        readonly Solid[] baskets = new Solid[4];
        readonly Transform[] basketModels = new Transform[4];
        readonly Transform[] cogs = new Transform[3];
        Transform sails, drum;
        Mover hoist;
        Plate plate;
        WindLines wind;
        Birds geese;
        LostDuck barley;
        float turn, speed, wound, drawnWound, cog;
        int pushes;
        bool freed, clear;

        protected override void Setup()
        {
            Prairie.Light(Light);
            // Late in the day, with the storm still a long way off.
            Light.Sun = new Color(0.78f, 0.6f, 0.4f);
            Light.Above = new Color(0.55f, 0.56f, 0.64f);
            SkyName = "SkyGrasslands";
            SkyHorizon = 0.12f;
            SkyTint = new Color(1f, 0.93f, 0.84f);
            Haze = Look.Hex(0xEBDCCB);
            HazeRange = new Vector2(34f, 130f);
            Earth = Look.Hex(0x7A5A3C);
            Soil = Surface.Soil;
            Dust = Look.Hex(0xCFE0A0);
            Stage.Left = -4f;
            Stage.Right = 97f;
            Stage.Front = -6f;
            Stage.Back = 6.4f;
            Stage.Height = Ground;
            Stage.Sea = -0.22f;
            VistaAim = new Vector3(45f, 8.4f, 4f);
            VistaAway = new Vector3(-9f, -3f, -46f);
        }

        static float Ground(float x, float z)
        {
            float h = Prairie.Hills(x, z);
            foreach (Vector2 p in Ponds)
            {
                float dx = (x - p.x) / p.y, dz = (z - 0.6f) / 9.5f, r = Mathf.Sqrt(dx * dx + dz * dz);
                h = Mathf.Lerp(h, -0.95f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - r) * 2.6f)));
                // A little island of reeds in the middle.
                float bx = (x - p.x) / 2.6f, bz = (z - 1.6f) / 2.2f;
                h = Mathf.Lerp(h, 0.06f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - Mathf.Sqrt(bx * bx + bz * bz)) * 2.4f)));
            }
            return h;
        }

        static float Drawn(float x, float z) { return Ground(x, z) + 0.04f * Sculpt.Fbm(new Vector3(x * 0.4f, 0f, z * 0.6f), 2); }

        protected override void Build()
        {
            Keepsake barleys = Finds.Barley(), gears = Finds.Gears(), cattails = Finds.Cattails();
            Patch(barleys, new Vector3(8f, 0f, -2.4f));
            Patch(cattails, new Vector3(Ponds[0].x, 0.06f, 1.6f), Needs.Duck);
            Patch(barleys, new Vector3(31f, 0f, -2.6f), Needs.Moose);
            Hotspot under = Patch(gears, new Vector3(33.4f, 0f, 3.4f), Needs.Anyone, 1.9f);
            Patch(gears, new Vector3(44.6f, Balcony, 1.3f), Needs.Duck);
            Patch(gears, new Vector3(50f, Attic, 1.4f), Needs.Duck);
            Patch(cattails, new Vector3(Ponds[1].x, 0.06f, 1.6f), Needs.Duck);
            Patch(barleys, new Vector3(82.4f, 0f, 2.6f), Needs.Moose);
            Patch(cattails, new Vector3(86f, 0f, -2.8f));
            Cover(under, Heavy.Boulder(Stage, Root, Light, new Vector3(33.4f, 0f, 3.4f)));
            Leave(new Vector3(92f, 0f, -0.4f));
            barley = Hide("BARLEY", new Vector3(47f, Attic, 1.7f), 90f);
            Unfinished = "THE MILL IS STILL JAMMED. SOMETHING IN THE GEARS.";

            for (float x = 40f; x < 57f; x += 2f) for (float z = -5f; z < 7f; z += 2f) if (z > 0f || x > 44f && x < 52f) Land.KeepClear(x, z, 1.2f);
            foreach (Vector2 p in Ponds) Land.KeepClear(p.x, 0.6f, p.y - 0.4f);
            Mill();
            Machinery();
            Dock();
            Winch();
            Land.Ground(Drawn, Prairie.Paint, Surface.Soil, -46f, 142f, -6f, 74f, new[] { Look.Hex(0x5C8A34), Look.Hex(0x7A5638), Look.Hex(0x96704A), Look.Hex(0x5E432C) }, null, -4f, 0.6f);
            Material water = Light.Sea();
            water.SetVector("_Shallow", new Vector4(0.5f, 0.76f, 0.84f, 1f));
            water.SetVector("_Middle", new Vector4(0.34f, 0.6f, 0.74f, 1f));
            water.SetVector("_Deep", new Vector4(0.3f, 0.5f, 0.6f, 1f));
            foreach (Vector2 p in Ponds)
            {
                Props.SeaSheet(Root, water, Ground, p.x - p.y - 1f, p.x + p.y + 1f, -5.95f, 11f, 0.8f).localPosition = new Vector3(0f, Stage.Sea, 0f);
                for (int i = 0; i < 46; i++)
                {
                    float a = i * 2.39996f, r = i % 3 == 0 ? 0.2f + 0.05f * (i % 5) : 0.78f + 0.05f * (i % 5);
                    float x = p.x + Mathf.Cos(a) * r * p.y, z = i % 3 == 0 ? 1.8f + Mathf.Sin(a) * 1.6f : 0.6f + Mathf.Sin(a) * r * 9f;
                    if (z < -1f && i % 2 == 0 || z < -5.6f || z > 10f || Mathf.Abs(z - 1.6f) < 1.4f && Mathf.Abs(x - p.x) < 1.2f) continue;
                    Reeds(x, z);
                }
                for (int i = 0; i < 7; i++) Lily(p.x + Land.Dice.Range(-0.7f, 0.7f) * p.y, Land.Dice.Range(-4.6f, -1.6f), i);
            }
            foreach (float[] m in new[] { new[] { -7f, 13.4f }, new[] { 28.4f, 62.6f }, new[] { 79.4f, 100f } }) Prairie.Meadow(Land, Drawn, m[0], m[1]);
            Barley(-8f, 13f);
            Barley(30f, 41f);
            Barley(80f, 101f);
            Props.Fence(Land, Drawn, -6f, 13f, 6.9f, Prairie.Wood);
            Props.Fence(Land, Drawn, 80f, 100f, 6.9f, Prairie.Wood);
            foreach (float x in new[] { 2f, 27f, 63f, 90f, 99f }) Props.Tree(Land.Near(x), Land.Leaves(x), new Vector3(x, 0f, 10.4f + x % 3f), 6.4f + x % 2f, x % 4f < 2.5f ? Look.Hex(0x86B84C) : Look.Hex(0xE9A7C0), false, Land.Dice, 90);
            Prairie.Distance(Land, -30f, 130f, MillX);
            // The pump mill from the map, small beside the big one.
            MeshKit[] parts = GaleGrasslands.WindmillParts();
            var pump = new GameObject("Old pump").transform;
            pump.SetParent(Root, false);
            pump.localPosition = new Vector3(80f, 0.2f, 11.6f);
            pump.localScale = Vector3.one * 1.9f;
            parts[0].Spawn("Tower", pump, Land.Solid);
            parts[1].Spawn("Head", pump, Land.Solid).localPosition = new Vector3(0f, GaleGrasslands.Tall, 0f);
            vane = parts[2].Spawn("Wheel", pump, Land.Solid);
            vane.localPosition = new Vector3(0f, GaleGrasslands.Tall + 0.12f, -0.4f);

            wind = new WindLines(Root, Light, 32f, 66f, -3f, 7f, new Color(1f, 1f, 1f, 0.7f), 12);
            geese = new Birds(Root, Light, 7, new Vector3(50f, 19f, 34f), new Vector3(100f, 0f, 6f), 1.7f, Look.Hex(0x3E4650), 0.018f, true);
            Lean(0f);
        }

        Transform vane;

        void Reeds(float x, float z)
        {
            MeshKit kit = Land.Leaves(x);
            float y = Ground(x, z);
            for (int i = 0; i < 5; i++)
            {
                float px = x + Land.Dice.Range(-0.3f, 0.3f), pz = z + Land.Dice.Range(-0.2f, 0.2f), tall = Land.Dice.Range(1f, 1.7f);
                var foot = new Vector3(px, y - 0.05f, pz);
                Vector3 tip = foot + new Vector3(Land.Dice.Range(-0.2f, 0.2f), tall - y * 0.6f, 0f);
                kit.Blade(foot, new Vector3(0.05f, 0f, 0.01f), tip, Look.Hex(0x4C7A34), Look.Hex(0xA9C05C), tall);
                if (i > 1) continue;
                kit.Bend = tall;
                kit.Tube(tip + Vector3.down * 0.42f, tip + Vector3.down * 0.08f, 0.065f, Look.Hex(0x7A4A2A), 6);
                kit.Bend = 0f;
            }
        }

        void Lily(float x, float z, int n)
        {
            MeshKit kit = Land.Near(x);
            const int sides = 12;
            Vector3 m = new Vector3(x, Stage.Sea + 0.07f, z);
            float r = 0.34f + 0.05f * (n % 4);
            for (int i = 1; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides + n, a1 = (i + 1f) * Mathf.PI * 2f / sides + n;
                kit.Triangle(m, m + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r, m + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r, Vector3.up, i % 2 == 0 ? Look.Hex(0x5C9C48) : Look.Hex(0x6DAE52));
            }
            if (n % 2 == 1) return;
            kit.Place(m + Vector3.up * 0.06f, Quaternion.identity, 1f);
            Finds.Star(kit, 7, Look.Hex(0xFBE6F0), Look.Hex(0xFFD977), 0.2f, 0.2f);
            kit.Place(Vector3.zero);
        }

        /// <summary>A field of ripe barley along the back.</summary>
        void Barley(float left, float right)
        {
            for (int i = 0; i < (right - left) * 34f; i++)
            {
                float x = Land.Dice.Range(left, right), z = Land.Dice.Range(7.4f, 12f), tall = Land.Dice.Range(0.9f, 1.3f);
                var foot = new Vector3(x, Ground(x, z) - 0.03f, z);
                Land.Leaves(x).Blade(foot, new Vector3(0.05f, 0f, 0.01f), foot + new Vector3(Land.Dice.Range(0f, 0.3f), tall, 0f), Look.Hex(0x9A8A3C), Look.Tone(Look.Hex(0xF2D477), Land.Dice.Range(0.85f, 1.1f)), tall);
            }
        }

        // ---------------------------------------------------------------- The mill

        static float Girth(float y) { return Mathf.Lerp(4.5f, 2.9f, Mathf.Clamp01(y / 14f)); }

        void Mill()
        {
            const int around = 32;
            float[] rows = { 0f, 0.9f, 2.6f, 4.4f, 6.2f, 8f, Balcony, 10.2f, 11.4f, 12.6f, Attic, 15.4f };
            var body = new MeshKit { Surface = Surface.Boards };
            Color white = Look.Hex(0xEFE6D2), stone = Look.Hex(0x9A8E80), dark = Look.Hex(0x4A3A30);
            var middle = new Vector3(MillX, 0f, MillZ);
            for (int r = 0; r + 1 < rows.Length; r++)
                for (int i = 0; i < around; i++)
                {
                    float a0 = i * Mathf.PI * 2f / around, a1 = (i + 1) * Mathf.PI * 2f / around, a = (a0 + a1) / 2f, y0 = rows[r], y1 = rows[r + 1];
                    Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, -Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, -Mathf.Cos(a1));
                    float front = Mathf.Cos(a), side = Mathf.Abs(Mathf.Sin(a)) * Girth(y0);
                    // Open where the gears are, and in front of the attic.
                    bool open = front > 0f && (y0 >= Balcony - 0.01f && y1 <= 12.61f && side < 2.2f || y0 >= Attic - 0.01f);
                    if (open) continue;
                    if (front < -0.35f) continue; // never seen from the front
                    body.Surface = r == 0 ? Surface.Rock : Surface.Boards;
                    Color c = Look.Tone(r == 0 ? stone : white, 0.93f + 0.07f * Mathf.Sin(i * 2.3f + r));
                    body.Quad(middle + d0 * Girth(y0) + Vector3.up * y0, middle + d1 * Girth(y0) + Vector3.up * y0, middle + d1 * Girth(y1) + Vector3.up * y1, middle + d0 * Girth(y1) + Vector3.up * y1, (d0 + d1).normalized, c);
                }
            // Inside: a back wall and a floor.
            body.Surface = Surface.Boards;
            Color inside = Look.Hex(0x8A6A4C);
            foreach (float[] room in new[] { new[] { Balcony, 13.5f, 6.4f }, new[] { Attic, 16.4f, 4.6f } })
                body.Quad(new Vector3(MillX - 3f, room[0], room[2]), new Vector3(MillX + 3f, room[0], room[2]), new Vector3(MillX + 3f, room[1], room[2]), new Vector3(MillX - 3f, room[1], room[2]), Vector3.back, inside);
            body.Surface = Surface.WoodSideways;
            // The balcony all the way across, the gear room behind it, and the attic floor.
            body.Box(new Vector3(MillX, Balcony - 0.12f, 1.35f), new Vector3(10.4f, 0.24f, 2.5f), Prairie.Wood);
            body.Box(new Vector3(MillX, Balcony - 0.12f, 4.4f), new Vector3(5f, 0.24f, 4f), Look.Tone(Prairie.Wood, 0.85f));
            body.Box(new Vector3(MillX, Attic - 0.12f, 2.5f), new Vector3(6f, 0.24f, 4f), Prairie.Wood);
            body.Surface = Surface.Wood;
            for (int i = 0; i < 6; i++)
            {
                float x = MillX - 4.6f + i * 1.84f;
                body.Tube(new Vector3(x, Balcony - 0.2f, 0.4f), new Vector3(Mathf.Lerp(x, MillX, 0.35f), Balcony - 3f, 2.4f), 0.1f, 0.09f, 5, Look.Tone(Prairie.Wood, 0.8f), Prairie.Wood);
            }
            for (int s = -1; s <= 1; s += 2) body.Tube(new Vector3(MillX + s * 2.6f, Attic - 0.2f, 0.7f), new Vector3(MillX + s * 2.4f, Attic - 2f, 2.6f), 0.1f, 0.09f, 5, Look.Tone(Prairie.Wood, 0.8f), Prairie.Wood);
            // The cap, like the keel of a boat turned over.
            const int ribs = 14;
            body.Surface = Surface.Boards;
            for (int i = 0; i < ribs; i++)
            {
                float a0 = Mathf.PI * i / ribs, a1 = Mathf.PI * (i + 1) / ribs;
                System.Func<float, float, Vector3> at = (a, z) => new Vector3(MillX - Mathf.Cos(a) * 3.5f, 15.4f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.8f) * 2.9f, z);
                Vector3 n = new Vector3(-Mathf.Cos((a0 + a1) / 2f), Mathf.Sin((a0 + a1) / 2f), 0f);
                Color c = Look.Tone(Look.Hex(0xA8432F), i % 2 == 0 ? 0.94f : 1.04f);
                body.Quad(at(a0, 1.2f), at(a1, 1.2f), at(a1, 9f), at(a0, 9f), n, c);
                body.Quad(at(a0, 1.2f), at(a1, 1.2f), at(a1, 5f), at(a0, 5f), -n, Look.Tone(inside, 0.8f));
            }
            body.Surface = Surface.Wood;
            for (int s = -1; s <= 1; s += 2) body.Tube(new Vector3(MillX + s * 3.3f, Attic, 1.4f), new Vector3(MillX + s * 3.4f, 15.6f, 1.4f), 0.12f, 0.12f, 6, white, white);
            body.Surface = Surface.Plain;
            // The door that moose do not fit through, and three round windows.
            float face = MillZ - Girth(1.4f) - 0.06f;
            body.Box(new Vector3(MillX - 0.4f, 1.3f, face + 0.02f), new Vector3(1.5f, 2.6f, 0.2f), Look.Hex(0x3F7F8C));
            body.Box(new Vector3(MillX - 0.4f, 1.3f, face - 0.09f), new Vector3(1.2f, 0.12f, 0.08f), white);
            foreach (float[] w in new[] { new[] { 1.5f, 4.6f }, new[] { -1.7f, 5.4f }, new[] { 1.2f, 7.2f } })
            {
                float wz = MillZ - Mathf.Sqrt(Girth(w[1]) * Girth(w[1]) - w[0] * w[0]) - 0.05f;
                body.Ball(new Vector3(MillX + w[0], w[1], wz), new Vector3(0.52f, 0.52f, 0.1f), 14, 6, (u, v) => white);
                body.Glow = 0.8f;
                body.Ball(new Vector3(MillX + w[0], w[1], wz - 0.06f), new Vector3(0.38f, 0.38f, 0.08f), 12, 5, (u, v) => Look.Hex(0xFFD98A));
                body.Glow = 0f;
            }
            body.Spawn("Windmill", Root, Land.Solid, Light.Ink());
            Land.Shade(new Vector3(MillX, 0f, 2.4f), 6f);

            Stage.Solids.Add(Hollow(Solid.Round(MillX, MillZ, 4.4f, 8.6f), -1000f));
            Stage.Solids.Add(Hollow(Solid.Box(MillX - 5.2f, MillX + 5.2f, 0.1f, 2.6f, Balcony), Balcony - 0.24f));
            Stage.Solids.Add(Hollow(Solid.Box(MillX - 2.5f, MillX + 2.5f, 2.4f, 6.4f, Balcony), Balcony - 0.24f));
            Stage.Solids.Add(Hollow(Solid.Box(MillX - 3f, MillX + 3f, 0.5f, 4.4f, Attic), Attic - 0.24f));
            // The wall with the gears in it: one gap, as wide as a duck seen from the front.
            Stage.Solids.Add(Hollow(Solid.Box(MillX - 5.2f, MillX - 0.17f, Door - 0.2f, Door + 0.2f, 12.6f), Balcony - 0.2f));
            Stage.Solids.Add(Hollow(Solid.Box(MillX + 0.17f, MillX + 5.2f, Door - 0.2f, Door + 0.2f, 12.6f), Balcony - 0.2f));
            foreach (float s in new[] { -1f, 1f }) Stage.Solids.Add(Hollow(Solid.Box(MillX + s * 2.5f - 0.3f, MillX + s * 2.5f + 0.3f, Door, 6.6f, 12.6f), Balcony - 0.2f));
            Stage.Solids.Add(Hollow(Solid.Box(MillX - 3f, MillX + 3f, 6.2f, 7f, 12.6f), Balcony - 0.2f));
            Stage.Solids.Add(Hollow(Solid.Box(MillX - 3.4f, MillX + 3.4f, 4.2f, 7f, 19f), Attic - 0.2f));
            Stage.Slots.Add(new Slot { X = MillX, Z = Door });
        }

        static Solid Hollow(Solid s, float bottom) { s.Bottom = bottom; return s; }

        /// <summary>A gear seen from the front.</summary>
        static MeshKit Cog(float radius, int teeth, Color brass)
        {
            var kit = new MeshKit { Glow = 0.12f };
            Color dark = Look.Tone(brass, 0.66f);
            const float thick = 0.18f;
            for (int i = 0; i < teeth * 2; i++)
            {
                float a0 = i * Mathf.PI / teeth, a1 = (i + 1) * Mathf.PI / teeth, r = i % 2 == 0 ? radius : radius * 0.86f, hole = radius * 0.66f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f), z = Vector3.back * thick;
                kit.Quad(d0 * hole + z, d1 * hole + z, d1 * r + z, d0 * r + z, Vector3.back, Look.Tone(brass, i % 2 == 0 ? 1.06f : 0.96f));
                kit.Quad(d0 * r + z, d1 * r + z, d1 * r, d0 * r, d0 + d1, dark);
                kit.Quad(d0 * hole + z, d1 * hole + z, d1 * hole, d0 * hole, -d0 - d1, dark);
                if (i % 2 == 0) continue;
                Vector3 side = new Vector3(-d1.y, d1.x, 0f);
                kit.Quad(d1 * r + z, d1 * radius + z, d1 * radius, d1 * r, side, dark);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                kit.Tube(Vector3.back * 0.08f, d * radius * 0.7f + Vector3.back * 0.08f, radius * 0.075f, radius * 0.06f, 6, brass, brass);
            }
            kit.Ball(Vector3.back * 0.12f, new Vector3(radius * 0.18f, radius * 0.18f, 0.14f), 12, 6, (u, v) => Look.Tone(brass, 1.15f));
            return kit;
        }

        void Machinery()
        {
            Material skin = Light.Solid();
            cogs[0] = Cog(1.5f, 16, Look.Hex(0xD9A441)).Spawn("Gear", Root, skin, Light.Ink());
            cogs[1] = Cog(1.5f, 16, Look.Hex(0xC98A3A)).Spawn("Gear", Root, skin, Light.Ink());
            cogs[2] = Cog(0.62f, 8, Look.Hex(0xE8C566)).Spawn("Gear", Root, skin, Light.Ink());
            cogs[0].localPosition = new Vector3(MillX - 1.85f, Balcony + 1.62f, Door);
            cogs[1].localPosition = new Vector3(MillX + 1.85f, Balcony + 1.62f, Door);
            cogs[2].localPosition = new Vector3(MillX, Balcony + 2.75f, Door + 0.05f);

            // The sails: four long lattices with cloth on them, and a basket at the end of each.
            var kit = new MeshKit { Surface = Surface.Wood };
            Color spar = Look.Hex(0x8A5F40), cloth = Look.Hex(0xF6EEDC);
            for (int i = 0; i < 4; i++)
            {
                kit.Place(Vector3.zero, Quaternion.Euler(0f, 0f, i * 90f));
                kit.Surface = Surface.Wood;
                kit.Tube(Vector3.zero, new Vector3(0f, -Reach, 0f), 0.17f, 0.1f, 7, spar, spar);
                for (int k = 0; k < 7; k++) kit.Tube(new Vector3(-0.1f, -1.7f - k * 0.92f, 0f), new Vector3(1.55f, -1.7f - k * 0.92f, 0.1f), 0.045f, spar, 4);
                kit.Tube(new Vector3(1.5f, -1.5f, 0.1f), new Vector3(1.5f, -7.4f, 0.1f), 0.05f, spar, 4);
                kit.Surface = Surface.Plain;
                Color stripe = i % 2 == 0 ? Look.Hex(0xD9573F) : Look.Hex(0x3F7F8C);
                for (int k = 0; k < 6; k++)
                {
                    float y0 = -1.75f - k * 0.92f, y1 = y0 - 0.84f;
                    Color c = k == 1 || k == 4 ? stripe : cloth;
                    kit.Thin(new Vector3(0.12f, y0, 0.04f), new Vector3(1.45f, y0, 0.14f), new Vector3(1.45f, y1, 0.14f), new Vector3(0.12f, y1, 0.04f), Vector3.back, c, Look.Tone(c, 0.8f));
                }
            }
            kit.Place(Vector3.zero);
            kit.Surface = Surface.Plain;
            kit.Tube(new Vector3(0f, 0f, 3.4f), new Vector3(0f, 0f, -0.35f), 0.26f, 0.3f, 10, Look.Hex(0x59636D), Look.Hex(0x8A949C));
            kit.Ball(new Vector3(0f, 0f, -0.3f), 0.5f, Look.Hex(0xD9A441), 14);
            sails = kit.Spawn("Sails", Root, Land.Solid, Light.Ink());
            sails.localPosition = Hub;
            for (int i = 0; i < 4; i++)
            {
                var b = new MeshKit { Surface = Surface.WoodSideways };
                Color wicker = Look.Hex(0xC08A4E);
                b.Box(new Vector3(0f, -0.1f, 0f), new Vector3(1.7f, 0.2f, 1.5f), wicker);
                b.Surface = Surface.Plain;
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(new Vector3(s * 0.82f, -0.2f, 0.7f), new Vector3(s * 0.82f, 0.5f, 0.7f), 0.045f, spar, 5);
                    b.Tube(new Vector3(s * 0.82f, 0.45f, 0.7f), new Vector3(0f, 1.5f, 0.7f), 0.03f, Look.Hex(0xE9DDC2), 4);
                }
                b.Tube(new Vector3(-0.82f, 0.32f, 0.7f), new Vector3(0.82f, 0.32f, 0.7f), 0.04f, wicker, 5);
                basketModels[i] = b.Spawn("Basket", Root, Land.Solid, Light.Ink());
                baskets[i] = Solid.Box(-0.85f, 0.85f, -0.75f, 0.75f, 0f);
                Stage.Solids.Add(baskets[i]);
            }

            // The sack hoist from the balcony to the attic.
            kit = new MeshKit { Surface = Surface.WoodSideways };
            kit.Box(new Vector3(0f, 0.04f, 0f), new Vector3(1.6f, 0.14f, 1.6f), Look.Hex(0xB5432F));
            kit.Surface = Surface.Plain;
            for (int s = -1; s <= 1; s += 2) kit.Tube(new Vector3(s * 0.75f, 0.1f, 0.7f), new Vector3(0f, 1.7f, 0.7f), 0.035f, Look.Hex(0xE9DDC2), 4);
            hoist = new Mover(kit.Spawn("Hoist", Root, Land.Solid, Light.Ink()), Solid.Box(-0.8f, 0.8f, -0.8f, 0.8f, 0f), new Vector3(MillX + 4f, Balcony, 1.3f), new Vector3(MillX + 4f, Attic, 1.3f), 0.11f, 0.2f, Stage) { Speed = 0.3f };
            kit = Land.Near(MillX + 4f);
            kit.Tube(new Vector3(MillX + 4f, Balcony, 2.1f), new Vector3(MillX + 4f, 16.4f, 2.1f), 0.05f, Look.Hex(0xE9DDC2), 5);
            kit.Tube(new Vector3(MillX + 2.6f, 16f, 2.1f), new Vector3(MillX + 4.4f, 16.4f, 2.1f), 0.1f, spar, 6);

            plate = new Plate(new Vector3(MillX, Balcony, 4.8f), Root, Light, Look.Hex(0xF2C14E));
            plate.Pressed += () => Play(Free());
        }

        /// <summary>Somewhere to wait for a basket.</summary>
        void Dock()
        {
            MeshKit kit = Land.Near(MillX);
            kit.Surface = Surface.WoodSideways;
            kit.Box(new Vector3(MillX, 1.6f, -3.4f), new Vector3(4.4f, 0.2f, 1.9f), Prairie.Wood);
            kit.Surface = Surface.Wood;
            for (int s = -1; s <= 1; s += 2) for (int d = -1; d <= 1; d += 2) kit.Box(new Vector3(MillX + s * 2f, 0.8f, -3.4f + d * 0.75f), new Vector3(0.2f, 1.6f, 0.2f), Look.Tone(Prairie.Wood, 0.8f));
            kit.Surface = Surface.Plain;
            Stage.Solids.Add(Solid.Box(MillX - 2.2f, MillX + 2.2f, -4.35f, -2.45f, 1.7f));
            Prairie.Bale(Land, Stage, new Vector3(MillX - 3.4f, 0f, -3.5f), 0.95f, 0.85f);
            Land.Shade(new Vector3(MillX, 0f, -3.4f), 2.6f);
        }

        void Winch()
        {
            MeshKit kit = Land.Near(Capstan.x);
            kit.Surface = Surface.Rock;
            kit.Tube(Capstan + Vector3.down * 0.1f, Capstan + Vector3.up * 0.22f, 1.5f, 1.4f, 18, Look.Hex(0x8A8072), Look.Hex(0xA89C8A));
            kit.Surface = Surface.Plain;
            Vector3 from = Capstan + new Vector3(0.4f, 0.8f, 0.3f), to = new Vector3(MillX - 3.2f, 5.4f, 2.8f), last = from;
            for (int i = 1; i <= 8; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / 8f) + Vector3.down * Mathf.Sin(i / 8f * Mathf.PI) * 0.4f;
                kit.Tube(last, p, 0.05f, Look.Hex(0xD9CBA8), 5);
                last = p;
            }
            var post = new MeshKit { Surface = Surface.Wood };
            post.Tube(Vector3.up * 0.2f, Vector3.up * 1.6f, 0.5f, 0.44f, 12, Look.Hex(0x8A5F40), Look.Hex(0xA87850));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                post.Tube(Vector3.up * 1.25f, d * 1.75f + Vector3.up * 1.25f, 0.1f, 0.08f, 6, Look.Hex(0xC79A66), Look.Hex(0xE0B47C));
            }
            post.Surface = Surface.Plain;
            for (int i = 0; i < 4; i++) post.Tube(Vector3.up * (0.5f + i * 0.13f), Vector3.up * (0.6f + i * 0.13f), 0.58f, Look.Hex(0xD9CBA8), 12);
            drum = post.Spawn("Capstan", Root, Land.Solid, Light.Ink());
            drum.localPosition = Capstan;
            Stage.Solids.Add(Solid.Round(Capstan.x, Capstan.z, 1.1f, 99f));
            Land.KeepClear(Capstan.x, Capstan.z, 2.4f);
            Land.Shade(Capstan, 2.2f);
        }

        // ---------------------------------------------------------------- Play

        void Lean(float dt)
        {
            speed = Mathf.MoveTowards(speed, pushes >= 3 ? freed ? 0.27f : 0.23f : 0f, dt * 0.08f);
            if (clear)
            {
                // Stand crosswise for a moment, so the sails are not in front of what is being said.
                float open = (Mathf.FloorToInt(turn / (Mathf.PI / 2f)) + 0.5f) * Mathf.PI / 2f;
                turn = Mathf.MoveTowards(turn, open, dt * 0.9f);
                speed = 0f;
            }
            else turn += speed * dt;
            sails.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg + Mathf.Sin(Clock * 0.9f) * (pushes >= 3 ? 0f : 0.7f));
            for (int i = 0; i < 4; i++)
            {
                float a = turn + i * Mathf.PI / 2f;
                Vector3 p = Hub + new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * Reach;
                baskets[i].Center = new Vector3(p.x, 0f, p.z);
                baskets[i].Top = p.y;
                baskets[i].Bottom = p.y - 0.25f;
                basketModels[i].localPosition = p;
                basketModels[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 1.7f + i) * 2f);
            }
            if (freed) cog += dt * 0.8f;
            float jam = freed ? 0f : Mathf.Max(0f, Mathf.Sin(Clock * 5f)) * 1.6f * Mathf.Clamp01(speed * 6f);
            cogs[0].localRotation = Quaternion.Euler(0f, 0f, cog * Mathf.Rad2Deg + jam);
            cogs[1].localRotation = Quaternion.Euler(0f, 0f, -cog * Mathf.Rad2Deg - jam);
            cogs[2].localRotation = Quaternion.Euler(0f, 0f, cog * 2.4f * Mathf.Rad2Deg + jam);
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene || pushes >= 3 || new Vector2(at.x - Capstan.x, at.z - Capstan.z).magnitude > 3f) return;
            pushes++;
            wound += 120f;
            Shake(0.3f);
            Sand.Burst(Capstan + Vector3.up * 0.3f, 8, 2.4f, 2f, 0.18f, 5f);
            if (pushes < 3)
            {
                Text.Note(pushes + " OF 3 TURNS", 1.6f);
                return;
            }
            Play(Turning());
        }

        IEnumerator Turning()
        {
            LookAt = new Vector3(46f, 7.6f, 0f);
            StandAt = new Vector3(-4f, -1f, -35f);
            yield return Wait(2.6f);
            yield return Say(Speaker.Duck, "IT'S A FERRIS WHEEL!");
            LookAt = null;
            StandAt = null;
        }

        IEnumerator Free()
        {
            clear = true;
            LookAt = new Vector3(MillX, Balcony + 1.5f, 2f);
            StandAt = new Vector3(0f, 1f, -11f);
            Shake(0.8f);
            Sand.Burst(new Vector3(MillX, Balcony + 2.6f, Door - 0.3f), 12, 3f, 3f, 0.14f, 6f);
            yield return Wait(0.5f);
            freed = true;
            Unfinished = "";
            yield return Wait(1.5f);
            yield return Say(Speaker.Duck, "A FEATHER WAS STUCK IN IT! A BROWN ONE. HMM.");
            LookAt = null;
            StandAt = null;
            clear = false;
            CheckDone();
        }

        protected override void Live(float dt, bool playing)
        {
            Lean(dt);
            drawnWound = Mathf.MoveTowards(drawnWound, wound, dt * 190f);
            drum.localRotation = Quaternion.Euler(0f, drawnWound, 0f);
            bool riding = Duck.Standing == hoist.Solid;
            hoist.Goal = freed && riding ? 1f : hoist.Now > 0f && Duck.Position.y > Attic - 1f && Duck.Position.y < Attic + 2f && !riding ? hoist.Goal : riding ? hoist.Goal : 0f;
            hoist.Tick(dt);
            plate.Tick(Clock, dt, plate.Under(Duck.Position) && Duck.Grounded);
            wind.Strength = Mathf.MoveTowards(wind.Strength, pushes >= 3 ? 0.7f : 0.2f, dt * 0.4f);
            wind.Tick(Clock * (pushes >= 3 ? 1f : 0.6f), 1f);
            vane.localRotation = Quaternion.Euler(0f, 0f, Clock * 60f);
            geese.Tick(Clock);
            if (!playing) return;
            if (Duck.Floating && Duck.Position.x < 30f) Remark(Speaker.Duck, "THIS IS MY FLOATING SPOT! IT STILL FITS!");
            foreach (Solid b in baskets) if (Duck.Standing == b && Duck.Position.y > 8f) Remark(Speaker.Duck, "I CAN SEE THE WHOLE WAY WE CAME!");
        }

        protected override bool Steady(Walker who)
        {
            foreach (Solid b in baskets) if (who.Standing == b) return false;
            return who.Standing != hoist.Solid;
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            foreach (Hotspot h in Spots) if (h.Showing) return false;
            if (pushes < 3 && p.x > 35f && p.x < 60f)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE CAPSTAN AROUND" : "TAB: THE MOOSE CAN WIND THE MILL UP");
                return true;
            }
            if (pushes < 3 || p.x < 36f || p.x > 60f) return false;
            if (p.y < 1.5f)
            {
                if (freed && barley.Found && Spots[4].Left + Spots[5].Left == 0) return false;
                Text.Hint(Active == Duck ? "HOP UP ONTO THE DOCK AND WAIT FOR A BASKET" : "TAB: THE DUCK CAN RIDE THE SAILS");
                return true;
            }
            foreach (Solid b in baskets)
                if (Duck.Standing == b)
                {
                    Text.Hint(p.y < Balcony + 1f ? "HOLD ON TIGHT..." : p.x > MillX ? "SPACE: GLIDE OVER TO THE BALCONY" : "HOLD SPACE: GLIDE DOWN TO THE MILL");
                    return true;
                }
            if (p.y < 4f)
            {
                Text.Hint("SPACE: HOP INTO A BASKET AS IT COMES BY");
                return true;
            }
            if (p.y > Balcony - 0.5f && p.y < Attic - 0.5f && !freed && Mathf.Abs(p.x - MillX) < 3f)
            {
                if (p.z < Door) Text.Hint(Duck.Sideways ? "UP: SLIP BETWEEN THE GEARS" : "HOLD SHIFT: TURN SIDEWAYS");
                else Text.Hint("STEP ON THE GOLD PLATE");
                return true;
            }
            if (p.y > Balcony - 0.5f && p.y < Attic - 0.5f && freed)
            {
                Text.Hint(p.z > Door ? "HOLD SHIFT: SLIP BACK OUT" : Duck.Standing == hoist.Solid ? "GOING UP" : "RIDE THE HOIST TO THE ATTIC");
                return true;
            }
            return false;
        }

        protected override void Follow(Walker other)
        {
            // The moose stays on the ground while the duck is up the mill, and the duck waits there for the moose.
            if (Mathf.Abs(other.Position.y - Active.Position.y) > 1.4f) return;
            base.Follow(other);
        }

        protected override int Part(Vector3 p) { return p.y > 5f ? 1 : 0; }

        protected override Vector3 Aim(Vector3 p) { return new Vector3(p.x + 0.8f, 1.9f + Mathf.Max(0f, p.y) * 0.96f, p.z * 0.5f - 0.3f); }

        protected override Vector3 Away(Vector3 p)
        {
            // Further back around the mill, to see the sails coming.
            float close = Mathf.Clamp01((13f - Mathf.Abs(p.x - MillX)) / 6f);
            return new Vector3(0f, Mathf.Lerp(3.2f, 2.4f, close), Mathf.Lerp(-17f, -20.5f, close));
        }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "I KNOW THIS POND.");
            yield return Wait(0.6f);
            yield return Say(Speaker.Duck, "THIS IS HOME.");
            yield return Say(Speaker.Moose, "SO IT IS.");
        }

        protected override IEnumerator Reunion()
        {
            clear = true;
            yield return Say(Speaker.Duck, "BARLEY! THERE YOU ARE!");
            yield return Say(Speaker.Friend, "I'VE BEEN UP HERE SINCE AUTUMN. BEST SPOT I EVER FOUND.");
            yield return Wait(0.8f);
            yield return Say(Speaker.Friend, "DID I WIN?");
            clear = false;
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "WE WENT THE WRONG WAY THE WHOLE TIME.");
            yield return Say(Speaker.Moose, "HMM.");
            yield return Say(Speaker.Duck, "AND WE'RE HOME.");
        }
    }
}
