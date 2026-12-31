using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The scenery of the first mini level: about 200 metres of Cozy Cove's beach, cut across by a tidal pool.
    /// Left to right: the crash, the driftwood, the moose's spot, the pool, the ledges, the rowing boat,
    /// the shipwreck, the boulder and the dock.
    /// </summary>
    public class CrashBeach
    {
        public const float Front = -8f, Back = 4.6f, Left = -7.5f;
        /// <summary>Where the sand stops and the dock begins, and how far out it goes. Change these to make the beach or the dock longer.</summary>
        public const float SandEnd = 156.5f, DockLength = 36f;
        public const float DockEnd = SandEnd + DockLength, DockTop = 0.16f, DockZ = -1f, DockHalf = 2.1f;
        public const float Shore = 21.5f, FarShore = 28.5f;
        public const float Sea = -0.3f, Ledge = 0.55f;
        const float EdgeLeft = -19f, EdgeRight = DockEnd + 13f, Bottom = -2.6f;

        public static readonly Vector3 Crash = new Vector3(-2.2f, 0f, -2.4f);
        public static readonly Vector3 CapRock = new Vector3(2.9f, 1.5f, -3.2f);
        public static readonly Vector3 Gap = new Vector3(1.1f, 0f, 0.7f);
        public static readonly Vector3 Towel = new Vector3(12.6f, 0f, 1.5f);
        public static readonly Vector3 Castle = new Vector3(16.2f, 0f, -2.9f);
        public static readonly Vector3 BallStart = new Vector3(18.4f, 0f, 0.6f);
        public static readonly Vector3 BallRest = new Vector3(24.6f, 0f, -0.6f);
        public static readonly Vector3 Island = new Vector3(26.1f, 1.45f, 2.3f);
        public static readonly Vector3 TopLedge = new Vector3(56.2f, 2.5f, 3.4f);
        public static readonly Vector3 Boat = new Vector3(81f, 0f, -2.6f);
        public static readonly Vector3 Wreck = new Vector3(108f, 0f, 2.6f);
        public static readonly Vector3 Boulder = new Vector3(135f, 0f, 0.6f);
        public static readonly Vector3 Exit = new Vector3(DockEnd - 3f, DockTop, DockZ);

        public readonly Look Light = new Look { Sun = new Color(0.6f, 0.55f, 0.44f) };
        public Solid CastleSolid { get; private set; }

        readonly Transform root;
        readonly Dice dice = new Dice(23);
        Material solid, ink;
        Transform castle, rubble, towel, clouds;

        public CrashBeach(Transform parent, Stage stage)
        {
            root = new GameObject("Beach").transform;
            root.SetParent(parent, false);
            solid = Light.Solid();
            ink = Light.Ink();

            stage.Height = Height;
            stage.Sea = Sea;
            stage.Left = Left;
            stage.Right = DockEnd;
            stage.Shoreline = Shoreline;
            stage.Front = Front;
            stage.Back = Back;

            BuildSand();
            BuildWater();
            BuildRocks(stage);
            BuildDriftwood(stage);
            BuildCamp(stage);
            BuildCastle(stage);
            BuildPlants();
            BuildLongBeach(stage);
            BuildDock(stage);
            BuildDistance();
        }

        /// <summary>How far back the dry sand goes. Past the pool the beach opens out.</summary>
        public static float Shoreline(float x)
        {
            float wide = 9.6f + 0.9f * Mathf.Sin(x * 0.11f) + 0.5f * Mathf.Sin(x * 0.23f + 1f);
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - FarShore - 1f) / 11f));
            float close = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - SandEnd + 16f) / 14f));
            return Mathf.Lerp(Mathf.Lerp(Back, wide, open), 5f, close);
        }

        /// <summary>How high the sand is anywhere, including under the water.</summary>
        public static float Height(float x, float z)
        {
            float pool = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - Shore) / 1.1f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((FarShore - x) / 1.1f));
            // The pool narrows and wanders a little toward the sea.
            float sea = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((z - Shoreline(x) - 0.1f - 0.35f * Mathf.Sin(x * 0.7f)) / 3.2f));
            // The beach slopes away under the dock.
            float end = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - SandEnd - 0.4f - 0.4f * Mathf.Sin(z * 0.9f)) / 3.5f));
            return Mathf.Lerp(-1.55f * pool, -2.1f, Mathf.Max(sea, end));
        }

        /// <summary>The sand as drawn: the same shape with ripples too small to feel.</summary>
        static float Drawn(float x, float z)
        {
            float h = Height(x, z);
            float dune = Mathf.Clamp01((Left + 0.5f - x) * 0.4f) * 0.9f;
            float ripple = 0.018f * Mathf.Sin(z * 5f + Mathf.Sin(x * 1.1f) * 1.6f) + 0.03f * Sculpt.Fbm(new Vector3(x, 0f, z) * 1.3f, 3);
            // The trench the duck ploughs when it lands.
            float along = Mathf.Clamp01((x + 6f) * 0.8f) * Mathf.Clamp01((Crash.x + 0.5f - x) * 1.4f);
            float across = Mathf.Abs(z - Crash.z - (Crash.x - x) * 0.06f);
            float trench = along * (0.07f * Mathf.Clamp01(1f - Mathf.Abs(across - 0.62f) * 4f) - 0.12f * Mathf.Clamp01(1f - across * 1.8f));
            return h + ripple - 0.03f + trench + dune * (0.7f + Sculpt.Fbm(new Vector3(x, 3f, z) * 0.5f, 3));
        }

        void BuildSand()
        {
            Color sand = Look.Hex(0xE0C89E), wet = Look.Hex(0xA58862), deep = Look.Hex(0x8C7A5C);
            Material ground = Light.Solid();
            ground.SetVector("_Finish", new Vector4(0.4f, 0.75f, Sea - 0.1f, 0.7f));

            var kit = new MeshKit { Surface = Surface.Sand };
            const float back = 16f;
            int across = Mathf.RoundToInt((EdgeRight - EdgeLeft) * 5f), deepRows = Mathf.RoundToInt((back - Front) * 5f);
            var p = new Vector3[across + 1, deepRows + 1];
            var c = new Color[across + 1, deepRows + 1];
            for (int i = 0; i <= across; i++)
            {
                for (int k = 0; k <= deepRows; k++)
                {
                    float x = Mathf.Lerp(EdgeLeft, EdgeRight, (float)i / across), z = Mathf.Lerp(Front, back, (float)k / deepRows);
                    float h = Drawn(x, z);
                    p[i, k] = new Vector3(x, h, z);
                    float damp = Mathf.Clamp01((0.02f - Height(x, z)) * 3.2f);
                    Color dry = Look.Tone(sand, 0.96f + 0.16f * Sculpt.Fbm(new Vector3(x * 0.6f, 5f, z * 0.6f), 3));
                    c[i, k] = Color.Lerp(Color.Lerp(dry, wet, damp), deep, Mathf.Clamp01((-0.9f - h) * 0.8f));
                }
            }
            kit.Sheet(p, c, Vector3.up);

            // The cut front of the block, in layers.
            Color[] layers = { Look.Hex(0xDDBE86), Look.Hex(0xC39A62), Look.Hex(0xD4B27C), Look.Hex(0x9C7448) };
            const int down = 20;
            var fp = new Vector3[across + 1, down + 1];
            var fc = new Color[across + 1, down + 1];
            for (int i = 0; i <= across; i++)
            {
                float x = Mathf.Lerp(EdgeLeft, EdgeRight, (float)i / across), top = Drawn(x, Front);
                for (int k = 0; k <= down; k++)
                {
                    float t = (float)k / down, y = Mathf.Lerp(top, Bottom, t);
                    float wave = Mathf.Sin(x * 0.7f) * 0.09f + Mathf.Sin(x * 1.9f) * 0.05f;
                    int layer = y > -0.35f + wave ? 0 : y > -0.95f - wave ? 1 : y > -1.6f + wave ? 2 : 3;
                    float rough = Sculpt.Ridge(new Vector3(x, y, 0f) * 0.9f, 3) * 0.6f + Sculpt.Fbm(new Vector3(x, y, 4f) * 2.4f, 3) * 0.4f;
                    fp[i, k] = new Vector3(x, y, Front - (layer % 2 == 0 ? 0.16f : 0.02f) * Mathf.Clamp01(t * 8f) - rough * 0.14f * Mathf.Clamp01(t * 8f));
                    fc[i, k] = Look.Tone(layers[layer], 0.78f + rough * 0.35f);
                }
            }
            kit.Surface = Surface.Soil;
            kit.Sheet(fp, fc, Vector3.back);

            // Far seabed, so the sea has a floor all the way out.
            kit.Surface = Surface.Plain;
            Color blue = Look.Hex(0x2A8FB5);
            kit.Quad(new Vector3(-70f, -2.3f, back - 0.5f), new Vector3(270f, -2.3f, back - 0.5f), new Vector3(270f, -2.3f, 90f), new Vector3(-70f, -2.3f, 90f), Vector3.up, blue);
            kit.Spawn("Sand", root, ground);
        }

        /// <summary>
        /// What the sea shader needs at a point: how strongly waves roll here, how deep the colour is and how solid.
        /// The tidal pool is sheltered, so it stays calm.
        /// </summary>
        static Color SeaPaint(float x, float z)
        {
            float pool = Mathf.Clamp01((x - Shore + 2f) / 2f) * Mathf.Clamp01((FarShore + 2f - x) / 2f) * Mathf.Clamp01((9f - z) / 4f);
            float dock = Mathf.Clamp01((x - SandEnd) / 5f), away = OffShore(x, z);
            float depth = Mathf.Max(0.06f, Mathf.Clamp01(away / 24f));
            depth = Mathf.Lerp(depth, 0.16f, pool);
            return new Color(1f - pool, Mathf.Lerp(depth, Mathf.Max(depth, 0.24f), dock), 0f, Mathf.Lerp(0.4f, 0.94f, Mathf.Clamp01((depth - 0.12f) * 2.2f)));
        }

        /// <summary>Distance out from the shoreline. Around the dock there is no beach, so waves pass straight through.</summary>
        static float OffShore(float x, float z)
        {
            return Mathf.Lerp(z - Shoreline(x), Mathf.Max(6f, z), Mathf.SmoothStep(0f, 1f, (x - SandEnd - 0.5f) / 4f));
        }

        static void SeaTile(MeshKit kit, float x0, float x1, float z0, float z1)
        {
            kit.Quad(new Vector3(x0, Sea, z0), new Vector3(x1, Sea, z0), new Vector3(x1, Sea, z1), new Vector3(x0, Sea, z1), Vector3.up,
                SeaPaint(x0, z0), SeaPaint(x1, z0), SeaPaint(x1, z1), SeaPaint(x0, z1), OffShore(x0, z0), OffShore(x1, z0), OffShore(x1, z1), OffShore(x0, z1));
        }

        void BuildWater()
        {
            var kit = new MeshKit();
            // The open sea: small tiles where the waves break, bigger ones further out.
            float z = Back - 1f, size = 0.4f;
            while (z < 88f)
            {
                float next = z + size;
                float middle = (EdgeLeft + EdgeRight) / 2f, reach = (EdgeRight - EdgeLeft) / 2f + 6f + z * 0.62f, wide = Mathf.Max(size, 0.9f);
                for (float x = middle - reach; x < middle + reach; x += wide) SeaTile(kit, x, x + wide, z, next);
                z = next;
                if (z > 17f) size *= 1.09f;
            }
            // The pool, and the water around the dock.
            WaterBlock(kit, Shore + 0.1f, FarShore - 0.1f);
            WaterBlock(kit, SandEnd + 0.1f, EdgeRight);

            // The thin sheet that each wave sends up the sand and drags back.
            kit.Glow = 1f;
            const float wash = 0.5f, step = 0.3f;
            for (float x = EdgeLeft; x < SandEnd - 1f; x += wash)
            {
                if (x + wash > Shore - 0.4f && x < FarShore + 0.4f) continue;
                for (float d = -2f; d < 1.7f; d += step)
                    kit.Quad(Wash(x, d), Wash(x + wash, d), Wash(x + wash, d + step), Wash(x, d + step), Vector3.up,
                        WashPaint(x), WashPaint(x + wash), WashPaint(x + wash), WashPaint(x), d, d, d + step, d + step);
            }
            kit.Spawn("Sea", root, Light.Sea());
        }

        static Vector3 Wash(float x, float away)
        {
            float z = Shoreline(x) + away;
            return new Vector3(x, Drawn(x, z) + 0.035f, z);
        }

        /// <summary>The narrow beach before the pool gets smaller washes, so they stay clear of the hotspots.</summary>
        static Color WashPaint(float x)
        {
            return new Color(Mathf.Lerp(0.55f, 1f, Mathf.Clamp01((x - FarShore) / 10f)), 0f, 0f, 1f);
        }

        /// <summary>Water up to the front, with a glassy cut face like the cube on the level select screen.</summary>
        static void WaterBlock(MeshKit kit, float left, float right)
        {
            int across = Mathf.RoundToInt((right - left) * 1.6f);
            const int deep = 28;
            for (int i = 0; i < across; i++)
            {
                float x0 = Mathf.Lerp(left, right, (float)i / across), x1 = Mathf.Lerp(left, right, (i + 1f) / across);
                for (int k = 0; k < deep; k++) SeaTile(kit, x0, x1, Mathf.Lerp(Front, Back - 1f, (float)k / deep), Mathf.Lerp(Front, Back - 1f, (k + 1f) / deep));
                float y0 = Mathf.Min(Sea, Height(x0, Front)), y1 = Mathf.Min(Sea, Height(x1, Front));
                Color still = new Color(0f, 0f, 0f, 0.55f), a = SeaPaint(x0, Front), b = SeaPaint(x1, Front);
                a.a = b.a = 0.5f;
                kit.Quad(new Vector3(x0, y0, Front), new Vector3(x1, y1, Front), new Vector3(x1, Sea, Front), new Vector3(x0, Sea, Front), Vector3.back, still, still, b, a, 0f, 0f, OffShore(x1, Front), OffShore(x0, Front));
            }
        }

        /// <summary>A boulder with a flat top at an exact height, so it looks like what it feels like.</summary>
        void FlatRock(MeshKit kit, float x, float z, float radius, float top, float bottom, Color color)
        {
            FlatRock(kit, x, z, radius, top, bottom, color, dice);
        }

        public static void FlatRock(MeshKit kit, float x, float z, float radius, float top, float bottom, Color color, Dice dice)
        {
            kit.Surface = Surface.Rock;
            const int sides = 12;
            var ring = new float[sides];
            for (int i = 0; i < sides; i++) ring[i] = radius * dice.Range(0.94f, 1.14f);
            float[] levels = { bottom, Mathf.Lerp(bottom, top, 0.5f), Mathf.Lerp(bottom, top, 0.86f), top };
            float[] widths = { 1.22f, 1.14f, 1.08f, 0.93f };
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * ring[i], d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * ring[j];
                Vector3 middle = new Vector3(x, 0f, z);
                for (int k = 0; k < 3; k++)
                {
                    float twist = 1f + 0.05f * Mathf.Sin(i * 2.4f + k * 1.7f);
                    Vector3 a = middle + d0 * widths[k] + Vector3.up * levels[k], b = middle + d1 * widths[k] + Vector3.up * levels[k];
                    Vector3 e = middle + d1 * widths[k + 1] + Vector3.up * levels[k + 1], f = middle + d0 * widths[k + 1] + Vector3.up * levels[k + 1];
                    kit.Triangle(a, b, e, d0 + d1, Look.Tone(color, 0.92f * twist));
                    kit.Triangle(a, e, f, d0 + d1, Look.Tone(color, 1.02f * twist));
                }
                kit.Triangle(middle + Vector3.up * top, middle + d0 * widths[3] + Vector3.up * top, middle + d1 * widths[3] + Vector3.up * top, Vector3.up, Look.Tone(color, 1.12f));
            }
        }

        void BuildRocks(Stage stage)
        {
            var kit = new MeshKit { Surface = Surface.Rock };
            Color grey = Look.Hex(0x9A9286), warm = Look.Hex(0xA8977F), dark = Look.Hex(0x77736E);

            // Two steps up to the bottle caps.
            FlatRock(kit, 1f, -3.5f, 0.75f, 0.75f, -0.3f, warm);
            stage.Solids.Add(Solid.Round(1f, -3.5f, 0.75f, 0.75f));
            FlatRock(kit, CapRock.x, CapRock.z, 0.9f, CapRock.y, -0.3f, grey);
            stage.Solids.Add(Solid.Round(CapRock.x, CapRock.z, 0.9f, CapRock.y));

            // The outcrop that closes the front half of the beach.
            for (int i = 0; i < 9; i++)
            {
                float z = 0.5f - i * 1.02f;
                kit.Rock(new Vector3(6.4f + 0.25f * Mathf.Sin(i * 2.2f), 0.7f, z), new Vector3(1.25f, 1.7f + 0.5f * Mathf.Sin(i * 1.7f + 0.6f), 0.95f), i % 2 == 0 ? grey : dark, dice, 16);
            }
            stage.Solids.Add(Solid.Box(5.4f, 7.4f, Front - 1f, 0.95f, 99f));

            // The island in the pool, too high to reach without the ball.
            FlatRock(kit, Island.x, Island.z, 0.85f, Island.y, -1.8f, grey);
            stage.Solids.Add(Solid.Round(Island.x, Island.z, 0.85f, Island.y));

            // A stone ledge along the far bank. A floating duck can't get up it, so the way across is the ball.
            for (float z = Front + 0.35f; z < Back + 1.2f; z += 0.82f)
                FlatRock(kit, FarShore - 0.1f + 0.07f * Mathf.Sin(z * 3.1f), z, 0.46f, Ledge, -1.6f, dice.Chance(0.5f) ? warm : grey);
            stage.Solids.Add(Solid.Box(FarShore - 0.55f, FarShore + 0.35f, Front - 1f, Back + 2f, Ledge));

            // Loose stones, all outside the walking area or too small to notice.
            Color[] stone = { grey, warm, dark };
            for (int i = 0; i < 90; i++)
            {
                float x = dice.Range(EdgeLeft + 1f, FarShore + 6f), z = i < 55 ? dice.Range(Back + 0.1f, Back + 3.5f) : dice.Range(Front + 0.1f, Back);
                float r = i < 55 ? dice.Range(0.1f, 0.42f) : dice.Range(0.04f, 0.1f);
                if (i >= 55 && x > Shore && x < FarShore) r *= 2.2f;
                kit.Rock(new Vector3(x, Drawn(x, z) + r * 0.15f, z), new Vector3(r * 1.4f, r * 0.8f, r * 1.1f), dice.Pick(stone), dice, 10);
            }
            kit.Spawn("Rocks", root, solid, ink, Shade(EdgeLeft, Shore));
        }

        /// <summary>A shadow on the dry sand between two places.</summary>
        Material Shade(float left, float right, float back = Back)
        {
            return Light.Shadow(new Vector3((left + right) / 2f, 0f, (Front + back) / 2f), new Vector2(right - left, back - Front), 0.3f);
        }

        void BuildDriftwood(Stage stage)
        {
            var kit = new MeshKit { Surface = Surface.Wood };
            Color[] wood = { Look.Hex(0xB9A48A), Look.Hex(0xA08C74), Look.Hex(0xCDBBA0), Look.Hex(0x8C7964) };
            const float half = 0.17f;
            // Upright trunks shoulder to shoulder, with one paper-thin gap.
            for (float x = Left - 1.5f; x < 5.6f; x += 0.42f)
            {
                if (Mathf.Abs(x - Gap.x) < half + 0.2f) continue;
                float r = dice.Range(0.18f, 0.25f), high = dice.Range(1.35f, 1.85f);
                Vector3 foot = new Vector3(x, -0.2f, Gap.z + dice.Range(-0.1f, 0.1f));
                Vector3 tip = new Vector3(x + dice.Range(-0.07f, 0.07f), high, Gap.z + dice.Range(-0.12f, 0.12f));
                Color c = dice.Pick(wood);
                kit.Tube(foot, tip, r, r * 0.8f, 9, Look.Tone(c, 0.8f), c);
            }
            // The two trunks that frame the gap are taller and paler, so it stands out.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 foot = new Vector3(Gap.x + s * (half + 0.21f), -0.2f, Gap.z);
                kit.Tube(foot, foot + new Vector3(s * 0.04f, 2.35f, 0f), 0.2f, 0.17f, 10, Look.Hex(0xD8C6A8), Look.Hex(0xF0E3CB));
                kit.Tube(foot + new Vector3(s * 0.03f, 1.7f, 0f), foot + new Vector3(s * 0.75f, 2.25f, -0.1f), 0.08f, 0.03f, 6, wood[2], wood[2]);
            }
            // Fallen logs lying against the row.
            for (int i = 0; i < 7; i++)
            {
                float x = Left + 0.4f + i * 1.75f;
                if (Mathf.Abs(x - Gap.x) < 1.5f) continue;
                Color c = dice.Pick(wood);
                kit.Tube(new Vector3(x - 0.9f, 0.12f, Gap.z - 0.42f), new Vector3(x + 0.7f, dice.Range(0.3f, 0.8f), Gap.z - 0.36f), 0.15f, 0.1f, 8, c, Look.Tone(c, 1.1f));
            }
            kit.Spawn("Driftwood", root, solid, ink, Shade(EdgeLeft, Shore));
            stage.Solids.Add(Solid.Box(Left - 2f, Gap.x - half, Gap.z - 0.3f, Gap.z + 0.25f, 99f));
            stage.Solids.Add(Solid.Box(Gap.x + half, 5.8f, Gap.z - 0.3f, Gap.z + 0.25f, 99f));
            stage.Slots.Add(new Slot { X = Gap.x, Z = Gap.z });
        }

        void BuildCamp(Stage stage)
        {
            var kit = new MeshKit();
            // Umbrella.
            Vector3 foot = Towel + new Vector3(-1.9f, -0.1f, 2.5f), top = foot + new Vector3(0.7f, 4.7f, -0.2f);
            kit.Tube(foot, top + Vector3.up * 0.15f, 0.055f, 0.05f, 8, Look.Hex(0xF4EAD2), Look.Hex(0xF4EAD2));
            const int panels = 10;
            for (int i = 0; i < panels; i++)
            {
                float a0 = i * Mathf.PI * 2f / panels, a1 = (i + 1) * Mathf.PI * 2f / panels;
                Color c = i % 2 == 0 ? Look.Hex(0xE94F46) : Look.Hex(0xFBF3E1);
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 m0 = top + d0 * 1.05f + Vector3.down * 0.3f, m1 = top + d1 * 1.05f + Vector3.down * 0.3f;
                Vector3 e0 = top + d0 * 1.75f + Vector3.down * 0.86f, e1 = top + d1 * 1.75f + Vector3.down * 0.86f;
                kit.Triangle(top, m0, m1, Vector3.up, c);
                kit.Quad(m0, m1, e1, e0, d0 + d1 + Vector3.up, c);
                kit.Triangle(top + Vector3.down * 0.03f, m0 + Vector3.down * 0.03f, m1 + Vector3.down * 0.03f, Vector3.down, Look.Tone(c, 0.7f));
                kit.Quad(m0 + Vector3.down * 0.03f, m1 + Vector3.down * 0.03f, e1 + Vector3.down * 0.03f, e0 + Vector3.down * 0.03f, -d0 - d1 + Vector3.down, Look.Tone(c, 0.7f));
            }
            // Cool box.
            Vector3 box = Towel + new Vector3(2f, 0f, 1.3f);
            kit.Box(box + Vector3.up * 0.3f, new Vector3(0.95f, 0.6f, 0.6f), Look.Hex(0x3E9BD6));
            kit.Box(box + Vector3.up * 0.66f, new Vector3(1.02f, 0.16f, 0.66f), Look.Hex(0xF6F3EA));
            kit.Tube(box + new Vector3(-0.4f, 0.74f, 0f), box + new Vector3(-0.3f, 0.95f, 0f), 0.03f, Look.Hex(0xD8D4C8));
            kit.Tube(box + new Vector3(0.4f, 0.74f, 0f), box + new Vector3(0.3f, 0.95f, 0f), 0.03f, Look.Hex(0xD8D4C8));
            kit.Tube(box + new Vector3(-0.3f, 0.95f, 0f), box + new Vector3(0.3f, 0.95f, 0f), 0.03f, Look.Hex(0xD8D4C8));
            kit.Spawn("Camp", root, solid, ink, Shade(EdgeLeft, Shore));
            stage.Solids.Add(Solid.Round(box.x, box.z, 0.5f, 0.75f));
            stage.Solids.Add(Solid.Round(foot.x, foot.z, 0.1f, 99f));

            var cloth = new MeshKit();
            Color[] stripes = { Look.Hex(0xF7D154), Look.Hex(0xFBF6E8), Look.Hex(0x47B5A6), Look.Hex(0xFBF6E8) };
            for (int i = 0; i < 14; i++)
            {
                float x0 = -1.6f + i * 0.23f;
                cloth.Box(new Vector3(x0 + 0.115f, 0.03f, 0f), new Vector3(0.23f, 0.05f, 1.35f), stripes[i % 4]);
            }
            towel = cloth.Spawn("Towel", root, solid, ink);
            towel.localPosition = Towel + new Vector3(0.1f, 0f, -0.05f);
        }

        /// <summary>0 is spread out on the sand, 1 is folded up and put away.</summary>
        public void FoldTowel(float amount)
        {
            towel.gameObject.SetActive(amount < 1f);
            towel.localScale = new Vector3(Mathf.Lerp(1f, 0.12f, amount), Mathf.Lerp(1f, 5f, amount), Mathf.Lerp(1f, 0.4f, amount));
            towel.localPosition = Towel + new Vector3(0.1f, Mathf.Sin(amount * Mathf.PI) * 0.6f, -0.05f);
        }

        /// <summary>The fair-weather clouds stay away while it storms.</summary>
        public void ShowClouds(bool show)
        {
            clouds.gameObject.SetActive(show);
        }

        void BuildCastle(Stage stage)
        {
            Color sand = Look.Hex(0xD2B482), light = Look.Hex(0xE0C698);
            var kit = new MeshKit { Surface = Surface.Sand };
            kit.Tube(new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.55f, 0f), 1.12f, 1f, 18, sand, light);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 2f;
                Tower(kit, new Vector3(Mathf.Cos(a) * 0.82f, 0f, Mathf.Sin(a) * 0.82f), 0.33f, 1.15f, sand, light);
            }
            Tower(kit, new Vector3(0f, 0.3f, 0f), 0.46f, 1.35f, sand, light);
            kit.Surface = Surface.Plain;
            kit.Tube(new Vector3(0f, 1.6f, 0f), new Vector3(0f, 2.45f, 0f), 0.025f, Look.Hex(0xF4EAD2), 6);
            kit.Box(new Vector3(0.21f, 2.28f, 0f), new Vector3(0.4f, 0.27f, 0.02f), Look.Hex(0xE3141E));
            kit.Box(new Vector3(0f, 0.22f, -1.06f), new Vector3(0.36f, 0.46f, 0.08f), Look.Hex(0x7E5F38));
            castle = kit.Spawn("Sandcastle", root, solid, ink);
            castle.localPosition = Castle;

            var heap = new MeshKit { Surface = Surface.Sand };
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.4f, r = i == 0 ? 0f : 0.45f + 0.06f * i;
                heap.Rock(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(0.42f, 0.2f, 0.38f) * dice.Range(0.6f, 1.1f), light, dice, 10);
            }
            rubble = heap.Spawn("Castle rubble", root, solid, ink);
            rubble.localPosition = Castle;
            rubble.gameObject.SetActive(false);

            CastleSolid = Solid.Round(Castle.x, Castle.z, 1.05f, 2.6f);
            stage.Solids.Add(CastleSolid);
        }

        static void Tower(MeshKit kit, Vector3 at, float radius, float height, Color low, Color high)
        {
            kit.Tube(at, at + Vector3.up * height, radius, radius * 0.84f, 14, low, high);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                kit.Box(at + new Vector3(Mathf.Cos(a) * radius * 0.7f, height + 0.05f, Mathf.Sin(a) * radius * 0.7f), Vector3.one * radius * 0.34f, high);
            }
        }

        public void KnockDownCastle()
        {
            castle.gameObject.SetActive(false);
            rubble.gameObject.SetActive(true);
            CastleSolid.Off = true;
        }

        public void ShakeCastle(float amount, float time)
        {
            castle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 40f) * amount * 4f);
        }

        void BuildPlants()
        {
            var trunks = new MeshKit { Surface = Surface.Bark };
            var leaves = new MeshKit { Surface = Surface.Wood };
            Vector3[] palms = { new Vector3(-9.3f, 0.5f, 2.6f), new Vector3(-8.3f, 0.3f, 4.2f), new Vector3(8.7f, 0f, 4.7f), new Vector3(18.8f, 0f, 4.75f), new Vector3(31f, 0f, 4.6f) };
            for (int n = 0; n < palms.Length; n++) Palm(trunks, leaves, palms[n], n);
            trunks.Spawn("Palm trunks", root, solid, ink, Shade(EdgeLeft, Shore));

            // Beach grass along the back and on the dunes.
            for (int i = 0; i < 900; i++)
            {
                int tuft = i / 12;
                float place = Mathf.Repeat(tuft * 0.6180339f, 1f);
                float x = Mathf.Lerp(EdgeLeft, FarShore + 3f, place), z = Back - 0.15f + Mathf.Repeat(tuft * 0.37f, 1f) * 0.5f;
                // Nothing grows where the waves wash over the sand.
                if (x > Left && Mathf.Abs(x - 8.7f) > 1.4f && Mathf.Abs(x - 18.8f) > 1.4f && Mathf.Abs(x - 31f) > 1.4f) continue;
                if (x < Left - 0.4f) z = Mathf.Lerp(Front + 0.3f, Back, Mathf.Repeat(tuft * 0.73f, 1f));
                x += dice.Range(-0.28f, 0.28f);
                z += dice.Range(-0.12f, 0.12f);
                if (Height(x, z) < -0.15f) continue;
                Vector3 foot = new Vector3(x, Drawn(x, z) - 0.03f, z);
                float high = dice.Range(0.3f, 0.85f);
                leaves.Blade(foot, new Vector3(0.035f, 0f, 0.01f), foot + new Vector3(dice.Range(-0.25f, 0.25f), high, dice.Range(-0.1f, 0.1f)), Look.Hex(0x6E8A3C), Look.Hex(0xC2CF74), high);
            }
            leaves.Spawn("Leaves", root, Light.Plants(new Vector3(0.13f, 0f, 0.04f), 1.7f));
        }

        void Palm(MeshKit trunks, MeshKit leaves, Vector3 at, int n)
        {
            Palm(trunks, leaves, at, n, dice);
        }

        public static void Palm(MeshKit trunks, MeshKit leaves, Vector3 at, int n, Dice dice)
        {
            float high = 4.2f + (n * 37 % 10) * 0.16f, lean = n % 2 == 0 ? 1.1f : -0.9f;
            Vector3 last = at + Vector3.down * 0.4f;
            const int rings = 11;
            for (int i = 1; i <= rings; i++)
            {
                float t = (float)i / rings;
                Vector3 next = at + new Vector3(lean * t * t, high * t, 0.15f * t);
                float r = Mathf.Lerp(0.26f, 0.13f, t);
                trunks.Tube(last, next, r, r * 1.12f, 9, Look.Hex(0x7D6146), Look.Hex(0xA88862));
                last = next;
            }
            for (int i = 0; i < 3; i++) trunks.Ball(last + new Vector3(Mathf.Cos(i * 2.1f) * 0.2f, -0.12f, Mathf.Sin(i * 2.1f) * 0.2f), 0.15f, Look.Hex(0x6A4630), 8);
            for (int f = 0; f < 11; f++) Frond(leaves, last, f * Mathf.PI * 2f / 11f + n, dice.Range(1.7f, 2.3f), dice.Range(0.25f, 0.6f));
        }

        static void Frond(MeshKit kit, Vector3 heart, float angle, float length, float rise)
        {
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)), side = new Vector3(-outward.z, 0f, outward.x);
            Color low = Look.Hex(0x2F7D3B), high = Look.Hex(0x7FC04C);
            const int parts = 9;
            Vector3 last = heart;
            for (int i = 1; i <= parts; i++)
            {
                float t = (float)i / parts;
                Vector3 next = heart + outward * length * t + Vector3.up * (rise * Mathf.Sin(t * Mathf.PI * 0.75f) * 1.6f - t * t * 1.35f);
                float w = Mathf.Sin(Mathf.Min(1f, t * 1.15f) * Mathf.PI * 0.86f + 0.2f) * 0.42f;
                Color c = Color.Lerp(low, high, t);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 tip = Vector3.Lerp(last, next, 1.3f) + side * s * w + Vector3.down * w * 0.35f;
                    kit.Quad(last, next, tip, Vector3.Lerp(last, tip, 0.5f), Vector3.up, Look.Tone(c, s > 0 ? 1f : 0.84f), c, c, c, t * 0.5f, t * 0.5f, t * 0.7f, t * 0.5f);
                }
                last = next;
            }
        }

        // ---------------------------------------------------------------- The long beach

        /// <summary>Everything between the pool and the dock, built in stretches so that only the ones in view are drawn.</summary>
        void BuildLongBeach(Stage stage)
        {
            float[] cuts = { FarShore + 1f, 48f, 68f, 94f, 122f, SandEnd };
            for (int n = 0; n + 1 < cuts.Length; n++)
            {
                float from = cuts[n], to = cuts[n + 1];
                MeshKit rocks = new MeshKit { Surface = Surface.Rock }, wood = new MeshKit { Surface = Surface.Wood }, trunks = new MeshKit { Surface = Surface.Bark };
                MeshKit leaves = new MeshKit { Surface = Surface.Wood }, bits = new MeshKit();
                if (n == 1) BuildLedges(rocks, stage);
                if (n == 2) BuildParasol(bits, stage, new Vector3(73f, 0f, 5.4f), Look.Hex(0x3B9BF0));
                if (n == 3) BuildWreck(wood, stage);
                if (n == 4) BuildParasol(bits, stage, new Vector3(146f, 0f, 4.6f), Look.Hex(0xF2A93B));
                Dress(rocks, wood, trunks, leaves, bits, stage, from, to, n);
                Material shade = Shade(from, to, 7f);
                rocks.Spawn("Far rocks", root, solid, ink, shade);
                wood.Spawn("Far driftwood", root, solid, ink, shade);
                trunks.Spawn("Far palm trunks", root, solid, ink, shade);
                bits.Spawn("Far beach things", root, solid, ink, shade);
                leaves.Spawn("Far leaves", root, Light.Plants(new Vector3(0.13f, 0f, 0.04f), 1.7f));
            }
        }

        /// <summary>Three big steps for a hopping duck. The moose can't lift its feet that high.</summary>
        void BuildLedges(MeshKit kit, Stage stage)
        {
            Color grey = Look.Hex(0x9A9286), warm = Look.Hex(0xA8977F), dark = Look.Hex(0x77736E);
            Vector3[] steps = { new Vector3(51.6f, 0.85f, 2.4f), new Vector3(53.8f, 1.7f, 3.6f), TopLedge };
            float[] wide = { 1f, 1.05f, 1.25f };
            for (int i = 0; i < steps.Length; i++)
            {
                FlatRock(kit, steps[i].x, steps[i].z, wide[i], steps[i].y, -0.3f, i % 2 == 0 ? warm : grey);
                stage.Solids.Add(Solid.Round(steps[i].x, steps[i].z, wide[i], steps[i].y));
            }
            // Crags behind, so it reads as one outcrop with no pockets to get stuck in.
            Vector3[] fill = { new Vector3(52.2f, 0.3f, 4.9f), new Vector3(55f, 0.3f, 5.2f), new Vector3(57.6f, 0.3f, 5f) };
            foreach (Vector3 at in fill)
            {
                kit.Rock(at, new Vector3(1.15f, 1.1f, 1.1f), dark, dice, 14);
                stage.Solids.Add(Solid.Round(at.x, at.z, 1f, 99f));
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 at = new Vector3(51.2f + i * 1.75f, 0.8f, 6.3f + 0.5f * Mathf.Sin(i * 2.3f));
                kit.Rock(at, new Vector3(1.5f, 2f + i * 0.35f, 1.2f), i % 2 == 0 ? dark : grey, dice, 16);
                stage.Solids.Add(Solid.Round(at.x, at.z, 1.25f, 99f));
            }
        }

        void BuildParasol(MeshKit kit, Stage stage, Vector3 foot, Color color)
        {
            Vector3 top = foot + new Vector3(0.6f, 4.2f, -0.2f);
            kit.Tube(foot + Vector3.down * 0.1f, top + Vector3.up * 0.15f, 0.055f, 0.05f, 8, Look.Hex(0xF4EAD2), Look.Hex(0xF4EAD2));
            for (int i = 0; i < 10; i++)
            {
                float a0 = i * Mathf.PI / 5f, a1 = (i + 1) * Mathf.PI / 5f;
                Vector3 e0 = top + new Vector3(Mathf.Cos(a0) * 1.7f, -0.8f, Mathf.Sin(a0) * 1.7f), e1 = top + new Vector3(Mathf.Cos(a1) * 1.7f, -0.8f, Mathf.Sin(a1) * 1.7f);
                Color c = i % 2 == 0 ? color : Look.Hex(0xFBF3E1);
                kit.Triangle(top, e0, e1, Vector3.up, c);
                kit.Triangle(top + Vector3.down * 0.03f, e0 + Vector3.down * 0.03f, e1 + Vector3.down * 0.03f, Vector3.down, Look.Tone(c, 0.7f));
            }
            for (int i = 0; i < 9; i++) kit.Box(foot + new Vector3(1.3f + i * 0.22f, 0.02f, -1.4f), new Vector3(0.22f, 0.05f, 1.2f), i % 2 == 0 ? color : Look.Hex(0xFBF6E8));
            stage.Solids.Add(Solid.Round(foot.x, foot.z, 0.1f, 99f));
        }

        /// <summary>The bones of an old ship, open enough to walk through.</summary>
        void BuildWreck(MeshKit kit, Stage stage)
        {
            Color old = Look.Hex(0x7D6650), pale = Look.Hex(0xA78F72);
            kit.Tube(Wreck + new Vector3(-6.2f, 0.12f, 1.9f), Wreck + new Vector3(6.4f, 0.2f, 1.9f), 0.26f, 0.2f, 8, old, old);
            for (int i = 0; i < 8; i++)
            {
                float along = -5.4f + i * 1.55f, size = 1f - 0.055f * Mathf.Abs(i - 3.5f) * Mathf.Abs(i - 3.5f) * 0.8f;
                Vector3 keel = Wreck + new Vector3(along, 0.1f, 1.9f), last = keel;
                for (int k = 1; k <= 7; k++)
                {
                    float t = k / 7f;
                    Vector3 next = keel + new Vector3(0.12f * Mathf.Sin(i * 3f) * t, 3.7f * size * Mathf.Pow(t, 1.25f), 2.1f * size * Mathf.Sin(t * Mathf.PI * 0.62f));
                    kit.Tube(last, next, 0.19f - 0.06f * (t - 0.14f), 0.19f - 0.06f * t, 8, i % 2 == 0 ? old : pale, i % 2 == 0 ? old : pale);
                    last = next;
                }
                // The front half has mostly rotted away.
                if (i % 3 != 1) kit.Tube(Wreck + new Vector3(along, -0.1f, -2.1f), Wreck + new Vector3(along + 0.1f, dice.Range(0.6f, 1.5f), -2.35f), 0.16f, 0.1f, 8, old, pale);
                if (i % 3 != 1) stage.Solids.Add(Solid.Round(Wreck.x + along, Wreck.z - 2.2f, 0.18f, 99f));
            }
            // A few planks still hang on, and the mast has come down across the bow.
            for (int k = 0; k < 3; k++)
                kit.Tube(Wreck + new Vector3(-5.3f + k * 1.2f, 1f + k * 0.75f, 3.55f + k * 0.2f), Wreck + new Vector3(1.2f + k * 1.5f, 1.05f + k * 0.8f, 3.6f + k * 0.2f), 0.13f, 0.12f, 6, pale, old);
            kit.Tube(Wreck + new Vector3(6.6f, 0.1f, 3.2f), Wreck + new Vector3(7.6f, 5.6f, 4.4f), 0.2f, 0.12f, 9, old, pale);
            kit.Tube(Wreck + new Vector3(6.3f, 4f, 4.3f), Wreck + new Vector3(8.6f, 4.5f, 3.8f), 0.09f, 0.07f, 7, pale, pale);
            stage.Solids.Add(Solid.Round(Wreck.x + 6.6f, Wreck.z + 3.2f, 0.25f, 99f));
            stage.Solids.Add(Solid.Box(Wreck.x - 6.2f, Wreck.x + 6.4f, Wreck.z + 1.7f, Wreck.z + 4.3f, 99f));
        }

        /// <summary>Palms, grass, stones, logs and starfish for one stretch, all clear of the hotspots.</summary>
        void Dress(MeshKit rocks, MeshKit wood, MeshKit trunks, MeshKit leaves, MeshKit bits, Stage stage, float from, float to, int seed)
        {
            Color[] stone = { Look.Hex(0x9A9286), Look.Hex(0xA8977F), Look.Hex(0x77736E) };
            int count = Mathf.RoundToInt((to - from) / 7f);
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(from, to, (i + dice.Range(0.25f, 0.75f)) / count);
                float z = Shoreline(x) - dice.Range(2.6f, 3.4f);
                if (x > SandEnd - 8f || x < FarShore + 8f || Busy(x, z, 3.6f)) continue;
                Palm(trunks, leaves, new Vector3(x, 0f, z), i + seed * 3);
                stage.Solids.Add(Solid.Round(x, z, 0.3f, 99f));
                Grass(leaves, x, z, 46);
            }
            // Boulders to walk around, some in the open and some along the back.
            for (int i = 0; i < count; i++)
            {
                float x = dice.Range(from + 2f, to - 2f), r = dice.Range(0.5f, 1.05f);
                float z = i % 2 == 0 ? dice.Range(Front + 1f, Front + 2.6f) : Shoreline(x) - dice.Range(0.2f, 1.4f);
                if (Busy(x, z, 4.4f) || x > SandEnd - 5f) continue;
                rocks.Rock(new Vector3(x, r * 0.25f, z), new Vector3(r * 1.3f, r, r * 1.05f), dice.Pick(stone), dice, 14);
                rocks.Rock(new Vector3(x + r * 1.3f, r * 0.05f, z - r * 0.35f), new Vector3(r * 0.6f, r * 0.45f, r * 0.55f), dice.Pick(stone), dice, 12);
                stage.Solids.Add(Solid.Round(x, z, r * 1.12f, 99f));
            }
            for (int i = 0; i < count * 7; i++)
            {
                float x = dice.Range(from, to), z = dice.Range(Front + 0.2f, Shoreline(x) + 2f), r = dice.Range(0.04f, z > Shoreline(x) ? 0.35f : 0.1f);
                rocks.Rock(new Vector3(x, Drawn(x, z) + r * 0.15f, z), new Vector3(r * 1.4f, r * 0.8f, r * 1.1f), dice.Pick(stone), dice, 10);
            }
            // Logs washed up along the grass.
            for (int i = 0; i < count; i++)
            {
                float x = dice.Range(from + 1f, to - 2f), z = Shoreline(x) - 1.7f, turn = dice.Range(-0.4f, 0.4f);
                if (Busy(x, z, 4f)) continue;
                Color c = dice.Chance(0.5f) ? Look.Hex(0xB9A48A) : Look.Hex(0xA08C74);
                wood.Tube(new Vector3(x - 1.1f, 0.1f, z - turn), new Vector3(x + 1.2f, 0.22f, z + turn), 0.17f, 0.11f, 9, c, Look.Tone(c, 1.1f));
            }
            Color[] star = { Look.Hex(0xE8743B), Look.Hex(0xD9506B), Look.Hex(0xF0B04A) };
            for (int i = 0; i < count; i++)
            {
                Vector3 at = new Vector3(dice.Range(from, to), 0.035f, dice.Range(Front + 1f, 6f));
                if (Height(at.x, at.z) < -0.02f) continue;
                Color c = dice.Pick(star);
                float spin = dice.Range(0f, 6f);
                for (int k = 0; k < 5; k++)
                {
                    float a = spin + k * Mathf.PI * 0.4f;
                    bits.Tube(at, at + new Vector3(Mathf.Cos(a) * 0.24f, -0.01f, Mathf.Sin(a) * 0.24f), 0.07f, 0.025f, 6, c, Look.Tone(c, 1.15f));
                }
            }
        }

        /// <summary>A ring of beach grass around the foot of something.</summary>
        void Grass(MeshKit leaves, float x, float z, int blades)
        {
            for (int k = 0; k < blades; k++)
            {
                float a = dice.Range(0f, Mathf.PI * 2f), r = dice.Range(0.15f, 0.75f), high = dice.Range(0.25f, 0.7f);
                Vector3 foot = new Vector3(x + Mathf.Cos(a) * r, 0f, z + Mathf.Sin(a) * r * 0.7f);
                foot.y = Drawn(foot.x, foot.z) - 0.03f;
                leaves.Blade(foot, new Vector3(0.035f, 0f, 0.01f), foot + new Vector3(dice.Range(-0.25f, 0.25f), high, dice.Range(-0.1f, 0.1f)), Look.Hex(0x6E8A3C), Look.Hex(0xC2CF74), high);
            }
        }

        /// <summary>Whether a place is too close to something the player needs to get at.</summary>
        static bool Busy(float x, float z, float room)
        {
            foreach (Vector3 p in new[] { TopLedge, new Vector3(52.5f, 0f, 3f), Boat, Wreck, new Vector3(Wreck.x - 5f, 0f, Wreck.z), new Vector3(Wreck.x + 5f, 0f, Wreck.z), Boulder })
                if (new Vector2(p.x - x, p.z - z).magnitude < room) return true;
            return false;
        }

        /// <summary>A wooden dock out over the water, with the way out at the far end.</summary>
        void BuildDock(Stage stage)
        {
            const float from = SandEnd - 2.5f, near = DockZ - DockHalf, far = DockZ + DockHalf;
            for (float left = from; left < DockEnd; left += 13f)
            {
                float right = Mathf.Min(left + 13f, DockEnd);
                var kit = new MeshKit { Surface = Surface.Wood };
                Color[] plank = { Look.Hex(0xB58D61), Look.Hex(0xA67E54), Look.Hex(0xC29B6E), Look.Hex(0x9C7750) };
                for (float x = left; x < right - 0.05f; x += 0.42f)
                    kit.Box(new Vector3(x + 0.19f, DockTop - 0.05f, DockZ + dice.Range(-0.05f, 0.05f)), new Vector3(0.38f, 0.1f, DockHalf * 2f + 0.3f), dice.Pick(plank));
                kit.Box(new Vector3((left + right) / 2f, DockTop - 0.2f, near + 0.2f), new Vector3(right - left, 0.2f, 0.16f), Look.Hex(0x7D5C3C));
                kit.Box(new Vector3((left + right) / 2f, DockTop - 0.2f, far - 0.2f), new Vector3(right - left, 0.2f, 0.16f), Look.Hex(0x7D5C3C));
                // Posts down to the seabed, joined by a sagging rope.
                for (float x = left + 0.4f; x < right; x += 3.25f)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float z = s < 0 ? near : far, high = s < 0 ? 0.75f : 1.15f;
                        kit.Tube(new Vector3(x, -2.3f, z), new Vector3(x, DockTop + high, z), 0.15f, 0.13f, 9, Look.Hex(0x6B4F36), Look.Hex(0x9A7650));
                        if (x + 3.25f > DockEnd) continue;
                        for (int k = 0; k < 5; k++)
                        {
                            float a = k / 5f, b = (k + 1) / 5f;
                            kit.Tube(new Vector3(x + a * 3.25f, DockTop + high - 0.12f - 0.3f * Mathf.Sin(a * Mathf.PI), z), new Vector3(x + b * 3.25f, DockTop + high - 0.12f - 0.3f * Mathf.Sin(b * Mathf.PI), z), 0.04f, 0.04f, 6, Look.Hex(0xE6D3A8), Look.Hex(0xE6D3A8));
                        }
                    }
                }
                kit.Spawn("Dock", root, solid, ink);
            }
            stage.Solids.Add(Solid.Box(from, DockEnd + 2f, near, far, DockTop));
            // The ropes hold everyone on the dock, and rocks close off the water on both sides of it.
            stage.Solids.Add(Solid.Box(from, DockEnd + 2f, near - 0.2f, near + 0.1f, 99f));
            stage.Solids.Add(Solid.Box(from, DockEnd + 2f, far - 0.1f, far + 0.2f, 99f));
            var rocks = new MeshKit { Surface = Surface.Rock };
            Color[] stone = { Look.Hex(0x9A9286), Look.Hex(0xA8977F), Look.Hex(0x77736E) };
            for (float z = Front + 0.4f; z < Shoreline(SandEnd) + 2f; z += 1.05f)
            {
                if (z > near - 0.7f && z < far + 0.7f) continue;
                rocks.Rock(new Vector3(SandEnd + 0.3f * Mathf.Sin(z * 2f), 0.1f, z), new Vector3(1.05f, 0.75f + 0.3f * Mathf.Sin(z * 1.7f), 0.8f), dice.Pick(stone), dice, 14);
            }
            rocks.Spawn("Dock rocks", root, solid, ink);
            stage.Solids.Add(Solid.Box(SandEnd - 0.8f, DockEnd + 2f, Front - 1f, near, 99f));
            stage.Solids.Add(Solid.Box(SandEnd - 0.8f, DockEnd + 2f, far, 20f, 99f));
        }

        /// <summary>Hazy shapes out at sea, including the shell arch that the third puck leads to.</summary>
        void BuildDistance()
        {
            const float ArchX = DockEnd - 12f;
            Color haze = Look.Hex(0xA9D3E2);
            var far = new MeshKit { Surface = Surface.Rock };
            Vector3[] stacks = { new Vector3(-14f, -1f, 40f), new Vector3(-9f, -1f, 46f), new Vector3(44f, -1f, 44f), new Vector3(51f, -1f, 50f), new Vector3(5f, -1f, 62f), new Vector3(78f, -1f, 56f), new Vector3(86f, -1f, 48f), new Vector3(121f, -1f, 60f), new Vector3(128f, -1f, 46f), new Vector3(152f, -1f, 54f), new Vector3(206f, -1f, 46f), new Vector3(214f, -1f, 55f) };
            foreach (Vector3 s in stacks)
                far.Rock(s, new Vector3(dice.Range(2.4f, 4f), dice.Range(3f, 6f), 2.5f), Color.Lerp(Look.Hex(0x8C958F), haze, 0.55f), dice, 16);
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= 26; i++)
            {
                float t = i / 26f, a = Mathf.PI * t;
                Vector3 next = new Vector3(ArchX - Mathf.Cos(a) * 5.6f, -1.6f + Mathf.Sin(a) * 9.4f, 40f);
                if (i > 0) far.Tube(last, next, 1.15f + 0.5f * Mathf.Abs(t - 0.5f), 1.15f + 0.5f * Mathf.Abs(t - 0.5f), 10, Color.Lerp(Look.Hex(0xF3DFC6), haze, 0.3f), Color.Lerp(Look.Hex(0xEBCDB2), haze, 0.3f));
                last = next;
            }
            for (int i = 0; i < 170; i++)
            {
                float a = Mathf.PI * dice.Range(0.02f, 0.98f), b = dice.Range(0f, Mathf.PI * 2f);
                Vector3 outward = new Vector3(-Mathf.Cos(a), Mathf.Sin(a), 0f) * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                Vector3 at = new Vector3(ArchX - Mathf.Cos(a) * 5.6f, -1.6f + Mathf.Sin(a) * 9.4f, 40f) + outward * 1.2f;
                far.Ball(at, dice.Range(0.25f, 0.5f), Color.Lerp(dice.Chance(0.5f) ? Look.Hex(0xFBF1DD) : Look.Hex(0xE3B7A4), haze, 0.25f), 7);
            }
            far.Spawn("Far away", root, Light.Solid(), Light.Ink(0.6f));

            var puffs = new MeshKit { Glow = 0.55f };
            for (int i = 0; i < 19; i++)
            {
                Vector3 at = new Vector3(-50f + i * 17f + dice.Range(-4f, 4f), dice.Range(15f, 27f), dice.Range(76f, 84f));
                for (int k = 0; k < 7; k++)
                    puffs.Ball(at + new Vector3((k - 3) * 2.1f, dice.Range(-0.4f, 1.3f), dice.Range(-1f, 1f)), new Vector3(2.6f, 1.7f - Mathf.Abs(k - 3) * 0.28f, 1.4f), 14, 8, (u, v) => Color.Lerp(Look.Hex(0xDDEBF2), Color.white, v * 1.4f));
            }
            clouds = puffs.Spawn("Clouds", root, Light.Solid());
        }
    }
}
