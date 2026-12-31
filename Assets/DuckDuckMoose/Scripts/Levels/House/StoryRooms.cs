using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Everything inside the house and around it.</summary>
    public partial class StoryHouse
    {
        Carpentry Wood() { return new Carpentry { Surface = Surface.WoodSideways }; }

        void Furnish(string name, Carpentry kit) { kit.Spawn(name, root, fine, ink); }

        /// <summary>A framed picture on the back wall.</summary>
        void Framed(Carpentry kit, Vector3 at, float wide, float high, Color frame, Color paper, string[] rows, System.Func<char, Color> paint)
        {
            kit.Surface = Surface.WoodSideways;
            kit.Block(at + Vector3.back * 0.03f, new Vector3(wide + 0.12f, high + 0.12f, 0.06f), frame, 0.02f);
            kit.Surface = Surface.Plain;
            kit.Block(at + Vector3.back * 0.05f, new Vector3(wide, high, 0.03f), paper, 0f);
            float size = Mathf.Min(wide / (rows[0].Length + 1f), high / (rows.Length + 1f));
            kit.Picture(at + Vector3.back * 0.07f, size, rows, paint);
        }

        void Rug(Carpentry kit, Vector3 at, float wide, float deep, Color middle, Color edge)
        {
            kit.Surface = Surface.Snow;
            for (int i = 0; i < 3; i++)
            {
                float k = 1f - i * 0.2f;
                Color c = i % 2 == 0 ? edge : middle;
                for (int a = 0; a < 36; a++)
                {
                    float a0 = a * Mathf.PI / 18f, a1 = (a + 1) * Mathf.PI / 18f, y = 0.02f + i * 0.008f;
                    kit.Triangle(at + Vector3.up * y, at + new Vector3(Mathf.Cos(a0) * wide * k, y, Mathf.Sin(a0) * deep * k), at + new Vector3(Mathf.Cos(a1) * wide * k, y, Mathf.Sin(a1) * deep * k), Vector3.up, c);
                }
            }
        }

        void Lamp(Carpentry kit, Vector3 at, float high, float shade, Color cloth)
        {
            kit.Surface = Surface.Plain;
            kit.Tube(at, at + Vector3.up * 0.05f, shade * 0.7f, shade * 0.55f, 14, Paint(0x8A5A24), Paint(0xC98F3B));
            kit.Tube(at + Vector3.up * 0.05f, at + Vector3.up * (high - shade), 0.03f, Paint(0xC98F3B), 8);
            Shine(0.75f, k => k.Tube(at + Vector3.up * (high - shade * 1.1f), at + Vector3.up * high, shade, shade * 0.6f, 16, Look.Tone(cloth, 1.15f), cloth));
            Lamplight(at + new Vector3(0f, high - shade * 0.5f, shade + 0.12f), 1.9f, 1.6f, 0.62f);
        }

        /// <summary>Adds something that glows only while this room's light is on.</summary>
        void Shine(float glow, System.Action<Carpentry> draw)
        {
            rooms[building].Lit.Glow = glow;
            draw(rooms[building].Lit);
            draw(rooms[building].Unlit);
        }

        void Coat(Carpentry kit, Vector3 hook, float length, Color cloth)
        {
            kit.Surface = Surface.Snow;
            Color dark = Look.Tone(cloth, 0.72f);
            kit.Tube(hook + new Vector3(0f, -length, 0f), hook + new Vector3(0f, -0.12f, 0f), 0.27f, 0.13f, 10, dark, cloth);
            kit.Ball(hook + Vector3.down * 0.14f, new Vector3(0.2f, 0.12f, 0.14f), 10, 6, (u, v) => cloth);
            foreach (float s in new[] { -1f, 1f })
                kit.Tube(hook + new Vector3(s * 0.26f, -length * 0.72f, -0.06f), hook + new Vector3(s * 0.15f, -0.2f, 0f), 0.08f, 0.09f, 8, dark, cloth);
            for (int i = 0; i < 3; i++) kit.Ball(hook + new Vector3(0f, -0.32f - i * 0.2f, -0.17f - i * 0.03f), 0.025f, Paint(0xF1DFA8), 6);
        }

        void BuildEntryway()
        {
            var kit = Wood();
            // Wainscot along the wall.
            for (float x = Left + 0.02f; x < StairLow - 0.1f; x += 0.3f) kit.Slab(x, x + 0.28f, 0.15f, 1.05f, Back - 0.05f, Back, Paint(0xEADFC4), 0.015f);
            kit.Slab(Left, StairLow, 1.05f, 1.14f, Back - 0.09f, Back, Paint(0xF4EBD6), 0.02f);
            // Door.
            float d = Door.x;
            kit.Slab(d - 0.62f, d + 0.62f, 0f, 2.55f, Back - 0.1f, Back, Paint(0xF4EBD6), 0.02f);
            kit.Slab(d - 0.5f, d + 0.5f, 0.02f, 2.42f, Back - 0.16f, Back - 0.05f, Paint(0xA8412F), 0.02f);
            kit.Slab(d - 0.36f, d + 0.36f, 0.2f, 1.05f, Back - 0.2f, Back - 0.1f, Paint(0xBF5540), 0.03f);
            kit.Ball(new Vector3(d + 0.38f, 1.15f, Back - 0.24f), 0.055f, Paint(0xE9B23A), 10);
            Window(kit, new Vector3(d, 1.75f, Back - 0.16f), 0.62f, 0.85f, Paint(0xF4EBD6));
            // Mat, boots and an umbrella stand.
            kit.Surface = Surface.Soil;
            kit.Slab(d - 0.6f, d + 0.6f, 0f, 0.04f, 0.9f, 1.7f, Paint(0x8A6A44), 0.015f);
            kit.Surface = Surface.Plain;
            foreach (float x in new[] { -7.62f, -7.4f })
            {
                kit.Tube(new Vector3(x, 0.05f, 1.75f), new Vector3(x, 0.5f, 1.78f), 0.09f, 0.1f, 10, Paint(0x2E6E8C), Paint(0x3C89A8));
                kit.Ball(new Vector3(x, 0.08f, 1.66f), new Vector3(0.09f, 0.08f, 0.17f), 10, 6, (u, v) => Paint(0x2E6E8C));
            }
            // Coat rack: big coats that reach nearly to the floor.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(-5.75f, -4.0f, 1.86f, 2.0f, Back - 0.12f, Back, Paint(0x8A4F2A), 0.02f);
            kit.Slab(-5.8f, -3.95f, 2.0f, 2.06f, Back - 0.4f, Back, Paint(0x8A4F2A), 0.02f);
            Coat(kit, new Vector3(-5.45f, 1.84f, 1.72f), 1.62f, Paint(0xD9A62E));
            Coat(kit, new Vector3(-4.88f, 1.84f, 1.55f), 1.5f, Paint(0x6E4630));
            Coat(kit, new Vector3(-4.32f, 1.84f, 1.72f), 1.66f, Paint(0x3D5C7A));
            kit.Surface = Surface.Snow;
            kit.Tube(new Vector3(-5.5f, 2.08f, 1.98f), new Vector3(-5.5f, 2.13f, 1.98f), 0.3f, 0.3f, 18, Paint(0xC9A25A), Paint(0xD9B871));
            kit.Ball(new Vector3(-5.5f, 2.16f, 1.98f), new Vector3(0.17f, 0.14f, 0.17f), 14, 7, (u, v) => v < 0.62f ? Paint(0xA8412F) : Paint(0xD9B871));
            Spot("THE COATS", new Vector3(-4.88f, 0f, 0.75f), new Vector3(-4.88f, 0f, 1.86f), "NOT IN THE COATS. JUST... COATS.", 1, 2);

            // The little table past the stairs, and a rug.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(0.95f, 1.95f, 0.78f, 0.86f, 1.55f, 2.1f, Paint(0x8A4F2A), 0.02f);
            kit.Slab(1.05f, 1.85f, 0.6f, 0.78f, 1.62f, 2.08f, Paint(0x9C5E34), 0.02f);
            kit.Legs(new Vector3(1.45f, 0f, 1.83f), 0.76f, 0.36f, 0.62f, 0.05f, Paint(0x8A4F2A));
            Lamp(kit, new Vector3(1.6f, 0.86f, 1.85f), 0.72f, 0.24f, Paint(0xFFE0A0));
            Rug(kit, new Vector3(-1.6f, 0f, -0.9f), 2.1f, 0.85f, Paint(0xD9B871), Paint(0x9C3B3B));
            Rug(kit, new Vector3(-5.6f, 0f, -0.6f), 1.3f, 0.7f, Paint(0xE4D6B6), Paint(0x4E7F74));
            Wall(0, 0.8f, Middle, 1.4f, Back);

            // Pictures climbing the stairs' wall.
            string[] hill = { "..........", "...oo.....", "...oo.....", "......g...", ".gg..ggg..", "gggggggggg" };
            string[] boat = { "....w.....", "....ww....", "....www...", "....w.....", ".rrrrrrr..", "bbbbbbbbbb" };
            System.Func<char, Color> paint = c => c == 'o' ? Paint(0xF2B84B) : c == 'g' ? Paint(0x5E8C57) : c == 'w' ? Paint(0xFFFFFF) : c == 'r' ? Paint(0xB5432F) : Paint(0x4A8DB0);
            Framed(kit, new Vector3(-2.75f, 1.75f, Back), 0.62f, 0.44f, Paint(0x8A4F2A), Paint(0xCFE0E0), hill, paint);
            Framed(kit, new Vector3(-1.75f, 2.35f, Back), 0.55f, 0.5f, Paint(0xC98F3B), Paint(0xDCE9E4), boat, paint);
            Furnish("Entryway", kit);

            // Grandfather clock by the wall.
            var clock = Wood();
            clock.Slab(-7.9f, -7.4f, 0f, 0.35f, 0.1f, 0.6f, Paint(0x6E3B1E), 0.03f);
            clock.Slab(-7.86f, -7.44f, 0.35f, 1.55f, 0.2f, 0.55f, Paint(0x7F4524), 0.02f);
            clock.Slab(-7.92f, -7.38f, 1.55f, 2.2f, 0.12f, 0.6f, Paint(0x6E3B1E), 0.03f);
            clock.Slab(-7.8f, -7.5f, 0.5f, 1.45f, 0.17f, 0.21f, Paint(0x2B1A14), 0.01f);
            clock.Surface = Surface.Plain;
            clock.Tube(new Vector3(-7.65f, 1.87f, 0.12f), new Vector3(-7.65f, 1.87f, 0.08f), 0.22f, Paint(0xF6ECD0), 24);
            clock.Tube(new Vector3(-7.65f, 1.87f, 0.07f), new Vector3(-7.65f, 2.02f, 0.07f), 0.014f, Paint(0x2B1A14), 5);
            clock.Tube(new Vector3(-7.65f, 1.87f, 0.07f), new Vector3(-7.74f, 1.92f, 0.07f), 0.018f, Paint(0x2B1A14), 5);
            Furnish("Clock", clock);
            var swing = new Carpentry();
            swing.Tube(Vector3.zero, Vector3.down * 0.7f, 0.012f, Paint(0xC98F3B), 6);
            swing.Tube(new Vector3(0f, -0.74f, 0.015f), new Vector3(0f, -0.74f, -0.015f), 0.09f, Paint(0xE9B23A), 18);
            pendulum = swing.Spawn("Pendulum", root, fine);
            pendulum.localPosition = new Vector3(-7.65f, 1.4f, 0.14f);
            Wall(0, Left, -7.35f, 0f, 0.65f);
            Wall(0, -5.75f, -4.05f, 1.35f, Back);

            Spot("THE CUPBOARD", new Vector3(-0.1f, 0f, 0.45f), new Vector3(-0.2f, 0f, 1.35f), "NOPE. ONE BROOM. NO CHILDREN.", 0, 4);
            Lamplight(new Vector3(-3.4f, 2.1f, 1.9f), 3.2f, 1.7f, 0.3f);
        }

        void BuildGarage()
        {
            var kit = Wood();
            // Workbench.
            kit.Slab(2.5f, 4.9f, 0.86f, 0.97f, 1.4f, 2.15f, Paint(0xB97A45), 0.02f);
            foreach (float x in new[] { 2.6f, 4.68f }) kit.Slab(x, x + 0.14f, 0f, 0.86f, 1.48f, 2.1f, Paint(0x8F5B33), 0.02f);
            kit.Slab(2.7f, 4.7f, 0.25f, 0.32f, 1.5f, 2.1f, Paint(0x9C6539), 0.02f);
            // Pegboard with tools.
            kit.Surface = Surface.Plain;
            kit.Slab(2.55f, 4.85f, 1.35f, 2.55f, Back - 0.06f, Back, Paint(0xC9A36B), 0.01f);
            for (int i = 0; i < 9; i++) for (int k = 0; k < 4; k++) kit.Block(new Vector3(2.75f + i * 0.24f, 1.5f + k * 0.3f, Back - 0.065f), Vector3.one * 0.022f, Paint(0x7D5F38), 0f);
            Color steel = Paint(0xB9C0C6), red = Paint(0xC2452F);
            float z = Back - 0.11f;
            kit.Tube(new Vector3(2.95f, 1.6f, z), new Vector3(2.95f, 2.15f, z), 0.028f, Paint(0xD39A5C), 7);
            kit.Block(new Vector3(2.95f, 2.2f, z), new Vector3(0.32f, 0.11f, 0.09f), steel, 0.02f);
            kit.Triangle(new Vector3(3.3f, 1.62f, z), new Vector3(3.3f, 1.82f, z), new Vector3(3.95f, 1.72f, z), Vector3.back, steel);
            kit.Block(new Vector3(3.24f, 1.73f, z), new Vector3(0.18f, 0.24f, 0.06f), red, 0.03f);
            for (int i = 0; i < 3; i++)
            {
                float x = 3.35f + i * 0.22f;
                kit.Tube(new Vector3(x, 2.02f, z), new Vector3(x, 2.24f, z), 0.014f, steel, 6);
                kit.Tube(new Vector3(x, 2.24f, z), new Vector3(x, 2.4f, z), 0.035f, i == 1 ? Paint(0xE0A62E) : red, 8);
            }
            kit.Tube(new Vector3(4.4f, 1.62f, z), new Vector3(4.4f, 2.2f, z), 0.03f, steel, 7);
            kit.Tube(new Vector3(4.4f, 2.27f, z + 0.03f), new Vector3(4.4f, 2.27f, z - 0.03f), 0.1f, steel, 8);
            // On the bench: a jar of brushes, a vice, a half-built birdhouse.
            kit.Tube(new Vector3(2.8f, 0.97f, 1.8f), new Vector3(2.8f, 1.17f, 1.8f), 0.09f, Paint(0x6FA3A8), 12);
            foreach (float s in new[] { -1f, 0f, 1f }) kit.Tube(new Vector3(2.8f + s * 0.03f, 1.15f, 1.8f), new Vector3(2.8f + s * 0.1f, 1.4f, 1.8f), 0.013f, Paint(0xD39A5C), 5);
            kit.Surface = Surface.WoodSideways;
            kit.Block(new Vector3(3.65f, 1.16f, 1.75f), new Vector3(0.34f, 0.36f, 0.3f), Paint(0xE0B277), 0.015f);
            kit.Place(new Vector3(3.65f, 1.34f, 1.75f), Quaternion.Euler(0f, 0f, 45f));
            kit.Block(Vector3.zero, new Vector3(0.3f, 0.3f, 0.34f), Paint(0xB5533A), 0.015f);
            kit.Place(Vector3.zero);
            kit.Surface = Surface.Plain;
            kit.Tube(new Vector3(3.65f, 1.2f, 1.61f), new Vector3(3.65f, 1.2f, 1.59f), 0.065f, Paint(0x2B1A14), 14);
            kit.Block(new Vector3(4.45f, 1.1f, 1.7f), new Vector3(0.3f, 0.22f, 0.22f), Paint(0x4B6A86), 0.03f);
            // Shelves with paint cans.
            kit.Surface = Surface.WoodSideways;
            for (int i = 0; i < 3; i++) kit.Slab(5.35f, 7.55f, 1.15f + i * 0.62f, 1.21f + i * 0.62f, 1.72f, 2.18f, Paint(0x9C6539), 0.015f);
            foreach (float x in new[] { 5.35f, 7.49f }) kit.Slab(x, x + 0.07f, 0f, 2.5f, 1.74f, 2.18f, Paint(0x8F5B33), 0.015f);
            kit.Surface = Surface.Plain;
            Color[] cans = { Paint(0x4B8F8C), Paint(0xD9A62E), Paint(0xC2553F), Paint(0x7F93A8), Paint(0xE8DCC0) };
            for (int i = 0; i < 10; i++)
            {
                Vector3 at = new Vector3(5.62f + (i % 5) * 0.42f, 1.21f + (i / 5) * 0.62f, 1.93f);
                if (i == 3 || i == 6) continue;
                kit.Tube(at, at + Vector3.up * 0.27f, 0.13f, steel, 14);
                kit.Tube(at + Vector3.up * 0.05f, at + Vector3.up * 0.21f, 0.135f, cans[(i * 3) % 5], 14);
            }
            // Tyres.
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = new Vector3(5.45f, 0.11f + i * 0.2f, 1.25f);
                kit.Tube(at + Vector3.down * 0.09f, at + Vector3.up * 0.09f, 0.36f, Paint(0x2C2B33), 20);
                kit.Tube(at + Vector3.up * 0.09f, at + Vector3.up * 0.095f, 0.2f, Paint(0x6A6A74), 16);
            }
            // The rolled-up door.
            kit.Surface = Surface.Snow;
            kit.Tube(new Vector3(7.72f, 2.7f, Front + 0.25f), new Vector3(7.72f, 2.7f, 1.75f), 0.25f, Paint(0xDAD4C6), 16);
            // A cardboard box big enough for a refrigerator, or a child.
            Color card = Paint(0xC4935A), inside = Paint(0x8F6638);
            const float bx = 6.6f, bz = 0.85f, r = 0.52f;
            kit.Slab(bx - r, bx + r, 0f, 0.82f, bz - r, bz - r + 0.04f, card, 0.01f);
            kit.Slab(bx - r, bx + r, 0f, 0.82f, bz + r - 0.04f, bz + r, inside, 0.01f);
            foreach (float s in new[] { -1f, 1f }) kit.Block(new Vector3(bx + s * (r - 0.02f), 0.41f, bz), new Vector3(0.04f, 0.82f, r * 2f), s < 0f ? card : inside, 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Place(new Vector3(bx + s * r, 0.82f, bz), Quaternion.Euler(0f, 0f, -s * 38f));
                kit.Block(new Vector3(s * 0.22f, 0f, 0f), new Vector3(0.44f, 0.03f, r * 2f), card, 0.01f);
            }
            kit.Place(new Vector3(bx, 0.82f, bz - r), Quaternion.Euler(-60f, 0f, 0f));
            kit.Block(new Vector3(0f, 0f, -0.2f), new Vector3(r * 2f, 0.03f, 0.4f), card, 0.01f);
            kit.Place(Vector3.zero);
            kit.Picture(new Vector3(bx, 0.45f, bz - r - 0.012f), 0.045f, new[] { "..x....x..", ".xxx..xxx.", "xxxxxxxxxx", "..x....x..", "..x....x..", "..x....x.." }, c => Paint(0x7A3E22));
            Furnish("Garage", kit);
            Wall(0, 2.3f, 5f, 1.3f, Back);
            Wall(0, 5f, 7.7f, 1.6f, Back);
            Wall(0, 5.05f, 5.85f, 0.85f, Back);
            Wall(0, bx - r, bx + r, bz - r, bz + r);
            Spot("THE BOX", new Vector3(6.6f, 0f, -0.2f), new Vector3(bx, 0.2f, bz), "EMPTY. GOOD BOX, THOUGH.", 0, 3);

            var hang = new Carpentry();
            hang.Tube(new Vector3(5.2f, Storey - Slab, 0f), new Vector3(5.2f, 2.72f, 0f), 0.015f, Paint(0x2B2B33), 5);
            hang.Tube(new Vector3(5.2f, 2.6f, 0f), new Vector3(5.2f, 2.74f, 0f), 0.24f, 0.06f, 16, Paint(0x3F6F62), Paint(0x3F6F62));
            Shine(1f, k => k.Ball(new Vector3(5.2f, 2.58f, 0f), 0.075f, Paint(0xFFF0C0), 10));
            Furnish("Garage lamp", hang);
            Lamplight(new Vector3(5.2f, 1.9f, 1.3f), 2.4f, 1.6f, 0.4f, 0xFFE9B8);
        }

        void BuildDriveway()
        {
            var kit = new Carpentry { Surface = Surface.Snow };
            for (int i = 0; i < 4; i++)
                kit.Slab(Right + 0.27f + i * 1.95f, Right + 0.24f + (i + 1) * 1.95f, -0.2f, 0f, Front + 0.1f, 2.6f, Look.Tone(Paint(0x8C8A92), dice.Range(0.93f, 1.06f)), 0.03f);
            kit.Spawn("Driveway", root, nightCalm, nightInk);

            // The family car: nothing fancy, and well looked after.
            var car = new Carpentry();
            Color paint = Paint(0x4E8C93), under = Paint(0x2E3440), chrome = Paint(0xC9CFD6), pane = Paint(0x9FC4D6);
            const float x0 = 9.7f, z0 = 0.35f, z1 = 2.0f;
            // The outline of the body, sill to roof, from the back of the car to the front.
            float[] xs = { 0f, 0.08f, 0.6f, 1.15f, 1.75f, 2.75f, 3.35f, 4.15f, 4.4f, 4.45f };
            float[] body = { 0.62f, 0.86f, 0.92f, 0.95f, 0.95f, 0.95f, 0.93f, 0.84f, 0.7f, 0.5f };
            float[] roof = { 0f, 0f, 0f, 0.98f, 1.46f, 1.5f, 0.98f, 0f, 0f, 0f };
            for (int i = 0; i < xs.Length - 1; i++)
            {
                float l = x0 + xs[i], r = x0 + xs[i + 1], a = body[i], b = body[i + 1];
                foreach (float z in new[] { z0, z1 })
                    car.Quad(new Vector3(l, 0.3f, z), new Vector3(r, 0.3f, z), new Vector3(r, b, z), new Vector3(l, a, z), z == z0 ? Vector3.back : Vector3.forward, paint);
                car.Quad(new Vector3(l, a, z0), new Vector3(r, b, z0), new Vector3(r, b, z1), new Vector3(l, a, z1), Vector3.up, Look.Tone(paint, 1.1f));
                if (roof[i] <= 0f || roof[i + 1] <= 0f) continue;
                float c = roof[i], d = roof[i + 1];
                const float inset = 0.13f;
                car.Quad(new Vector3(l, a, z0 + 0.03f), new Vector3(r, b, z0 + 0.03f), new Vector3(r, d, z0 + inset), new Vector3(l, c, z0 + inset), Vector3.back, paint);
                car.Quad(new Vector3(l, c, z0 + inset), new Vector3(r, d, z0 + inset), new Vector3(r, d, z1 - inset), new Vector3(l, c, z1 - inset), Vector3.up, i == 4 ? Look.Tone(paint, 1.15f) : pane);
            }
            car.Quad(new Vector3(x0, 0.3f, z0), new Vector3(x0, 0.3f, z1), new Vector3(x0, body[0], z1), new Vector3(x0, body[0], z0), Vector3.left, paint);
            car.Quad(new Vector3(x0 + 4.45f, 0.3f, z0), new Vector3(x0 + 4.45f, 0.3f, z1), new Vector3(x0 + 4.45f, 0.5f, z1), new Vector3(x0 + 4.45f, 0.5f, z0), Vector3.right, paint);
            // Side windows, door lines, handles.
            car.Glow = 0.25f;
            float w = z0 + 0.05f;
            car.Quad(new Vector3(x0 + 1.42f, 1.0f, w - 0.02f), new Vector3(x0 + 2.18f, 1.0f, w - 0.02f), new Vector3(x0 + 2.18f, 1.39f, w + 0.05f), new Vector3(x0 + 1.8f, 1.39f, w + 0.05f), Vector3.back, pane);
            car.Quad(new Vector3(x0 + 2.28f, 1.0f, w - 0.02f), new Vector3(x0 + 3.16f, 1.0f, w - 0.02f), new Vector3(x0 + 2.74f, 1.41f, w + 0.05f), new Vector3(x0 + 2.28f, 1.4f, w + 0.05f), Vector3.back, pane);
            car.Glow = 0f;
            foreach (float x in new[] { 1.3f, 2.23f, 3.2f }) car.Slab(x0 + x, x0 + x + 0.018f, 0.38f, 0.92f, z0 - 0.006f, z0 + 0.02f, under, 0f);
            foreach (float x in new[] { 1.95f, 2.95f }) car.Slab(x0 + x, x0 + x + 0.17f, 0.78f, 0.82f, z0 - 0.03f, z0 + 0.02f, chrome, 0.01f);
            foreach (float x in new[] { x0 - 0.08f, x0 + 4.4f }) car.Slab(x, x + 0.13f, 0.3f, 0.45f, z0 - 0.04f, z1 + 0.04f, chrome, 0.03f);
            car.Slab(x0 - 0.02f, x0 + 0.1f, 0.6f, 0.76f, z0 - 0.012f, z0 + 0.2f, Paint(0xC2352A), 0.02f);
            car.Slab(x0 + 4.2f, x0 + 4.44f, 0.55f, 0.72f, z0 - 0.012f, z0 + 0.25f, Paint(0xFFF0C0), 0.02f);
            car.Slab(x0 + 0.1f, x0 + 4.35f, 0.22f, 0.32f, z0 + 0.06f, z1 - 0.06f, under, 0.02f);
            foreach (float x in new[] { 0.9f, 3.55f })
                foreach (float z in new[] { z0 - 0.03f, z1 - 0.2f })
                {
                    Vector3 hub = new Vector3(x0 + x, 0.33f, z);
                    car.Tube(hub, hub + Vector3.forward * 0.24f, 0.33f, Paint(0x24232B), 24);
                    car.Tube(hub + Vector3.back * 0.02f, hub, 0.2f, chrome, 18);
                    car.Tube(hub + Vector3.back * 0.03f, hub, 0.07f, Paint(0x8A929C), 12);
                }
            car.Spawn("Car", root, nightSolid, nightInk);
            Wall(0, x0 - 0.05f, x0 + 4.5f, z0, z1);
            Spot("THE CAR", new Vector3(9.2f, 0f, 0.3f), new Vector3(10.15f, 0.3f, 2.3f), "NOBODY BEHIND THE CAR. NOBODY UNDER IT, EITHER.", 1, 2);
        }

        void BuildKitchen()
        {
            float y = Storey;
            var kit = Wood();
            Color cupboard = Paint(0x5F9A92), top = Paint(0xE8D9B8), knob = Paint(0xE9B23A);
            // Refrigerator, with drawings on it.
            kit.Surface = Surface.Plain;
            kit.Slab(-7.85f, -7.0f, y, y + 1.95f, 1.4f, 2.15f, Paint(0xEFE6D2), 0.08f);
            kit.Slab(-7.83f, -7.02f, y + 1.27f, y + 1.29f, 1.385f, 1.42f, Paint(0x9A9284), 0f);
            foreach (float h in new[] { 0.95f, 1.45f }) kit.Slab(-7.16f, -7.11f, y + h, y + h + 0.24f, 1.32f, 1.38f, Paint(0xB9C0C6), 0.02f);
            string[] duck = { "..gg....", ".bgg....", "..gwwww.", "...wwwww", "...www..", "...o.o.." };
            kit.Slab(-7.76f, -7.3f, y + 0.72f, y + 1.1f, 1.375f, 1.39f, Paint(0xFFFDF4), 0f);
            kit.Picture(new Vector3(-7.53f, y + 0.91f, 1.37f), 0.05f, duck, c => c == 'g' ? Paint(0x2E8C5A) : c == 'b' || c == 'o' ? Paint(0xF28A2E) : Paint(0xB08A62));
            kit.Block(new Vector3(-7.53f, y + 1.1f, 1.37f), Vector3.one * 0.05f, Paint(0xC2352A), 0.01f);
            // Counter, sink and stove.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(-6.95f, -4.25f, y + 0.08f, y + 0.84f, 1.55f, 2.15f, cupboard, 0.02f);
            kit.Slab(-7.0f, -4.2f, y + 0.84f, y + 0.92f, 1.48f, 2.17f, top, 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float x = -6.0f + (i - 1) * 0.55f;
                if (i == 0) x = -4.55f - 0.0f;
                if (i == 0) continue;
                kit.Slab(x + 0.06f, x + 0.5f, y + 0.16f, y + 0.58f, 1.52f, 1.56f, Look.Tone(cupboard, 1.1f), 0.015f);
                kit.Slab(x + 0.06f, x + 0.5f, y + 0.63f, y + 0.79f, 1.52f, 1.56f, Look.Tone(cupboard, 1.1f), 0.015f);
                kit.Ball(new Vector3(x + 0.28f, y + 0.71f, 1.5f), 0.025f, knob, 8);
                kit.Ball(new Vector3(x + 0.42f, y + 0.4f, 1.5f), 0.025f, knob, 8);
            }
            kit.Surface = Surface.Plain;
            kit.Slab(-6.85f, -6.08f, y + 0.05f, y + 0.95f, 1.47f, 2.12f, Paint(0xE9E2D2), 0.03f);
            kit.Slab(-6.75f, -6.18f, y + 0.2f, y + 0.58f, 1.45f, 1.48f, Paint(0x2B2B33), 0.02f);
            kit.Slab(-6.72f, -6.21f, y + 0.63f, y + 0.66f, 1.41f, 1.45f, Paint(0xB9C0C6), 0.01f);
            for (int i = 0; i < 4; i++) kit.Ball(new Vector3(-6.7f + i * 0.155f, y + 0.8f, 1.46f), 0.03f, Paint(0xB5432F), 8);
            // Kettle.
            Vector3 kettle = new Vector3(-6.3f, y + 1.08f, 1.8f);
            kit.Ball(kettle, new Vector3(0.17f, 0.13f, 0.17f), 16, 8, (u, v) => Paint(0xC2452F));
            kit.Tube(kettle + new Vector3(0.12f, 0.02f, 0f), kettle + new Vector3(0.27f, 0.13f, 0f), 0.045f, 0.025f, 8, Paint(0xC2452F), Paint(0xC2452F));
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * Mathf.PI / 6f, a1 = (i + 1) * Mathf.PI / 6f;
                kit.Tube(kettle + new Vector3(Mathf.Cos(a0) * 0.13f, 0.09f + Mathf.Sin(a0) * 0.16f, 0f), kettle + new Vector3(Mathf.Cos(a1) * 0.13f, 0.09f + Mathf.Sin(a1) * 0.16f, 0f), 0.018f, Paint(0x2B1A14), 6);
            }
            kit.Tube(new Vector3(-5.2f, y + 0.92f, 2.0f), new Vector3(-5.2f, y + 1.2f, 2.0f), 0.022f, Paint(0xB9C0C6), 7);
            kit.Tube(new Vector3(-5.2f, y + 1.2f, 2.0f), new Vector3(-5.2f, y + 1.17f, 1.8f), 0.022f, Paint(0xB9C0C6), 7);
            // A cookie jar and a bowl of apples.
            kit.Tube(new Vector3(-4.5f, y + 0.92f, 1.85f), new Vector3(-4.5f, y + 1.17f, 1.85f), 0.12f, 0.14f, 14, Paint(0x7F93A8), Paint(0xA9BCCB));
            kit.Ball(new Vector3(-4.5f, y + 1.19f, 1.85f), new Vector3(0.13f, 0.06f, 0.13f), 12, 6, (u, v) => Paint(0x7F93A8));
            // Window over the sink, cupboards either side.
            Window(kit, new Vector3(-5.2f, y + 1.85f, Back), 0.95f, 0.85f, Paint(0xF4EBD6));
            Curtains(kit, new Vector3(-5.2f, y + 1.85f, Back), 0.95f, 0.85f, Paint(0xD9694A));
            kit.Surface = Surface.WoodSideways;
            kit.Slab(-6.92f, -6.02f, y + 1.55f, y + 2.35f, 1.8f, 2.17f, cupboard, 0.02f);
            foreach (float x in new[] { -6.87f, -6.45f }) kit.Slab(x, x + 0.38f, y + 1.6f, y + 2.3f, 1.77f, 1.81f, Look.Tone(cupboard, 1.1f), 0.015f);
            kit.Slab(-4.5f, -3.75f, y + 1.62f, y + 1.68f, 1.85f, 2.17f, Paint(0x9C5E34), 0.015f);
            kit.Surface = Surface.Plain;
            for (int i = 0; i < 4; i++) kit.Tube(new Vector3(-4.38f + i * 0.17f, y + 1.68f, 2f), new Vector3(-4.38f + i * 0.17f, y + 1.86f, 2f), 0.06f, new[] { Paint(0xD9A62E), Paint(0xC2553F), Paint(0xEFE6D2), Paint(0x4B8F8C) }[i], 10);
            Wall(1, Left, -4.15f, 1.35f, Back);

            // The table, with a long cloth to hide under.
            kit.Surface = Surface.WoodSideways;
            const float tx = -6.05f, tz = -1.32f;
            kit.Slab(tx - 0.95f, tx + 0.95f, y + 0.9f, y + 0.97f, tz - 0.5f, tz + 0.5f, Paint(0xB97A45), 0.02f);
            kit.Legs(new Vector3(tx, y, tz), 1.7f, 0.8f, 0.9f, 0.05f, Paint(0x9C5E34));
            kit.Surface = Surface.Snow;
            Color cloth = Paint(0xF3E8CF), check = Paint(0xC2553F);
            kit.Slab(tx - 0.98f, tx + 0.98f, y + 0.97f, y + 0.985f, tz - 0.53f, tz + 0.53f, cloth, 0.01f);
            for (int i = 0; i < 14; i++)
            {
                float l = tx - 0.98f + i * 0.14f, drop = 0.17f + 0.03f * Mathf.Sin(i * 1.9f);
                kit.Quad(new Vector3(l, y + 0.98f - drop, tz - 0.555f + 0.012f * (i % 2)), new Vector3(l + 0.14f, y + 0.98f - drop, tz - 0.555f + 0.012f * ((i + 1) % 2)), new Vector3(l + 0.14f, y + 0.985f, tz - 0.53f), new Vector3(l, y + 0.985f, tz - 0.53f), Vector3.back, i % 2 == 0 ? check : cloth);
            }
            kit.Surface = Surface.Plain;
            // Cocoa for two.
            foreach (float x in new[] { -0.45f, 0.35f })
            {
                Vector3 mug = new Vector3(tx + x, y + 0.985f, tz - 0.1f);
                kit.Tube(mug, mug + Vector3.up * 0.15f, 0.075f, x < 0f ? Paint(0x2E8C5A) : Paint(0x7F5638), 12);
                kit.Tube(mug + Vector3.up * 0.15f, mug + Vector3.up * 0.152f, 0.06f, Paint(0x4A2A18), 12);
            }
            kit.Tube(new Vector3(tx - 0.05f, y + 0.99f, tz + 0.1f), new Vector3(tx - 0.05f, y + 1.01f, tz + 0.1f), 0.2f, Paint(0xFFFDF4), 18);
            for (int i = 0; i < 4; i++) kit.Tube(new Vector3(tx - 0.14f + (i % 2) * 0.17f, y + 1.01f, tz + 0.02f + (i / 2) * 0.15f), new Vector3(tx - 0.14f + (i % 2) * 0.17f, y + 1.04f, tz + 0.02f + (i / 2) * 0.15f), 0.07f, Paint(0xC4853F), 10);
            // Chairs at each end.
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Surface = Surface.WoodSideways;
                float x = tx + s * 1.32f;
                if (s > 0f) x += 0.05f;
                kit.Slab(x - 0.22f, x + 0.22f, y + 0.46f, y + 0.52f, tz - 0.2f, tz + 0.24f, Paint(0x9C5E34), 0.02f);
                kit.Legs(new Vector3(x, y, tz + 0.02f), 0.34f, 0.34f, 0.46f, 0.035f, Paint(0x8A4F2A));
                foreach (float z in new[] { -0.15f, 0.19f }) kit.Tube(new Vector3(x + s * 0.19f, y + 0.5f, tz + z), new Vector3(x + s * 0.24f, y + 1.15f, tz + z), 0.03f, Paint(0x8A4F2A), 7);
                for (int i = 0; i < 2; i++) kit.Block(new Vector3(x + s * (0.21f + i * 0.02f), y + 0.8f + i * 0.24f, tz + 0.02f), new Vector3(0.04f, 0.12f, 0.36f), Paint(0x9C5E34), 0.015f);
            }
            Wall(1, tx - 1.0f, tx + 1.0f, tz - 0.55f, tz + 0.45f);
            Spot("THE TABLE", new Vector3(tx + 0.1f, y, -0.4f), new Vector3(tx + 0.05f, y, tz), "NOT UNDER THE TABLE. FOUND A PEA.", 0, 5);

            // Hanging lamp over the table.
            kit.Surface = Surface.Plain;
            kit.Tube(new Vector3(tx, y + Storey - Slab, tz), new Vector3(tx, y + 2.45f, tz), 0.014f, Paint(0x2B2B33), 5);
            Shine(0.5f, k => k.Tube(new Vector3(tx, y + 2.2f, tz), new Vector3(tx, y + 2.48f, tz), 0.36f, 0.08f, 20, Paint(0xE8A13A), Paint(0xB5533A)));
            Shine(1f, k => k.Ball(new Vector3(tx, y + 2.2f, tz), 0.09f, Paint(0xFFF3CF), 10));
            Lamplight(new Vector3(tx, y + 1.9f, 1.3f), 3f, 1.7f, 0.42f);

            // By the bedroom door: a hall tree of a plant.
            kit.Surface = Surface.Rock;
            kit.Tube(new Vector3(1.55f, y, 1.75f), new Vector3(1.55f, y + 0.36f, 1.75f), 0.17f, 0.23f, 14, Paint(0xA8573A), Paint(0xC26A45));
            kit.Surface = Surface.Plain;
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.4f, lean = 0.12f + 0.3f * (i % 4) / 3f, high = 1.25f - lean * 1.3f;
                Vector3 root0 = new Vector3(1.55f, y + 0.34f, 1.75f), tip = root0 + new Vector3(Mathf.Cos(a) * lean, high, Mathf.Sin(a) * lean * 0.6f);
                Vector3 mid = Vector3.Lerp(root0, tip, 0.55f), side = new Vector3(0.075f, 0f, 0f);
                Color leaf = Look.Tone(Paint(0x4E8C4A), 0.8f + 0.1f * (i % 5));
                kit.Quad(root0, mid - side, tip, mid + side, Vector3.back, leaf);
            }
            string[] pie = { "...wwww...", ".wwwwwwww.", "oooooooooo", ".oooooooo.", "..rrrrrr.." };
            Framed(kit, new Vector3(-2.35f, y + 1.85f, Back), 0.6f, 0.42f, Paint(0x8A4F2A), Paint(0xBFD8CF), pie, c => c == 'w' ? Paint(0xFFF6DF) : c == 'o' ? Paint(0xC98540) : Paint(0xB5432F));
            Furnish("Kitchen", kit);
        }

        void BuildGrampsRoom()
        {
            float y = Storey;
            var kit = Wood();
            Color walnut = Paint(0x6E4226), oak = Paint(0x8A5630);
            // Wardrobe, one door ajar.
            kit.Slab(2.65f, 4.05f, y, y + 0.14f, 1.45f, 2.15f, walnut, 0.02f);
            kit.Slab(2.6f, 4.1f, y + 2.3f, y + 2.46f, 1.4f, 2.17f, walnut, 0.04f);
            foreach (float x in new[] { 2.65f, 3.97f }) kit.Slab(x, x + 0.08f, y + 0.14f, y + 2.3f, 1.45f, 2.15f, oak, 0.015f);
            kit.Slab(2.7f, 4.0f, y + 0.14f, y + 2.3f, 2.08f, 2.14f, Paint(0x2F1D16), 0f);
            kit.Slab(3.37f, 3.97f, y + 0.16f, y + 2.28f, 1.43f, 1.49f, oak, 0.02f);
            kit.Slab(3.46f, 3.88f, y + 0.3f, y + 1.1f, 1.41f, 1.45f, Paint(0x9C6539), 0.02f);
            kit.Slab(3.46f, 3.88f, y + 1.24f, y + 2.14f, 1.41f, 1.45f, Paint(0x9C6539), 0.02f);
            kit.Ball(new Vector3(3.44f, y + 1.17f, 1.39f), 0.035f, Paint(0xE9B23A), 8);
            kit.Place(new Vector3(2.7f, y, 1.46f), Quaternion.Euler(0f, 105f, 0f));
            kit.Slab(0f, 0.62f, 0.16f, 2.28f, -0.03f, 0.03f, oak, 0.02f);
            kit.Place(Vector3.zero);
            // Gramps owns four of the same cardigan.
            for (int i = 0; i < 3; i++) Coat(kit, new Vector3(2.95f + i * 0.2f, y + 2.18f, 1.85f), 1.05f, i == 1 ? Paint(0x7F5638) : Paint(0x6B4631));
            Wall(1, 2.6f, 4.1f, 1.38f, Back);
            Spot("THE WARDROBE", new Vector3(3.15f, y, 0.75f), new Vector3(3.05f, y + 0.12f, 1.62f), "ONLY CARDIGANS. A LOT OF CARDIGANS.", 1, 4);

            // Bed with a patchwork quilt.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(7.55f, 7.68f, y, y + 1.4f, 0.75f, 2.12f, walnut, 0.03f);
            kit.Slab(5.2f, 5.32f, y, y + 0.8f, 0.75f, 2.12f, walnut, 0.03f);
            kit.Slab(5.3f, 7.58f, y + 0.18f, y + 0.36f, 0.8f, 2.08f, oak, 0.02f);
            kit.Surface = Surface.Snow;
            kit.Slab(5.32f, 7.56f, y + 0.36f, y + 0.6f, 0.8f, 2.08f, Paint(0xF3EDDD), 0.07f);
            Color[] patches = { Paint(0x8A3B32), Paint(0xD0A24A), Paint(0x3F6B72), Paint(0xE4D6B6), Paint(0x6B4631) };
            for (int i = 0; i < 6; i++)
                for (int k = 0; k < 5; k++)
                {
                    Vector3 at = k < 4 ? new Vector3(5.47f + i * 0.27f, y + 0.625f, 1.92f - k * 0.31f) : new Vector3(5.47f + i * 0.27f, y + 0.5f, 0.785f);
                    kit.Block(at, k < 4 ? new Vector3(0.265f, 0.06f, 0.305f) : new Vector3(0.265f, 0.28f, 0.05f), patches[(i * 2 + k * 3) % 5], 0.02f);
                }
            kit.Ball(new Vector3(7.2f, y + 0.7f, 1.45f), new Vector3(0.24f, 0.12f, 0.45f), 14, 7, (u, v) => Paint(0xFFFBEF));
            Wall(1, 5.15f, Right, 0.65f, Back);
            // Bedside table: lamp, reading glasses, an alarm clock.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(4.4f, 5.0f, y, y + 0.62f, 1.55f, 2.12f, oak, 0.02f);
            kit.Slab(4.36f, 5.04f, y + 0.62f, y + 0.68f, 1.5f, 2.15f, walnut, 0.015f);
            kit.Slab(4.46f, 4.94f, y + 0.34f, y + 0.56f, 1.52f, 1.56f, Paint(0x9C6539), 0.015f);
            kit.Ball(new Vector3(4.7f, y + 0.45f, 1.5f), 0.025f, Paint(0xE9B23A), 8);
            Lamp(kit, new Vector3(4.78f, y + 0.68f, 1.85f), 0.78f, 0.25f, Paint(0xFFD58A));
            kit.Surface = Surface.Plain;
            kit.Tube(new Vector3(4.5f, y + 0.78f, 1.72f), new Vector3(4.5f, y + 0.78f, 1.64f), 0.09f, Paint(0xC2452F), 14);
            kit.Tube(new Vector3(4.5f, y + 0.78f, 1.64f), new Vector3(4.5f, y + 0.78f, 1.635f), 0.07f, Paint(0xFFFBEF), 14);
            Wall(1, 4.3f, 5.1f, 1.45f, Back);
            // Window, and a photograph of someone much younger.
            Window(kit, new Vector3(6.35f, y + 1.85f, Back), 1.1f, 0.95f, Paint(0xF4EBD6));
            Curtains(kit, new Vector3(6.35f, y + 1.85f, Back), 1.1f, 0.95f, Paint(0x8A3B32));
            string[] pair = { "..........", "..k...k...", "..s...s...", ".bbb.ggg..", ".bbb.ggg..", ".b.b.g.g.." };
            Framed(kit, new Vector3(4.65f, y + 1.95f, Back), 0.44f, 0.36f, Paint(0xC98F3B), Paint(0xD9CBA8), pair, c => c == 'k' ? Paint(0x4A3524) : c == 's' ? Paint(0xB98E62) : c == 'b' ? Paint(0x6B5540) : Paint(0x8D7F66));
            // Armchair in the corner, with a footstool.
            kit.Surface = Surface.Snow;
            Color seat = Paint(0x4F7A5C);
            const float ax = 7.15f, az = -1.15f;
            kit.Slab(ax - 0.42f, ax + 0.42f, y + 0.14f, y + 0.46f, az - 0.38f, az + 0.38f, seat, 0.07f);
            kit.Slab(ax + 0.26f, ax + 0.52f, y + 0.14f, y + 1.12f, az - 0.4f, az + 0.42f, Look.Tone(seat, 0.95f), 0.1f);
            foreach (float s in new[] { -1f, 1f }) kit.Slab(ax - 0.42f, ax + 0.36f, y + 0.14f, y + 0.64f, az + s * 0.42f - 0.09f, az + s * 0.42f + 0.09f, Look.Tone(seat, 1.05f), 0.07f);
            kit.Legs(new Vector3(ax, y, az), 0.7f, 0.7f, 0.15f, 0.04f, walnut);
            Wall(1, ax - 0.5f, ax + 0.6f, az - 0.6f, az + 0.45f);
            Rug(kit, new Vector3(4.6f, y, -0.5f), 1.7f, 0.85f, Paint(0xC9A25A), Paint(0x3F5C72));
            Furnish("Gramps' room", kit);
        }

        void BuildAttic()
        {
            float y = Storey * 2f;
            var kit = Wood();
            // Bookshelf.
            Color pine = Paint(0xB97A45), dark = Paint(0x5A3A24);
            kit.Slab(2.0f, 3.4f, y, y + 2.0f, 2.1f, 2.18f, dark, 0f);
            foreach (float x in new[] { 1.98f, 3.34f }) kit.Slab(x, x + 0.08f, y, y + 2.05f, 1.72f, 2.18f, pine, 0.015f);
            float[] boards = { 0f, 0.5f, 1.0f, 1.5f, 1.99f };
            foreach (float h in boards) kit.Slab(1.98f, 3.42f, y + h, y + h + 0.07f, 1.7f, 2.18f, pine, 0.015f);
            kit.Surface = Surface.Plain;
            Color[] spines = { Paint(0xB5432F), Paint(0x3D6E8C), Paint(0xD9A62E), Paint(0x4E8C5A), Paint(0x7A4C7E), Paint(0xE4D6B6), Paint(0x2F4858) };
            for (int row = 0; row < 4; row++)
            {
                float x = 2.1f;
                int i = 0;
                while (x < 3.26f)
                {
                    float w = dice.Range(0.055f, 0.11f), h = dice.Range(0.29f, 0.4f);
                    // The homemade book has its own gap on the third shelf.
                    if (row == 2 && x > 2.55f && x < 2.8f) { x = 2.8f; continue; }
                    if (row == 1 && x > 2.75f) break;
                    kit.Block(new Vector3(x + w / 2f, y + boards[row] + 0.07f + h / 2f, 1.9f), new Vector3(w - 0.008f, h, 0.28f), spines[(i * 3 + row * 2) % 7], 0.01f);
                    if (i % 3 == 0) kit.Block(new Vector3(x + w / 2f, y + boards[row] + 0.07f + h * 0.75f, 1.757f), new Vector3(w * 0.7f, 0.03f, 0.01f), Paint(0xF1DFA8), 0f);
                    x += w;
                    i++;
                }
            }
            // A toy boat and a globe among the books.
            kit.Block(new Vector3(3.05f, y + 0.63f, 1.9f), new Vector3(0.34f, 0.1f, 0.14f), Paint(0xB5432F), 0.03f);
            kit.Tube(new Vector3(3.05f, y + 0.66f, 1.9f), new Vector3(3.05f, y + 0.95f, 1.9f), 0.01f, dark, 5);
            kit.Triangle(new Vector3(3.07f, y + 0.72f, 1.89f), new Vector3(3.07f, y + 0.94f, 1.89f), new Vector3(3.2f, y + 0.72f, 1.89f), Vector3.back, Paint(0xFFFBEF));
            kit.Tube(new Vector3(2.35f, y + 2.06f, 1.92f), new Vector3(2.35f, y + 2.12f, 1.92f), 0.1f, 0.05f, 12, dark, dark);
            kit.Ball(new Vector3(2.35f, y + 2.3f, 1.92f), Vector3.one * 0.18f, 18, 10, (u, v) => Sculpt.Noise(new Vector3(u * 7f, v * 4f, 1f)) > 0.08f ? Paint(0x5E9A5A) : Paint(0x3F87B0));
            Wall(2, 1.95f, 3.45f, 1.6f, Back);

            // Bed under the slope, with a star blanket.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(3.65f, 3.77f, y, y + 0.72f, 0.9f, 2.12f, pine, 0.03f);
            kit.Slab(5.95f, 6.07f, y, y + 1.05f, 0.9f, 2.12f, pine, 0.03f);
            kit.Slab(3.75f, 5.97f, y + 0.12f, y + 0.32f, 0.95f, 2.1f, pine, 0.02f);
            kit.Surface = Surface.Snow;
            kit.Slab(3.77f, 5.95f, y + 0.32f, y + 0.55f, 0.93f, 2.1f, Paint(0xF3EDDD), 0.07f);
            kit.Slab(3.8f, 5.35f, y + 0.36f, y + 0.61f, 0.88f, 2.12f, Paint(0x35508A), 0.07f);
            kit.Surface = Surface.Plain;
            for (int i = 0; i < 9; i++)
            {
                Vector3 at = new Vector3(3.98f + (i % 5) * 0.29f, y + 0.4f + (i / 5) * 0.12f, 0.875f);
                kit.Place(at, Quaternion.Euler(0f, 0f, 45f));
                kit.Block(Vector3.zero, new Vector3(0.05f, 0.05f, 0.01f), Paint(0xFFE08A), 0f);
            }
            kit.Place(Vector3.zero);
            kit.Surface = Surface.Snow;
            kit.Ball(new Vector3(5.65f, y + 0.65f, 1.5f), new Vector3(0.2f, 0.11f, 0.42f), 14, 7, (u, v) => Paint(0xFFFBEF));
            Wall(2, 3.6f, 6.1f, 0.8f, Back);

            // Tent made from a sheet.
            const float cx = -4.35f, cz = 1.0f, wide = 0.85f, deep = 0.75f, high = 1.55f;
            Color sheet = Paint(0xE9D3A6), stripe = Paint(0xC2553F);
            Vector3 peak = new Vector3(cx, y + high, cz);
            for (int side = 0; side < 4; side++)
            {
                float a = side * Mathf.PI / 2f;
                Vector3 n = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a)), t = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 l = new Vector3(cx, y, cz) + Vector3.Scale(n - t, new Vector3(wide, 0f, deep)), r = new Vector3(cx, y, cz) + Vector3.Scale(n + t, new Vector3(wide, 0f, deep));
                for (int i = 0; i < 8; i++)
                {
                    // The front is pulled open like curtains.
                    if (side == 0 && i >= 2 && i <= 5) continue;
                    Vector3 p0 = Vector3.Lerp(l, r, i / 8f), p1 = Vector3.Lerp(l, r, (i + 1) / 8f);
                    Vector3 high0 = Vector3.Lerp(p0, peak, 0.96f), high1 = Vector3.Lerp(p1, peak, 0.96f);
                    kit.Quad(p0, p1, high1, high0, n + Vector3.up * 0.4f, i % 2 == 0 ? stripe : sheet);
                    kit.Quad(p0 - n * 0.02f, p1 - n * 0.02f, high1 - n * 0.02f, high0 - n * 0.02f, -n - Vector3.up * 0.4f, Look.Tone(i % 2 == 0 ? stripe : sheet, 0.6f));
                }
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 foot = new Vector3(cx + ((i & 1) * 2 - 1) * wide, y, cz + ((i >> 1) * 2 - 1) * deep);
                kit.Tube(foot, peak + (peak - foot) * 0.14f, 0.028f, Paint(0x8A4F2A), 7);
            }
            Wall(2, cx - wide, cx + wide, cz - deep, Back);
            Spot("THE TENT", new Vector3(cx, y, -0.15f), new Vector3(cx, y, cz - 0.1f), "NOBODY IN THE TENT. ONE BEAR. HELLO, BEAR.", 4, 5);

            // Toys: a chest, blocks, a ball, a small bear.
            kit.Surface = Surface.WoodSideways;
            kit.Slab(-2.6f, -1.6f, y, y + 0.42f, 0.42f, 0.9f, Paint(0x3E7C8A), 0.03f);
            kit.Slab(-2.64f, -1.56f, y + 0.42f, y + 0.52f, 0.38f, 0.92f, Paint(0xD9A62E), 0.04f);
            Wall(2, -2.65f, -1.55f, 0.35f, Back);
            Vector3 blocks = new Vector3(-0.7f, y, 0.6f);
            Color[] paints = { Paint(0xC2453A), Paint(0x3F87B0), Paint(0xE0A62E), Paint(0x4E8C5A) };
            for (int i = 0; i < 4; i++) kit.Block(blocks + new Vector3(i == 3 ? 0.13f : i * 0.25f, i == 3 ? 0.33f : 0.11f, 0f), Vector3.one * 0.21f, paints[i], 0.025f);
            kit.Surface = Surface.Plain;
            Vector3 bear = new Vector3(-3.1f, y, 0.72f);
            Color fur = Paint(0xA8713F);
            kit.Ball(bear + Vector3.up * 0.2f, new Vector3(0.15f, 0.18f, 0.12f), 12, 7, (u, v) => fur);
            kit.Ball(bear + Vector3.up * 0.44f, 0.13f, fur, 12);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Ball(bear + new Vector3(s * 0.1f, 0.55f, 0f), 0.05f, fur, 8);
                kit.Ball(bear + new Vector3(s * 0.12f, 0.06f, -0.12f), 0.07f, fur, 8);
                kit.Ball(bear + new Vector3(s * 0.045f, 0.47f, -0.125f), 0.018f, Paint(0x1B1420), 6);
            }
            kit.Ball(bear + new Vector3(0f, 0.41f, -0.125f), new Vector3(0.05f, 0.035f, 0.03f), 8, 5, (u, v) => Paint(0xE4C89A));
            Rug(kit, new Vector3(1.6f, y, -0.6f), 1.75f, 0.85f, Paint(0xF1DFA8), Paint(0x3E6E8E));

            // Round window over the stairs.
            Vector3 eye = new Vector3(-1.25f, y + 2.15f, Back);
            kit.Glow = 1f;
            for (int i = 0; i < 28; i++)
            {
                float a0 = i * Mathf.PI / 14f, a1 = (i + 1) * Mathf.PI / 14f;
                Vector3 e0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), e1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                kit.Quad(eye + Vector3.back * 0.02f, eye + Vector3.back * 0.02f, eye + e1 * 0.62f + Vector3.back * 0.02f, eye + e0 * 0.62f + Vector3.back * 0.02f, Vector3.back, Paint(0x35406E), Paint(0x35406E), Color.Lerp(Paint(0x7A6A92), Paint(0x27345E), e1.y * 0.5f + 0.5f), Color.Lerp(Paint(0x7A6A92), Paint(0x27345E), e0.y * 0.5f + 0.5f), 0f, 0f, 0f, 0f);
            }
            kit.Tube(eye + new Vector3(0.18f, 0.16f, -0.03f), eye + new Vector3(0.18f, 0.16f, -0.035f), 0.16f, Paint(0xFFF1C4), 20);
            kit.Glow = 0f;
            kit.Surface = Surface.WoodSideways;
            for (int i = 0; i < 28; i++)
            {
                float a0 = i * Mathf.PI / 14f, a1 = (i + 1) * Mathf.PI / 14f;
                kit.Tube(eye + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.65f + Vector3.back * 0.05f, eye + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.65f + Vector3.back * 0.05f, 0.065f, Paint(0xF4EBD6), 8);
            }
            kit.Block(eye + Vector3.back * 0.05f, new Vector3(1.25f, 0.05f, 0.05f), Paint(0xF4EBD6), 0.01f);
            kit.Block(eye + Vector3.back * 0.05f, new Vector3(0.05f, 1.25f, 0.05f), Paint(0xF4EBD6), 0.01f);

            // Crayon drawings pinned up.
            string[] sun = { "y..yy..y", "..yyyy..", ".yyyyyy.", "..yyyy..", "y..yy..y", "gggggggg" };
            string[] rocket = { "...r....", "..www...", "..wbw...", "..www...", ".rwwwr..", "...oo..." };
            System.Func<char, Color> crayon = c => c == 'y' ? Paint(0xF2B52E) : c == 'g' ? Paint(0x5E9A5A) : c == 'r' ? Paint(0xC2453A) : c == 'b' ? Paint(0x3F87B0) : c == 'o' ? Paint(0xF28A2E) : Paint(0xB9C0C6);
            foreach (int i in new[] { 0, 1 })
            {
                Vector3 at = i == 0 ? new Vector3(1.35f, y + 1.65f, Back - 0.03f) : new Vector3(4.25f, y + 1.45f, Back - 0.03f);
                kit.Place(at, Quaternion.Euler(0f, 0f, i == 0 ? -6f : 5f));
                kit.Surface = Surface.Plain;
                kit.Block(Vector3.zero, new Vector3(0.5f, 0.4f, 0.01f), Paint(0xFFFBEF), 0f);
                kit.Picture(Vector3.back * 0.012f, 0.05f, i == 0 ? sun : rocket, crayon);
                kit.Block(new Vector3(0f, 0.19f, -0.015f), new Vector3(0.13f, 0.05f, 0.01f), Paint(0xE9D98A), 0f);
            }
            kit.Place(Vector3.zero);
            Furnish("Attic", kit);
            var lampKit = new Carpentry();
            // Night light on a stool by the bed.
            lampKit.Surface = Surface.WoodSideways;
            lampKit.Tube(new Vector3(5.75f, y + 0.0f, 0.55f), new Vector3(5.75f, y + 0.4f, 0.55f), 0.13f, 0.16f, 12, pine, pine);
            Lamp(lampKit, new Vector3(5.75f, y + 0.4f, 0.55f), 0.55f, 0.2f, Paint(0xFFC766));
            Furnish("Night light", lampKit);

            // The homemade book, sticking out a little.
            var book = new Carpentry();
            book.Block(Vector3.zero, new Vector3(0.13f, 0.4f, 0.3f), Paint(0xC4935A), 0.012f);
            book.Block(new Vector3(0f, 0.1f, -0.152f), new Vector3(0.135f, 0.09f, 0.008f), Paint(0xD8D2C0), 0f);
            book.Block(new Vector3(0f, -0.11f, -0.152f), new Vector3(0.135f, 0.09f, 0.008f), Paint(0xD8D2C0), 0f);
            bookOnShelf = book.Spawn("Homemade book", root, fine, thinInk);
            bookOnShelf.localPosition = new Vector3(2.67f, y + 1.28f, 1.8f);
            bookOnShelf.localRotation = Quaternion.Euler(0f, 0f, -5f);

            // Paper birds turning on threads.
            var birds = new Carpentry();
            birds.Tube(new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), 0.015f, dark, 5);
            birds.Tube(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), 0.015f, dark, 5);
            birds.Tube(Vector3.zero, Vector3.up * 1.2f, 0.008f, dark, 4);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f, low = -0.32f - 0.12f * (i % 2);
                Vector3 at = new Vector3(Mathf.Cos(a) * 0.5f, low, Mathf.Sin(a) * 0.5f);
                birds.Tube(at, new Vector3(at.x, 0f, at.z), 0.006f, dark, 4);
                Color c = i == 0 ? Paint(0x2E9C62) : Paint(0xFFFBEF);
                Vector3 ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.17f, wing = new Vector3(Mathf.Cos(a), 0.45f, Mathf.Sin(a)) * 0.17f;
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 tip = at + new Vector3(wing.x * s, wing.y, wing.z * s);
                    birds.Triangle(at + ahead, at - ahead, tip, Vector3.up, c);
                    birds.Triangle(at + ahead, at - ahead, tip, Vector3.down, Look.Tone(c, 0.8f));
                }
            }
            mobile = birds.Spawn("Mobile", root, fine);
            mobile.localPosition = new Vector3(3.0f, y + 2.75f, -0.5f);

            // String lights along the ceiling.
            var cord = new Carpentry();
            var bulbs = new Carpentry { Glow = 1f };
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= 30; i++)
            {
                float x = -4.9f + i * 9.8f / 30f, sag = Mathf.Abs(Mathf.Sin(i * Mathf.PI / 5f)) * 0.22f;
                Vector3 at = new Vector3(x, RoofAt(x) - 0.3f - sag, 1.95f);
                if (i > 0) cord.Tube(last, at, 0.012f, Paint(0x2F4A3A), 4);
                last = at;
                Color c = new[] { Paint(0xFFE08A), Paint(0xFFB07A), Paint(0xBFE8C0), Paint(0xFFF3CF) }[i % 4];
                bulbs.Ball(at + Vector3.down * 0.07f, 0.05f, c, 8);
                bulbs.Halo(at + new Vector3(0f, -0.07f, -0.06f), 0.24f, 0.24f, c, 0.4f);
            }
            cord.Spawn("Cord", root, fine);
            twinkleMaterial = Warm.Glass();
            twinkle = bulbs.Spawn("String lights", root, twinkleMaterial);
            Lamplight(new Vector3(0f, y + 1.9f, 1.4f), 3.6f, 2f, 0.3f);
        }

        void BuildGarden()
        {
            const float left = -34f, right = 46f, front = -32f, back = 30f;
            var kit = new MeshKit { Surface = Surface.Soil };
            const int across = 100, deep = 62;
            var p = new Vector3[across + 1, deep + 1];
            var c = new Color[across + 1, deep + 1];
            for (int i = 0; i <= across; i++)
                for (int k = 0; k <= deep; k++)
                {
                    float x = Mathf.Lerp(left, right, i / (float)across), z = Mathf.Lerp(front, back, k / (float)deep);
                    float hill = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((z - 4f) / 22f)) * 1.6f;
                    p[i, k] = new Vector3(x, -0.3f + 0.12f * Sculpt.Noise(new Vector3(x, 0f, z) * 0.4f) + hill, z);
                    c[i, k] = Color.Lerp(Paint(0x46703F), Paint(0x6B8F4A), Sculpt.Noise(new Vector3(x, 7f, z) * 0.6f) * 0.5f + 0.5f);
                }
            kit.Sheet(p, c, Vector3.up);
            kit.Spawn("Lawn", root, nightSolid);

            var grass = new MeshKit();
            for (int i = 0; i < 9000; i++)
            {
                float x = dice.Range(-17f, 27f), z = dice.Range(-9f, 7f);
                if (x > Left - 0.4f && x < 16.3f && z > Front - 0.35f && z < 2.8f) continue;
                Vector3 foot = new Vector3(x, -0.34f + 0.12f * Sculpt.Noise(new Vector3(x, 0f, z) * 0.4f) + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((z - 4f) / 22f)) * 1.6f, z);
                float h = dice.Range(0.18f, 0.46f);
                Color low = Paint(0x3A5F38), high = Color.Lerp(Paint(0x7DAE58), Paint(0xB4CC6C), dice.Range(0f, 1f));
                grass.Blade(foot, new Vector3(0.035f, 0f, 0f), foot + new Vector3(dice.Range(-0.08f, 0.08f), h, 0f), low, high, 0.6f);
            }
            grass.Spawn("Grass", root, Night.Plants(new Vector3(0.07f, 0f, 0.02f), 1.4f));

            var trees = new Carpentry { Surface = Surface.Wood };
            var leaves = new MeshKit();
            var scatter = new Dice(77);
            float[] at = { -13.2f, -16.5f, -10.8f, 19.6f, 22.5f, 17.6f };
            float[] far = { 3.5f, 6.5f, 8f, 4.5f, 7.5f, 9f };
            for (int i = 0; i < at.Length; i++)
            {
                float high = 3.4f + (i % 3) * 0.7f;
                Vector3 foot = new Vector3(at[i], -0.35f, far[i]);
                trees.Surface = Surface.Wood;
                trees.Tube(foot, foot + Vector3.up * high * 0.7f, 0.32f, 0.18f, 10, Paint(0x5A4030), Paint(0x7A5A42));
                trees.Surface = Surface.Soil;
                for (int k = 0; k < 7; k++)
                {
                    float a = k * 2.4f, r = k == 0 ? 0f : 0.85f;
                    Vector3 clump = foot + new Vector3(Mathf.Cos(a) * r, high + (k % 3) * 0.55f, Mathf.Sin(a) * r * 0.6f);
                    float size = dice.Range(0.95f, 1.3f);
                    Color leaf = Look.Tone(i % 2 == 0 ? Paint(0xE8924A) : Paint(0x6F9A54), dice.Range(0.85f, 1.15f));
                    trees.Ball(clump, size * 0.86f, Look.Tone(leaf, 0.42f), 12);
                    leaves.Leaves(clump, Vector3.one * size, leaf, scatter, 420, 0.24f);
                }
            }
            // A hedge and a picket fence.
            for (int i = 0; i < 26; i++)
            {
                Vector3 bush = new Vector3(-26f + i * 1.9f, 0.1f, 9.5f + (i % 2) * 0.5f), size = new Vector3(1.3f, dice.Range(0.7f, 1.1f), 0.8f);
                Color leaf = Look.Tone(Paint(0x4E7A48), dice.Range(0.85f, 1.12f));
                Color inside = Look.Tone(leaf, 0.42f);
                trees.Ball(bush, size * 0.88f, 12, 7, (u, v) => inside);
                leaves.Leaves(bush, size, leaf, scatter, 420, 0.2f);
            }
            trees.Surface = Surface.Wood;
            for (int i = 0; i < 80; i++)
            {
                float x = -19f + i * 0.55f;
                if (x > Left - 1f && x < Right + 0.6f) continue;
                trees.Slab(x, x + 0.2f, -0.35f, 0.72f, 4.1f, 4.18f, Paint(0xDCD3BE), 0.03f);
                trees.Triangle(new Vector3(x, 0.72f, 4.1f), new Vector3(x + 0.2f, 0.72f, 4.1f), new Vector3(x + 0.1f, 0.86f, 4.1f), Vector3.back, Paint(0xDCD3BE));
            }
            foreach (float y in new[] { 0.05f, 0.5f })
            {
                trees.Slab(-19f, Left - 0.9f, y, y + 0.09f, 4.18f, 4.24f, Paint(0xC9BFA8), 0.01f);
                trees.Slab(Right + 0.6f, 25f, y, y + 0.09f, 4.18f, 4.24f, Paint(0xC9BFA8), 0.01f);
            }
            // Mailbox and a street lamp at the end of the drive.
            trees.Slab(15.95f, 16.07f, -0.35f, 0.95f, -1.76f, -1.64f, Paint(0xB08A5A), 0.02f);
            trees.Surface = Surface.Plain;
            trees.Block(new Vector3(16.01f, 1.1f, -1.7f), new Vector3(0.6f, 0.34f, 0.34f), Paint(0xB5432F), 0.08f);
            trees.Slab(16.18f, 16.22f, 1.2f, 1.48f, -1.9f, -1.87f, Paint(0xE9B23A), 0f);
            trees.Tube(new Vector3(16.9f, -0.35f, 2.8f), new Vector3(16.9f, 4.2f, 2.8f), 0.08f, 0.055f, 10, Paint(0x2F3A44), Paint(0x3D4A56));
            trees.Tube(new Vector3(16.9f, 4.2f, 2.8f), new Vector3(16.35f, 4.4f, 2.8f), 0.05f, Paint(0x3D4A56), 8);
            trees.Glow = 1f;
            trees.Ball(new Vector3(16.3f, 4.28f, 2.8f), new Vector3(0.22f, 0.13f, 0.18f), 14, 7, (u, v) => Paint(0xFFE9B0));
            trees.Spawn("Garden", root, nightSolid, nightInk);
            leaves.Spawn("Leaves", root, Night.Plants(new Vector3(0.05f, 0f, 0.02f), 1.4f));
            var light = new Carpentry { Glow = 1f };
            light.Halo(new Vector3(16.3f, 4.25f, 2.6f), 2.6f, 2.4f, Paint(0xFFD58A), 0.6f);
            // Moon.
            light.Halo(new Vector3(-21f, 19f, 60f), 7f, 7f, Paint(0xDDE4FF), 0.4f);
            for (int i = 0; i < 30; i++)
            {
                float a0 = i * Mathf.PI / 15f, a1 = (i + 1) * Mathf.PI / 15f;
                Vector3 m = new Vector3(-21f, 19f, 59f);
                light.Triangle(m, m + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 2.1f, m + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 2.1f, Vector3.back, Paint(0xFFF6DA));
            }
            light.Spawn("Night lights", root, Night.Glass());
        }
    }
}
