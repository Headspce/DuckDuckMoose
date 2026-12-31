using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Everything there is to harvest after The Crash: a name and a small model for each, about a hand wide.
    /// To swap one, change its name here and the shape it points to. The picture on screen is the same model.
    /// </summary>
    public static class Finds
    {
        // Cozy Cove
        public static Keepsake SeaGlass() { return new Keepsake("SEA GLASS", (k, n) => Shard(k, Pick(n, 0x7FD6C2, 0x5FB6E0, 0xBFE8B0, 0xF2F6EE))); }
        public static Keepsake Floats() { return new Keepsake("GLASS FLOATS", GlassFloat); }
        public static Keepsake Knots() { return new Keepsake("ROPE KNOTS", Knot); }
        public static Keepsake AngelWings() { return new Keepsake("ANGEL WINGS", AngelWing); }
        public static Keepsake Spirals() { return new Keepsake("SPIRAL SHELLS", Spiral); }
        public static Keepsake Pearls() { return new Keepsake("PEARLS", Pearl); }
        // Dismal Desert
        public static Keepsake Tickets() { return new Keepsake("NORTHBOUND TICKETS", Ticket); }
        public static Keepsake SignalGlass() { return new Keepsake("SIGNAL GLASS", (k, n) => Lens(k, Pick(n, 0xE8372C, 0x2FBF62), Look.Hex(0x4A4640))); }
        public static Keepsake Spikes() { return new Keepsake("RAILROAD SPIKES", Spike); }
        public static Keepsake Postcards() { return new Keepsake("UNSENT POSTCARDS", Postcard); }
        public static Keepsake DesertRoses() { return new Keepsake("DESERT ROSES", DesertRose); }
        public static Keepsake Wire() { return new Keepsake("TELEGRAPH WIRE", (k, n) => Coil(k, Look.Hex(0xC9773F), 0.03f)); }
        // Meteor Mountains
        public static Keepsake Embers() { return new Keepsake("EMBER STONES", Ember); }
        public static Keepsake Crystals() { return new Keepsake("PURPLE CRYSTALS", (k, n) => Points(k, n, Look.Hex(0x7A3FC4), Look.Hex(0xD6A6FF), 0.35f)); }
        public static Keepsake Markers() { return new Keepsake("TRAIL MARKERS", Marker); }
        public static Keepsake Iron() { return new Keepsake("METEOR IRON", MeteorIron); }
        public static Keepsake IceLenses() { return new Keepsake("ICE LENSES", (k, n) => Lens(k, Look.Hex(0xBFE9FF), Look.Hex(0xF4FBFF))); }
        public static Keepsake Echoes() { return new Keepsake("ECHOES", Echo, -30f); }
        // Crescent Clouds
        public static Keepsake Wool() { return new Keepsake("CLOUD WOOL", CloudWool); }
        public static Keepsake Rainbows() { return new Keepsake("RAINBOW PIECES", Rainbow, -20f); }
        public static Keepsake Feathers() { return new Keepsake("FLOCK FEATHERS", Feather); }
        public static Keepsake Sparks() { return new Keepsake("STAR SPARKS", (k, n) => Star(k, 5, Look.Hex(0xFFE27A), Look.Hex(0xFFF8D6), 1f)); }
        public static Keepsake Thread() { return new Keepsake("SILVER THREAD", Spool); }
        public static Keepsake Moonstones() { return new Keepsake("MOONSTONES", Moonstone); }
        public static Keepsake Wishes() { return new Keepsake("FALLEN WISHES", Wish); }
        public static Keepsake MoonDust() { return new Keepsake("MOON DUST", DustJar); }
        public static Keepsake Ribbons() { return new Keepsake("COMET RIBBONS", (k, n) => Ribbon(k, Pick(n, 0x8FD8FF, 0xC7B2FF, 0xFFF1C2), Look.Hex(0xFFFFFF))); }
        // Gale Grasslands
        public static Keepsake Clocks() { return new Keepsake("DANDELION CLOCKS", Dandelion); }
        public static Keepsake Keys() { return new Keepsake("MAPLE KEYS", MapleKey); }
        public static Keepsake KiteTails() { return new Keepsake("KITE TAILS", (k, n) => Ribbon(k, Pick(n, 0xE84C3D, 0x3B8FE0, 0xF6C945), Pick(n + 1, 0xE84C3D, 0x3B8FE0, 0xF6C945))); }
        public static Keepsake Barley() { return new Keepsake("BARLEY STALKS", BarleyStalk); }
        public static Keepsake Gears() { return new Keepsake("BRASS GEARS", Gear); }
        public static Keepsake Cattails() { return new Keepsake("CATTAILS", Cattail); }

        static Color Pick(int n, params int[] from) { return Look.Hex(from[n % from.Length]); }

        static Vector3 Around(float a, float r, float y) { return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }

        static void Shard(MeshKit k, Color c)
        {
            k.Glow = 0.35f;
            const int sides = 6;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides, r0 = i % 2 == 0 ? 0.2f : 0.15f, r1 = i % 2 == 0 ? 0.15f : 0.2f;
                Vector3 p0 = Around(a0, r0, 0.02f), p1 = Around(a1, r1, 0.02f), t0 = Around(a0, r0 * 0.7f, 0.1f), t1 = Around(a1, r1 * 0.7f, 0.1f);
                k.Quad(p0, p1, t1, t0, p0 + p1, Look.Tone(c, 0.8f));
                k.Triangle(new Vector3(0f, 0.11f, 0f), t0, t1, Vector3.up, Look.Tone(c, i % 2 == 0 ? 1.05f : 1.2f));
            }
            k.Glow = 0f;
        }

        static void GlassFloat(MeshKit k, int n)
        {
            Color c = Pick(n, 0x3FAE8E, 0x4FA6D8, 0x6CC46A);
            k.Glow = 0.3f;
            k.Ball(new Vector3(0f, 0.14f, 0f), Vector3.one * 0.15f, 10, 6, (u, v) => Look.Tone(c, 0.75f + 0.6f * v));
            k.Glow = 0f;
            Color rope = Look.Hex(0xCDB083);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                k.Tube(Around(a, 0.16f, 0.14f), new Vector3(0f, 0.31f, 0f), 0.018f, rope, 4);
                k.Tube(Around(a, 0.165f, 0.14f), Around(a + Mathf.PI / 2f, 0.165f, 0.14f), 0.018f, rope, 4);
            }
        }

        static void Knot(MeshKit k, int n)
        {
            Color c = Pick(n, 0xD8BC8C, 0xC4A26C, 0xE4CFA6);
            Vector3 last = Vector3.zero;
            const int parts = 16;
            for (int i = 0; i <= parts; i++)
            {
                float a = i * Mathf.PI * 2f / parts;
                // A trefoil, lying flat.
                Vector3 p = new Vector3(Mathf.Sin(a) + 2f * Mathf.Sin(2f * a), 0f, Mathf.Cos(a) - 2f * Mathf.Cos(2f * a)) * 0.062f + Vector3.up * (0.06f - 0.035f * Mathf.Sin(3f * a));
                if (i > 0) k.Tube(last, p, 0.036f, i % 2 == 0 ? c : Look.Tone(c, 0.86f), 5);
                last = p;
            }
        }

        static void AngelWing(MeshKit k, int n)
        {
            Color white = Look.Hex(0xFBF7F0), blush = Look.Hex(0xF3D9CF);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a0 = 0.15f + i * 0.26f, a1 = a0 + 0.26f, r0 = 0.34f - i * 0.025f, r1 = 0.34f - (i + 1) * 0.025f;
                    Vector3 hinge = new Vector3(0f, 0.03f, -0.14f);
                    Vector3 p = hinge + new Vector3(Mathf.Sin(a0) * side * r0, 0.04f + 0.05f * Mathf.Sin(a0), Mathf.Cos(a0) * r0), q = hinge + new Vector3(Mathf.Sin(a1) * side * r1, 0.04f + 0.05f * Mathf.Sin(a1), Mathf.Cos(a1) * r1);
                    k.Thin(hinge, p, q, q, Vector3.up, i % 2 == 0 ? white : blush, blush);
                }
            }
        }

        static void Spiral(MeshKit k, int n)
        {
            Color c = Pick(n, 0xD98E5F, 0xE8B98A, 0xB9705A);
            Vector3 last = new Vector3(-0.2f, 0.09f, 0f);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f, r = 0.12f * (1f - t * 0.9f);
                Vector3 p = new Vector3(-0.2f + 0.46f * t, 0.09f - 0.04f * t, 0f);
                k.Tube(last, p, r * 1.18f, r * 0.8f, 8, c, Look.Hex(0xFBEBD6));
                last = p;
            }
        }

        static void Pearl(MeshKit k, int n)
        {
            k.Glow = 0.35f;
            k.Ball(new Vector3(0f, 0.1f, 0f), Vector3.one * 0.105f, 10, 6, (u, v) => Color.Lerp(Look.Hex(0xE3C9D8), Look.Hex(0xFFFDF8), v));
            k.Glow = 0f;
        }

        static void Card(MeshKit k, float wide, float tall, Color paper)
        {
            k.Box(new Vector3(0f, 0.025f, 0f), new Vector3(wide, 0.02f, tall), paper);
        }

        static void Ticket(MeshKit k, int n)
        {
            Color paper = Pick(n, 0xF0D9A0, 0xE8C98A), red = Look.Hex(0xB4402F);
            Card(k, 0.42f, 0.22f, paper);
            k.Box(new Vector3(0f, 0.037f, 0.075f), new Vector3(0.36f, 0.006f, 0.025f), red);
            // An arrow that points up the ticket: north.
            k.Triangle(new Vector3(-0.12f, 0.038f, 0.045f), new Vector3(-0.17f, 0.038f, -0.02f), new Vector3(-0.07f, 0.038f, -0.02f), Vector3.up, red);
            k.Box(new Vector3(-0.12f, 0.037f, -0.045f), new Vector3(0.03f, 0.006f, 0.06f), red);
            for (int i = 0; i < 2; i++) k.Box(new Vector3(0.06f, 0.037f, 0.02f - i * 0.05f), new Vector3(0.18f, 0.006f, 0.016f), Look.Hex(0x6B5638));
        }

        static void Postcard(MeshKit k, int n)
        {
            Card(k, 0.4f, 0.28f, Look.Hex(0xFAF3E2));
            Color sky = Pick(n, 0xF2A65A, 0x6FB7E8, 0xE88B9A), land = Pick(n, 0xB9603A, 0x3F9A6B, 0x7A5AA8);
            k.Box(new Vector3(0f, 0.037f, 0.04f), new Vector3(0.35f, 0.006f, 0.15f), sky);
            k.Box(new Vector3(0f, 0.039f, -0.07f), new Vector3(0.35f, 0.006f, 0.08f), land);
            k.Box(new Vector3(0.1f, 0.041f, 0.06f), new Vector3(0.06f, 0.006f, 0.06f), Look.Hex(0xFFF1B8));
        }

        /// <summary>A round piece of glass in a rim.</summary>
        static void Lens(MeshKit k, Color glass, Color rim)
        {
            k.Tube(new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0.07f, 0f), 0.19f, 0.18f, 12, Look.Tone(rim, 0.8f), rim);
            k.Glow = 0.55f;
            k.Ball(new Vector3(0f, 0.055f, 0f), new Vector3(0.15f, 0.085f, 0.15f), 10, 5, (u, v) => Look.Tone(glass, 0.75f + 0.55f * v));
            k.Glow = 0f;
        }

        static void Spike(MeshKit k, int n)
        {
            Color iron = Pick(n, 0x8A5A40, 0x7C6A5E, 0x9A6A48);
            k.Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.36f, 0.055f, 0.055f), iron);
            k.Tube(new Vector3(0.18f, 0.05f, 0f), new Vector3(0.29f, 0.05f, 0f), 0.036f, 0.002f, 4, iron, Look.Tone(iron, 1.2f));
            k.Tube(new Vector3(-0.23f, 0.05f, 0f), new Vector3(-0.17f, 0.05f, 0f), 0.075f, 0.075f, 7, Look.Tone(iron, 1.15f), iron);
        }

        static void DesertRose(MeshKit k, int n)
        {
            Color c = Pick(n, 0xF2B8A0, 0xE59A8C, 0xF8D3B8);
            k.Glow = 0.4f;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f, tilt = 0.35f + 0.05f * i, r = 0.25f - 0.022f * i;
                Vector3 outward = Around(a, 1f, 0f), side = new Vector3(-outward.z, 0f, outward.x), foot = outward * 0.03f + Vector3.up * 0.02f;
                Vector3 tip = outward * r * Mathf.Cos(tilt) + Vector3.up * (0.05f + r * Mathf.Sin(tilt) * 1.4f);
                k.Thin(foot, foot * 0.5f + tip * 0.5f + side * 0.12f, tip, foot * 0.5f + tip * 0.5f - side * 0.12f, Vector3.up, Look.Tone(c, 0.9f + 0.05f * (i % 4)), Look.Tone(c, 0.7f));
            }
            k.Glow = 0f;
        }

        static void Coil(MeshKit k, Color c, float thick)
        {
            Vector3 last = Vector3.zero;
            const int parts = 22;
            for (int i = 0; i <= parts; i++)
            {
                float a = i * 0.62f, r = 0.17f - 0.02f * Mathf.Sin(i * 1.3f);
                Vector3 p = Around(a, i > parts - 2 ? 0.27f : r, 0.04f + 0.1f * i / parts);
                if (i > 0) k.Tube(last, p, thick * 0.7f, i % 2 == 0 ? c : Look.Tone(c, 1.2f), 4);
                last = p;
            }
        }

        static void Ember(MeshKit k, int n)
        {
            k.Rock(new Vector3(0f, 0.09f, 0f), new Vector3(0.17f, 0.12f, 0.15f), Look.Hex(0x3A2C2E), new Dice(n + 2), 6);
            k.Glow = 1f;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.6f + n;
                k.Tube(Around(a, 0.05f, 0.19f), Around(a + 0.4f, 0.165f, 0.08f), 0.02f, 0.012f, 4, Look.Hex(0xFFD26A), Look.Hex(0xFF6A2A));
            }
            k.Glow = 0f;
        }

        /// <summary>A little cluster of pointed crystals.</summary>
        public static void Points(MeshKit k, int n, Color low, Color high, float glow, float size = 1f)
        {
            k.Glow = glow;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 2.1f + n, r = i == 0 ? 0f : 0.09f, tall = (i == 0 ? 0.36f : 0.22f) * size;
                Vector3 foot = Around(a, r * size, 0f), up = (Vector3.up + Around(a, i == 0 ? 0.1f : 0.5f, 0f)).normalized;
                k.Tube(foot, foot + up * tall * 0.7f, 0.055f * size, 0.06f * size, 5, low, Color.Lerp(low, high, 0.6f));
                k.Tube(foot + up * tall * 0.7f, foot + up * tall, 0.06f * size, 0.002f, 5, Color.Lerp(low, high, 0.6f), high);
            }
            k.Glow = 0f;
        }

        static void Marker(MeshKit k, int n)
        {
            Color tin = Look.Hex(0xBFC7CE), paint = Pick(n, 0xE8743B, 0xF2C230, 0x3F9AD6);
            k.Box(new Vector3(0f, 0.03f, 0f), new Vector3(0.26f, 0.02f, 0.26f), tin);
            k.Triangle(new Vector3(0f, 0.045f, 0.1f), new Vector3(-0.1f, 0.045f, -0.02f), new Vector3(0.1f, 0.045f, -0.02f), Vector3.up, paint);
            k.Box(new Vector3(0f, 0.042f, -0.06f), new Vector3(0.06f, 0.008f, 0.1f), paint);
        }

        static void MeteorIron(MeshKit k, int n)
        {
            k.Rock(new Vector3(0f, 0.1f, 0f), new Vector3(0.19f, 0.13f, 0.15f), Pick(n, 0x6E7682, 0x59606C, 0x848C98), new Dice(n + 11), 7);
        }

        /// <summary>Rings of sound that hang in the cold air.</summary>
        static void Echo(MeshKit k, int n)
        {
            k.Glow = 0.85f;
            for (int i = 0; i < 3; i++)
            {
                float r = 0.07f + i * 0.065f;
                Color c = Look.Tone(Look.Hex(0x9FE3FF), 1.1f - i * 0.16f);
                Vector3 last = Vector3.zero;
                for (int s = 0; s <= 10; s++)
                {
                    float a = s * Mathf.PI / 5f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, 0.24f + Mathf.Sin(a) * r, i * 0.05f - 0.05f);
                    if (s > 0) k.Tube(last, p, 0.016f, c, 3);
                    last = p;
                }
            }
            k.Glow = 0f;
        }

        static void CloudWool(MeshKit k, int n)
        {
            k.Glow = 0.3f;
            for (int i = 0; i < 4; i++) k.Ball(Around(i * 1.7f + n, i == 0 ? 0f : 0.1f, 0.1f + (i == 0 ? 0.05f : 0f)), i == 0 ? 0.13f : 0.1f, i % 2 == 0 ? Look.Hex(0xFFFFFF) : Look.Hex(0xE3EDF8), 7);
            k.Glow = 0f;
        }

        static readonly int[] Bands = { 0xF05A5A, 0xF8A145, 0xFBE25A, 0x6CD07A, 0x57A8F2, 0x9A78E8 };
        public static Color Band(int i) { return Look.Hex(Bands[i % Bands.Length]); }

        static void Rainbow(MeshKit k, int n)
        {
            k.Glow = 0.75f;
            for (int b = 0; b < 6; b++)
            {
                float r0 = 0.25f - b * 0.03f, r1 = r0 - 0.03f;
                for (int i = 0; i < 5; i++)
                {
                    float a0 = 0.35f + i * 0.48f, a1 = a0 + 0.48f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    k.Thin(p0 * r1, p1 * r1, p1 * r0, p0 * r0, Vector3.back, Band(b), Band(b));
                }
            }
            k.Glow = 0f;
        }

        static void Feather(MeshKit k, int n)
        {
            Color c = Pick(n, 0x8A6A4E, 0xD8CBB8, 0x2F6FB5), shaft = Look.Hex(0xF4ECDD);
            Vector3 last = new Vector3(-0.24f, 0.03f, 0f);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f, w = 0.085f * Mathf.Sin(Mathf.Min(1f, t * 1.05f) * Mathf.PI * 0.92f), w0 = 0.085f * Mathf.Sin((i - 1) / 6f * 1.05f * Mathf.PI * 0.92f);
                Vector3 p = new Vector3(-0.24f + 0.5f * t, 0.03f + 0.07f * Mathf.Sin(t * Mathf.PI), 0.03f * t * t);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = last + new Vector3(-0.03f, 0f, s * w0), b = p + new Vector3(-0.03f, 0f, s * w);
                    k.Thin(last, p, b, a, Vector3.up, Look.Tone(c, s > 0 ? 1f : 0.85f), Look.Tone(c, 0.7f));
                }
                k.Tube(last + Vector3.up * 0.006f, p + Vector3.up * 0.006f, 0.01f, shaft, 3);
                last = p;
            }
        }

        /// <summary>A fat star lying flat.</summary>
        public static void Star(MeshKit k, int points, Color edge, Color middle, float glow, float size = 0.21f)
        {
            k.Glow = glow;
            for (int i = 0; i < points * 2; i++)
            {
                float a0 = i * Mathf.PI / points, a1 = (i + 1) * Mathf.PI / points, r0 = i % 2 == 0 ? size : size * 0.48f, r1 = i % 2 == 0 ? size * 0.48f : size;
                Vector3 p = Around(a0, r0, 0.04f), q = Around(a1, r1, 0.04f);
                k.Triangle(new Vector3(0f, 0.12f, 0f), p, q, Vector3.up, i % 2 == 0 ? edge : Color.Lerp(edge, middle, 0.5f));
                k.Triangle(new Vector3(0f, 0f, 0f), p, q, Vector3.down, edge);
            }
            k.Glow = 0f;
        }

        static void Spool(MeshKit k, int n)
        {
            Color wood = Look.Hex(0xA8784C), silver = Look.Hex(0xE6EDF6);
            k.Tube(new Vector3(0f, 0f, 0f), new Vector3(0f, 0.035f, 0f), 0.13f, 0.13f, 9, wood, wood);
            k.Glow = 0.4f;
            for (int i = 0; i < 4; i++) k.Tube(new Vector3(0f, 0.035f + i * 0.04f, 0f), new Vector3(0f, 0.075f + i * 0.04f, 0f), 0.095f, 0.105f, 8, Look.Tone(silver, 0.8f), silver);
            k.Glow = 0f;
            k.Tube(new Vector3(0f, 0.195f, 0f), new Vector3(0f, 0.23f, 0f), 0.13f, 0.13f, 9, wood, Look.Tone(wood, 1.2f));
        }

        static void Moonstone(MeshKit k, int n)
        {
            k.Glow = 0.5f;
            k.Ball(new Vector3(0f, 0.08f, 0f), new Vector3(0.17f, 0.095f, 0.12f), 10, 6, (u, v) => Color.Lerp(Look.Hex(0x9DB3D6), Look.Hex(0xF6FAFF), Mathf.Clamp01(v * 1.2f + 0.25f * Mathf.Sin(u * 12f))));
            k.Glow = 0f;
        }

        static void Wish(MeshKit k, int n)
        {
            Star(k, 4, Look.Hex(0xBFD8FF), Look.Hex(0xFFFFFF), 1f, 0.16f);
            k.Glow = 0.8f;
            k.Tube(new Vector3(0.08f, 0.05f, 0.08f), new Vector3(0.28f, 0.1f, 0.24f), 0.03f, 0.003f, 5, Look.Hex(0xDCE9FF), Look.Hex(0x9FBDF2));
            k.Glow = 0f;
        }

        static void DustJar(MeshKit k, int n)
        {
            Color glass = Look.Hex(0xB9CBE4);
            k.Glow = 0.6f;
            k.Tube(new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0.12f, 0f), 0.11f, 0.11f, 9, Look.Hex(0xF4F1E4), Look.Hex(0xFFFDF2));
            k.Glow = 0.2f;
            k.Tube(new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.2f, 0f), 0.11f, 0.08f, 9, glass, glass);
            k.Glow = 0f;
            k.Tube(new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.26f, 0f), 0.075f, 0.07f, 8, Look.Hex(0xA87C52), Look.Hex(0xC49A6C));
        }

        static void Ribbon(MeshKit k, Color a, Color b)
        {
            k.Glow = 0.4f;
            Vector3 last = new Vector3(-0.27f, 0.05f, 0f);
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                Vector3 p = new Vector3(-0.27f + 0.54f * t, 0.09f + 0.06f * Mathf.Sin(t * 9f), 0.08f * Mathf.Sin(t * 6f)), w = Vector3.forward * (0.06f * (1.1f - t * 0.6f));
                Color c = i % 2 == 0 ? a : b;
                k.Thin(last - w, last + w, p + w, p - w, Vector3.up, c, Look.Tone(c, 0.75f));
                last = p;
            }
            k.Glow = 0f;
        }

        static void Dandelion(MeshKit k, int n)
        {
            Vector3 head = new Vector3(0.12f, 0.17f, 0f);
            k.Tube(new Vector3(-0.24f, 0.03f, 0f), head, 0.014f, Look.Hex(0x8DB45A), 4);
            k.Ball(head, 0.035f, Look.Hex(0x8A7A55), 5);
            k.Glow = 0.4f;
            for (int i = 0; i < 16; i++)
            {
                float y = 1f - i * 2f / 15f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * 2.4f;
                Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                k.Tube(head + d * 0.03f, head + d * 0.13f, 0.004f, 0.022f, 3, Look.Hex(0xE8E6DA), Look.Hex(0xFFFFFF));
            }
            k.Glow = 0f;
        }

        static void MapleKey(MeshKit k, int n)
        {
            Color c = Pick(n, 0xC9A24E, 0xA8B24A, 0xD07C3C);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(new Vector3(s * 0.05f, 0.05f, -0.04f), 0.045f, Look.Tone(c, 0.75f), 6);
                Vector3 a = new Vector3(s * 0.06f, 0.06f, -0.03f), b = new Vector3(s * 0.2f, 0.07f, -0.06f), d = new Vector3(s * 0.28f, 0.08f, 0.1f), e = new Vector3(s * 0.12f, 0.07f, 0.06f);
                k.Thin(a, b, d, e, Vector3.up, c, Look.Tone(c, 0.75f));
            }
        }

        static void BarleyStalk(MeshKit k, int n)
        {
            Color gold = Pick(n, 0xE2B84E, 0xD0A03C, 0xEFD07A);
            k.Tube(new Vector3(-0.26f, 0.03f, 0f), new Vector3(0.06f, 0.05f, 0f), 0.014f, Look.Tone(gold, 0.85f), 4);
            for (int i = 0; i < 5; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = new Vector3(0.04f + i * 0.045f, 0.055f, s * 0.028f);
                    k.Tube(p, p + new Vector3(0.05f, 0.015f, s * 0.012f), 0.026f, 0.008f, 4, gold, Look.Tone(gold, 1.15f));
                    k.Tube(p + new Vector3(0.05f, 0.015f, s * 0.012f), p + new Vector3(0.17f, 0.05f, s * 0.05f), 0.005f, 0.002f, 3, gold, gold);
                }
        }

        static void Gear(MeshKit k, int n) { Cog(k, Vector3.zero, 0.17f, 0.07f, 8, Pick(n, 0xD9A441, 0xC48A34, 0xE8BC60)); }

        /// <summary>A toothed wheel lying flat.</summary>
        public static void Cog(MeshKit k, Vector3 at, float radius, float thick, int teeth, Color c)
        {
            k.Tube(at, at + Vector3.up * thick, radius, radius, teeth * 2, Look.Tone(c, 0.8f), c);
            for (int i = 0; i < teeth; i++)
            {
                float a = i * Mathf.PI * 2f / teeth;
                Vector3 d = Around(a, 1f, 0f), s = new Vector3(-d.z, 0f, d.x) * radius * 0.17f, low = at + Vector3.up * 0.002f, high = at + Vector3.up * thick;
                Vector3 near = d * radius * 0.94f, far = d * radius * 1.24f;
                k.Quad(high + near - s, high + near + s, high + far + s * 0.7f, high + far - s * 0.7f, Vector3.up, c);
                k.Quad(low + far - s * 0.7f, low + far + s * 0.7f, high + far + s * 0.7f, high + far - s * 0.7f, d, Look.Tone(c, 0.85f));
                k.Quad(low + near + s, low + far + s * 0.7f, high + far + s * 0.7f, high + near + s, s, Look.Tone(c, 0.75f));
                k.Quad(low + near - s, low + far - s * 0.7f, high + far - s * 0.7f, high + near - s, -s, Look.Tone(c, 0.75f));
            }
            k.Tube(at + Vector3.up * thick, at + Vector3.up * thick * 1.25f, radius * 0.36f, radius * 0.3f, 8, Look.Tone(c, 0.6f), Look.Tone(c, 1.15f));
        }

        static void Cattail(MeshKit k, int n)
        {
            Color brown = Pick(n, 0x7A4A2A, 0x8C5832);
            k.Tube(new Vector3(-0.28f, 0.04f, 0f), new Vector3(0.3f, 0.07f, 0f), 0.012f, Look.Hex(0x9DB35C), 4);
            k.Tube(new Vector3(0f, 0.055f, 0f), new Vector3(0.2f, 0.065f, 0f), 0.045f, 0.045f, 8, brown, Look.Tone(brown, 1.15f));
        }
    }
}
