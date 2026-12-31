using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>What the two levels at home are made of: spring on the prairie, with weather coming.</summary>
    public static class Prairie
    {
        public static readonly Color Low = Look.Hex(0x3E7A2B), High = Look.Hex(0xA9DC5C), Wood = Look.Hex(0x9A8468), Straw = Look.Hex(0xE0C46A);

        public static void Light(Look light)
        {
            light.SunDirection = new Vector3(0.58f, -0.6f, 0.42f);
            light.Sun = new Color(0.7f, 0.64f, 0.46f);
            light.Above = new Color(0.56f, 0.62f, 0.66f);
            light.Below = new Color(0.36f, 0.4f, 0.32f);
        }

        /// <summary>The swell of the land beyond the stage: long low hills, one behind the other.</summary>
        public static float Hills(float x, float z)
        {
            if (z < 7f) return 0f;
            float far = Mathf.Clamp01((z - 7f) / 26f);
            return far * (1.4f + 2.6f * Sculpt.Fbm(new Vector3(x * 0.035f, 2f, z * 0.05f), 3) + 1.6f * Mathf.Clamp01((z - 30f) / 30f));
        }

        public static Color Paint(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.35f, 7f, z * 0.45f), 3), broad = Sculpt.Fbm(new Vector3(x * 0.06f, 3f, z * 0.09f), 2);
            Color grass = Color.Lerp(Look.Hex(0x4F8A32), Look.Hex(0x8FBF4A), Mathf.Clamp01(0.5f + grain));
            // Fields that were ploughed last autumn, off in the distance.
            if (z > 16f)
            {
                float field = Mathf.Sin(Mathf.FloorToInt(x / 17f) * 3.1f + Mathf.FloorToInt(z / 13f) * 5.3f);
                if (field > 0.45f) grass = Color.Lerp(grass, Look.Tone(Look.Hex(0xB59A5C), 0.94f + 0.08f * Mathf.Sin(x * 2.4f)), 0.75f);
                else if (field < -0.5f) grass = Color.Lerp(grass, Look.Hex(0xC9CF62), 0.6f);
            }
            else grass = Color.Lerp(grass, Look.Hex(0xC2C06A), Mathf.Clamp01(broad * 1.6f));
            return Color.Lerp(grass, Look.Hex(0x7A5A3C), Mathf.Clamp01(-y * 2.2f));
        }

        static readonly Color[] petals = { Look.Hex(0xFFFFFF), Look.Hex(0xFFE14D), Look.Hex(0xF49AC0), Look.Hex(0xB59BF0), Look.Hex(0xFF7A54) };

        /// <summary>Long grass behind, short grass in front, and spring flowers.</summary>
        public static void Meadow(Scenery land, System.Func<float, float, float> ground, float left, float right)
        {
            float wide = right - left;
            Props.Grass(land, ground, left, right, 5.4f, 9.5f, (int)(wide * 2.6f), 7, 1f, Low, High);
            Props.Grass(land, ground, left, right, 2.2f, 5.4f, (int)(wide * 0.9f), 6, 0.55f, Low, High);
            Props.Grass(land, ground, left, right, -5.6f, 2.2f, (int)(wide * 1.3f), 5, 0.26f, Low, Look.Hex(0xBCE070));
            for (int i = 0; i < wide * 1.1f; i++)
            {
                float x = land.Dice.Range(left, right), z = land.Dice.Range(-5.4f, 6.4f);
                if (!land.Free(x, z)) continue;
                MeshKit kit = land.Near(x);
                float tall = land.Dice.Range(0.16f, 0.4f), y = ground(x, z);
                kit.Tube(new Vector3(x, y, z), new Vector3(x, y + tall, z), 0.012f, Look.Hex(0x4C8A34), 3);
                kit.Place(new Vector3(x, y + tall, z), Quaternion.Euler(-28f, i * 40f, 0f), 0.8f);
                Finds.Star(kit, i % 3 == 0 ? 6 : 5, land.Dice.Pick(petals), Look.Hex(0xFFD23C), 0f, 0.17f);
                kit.Place(Vector3.zero);
            }
        }

        /// <summary>Farms, woods, a road with wires along it, and a lone tree or two.</summary>
        public static void Distance(Scenery land, float left, float right, float skip)
        {
            Dice dice = land.Dice;
            int n = 0;
            for (float x = left; x < right; x += dice.Range(13f, 22f), n++)
            {
                float z = dice.Range(26f, 52f), y = Hills(x, z) - 0.3f;
                if (Mathf.Abs(x - skip) < 12f) z += 16f;
                Props.Woods(land.Far(x), new Vector3(x, y + 0.4f, z), dice.Range(3f, 7f), 2.4f, dice.Range(1.5f, 2.4f), 14, dice, Look.Hex(0x5E9438), Look.Hex(0x86B44A), Look.Hex(0x47803A));
                if (n % 4 != 1) continue;
                float fx = x + 9f, fz = z - 5f;
                Props.Barn(land.Far(fx), new Vector3(fx, Hills(fx, fz) - 0.2f, fz), 6.4f, 7f, 3f, 5.4f);
                Props.Silo(land.Far(fx), new Vector3(fx + 5f, Hills(fx + 5f, fz) - 0.2f, fz + 1f), 1.2f, 6.6f);
            }
            Vector3 last = Vector3.zero;
            for (float x = left; x < right; x += 14f)
            {
                Vector3 at = new Vector3(x, Hills(x, 19f) - 0.1f, 19f);
                Props.Pole(land.Near(x), at, 6f, dice.Range(-0.2f, 0.2f));
                Vector3 top = at + Vector3.up * 5.7f;
                if (x > left + 1f) Props.Wires(land.Near(x), last, top);
                last = top;
            }
        }

        /// <summary>A bale of hay to climb on, flat side to the camera.</summary>
        public static void Bale(Scenery land, Stage stage, Vector3 at, float radius, float top)
        {
            MeshKit kit = land.Near(at.x);
            kit.Surface = Surface.Wood;
            Color light = Straw, dark = Look.Hex(0xB08C3E);
            // Square bales, stacked to the height that is wanted.
            float tall = 0.58f;
            int rows = Mathf.Max(1, Mathf.RoundToInt((top - at.y) / tall));
            for (int r = 0; r < rows; r++)
            {
                float h = (top - at.y) / rows, y = at.y + h * (r + 0.5f);
                for (int s = 0; s < 2; s++)
                {
                    kit.Place(new Vector3(at.x + (s - 0.5f) * radius, y, at.z), Quaternion.Euler(0f, land.Dice.Range(-3f, 3f), 0f));
                    kit.Box(Vector3.zero, new Vector3(radius * 0.98f, h * 0.97f, radius * 1.8f), Look.Tone(light, land.Dice.Range(0.88f, 1.05f)));
                    for (int b = -1; b <= 1; b += 2) kit.Box(new Vector3(b * radius * 0.24f, 0f, 0f), new Vector3(0.05f, h * 0.99f, radius * 1.83f), dark);
                }
            }
            kit.Place(Vector3.zero);
            kit.Surface = Surface.Plain;
            stage.Solids.Add(Solid.Box(at.x - radius, at.x + radius, at.z - radius * 0.9f, at.z + radius * 0.9f, top));
            land.KeepClear(at.x, at.z, radius + 0.5f);
            land.Shade(new Vector3(at.x, at.y, at.z), radius * 1.6f);
        }
    }

    /// <summary>
    /// The Open Field. The duck is on its own. Gusts carry it over the creeks and comb the tall grass flat, until the
    /// wind turns round and only something the size of a moose can stand up to it.
    /// </summary>
    public class GaleGrasslands1 : MiniLevel
    {
        protected override int World { get { return 5; } }
        protected override int Level { get { return 1; } }
        protected override string Title { get { return "THE OPEN FIELD"; } }

        const float Every = 7f, Meeting = 63.5f, HeadLeft = 67f, HeadRight = 100f;
        static readonly Vector2[] Creeks = { new Vector2(24f, 32.6f), new Vector2(44f, 52.8f) };
        static readonly Vector3 WagonFrom = new Vector3(102.6f, 0f, 1.4f), WagonTo = new Vector3(107.1f, 0f, 1.4f);

        class Tussock
        {
            public Transform Model;
            public Hotspot Spot;
            public Vector3 At;
            public float Flat;
            public bool Open;
        }

        readonly Tussock[] tussocks = new Tussock[2];
        WindLines tail, head;
        Mover wagon;
        Transform kite;
        Birds larks;
        float gust, push;
        int gusts;
        bool blowing;

        protected override void Setup()
        {
            Prairie.Light(Light);
            SkyName = "SkyGrasslands";
            SkyHorizon = 0.12f;
            Haze = Look.Hex(0xDCE4E2);
            HazeRange = new Vector2(34f, 130f);
            Earth = Look.Hex(0x7A5A3C);
            Soil = Surface.Soil;
            Dust = Look.Hex(0xCFE0A0);
            Stage.Left = -4f;
            Stage.Right = 131f;
            Stage.Front = -6f;
            Stage.Back = 6.4f;
            Stage.Height = Ground;
            Stage.Sea = -1.5f;
            Together = false;
            VistaAim = new Vector3(76f, 4f, 10f);
            VistaAway = new Vector3(-16f, 8f, -42f);
        }

        static float Ground(float x, float z)
        {
            float h = Prairie.Hills(x, z);
            foreach (Vector2 c in Creeks)
            {
                // They wander a little on their way to the horizon.
                float bend = z > 7f ? Mathf.Sin((z - 7f) * 0.16f) * 3f : 0f, from = Mathf.Abs(x - bend - (c.x + c.y) / 2f) - (c.y - c.x) / 2f;
                h = Mathf.Lerp(h, -2.6f, Mathf.Clamp01(-from / 0.8f));
            }
            return h;
        }

        static float Drawn(float x, float z) { return Ground(x, z) + 0.05f * Sculpt.Fbm(new Vector3(x * 0.4f, 0f, z * 0.6f), 2); }

        protected override void Build()
        {
            Keepsake clocks = Finds.Clocks(), keys = Finds.Keys(), tails = Finds.KiteTails();
            Patch(clocks, new Vector3(8f, 0f, -2.2f));
            Hotspot one = Patch(keys, new Vector3(17.6f, 0f, 1.8f), Needs.Anyone, 0.01f);
            Patch(tails, new Vector3(39.2f, 2.2f, 3.4f), Needs.Duck);
            Hotspot two = Patch(clocks, new Vector3(57.4f, 0f, -2f), Needs.Anyone, 0.01f);
            Patch(keys, new Vector3(74.4f, 0f, -2.6f), Needs.Moose);
            Hotspot under = Patch(tails, new Vector3(86f, 0f, 2.6f), Needs.Anyone, 1.6f);
            Patch(clocks, new Vector3(113.4f, 3.4f, 0.4f), Needs.Duck);
            Patch(tails, new Vector3(105.6f, 0f, -3f));
            Patch(keys, new Vector3(121f, 0f, -2.4f), Needs.Moose);
            Cover(under, Heavy.Make("Hay bale", Props.HayBale(0.95f, 1.6f), 1.1f, true, Stage, Root, Light, new Vector3(86f, 0f, 2.6f)));
            Leave(new Vector3(127f, 0f, -0.4f));
            tussocks[0] = Tall(one);
            tussocks[1] = Tall(two);

            foreach (Vector2 c in Creeks) for (float z = -5f; z < 9f; z += 2f) Land.KeepClear((c.x + c.y) / 2f, z, (c.y - c.x) / 2f + 0.3f);
            Prairie.Bale(Land, Stage, new Vector3(36.6f, 0f, 3.6f), 1.05f, 1.1f);
            Prairie.Bale(Land, Stage, new Vector3(39.2f, 0f, 3.4f), 1.4f, 2.2f);
            Farmyard();
            Land.Ground(Drawn, Prairie.Paint, Surface.Soil, -46f, 170f, -6f, 74f, new[] { Look.Hex(0x5C8A34), Look.Hex(0x7A5638), Look.Hex(0x96704A), Look.Hex(0x5E432C) }, null, -4f, 0.6f);
            Material water = Light.Sea();
            water.SetVector("_Shallow", new Vector4(0.5f, 0.74f, 0.72f, 1f));
            water.SetVector("_Middle", new Vector4(0.28f, 0.55f, 0.62f, 1f));
            water.SetVector("_Deep", new Vector4(0.2f, 0.42f, 0.52f, 1f));
            foreach (Vector2 c in Creeks) Props.SeaSheet(Root, water, Ground, c.x - 3f, c.y + 4f, -5.9f, 40f, 0.45f).localPosition = new Vector3(0f, Stage.Sea, 0f);

            foreach (float[] m in new[] { new[] { -7f, 23.6f }, new[] { 33f, 43.6f }, new[] { 53.2f, 134f } }) Prairie.Meadow(Land, Drawn, m[0], m[1]);
            foreach (float[] f in new[] { new[] { -6f, 22f }, new[] { 54f, 100f }, new[] { 118f, 134f } }) Props.Fence(Land, Drawn, f[0], f[1], 7.4f, Prairie.Wood);
            foreach (float x in new[] { 5f, 34f, 62f, 79f, 94f, 130f }) Props.Tree(Land.Near(x), Land.Leaves(x), new Vector3(x, 0f, 9.4f + x % 3f), 6f + x % 2f, x % 4f < 2f ? Look.Hex(0x7DB548) : Look.Hex(0xE9A7C0), false, Land.Dice, 90);
            foreach (Vector2 c in Creeks) for (int i = 0; i < 12; i++) Props.Seaweed(Land.Leaves(c.x), new Vector3(i % 2 == 0 ? c.x + 0.7f : c.y - 0.6f, -1.7f, -5f + i * 1.1f), 1.5f, 5, Land.Dice, Look.Hex(0x4A7A30), Look.Hex(0xB9CC5E));
            Prairie.Distance(Land, -30f, 160f, 112f);
            Kite();
            tail = new WindLines(Root, Light, 2f, 62f, -4f, 7f, new Color(1f, 1f, 1f, 0.8f), 14);
            head = new WindLines(Root, Light, HeadLeft - 2f, HeadRight + 2f, -4f, 7f, new Color(1f, 1f, 1f, 0.9f), 13);
            larks = new Birds(Root, Light, 6, new Vector3(60f, 13f, 34f), new Vector3(70f, 3f, 10f), 1.2f, Look.Hex(0x3E4650));
            Duck.Splashed += at =>
            {
                if (at.y > -1f) return;
                Spray.Burst(at + Vector3.up * 0.3f, 10, 2f, 3.4f, 0.12f);
                fell = true;
            };
        }

        bool fell;

        Tussock Tall(Hotspot spot)
        {
            // Its own mesh, so that a gust can lay it flat.
            var kit = new MeshKit();
            for (int i = 0; i < 420; i++)
            {
                float a = Land.Dice.Range(0f, 6.28f), r = Mathf.Sqrt(Land.Dice.Range(0f, 1f)) * 2.1f, tall = Land.Dice.Range(1.2f, 1.9f);
                Vector3 foot = new Vector3(Mathf.Cos(a) * r, -0.03f, Mathf.Sin(a) * r * 0.8f);
                kit.Blade(foot, new Vector3(0.06f, 0f, 0.01f), foot + new Vector3(Land.Dice.Range(-0.35f, 0.35f), tall, Land.Dice.Range(-0.2f, 0.2f)), Prairie.Low, Look.Tone(Look.Hex(0xD8DC7A), Land.Dice.Range(0.85f, 1.1f)), tall);
            }
            Vector3 at = spot.Position;
            Transform model = kit.Spawn("Tall grass", Root, Light.Plants(new Vector3(0.16f, 0f, 0.04f), 2.2f));
            model.localPosition = at;
            Land.Shade(at, 2.6f, 0.25f);
            return new Tussock { Model = model, Spot = spot, At = at };
        }

        void Farmyard()
        {
            Props.Barn(Land.Near(113f), new Vector3(113.4f, 0f, 4.4f), 9f, 4.6f, 3.6f, 6.8f);
            Props.Silo(Land.Near(120f), new Vector3(120.4f, 0f, 6.6f), 1.5f, 8f);
            Stage.Solids.Add(Solid.Box(108.9f, 117.9f, 2.1f, 9f, 99f));
            Stage.Solids.Add(Solid.Round(120.4f, 6.6f, 1.6f, 99f));
            MeshKit kit = Land.Near(113.4f);
            kit.Surface = Surface.WoodSideways;
            // The loft landing, on posts that a moose can walk between.
            kit.Box(new Vector3(113.4f, 3.3f, 0.6f), new Vector3(4.4f, 0.2f, 3f), Prairie.Wood);
            kit.Surface = Surface.Wood;
            foreach (float x in new[] { 111.4f, 115.4f }) kit.Box(new Vector3(x, 1.6f, -0.7f), new Vector3(0.2f, 3.2f, 0.2f), Look.Tone(Prairie.Wood, 0.8f));
            var loft = Solid.Box(111.2f, 115.6f, -0.9f, 2.1f, 3.4f);
            loft.Bottom = 3.2f;
            Stage.Solids.Add(loft);
            // A water tank to hop on between the wagon and the loft.
            kit.Surface = Surface.Boards;
            kit.Tube(new Vector3(109.7f, 0f, 0.9f), new Vector3(109.7f, 2.25f, 0.9f), 0.95f, 0.9f, 14, Look.Hex(0x7E97A6), Look.Hex(0x9FB6C2));
            kit.Surface = Surface.Plain;
            for (int i = 0; i < 3; i++) kit.Tube(new Vector3(109.7f, 0.3f + i * 0.8f, 0.9f), new Vector3(109.7f, 0.4f + i * 0.8f, 0.9f), 0.99f, Look.Hex(0x5B6A72), 14);
            Stage.Solids.Add(Solid.Round(109.7f, 0.9f, 0.95f, 2.25f));
            Land.KeepClear(109.7f, 0.9f, 1.5f);
            Land.KeepClear(113.4f, 1f, 4.4f);
            for (float x = 101f; x < 111f; x += 2f) Land.KeepClear(x, 1.4f, 1.6f);
            Land.Shade(new Vector3(113.4f, 0f, 1.8f), 5f);

            // The hay wagon, with its brake on.
            var cart = new MeshKit { Surface = Surface.WoodSideways };
            cart.Box(new Vector3(0f, 0.72f, 0f), new Vector3(2.7f, 0.16f, 1.7f), Look.Hex(0xB5432F));
            cart.Surface = Surface.Wood;
            for (int i = 0; i < 3; i++) cart.Box(new Vector3(-0.86f + i * 0.86f, 0.95f, 0f), new Vector3(0.82f, 0.32f, 1.5f), Look.Tone(Prairie.Straw, 0.93f + 0.06f * (i % 2)));
            cart.Surface = Surface.Plain;
            foreach (float x in new[] { -0.95f, 0.95f })
                foreach (float z in new[] { -0.92f, 0.92f })
                {
                    for (int s = 0; s < 4; s++)
                    {
                        float a = s * Mathf.PI / 4f;
                        Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.42f, m = new Vector3(x, 0.45f, z);
                        cart.Tube(m - d, m + d, 0.035f, Look.Hex(0xE9DDC2), 4);
                    }
                    for (int s = 0; s < 14; s++)
                    {
                        float a0 = s * Mathf.PI / 7f, a1 = (s + 1) * Mathf.PI / 7f;
                        cart.Tube(new Vector3(x + Mathf.Cos(a0) * 0.42f, 0.45f + Mathf.Sin(a0) * 0.42f, z), new Vector3(x + Mathf.Cos(a1) * 0.42f, 0.45f + Mathf.Sin(a1) * 0.42f, z), 0.05f, Look.Hex(0x4C3A2C), 5);
                    }
                }
            wagon = new Mover(cart.Spawn("Hay wagon", Root, Land.Solid, Light.Ink()), Solid.Box(-1.3f, 1.3f, -0.85f, 0.85f, 1.1f), WagonFrom, WagonTo, 1.1f, 0f, Stage) { Speed = 0.7f };
        }

        void Kite()
        {
            var kit = new MeshKit { Glow = 0.25f };
            Color red = Look.Hex(0xE84C3D), gold = Look.Hex(0xF6C945);
            Vector3 up = new Vector3(0f, 1.2f, 0f), down = new Vector3(0f, -1.7f, 0f), l = new Vector3(-1f, 0.2f, 0f), r = new Vector3(1f, 0.2f, 0f), m = new Vector3(0f, 0.2f, -0.15f);
            foreach (Vector3 face in new[] { Vector3.back, Vector3.forward })
            {
                kit.Triangle(up, l, m, face, red);
                kit.Triangle(up, m, r, face, gold);
                kit.Triangle(down, m, l, face, gold);
                kit.Triangle(down, r, m, face, red);
            }
            Vector3 last = down;
            for (int i = 1; i <= 12; i++)
            {
                Vector3 p = down + new Vector3(i * 0.36f, -0.28f * i + 0.18f * Mathf.Sin(i * 1.1f), 0f);
                kit.Tube(last, p, 0.025f, Look.Hex(0xF4F0E4), 4);
                if (i % 3 == 0) foreach (int s in new[] { -1, 1 }) kit.Ball(p + new Vector3(s * 0.14f, s * 0.05f, 0f), new Vector3(0.15f, 0.09f, 0.04f), 6, 4, (u, v) => i % 2 == 0 ? red : gold);
                last = p;
            }
            kite = kit.Spawn("Kite", Root, Light.Plants(Vector3.zero, 0f));
        }

        // ---------------------------------------------------------------- Wind

        /// <summary>Strong once a moment, with a rush of streaks beforehand to say that it is coming.</summary>
        static float Gust(float t)
        {
            t %= Every;
            return Mathf.Clamp01((t - 3.6f) / 0.5f) * Mathf.Clamp01((6.6f - t) / 0.4f);
        }

        bool Sheltered(Walker who)
        {
            Vector3 d = Moose.Position - who.Position;
            return Together && d.x > 0.1f && d.x < 4.6f && Mathf.Abs(d.z) < 1.7f;
        }

        protected override Vector3 Wind(Walker who)
        {
            if (who != Duck || InScene) return Vector3.zero;
            float x = Duck.Position.x;
            if (x < HeadLeft - 6f) return Duck.Grounded ? Vector3.zero : new Vector3(4.6f * gust, 0f, 0f);
            float strong = Mathf.Clamp01((x - HeadLeft) / 1.5f) * Mathf.Clamp01((HeadRight - x) / 2f);
            if (strong <= 0f || !Together || Sheltered(Duck)) return Vector3.zero;
            // Even a run gets nowhere.
            return new Vector3((Duck.Grounded ? -7.6f : -9f) * strong, 0f, 0f);
        }

        IEnumerator Company()
        {
            Text.ShowTally(false);
            LookAt = new Vector3(61.4f, 1.7f, -0.4f);
            StandAt = new Vector3(0f, 2.2f, -13f);
            yield return Say(Speaker.Duck, "IT'S TOO STRONG. I CAN'T DO IT BY MYSELF.");
            Join(new Vector3(53.6f, 0f, -1f));
            Moose.WalkTo = new Vector3(60f, 0f, -1f);
            Duck.Face(Moose.Position);
            for (float t = 0f; t < 5f && Moose.WalkTo.HasValue; t += Time.deltaTime) yield return null;
            Moose.WalkTo = null;
            yield return Wait(0.5f);
            yield return Say(Speaker.Moose, "I SHOULD HAVE SAID.");
            yield return Wait(0.9f);
            yield return Say(Speaker.Duck, "I LIKED THE COMPANY TOO.");
            yield return Say(Speaker.Moose, "STAY BEHIND ME. I'M WIDE.");
            LookAt = null;
            StandAt = null;
            Text.ShowTally(true);
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene || wagon.Goal > 0f || new Vector2(at.x - WagonFrom.x, at.z - WagonFrom.z).magnitude > 3f) return;
            wagon.Goal = 1f;
            Shake(0.4f);
            Sand.Burst(WagonFrom + new Vector3(-1f, 0.2f, 0f), 10, 3f, 2f, 0.2f, 5f);
            Remark(Speaker.Moose, "SPECIAL DELIVERY.");
        }

        protected override void Live(float dt, bool playing)
        {
            float t = Clock % Every;
            gust = Gust(Clock);
            if (gust > 0.5f && !blowing) gusts++;
            blowing = gust > 0.5f;
            float x = Active.Position.x;
            // The streaks start a moment before the push does.
            tail.Strength = x < HeadLeft ? Mathf.Clamp01((t - 2.7f) / 0.8f) * Mathf.Clamp01((7f - t) / 0.5f) : 0f;
            tail.Tick(Clock, 1f);
            head.Strength = Mathf.MoveTowards(head.Strength, x > HeadLeft - 8f && x < HeadRight + 8f ? 1f : 0f, dt);
            head.Tick(Clock * 1.4f, -1f);
            foreach (Tussock g in tussocks)
            {
                bool near = Mathf.Abs(Active.Position.x - g.At.x) < 11f;
                if (blowing && near && !g.Open)
                {
                    g.Open = true;
                    g.Spot.Reveal();
                    Fluff.Burst(g.At + Vector3.up * 0.8f, 10, 2f, 2.6f, 0.1f, 2f);
                    if (playing) Remark(Speaker.Duck, "THERE'S SOMETHING UNDER THE GRASS!");
                }
                g.Flat = Mathf.MoveTowards(g.Flat, g.Open ? 1f : near ? tail.Strength * 0.3f : 0f, dt * 2.2f);
                g.Model.localRotation = Quaternion.Euler(0f, 0f, -g.Flat * 12f);
                g.Model.localScale = new Vector3(1f + g.Flat * 0.35f, Mathf.Lerp(1f, 0.16f, g.Flat), 1f + g.Flat * 0.2f);
            }
            wagon.Tick(dt);
            larks.Tick(Clock);
            kite.localPosition = new Vector3(58f + Mathf.Sin(Clock * 0.3f) * 3f, 11.6f + Mathf.Sin(Clock * 0.8f) * 0.8f, 15f);
            kite.localRotation = Quaternion.Euler(0f, 0f, -24f + Mathf.Sin(Clock * 1.3f) * 9f);
            if (Duck.Grounded && Duck.Position.y < -0.8f) fell = true;
            if (fell)
            {
                fell = false;
                float bank = Duck.Position.x < 40f ? Creeks[0].x : Creeks[1].x;
                PutBack(Duck, new Vector3(bank - 1.6f, 0f, Mathf.Clamp(Duck.Position.z, -4f, 4f)));
                if (playing) Remark(Speaker.Duck, "BRR! I'LL WAIT FOR THE WIND.");
            }
            if (!playing) return;
            if (!Together && Duck.Position.x > Meeting) Play(Company());
            else if (Together && Active == Duck && Duck.Position.x > HeadLeft + 0.2f && Duck.Position.x < HeadRight && !Sheltered(Duck))
            {
                push += dt;
                if (push > 1.2f) Remark(Speaker.Duck, "I'M WALKING BACKWARDS!");
            }
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            if (!Together)
            {
                foreach (Vector2 c in Creeks)
                    if (p.x > c.x - 4.5f && p.x < c.y)
                    {
                        Text.Hint(blowing ? "SPACE: HOP AND HOLD TO GLIDE!" : "WAIT AT THE EDGE FOR A GUST OF WIND");
                        return true;
                    }
                foreach (Tussock g in tussocks)
                    if (!g.Open && Mathf.Abs(p.x - g.At.x) < 4.5f)
                    {
                        Text.Hint("WAIT AND SEE WHAT THE WIND DOES");
                        return true;
                    }
                return false;
            }
            foreach (Hotspot h in Spots) if (h.Showing) return false;
            if (Active == Duck && p.x > HeadLeft - 2.5f && p.x < HeadRight)
            {
                Text.Hint(Sheltered(Duck) ? "TAB: THE MOOSE LEADS, THE DUCK STAYS BEHIND" : "TAB: LET THE MOOSE GO FIRST");
                return true;
            }
            if (wagon.Goal <= 0f && p.x > WagonFrom.x - 3f && p.x < 112f && Spots[6].Left > 0)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE HAY WAGON" : "TAB: THE MOOSE CAN GET THE WAGON ROLLING");
                return true;
            }
            return false;
        }

        protected override int Part(Vector3 p) { return p.x < 48f ? 0 : 1; }

        protected override void Follow(Walker other)
        {
            Vector3 p = Active.Position;
            if (other == Duck && p.x > HeadLeft - 3f && p.x < HeadRight + 2f && Duck.Position.y < 1f)
            {
                // Right behind the moose, in the still air.
                Vector3 to = new Vector3(p.x - 1.7f, 0f, p.z - 0.15f), d = to - Duck.Position;
                if (Mathf.Abs(d.x) < 9f)
                {
                    Duck.Haste = Mathf.Lerp(1f, 2.6f, d.magnitude / 3f);
                    if (new Vector2(d.x, d.z).magnitude > 0.25f) Duck.Controls.Direction = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 2f, 1f);
                    return;
                }
            }
            base.Follow(other);
        }

        protected override Vector3 Away(Vector3 p) { return new Vector3(0f, 3f, -17f); }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "I DON'T NEED A MOOSE. I'VE GOT ME.");
            yield return Wait(0.7f);
            yield return Say(Speaker.Duck, "IT'S QUIET.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "I KNOW THAT FENCE. AND THAT TREE. AND THAT OTHER TREE.");
            yield return Say(Speaker.Moose, "THERE'S A STORM COMING.");
            yield return Say(Speaker.Duck, "THEN WE'D BETTER GET EVERYBODY HOME.");
        }
    }
}
