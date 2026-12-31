using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>What both desert levels are made of.</summary>
    public static class Desert
    {
        public static readonly Color Groove = Look.Hex(0xA4532F), Rib = Look.Hex(0xEFA668);

        public static void Light(Look light)
        {
            light.SunDirection = new Vector3(0.5f, -0.6f, 0.42f);
            light.Sun = new Color(0.78f, 0.6f, 0.42f);
            light.Above = new Color(0.6f, 0.55f, 0.58f);
            light.Below = new Color(0.46f, 0.34f, 0.3f);
        }

        public static Color Paint(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.3f, 3f, z * 0.4f), 2), wide = Sculpt.Fbm(new Vector3(x * 0.05f, 8f, z * 0.05f), 2);
            Color c = Color.Lerp(Look.Hex(0xDB9A5E), Look.Hex(0xF0C48A), Mathf.Clamp01(0.5f + grain + wide));
            return Color.Lerp(c, Look.Hex(0xB9693C), Mathf.Clamp01(steep * 0.9f + (z > 20f ? 0.15f : 0f)));
        }

        /// <summary>Mesas marching off to the horizon, with cactus and dry grass closer by.</summary>
        public static void Distance(Scenery land, System.Func<float, float, float> ground, float left, float right, float near)
        {
            Dice dice = land.Dice;
            int seed = 0;
            for (float x = left - 30f; x < right + 50f; x += dice.Range(17f, 27f), seed++)
            {
                float z = dice.Range(55f, 100f), r = dice.Range(8f, 17f), h = dice.Range(13f, 30f);
                Props.Crag(land.Far(x), new Vector3(x, -1f, z), r, h, seed + 20, Groove, Rib, 0.84f, 1000f, 24, 8, 0.82f);
            }
            for (float x = left; x < right + 20f; x += dice.Range(20f, 34f), seed++)
            {
                float z = dice.Range(30f, 40f), r = dice.Range(3f, 6f);
                Props.Crag(land.Far(x), new Vector3(x, -0.5f, z), r, dice.Range(6f, 14f), seed + 40, Groove, Rib, 0.82f, 1000f, 20, 8, 0.7f);
            }
            for (float x = left; x < right; x += dice.Range(6f, 13f))
            {
                float z = dice.Range(near, near + 12f), s = dice.Range(1f, 1.9f);
                DismalDesert.Cactus(land.Near(x), new Vector3(x, ground(x, z), z), s);
                land.Shade(new Vector3(x, ground(x, z), z), 0.9f * s);
            }
            Props.Grass(land, ground, left, right, near - 2.5f, near + 12f, (int)((right - left) * 1.1f), 6, 0.7f, Look.Hex(0x9A7638), Look.Hex(0xE3C267));
            Props.Pebbles(land, ground, left, right, -5.6f, near + 3f, (int)((right - left) * 1.1f), 0.2f, Look.Hex(0xB5703F), Look.Hex(0xD49A66), Look.Hex(0x8C5636));
        }
    }

    /// <summary>
    /// The Railroad. A rockfall blocks the way north. The duck slips into the loading pen to work the catch, the moose
    /// throws the switch, and the next train clears the line for them.
    /// </summary>
    public class DismalDesert1 : MiniLevel
    {
        protected override int World { get { return 2; } }
        protected override int Level { get { return 1; } }
        protected override string Title { get { return "THE RAILROAD"; } }

        const float Main = 10.5f, Siding = 1f, Size = 3f, Every = 26f, Fall = 92f;
        static readonly Vector3 Lever = new Vector3(66.5f, 0f, -0.6f), Pen = new Vector3(59f, 0f, 1.7f);
        static readonly float[] Behind = { 0f, 4.86f, 9.15f, 14.4f };

        Transform[] cars;
        Transform arm, lamp, catchBar, rocks, rubble;
        Material lampSkin;
        Solid rockSolid;
        Plate plate;
        Burst burst;
        Birds vultures;
        float train = -26f, swing, puff;
        bool free, thrown, clear;

        protected override void Setup()
        {
            Desert.Light(Light);
            SkyName = "SkyDesert";
            SkyHorizon = 0.18f;
            Haze = Look.Hex(0xF4D9BC);
            HazeRange = new Vector2(40f, 170f);
            Earth = Look.Hex(0xC98A50);
            Dust = Look.Hex(0xE9BC8A);
            Stage.Left = -4f;
            Stage.Right = 126f;
            Stage.Front = -6f;
            Stage.Back = 6.8f;
            Stage.Height = (x, z) => 0f;
            VistaAim = new Vector3(66f, 4f, 9f);
            VistaAway = new Vector3(-24f, 9f, -42f);
        }

        static float Drawn(float x, float z)
        {
            float h = 0.05f * Sculpt.Fbm(new Vector3(x * 0.4f, 0f, z * 0.5f), 2);
            // Low dunes beyond the main line.
            float back = Mathf.Clamp01((z - 13f) / 10f);
            return h + back * 2.4f * Sculpt.Fbm(new Vector3(x * 0.05f, 2f, z * 0.06f), 3) + back * 0.3f;
        }

        /// <summary>How far back the rails run at a place, for a train that takes the siding or stays on the main line.</summary>
        static float Track(float x, bool siding)
        {
            if (!siding) return Main;
            float s = Mathf.SmoothStep(0f, 1f, (x - 62f) / 17f) * (1f - Mathf.SmoothStep(0f, 1f, (x - 103f) / 22f));
            return Mathf.Lerp(Main, Siding, s);
        }

        protected override void Build()
        {
            Keepsake tickets = Finds.Tickets(), glass = Finds.SignalGlass(), spikes = Finds.Spikes();
            Patch(tickets, new Vector3(8f, 0f, -2.2f));
            Patch(spikes, new Vector3(17.6f, 0f, 2.2f), Needs.Moose);
            Patch(glass, new Vector3(31f, 3.6f, 3.4f), Needs.Duck);
            Patch(tickets, new Vector3(41.2f, 3.2f, 3.4f), Needs.Duck);
            Patch(glass, new Vector3(57.2f, 0f, 3.7f), Needs.Duck);
            Patch(spikes, new Vector3(51.4f, 0f, -2.6f));
            Hotspot under = Patch(glass, new Vector3(74f, 0f, -3f), Needs.Anyone, 1.7f);
            Patch(tickets, new Vector3(102f, 0f, -2.4f));
            Patch(spikes, new Vector3(110f, 0f, -3.2f), Needs.Moose);
            Cover(under, Heavy.Make("Crate", Crate(), 1.15f, false, Stage, Root, Light, new Vector3(74f, 0f, -3f)));
            Leave(new Vector3(119f, 0f, -1.6f));
            Unfinished = "LOCKED. AND THERE'S STILL HALF A MOUNTAIN IN THE WAY.";

            Land.Ground(Drawn, Desert.Paint, Surface.Sand, -50f, 160f, -6f, 130f, new[] { Look.Hex(0xD6935A), Look.Hex(0xB5683C), Look.Hex(0xC98350), Look.Hex(0x8F4E30) }, null, -4f, 0.7f);
            Rails();
            Station();
            LoadingPen();
            Rockfall();
            Desert.Distance(Land, Drawn, -46f, 156f, 14f);

            MeshKit[] shapes = DismalDesert.TrainCars();
            cars = new Transform[shapes.Length];
            for (int i = 0; i < cars.Length; i++)
            {
                cars[i] = shapes[i].Spawn("Train", Root, Land.Solid, Light.Ink());
                cars[i].localScale = Vector3.one * Size;
            }
            vultures = new Birds(Root, Light, 4, new Vector3(88f, 17f, 26f), new Vector3(10f, 1.5f, 7f), 2.2f, Look.Hex(0x2C2530), 0.25f);
        }

        static MeshKit Crate()
        {
            var kit = new MeshKit { Surface = Surface.Boards };
            Color wood = Look.Hex(0xA9743F), rim = Look.Hex(0x7B5230);
            kit.Box(new Vector3(0f, 0.8f, 0f), new Vector3(1.7f, 1.6f, 1.7f), wood);
            kit.Surface = Surface.Wood;
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    kit.Box(new Vector3(a * 0.83f, 0.8f, b * 0.83f), new Vector3(0.16f, 1.68f, 0.16f), rim);
                    kit.Box(new Vector3(0f, 0.8f + a * 0.76f, b * 0.87f), new Vector3(1.7f, 0.16f, 0.08f), rim);
                    kit.Box(new Vector3(b * 0.87f, 0.8f + a * 0.76f, 0f), new Vector3(0.08f, 0.16f, 1.7f), rim);
                }
            return kit;
        }

        void Rails()
        {
            Color wood = Look.Hex(0x6B4630), steel = Look.Hex(0xB9C0C9), shine = Look.Hex(0xE8EDF2), gravel = Look.Hex(0xA98468);
            for (int line = 0; line < 2; line++)
            {
                bool siding = line == 1;
                float from = siding ? 62f : -50f, to = siding ? 125f : 160f;
                for (float x = from; x < to; x += 1.5f)
                {
                    float z = Track(x + 0.75f, siding), next = Track(x + 2.25f, siding), slope = Mathf.Atan2(next - z, 1.5f) * Mathf.Rad2Deg;
                    MeshKit kit = Land.Near(x);
                    // Where the siding crosses the path it lies almost flush, so nobody trips.
                    float lift = siding ? 0.02f : 0.12f;
                    kit.Surface = Surface.Wood;
                    kit.Place(new Vector3(x + 0.75f, lift, z), Quaternion.Euler(0f, -slope, 0f));
                    kit.Box(Vector3.zero, new Vector3(0.34f, 0.12f, 3.1f), wood);
                    kit.Surface = Surface.Plain;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        kit.Box(new Vector3(0.05f, 0.1f, s * 1.15f), new Vector3(1.62f, 0.12f, 0.1f), steel);
                        kit.Box(new Vector3(0.05f, 0.165f, s * 1.15f), new Vector3(1.62f, 0.02f, 0.07f), shine);
                    }
                    kit.At = Matrix4x4.identity;
                    if (siding) continue;
                    kit.Surface = Surface.Soil;
                    kit.Quad(new Vector3(x, -0.05f, Main - 2.3f), new Vector3(x + 1.5f, -0.05f, Main - 2.3f), new Vector3(x + 1.5f, 0.1f, Main - 1.6f), new Vector3(x, 0.1f, Main - 1.6f), Vector3.up + Vector3.back, gravel);
                    kit.Quad(new Vector3(x, 0.1f, Main - 1.6f), new Vector3(x + 1.5f, 0.1f, Main - 1.6f), new Vector3(x + 1.5f, 0.1f, Main + 2f), new Vector3(x, 0.1f, Main + 2f), Vector3.up, gravel);
                }
            }
            for (float x = -40f; x < 160f; x += 16f)
            {
                Props.Pole(Land.Near(x), new Vector3(x, 0f, Main + 4f), 7f, 0f);
                Props.Wires(Land.Near(x), new Vector3(x, 7f, Main + 4f), new Vector3(x + 16f, 7f, Main + 4f));
            }
        }

        void Step(Vector3 at, float half, float top)
        {
            MeshKit kit = Land.Near(at.x);
            kit.Surface = Surface.Boards;
            kit.Box(new Vector3(at.x, top / 2f, at.z), new Vector3(half * 2f, top, half * 2f), Look.Hex(0xB07A46));
            kit.Surface = Surface.Wood;
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Box(new Vector3(at.x, top / 2f + s * (top / 2f - 0.08f), at.z - half), new Vector3(half * 2f + 0.06f, 0.15f, 0.08f), Look.Hex(0x7B5230));
                kit.Box(new Vector3(at.x + s * (half - 0.05f), top / 2f, at.z - half), new Vector3(0.15f, top, 0.09f), Look.Hex(0x7B5230));
            }
            Stage.Solids.Add(Solid.Box(at.x - half, at.x + half, at.z - half, at.z + half, top));
            Land.KeepClear(at.x, at.z, half + 0.6f);
            Land.Shade(at, half * 1.6f);
        }

        /// <summary>A water tower with crates for stairs, and a boxcar left behind long ago.</summary>
        void Station()
        {
            Step(new Vector3(25.8f, 0f, 3f), 0.8f, 1.25f);
            Step(new Vector3(28f, 0f, 3.6f), 0.95f, 2.45f);
            MeshKit kit = Land.Near(31f);
            Color wood = Look.Hex(0x8F5E3A), iron = Look.Hex(0x4B4A52);
            Vector3 tower = new Vector3(31f, 0f, 3.6f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                kit.Tube(tower + new Vector3(Mathf.Cos(a) * 1.35f, 0f, Mathf.Sin(a) * 1.35f), tower + new Vector3(Mathf.Cos(a) * 1.25f, 1.5f, Mathf.Sin(a) * 1.25f), 0.12f, wood, 6);
            }
            kit.Surface = Surface.Boards;
            kit.Tube(tower + Vector3.up * 1.4f, tower + Vector3.up * 3.6f, 1.6f, 1.55f, 18, wood, Look.Tone(wood, 1.3f));
            kit.Surface = Surface.Plain;
            for (int i = 0; i < 3; i++) kit.Tube(tower + Vector3.up * (1.6f + i * 0.85f), tower + Vector3.up * (1.72f + i * 0.85f), 1.63f, iron, 18);
            Stage.Solids.Add(Solid.Round(tower.x, tower.z, 1.6f, 3.6f));
            Land.KeepClear(tower.x, tower.z, 2.2f);
            Land.Shade(tower, 2.4f);

            // The boxcar: a long roof to glide to.
            kit = Land.Near(41.2f);
            Color rust = Look.Hex(0xA8432C), roof = Look.Hex(0x5E4A44);
            kit.Surface = Surface.Boards;
            kit.Box(new Vector3(41.2f, 1.95f, 3.4f), new Vector3(8f, 2.1f, 2.6f), rust);
            kit.Surface = Surface.Wood;
            kit.Box(new Vector3(41.2f, 3.1f, 3.4f), new Vector3(8.4f, 0.2f, 2.9f), roof);
            kit.Surface = Surface.Plain;
            kit.Box(new Vector3(41.2f, 1.85f, 2.07f), new Vector3(2.2f, 1.8f, 0.1f), Look.Tone(rust, 0.72f));
            kit.Box(new Vector3(41.2f, 0.8f, 3.4f), new Vector3(8.2f, 0.22f, 2.4f), iron);
            for (int i = 0; i < 4; i++)
                kit.Tube(new Vector3(38.4f + (i / 2) * 4.6f + (i % 2) * 1.1f, 0.42f, 2.05f), new Vector3(38.4f + (i / 2) * 4.6f + (i % 2) * 1.1f, 0.42f, 2.3f), 0.42f, iron, 14);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Tube(new Vector3(41.2f + s * 2.6f - 0.9f, 1.1f, 2.05f), new Vector3(41.2f + s * 2.6f + 0.9f, 2.8f, 2.05f), 0.05f, Look.Hex(0xE8D8BA), 4);
                kit.Tube(new Vector3(41.2f + s * 2.6f + 0.9f, 1.1f, 2.05f), new Vector3(41.2f + s * 2.6f - 0.9f, 2.8f, 2.05f), 0.05f, Look.Hex(0xE8D8BA), 4);
            }
            Stage.Solids.Add(Solid.Box(37.1f, 45.3f, 2f, 4.8f, 3.2f));
            for (float x = 37.4f; x < 46f; x += 1.6f) Land.KeepClear(x, 3.4f, 1.8f);
            Land.Shade(new Vector3(39.2f, 0f, 2.8f), 2.6f);
            Land.Shade(new Vector3(43.2f, 0f, 2.8f), 2.6f);
        }

        /// <summary>Tall boards all round, with one missing plank. The catch for the switch is inside.</summary>
        void LoadingPen()
        {
            const float left = 54.8f, right = 63.2f, back = 6f;
            MeshKit kit;
            Color[] wood = { Look.Hex(0xB9854E), Look.Hex(0xA06F3E), Look.Hex(0xC99A62) };
            System.Action<Vector3, float> plank = (at, turn) =>
            {
                kit = Land.Near(at.x);
                kit.Surface = Surface.Wood;
                kit.Place(at, Quaternion.Euler(0f, turn, 0f));
                float tall = Land.Dice.Range(1.45f, 1.75f);
                kit.Box(new Vector3(0f, tall / 2f, 0f), new Vector3(0.38f, tall, 0.1f), Land.Dice.Pick(wood));
                kit.At = Matrix4x4.identity;
            };
            for (float x = left; x < right + 0.1f; x += 0.42f) if (Mathf.Abs(x - Pen.x) > 0.37f) plank(new Vector3(x, 0f, Pen.z), 0f);
            for (float z = Pen.z + 0.4f; z < back; z += 0.42f)
            {
                plank(new Vector3(left, 0f, z), 90f);
                plank(new Vector3(right, 0f, z), 90f);
            }
            kit = Land.Near(Pen.x);
            for (int s = -1; s <= 1; s += 2)
                kit.Tube(new Vector3(Pen.x + s * 0.42f, 0f, Pen.z), new Vector3(Pen.x + s * 0.42f, 2.3f, Pen.z), 0.13f, 0.11f, 8, Look.Hex(0xE9D3A8), Look.Hex(0xF6E8C8));
            Stage.Solids.Add(Solid.Box(left - 0.2f, Pen.x - 0.17f, Pen.z - 0.25f, Pen.z + 0.25f, 99f));
            Stage.Solids.Add(Solid.Box(Pen.x + 0.17f, right + 0.2f, Pen.z - 0.25f, Pen.z + 0.25f, 99f));
            Stage.Solids.Add(Solid.Box(left - 0.25f, left + 0.2f, Pen.z, 9f, 99f));
            Stage.Solids.Add(Solid.Box(right - 0.2f, right + 0.25f, Pen.z, 9f, 99f));
            Stage.Slots.Add(new Slot { X = Pen.x, Z = Pen.z });
            Land.KeepClear(Pen.x, 3.6f, 4.4f);
            plate = new Plate(new Vector3(61.2f, 0f, 4f), Root, Light, Look.Hex(0x4FB3E8));
            plate.Pressed += () => Play(Unlock());

            // The big switch, held by a bar until the catch lets go.
            kit = Land.Near(Lever.x);
            Color iron = Look.Hex(0x3E4048);
            kit.Box(Lever + new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 1f), iron);
            kit.Tube(Lever + new Vector3(-1f, 0f, 0.7f), Lever + new Vector3(-1f, 4.2f, 0.7f), 0.09f, iron, 8);
            var a1 = new MeshKit();
            a1.Tube(Vector3.zero, new Vector3(0f, 2.3f, 0f), 0.11f, 0.08f, 8, Look.Hex(0xD0402F), Look.Hex(0xE8604A));
            a1.Ball(new Vector3(0f, 2.4f, 0f), 0.24f, Look.Hex(0xF2C14E), 12);
            arm = a1.Spawn("Switch", Root, Land.Solid, Light.Ink());
            arm.localPosition = Lever + Vector3.up * 0.4f;
            var bar = new MeshKit();
            bar.Box(Vector3.zero, new Vector3(1.7f, 0.18f, 0.18f), Look.Hex(0x4FB3E8));
            catchBar = bar.Spawn("Catch", Root, Land.Solid, Light.Ink());
            catchBar.localPosition = Lever + new Vector3(0f, 1.2f, -0.35f);
            var disc = new MeshKit { Glow = 1f };
            disc.Tube(Vector3.zero, new Vector3(0f, 0f, -0.12f), 0.42f, 0.38f, 16, Color.white, Color.white);
            lampSkin = Light.Glass();
            lamp = disc.Spawn("Signal", Root, lampSkin);
            lamp.localPosition = Lever + new Vector3(-1f, 3.9f, 0.55f);
            Stage.Solids.Add(Solid.Box(Lever.x - 0.9f, Lever.x + 0.9f, Lever.z - 0.5f, Lever.z + 0.6f, 2.4f));
            Land.KeepClear(Lever.x, Lever.z, 2f);
            Land.Shade(Lever, 1.6f);
        }

        void Rockfall()
        {
            var kit = new MeshKit { Surface = Surface.Rock };
            var dice = new Dice(77);
            Color[] stone = { Look.Hex(0xC9733F), Look.Hex(0xDE8F58), Look.Hex(0xA9582F) };
            for (int i = 0; i < 26; i++)
            {
                float z = Mathf.Lerp(-6f, 7.5f, (i % 9) / 8f), up = i / 9, s = dice.Range(1.25f, 1.9f) - up * 0.15f;
                kit.Rock(new Vector3(Fall + dice.Range(-1f, 1f) * (1.3f - up * 0.4f), 0.5f + up * 1.7f, z), new Vector3(s * 1.15f, s, s * 1.05f), dice.Pick(stone), dice, 10);
            }
            rocks = kit.Spawn("Rockfall", Root, Land.Solid, Light.Ink());
            rockSolid = Solid.Box(Fall - 2.6f, Fall + 2.6f, -9f, 9f, 99f);
            Stage.Solids.Add(rockSolid);
            for (float z = -5f; z < 7f; z += 2f) Land.KeepClear(Fall, z, 3.2f);
            kit = new MeshKit { Surface = Surface.Rock };
            for (int i = 0; i < 20; i++)
            {
                float z = i % 2 == 0 ? dice.Range(5.4f, 8.5f) : dice.Range(-5.95f, -5.2f);
                kit.Rock(new Vector3(Fall + dice.Range(-3.5f, 4.5f), 0.1f, z), Vector3.one * (i % 2 == 0 ? dice.Range(0.5f, 1.3f) : dice.Range(0.12f, 0.3f)), dice.Pick(stone), dice, 9);
            }
            rubble = kit.Spawn("Rubble", Root, Land.Solid, Light.Ink());
            rubble.gameObject.SetActive(false);
            kit = new MeshKit { Surface = Surface.Rock };
            kit.Rock(Vector3.zero, Vector3.one, stone[1], dice, 8);
            burst = new Burst(kit, 16, Root, Land.Solid);
        }

        IEnumerator Unlock()
        {
            LookAt = Lever + new Vector3(-1f, 1.6f, 0f);
            StandAt = new Vector3(0f, 2.6f, -11f);
            yield return Wait(0.6f);
            free = true;
            Sand.Burst(Lever + Vector3.up * 1.2f, 6, 2f, 3f, 0.12f);
            yield return Wait(1f);
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Duck, "THE CATCH IS OFF! GIVE IT A WHACK!");
        }

        IEnumerator Clear()
        {
            thrown = true;
            LookAt = Lever + new Vector3(-1f, 1.8f, 0f);
            StandAt = new Vector3(0f, 3f, -12f);
            Shake(0.5f);
            yield return Wait(1.1f);
            // Everybody off the line.
            foreach (Walker w in new Walker[] { Duck, Moose })
            {
                float x = Mathf.Min(w.Position.x, 78f);
                w.Place(new Vector3(x, 0f, w == Moose ? -4.6f : -3.6f), 90f);
            }
            train = 6f;
            while (train < Fall - 3f)
            {
                LookAt = new Vector3(Mathf.Clamp(train + 4f, 62f, Fall - 4f), 2.2f, 1f);
                StandAt = new Vector3(5f, 6f, -21f);
                yield return null;
            }
            rocks.gameObject.SetActive(false);
            rubble.gameObject.SetActive(true);
            rockSolid.Off = true;
            burst.Go(new Vector3(Fall, 1.5f, 1f), 1.8f, 7f, new Vector3(9f, 3f, 0f));
            for (int i = 0; i < 4; i++) Sand.Burst(new Vector3(Fall + i - 1f, 1f, 1f - i), 9, 5f, 6f, 0.7f, 5f);
            Shake(1f);
            clear = true;
            while (train < 118f)
            {
                LookAt = new Vector3(Fall + 1f, 2.2f, 1f);
                yield return null;
            }
            Unfinished = "";
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Duck, "WE COULD HAVE JUST TAKEN THE TRAIN.");
            yield return Say(Speaker.Moose, "YOU SAID YOU KNEW A SHORTCUT.");
            CheckDone();
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene || thrown || new Vector2(at.x - Lever.x, at.z - Lever.z).magnitude > 2.2f) return;
            if (free) Play(Clear());
            else
            {
                Shake(0.3f);
                Remark(Speaker.Moose, "STUCK. THERE'S A BLUE CATCH HOLDING IT.");
            }
        }

        void MoveTrain(float dt)
        {
            bool siding = thrown && train < 160f && !HaveRun;
            train += dt * (siding ? 17f : 15f);
            if (train > 190f && !(thrown && !clear))
            {
                HaveRun = clear;
                train = 190f - 15f * Every;
            }
            for (int i = 0; i < cars.Length; i++)
            {
                float x = train - Behind[i], z = Track(x, siding), ahead = Track(x + 1f, siding);
                bool show = x > -48f && x < 158f;
                cars[i].gameObject.SetActive(show);
                if (!show) continue;
                cars[i].localPosition = new Vector3(x, (siding ? 0.1f : 0.2f) + Mathf.Abs(Mathf.Sin(x * 1.6f + i)) * 0.04f, z);
                cars[i].localRotation = Quaternion.LookRotation(new Vector3(1f, 0f, ahead - z), Vector3.up);
            }
            puff -= dt;
            if (puff > 0f || train < -40f || train > 150f) return;
            puff = 0.13f;
            Fluff.Burst(new Vector3(train + 1.8f, 5.4f, Track(train, siding)), 1, 1f, 4f, 0.9f, -1.5f);
        }

        bool HaveRun;

        protected override void Live(float dt, bool playing)
        {
            MoveTrain(dt);
            burst.Tick(dt);
            plate.Tick(Clock, dt, playing && plate.Under(Duck.Position));
            swing = Mathf.MoveTowards(swing, thrown ? 1f : 0f, dt * 3f);
            arm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(28f, -34f, Mathf.SmoothStep(0f, 1f, swing)));
            catchBar.localPosition = Vector3.Lerp(catchBar.localPosition, Lever + (free ? new Vector3(0.4f, 0.12f, -0.9f) : new Vector3(0f, 1.2f, -0.35f)), 1f - Mathf.Exp(-6f * dt));
            Color on = thrown ? Look.Hex(0x35C86A) : Look.Hex(0xF03A2C);
            lampSkin.SetVector("_Look", new Vector4(0f, 0f, 0f, 1f));
            lamp.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Clock * 5f));
            if (lit != thrown || first)
            {
                first = false;
                lit = thrown;
                var disc = new MeshKit { Glow = 1f };
                disc.Tube(Vector3.zero, new Vector3(0f, 0f, -0.12f), 0.42f, 0.38f, 16, on, Look.Tone(on, 1.3f));
                lamp.GetComponent<MeshFilter>().sharedMesh = disc.Build("Signal");
            }
            vultures.Tick(Clock);
            if (!playing) return;
            if (!clear && Active.Position.x > 82f) Remark(Speaker.Moose, "THAT'S A LOT OF ROCK. EVEN FOR ME.");
            else if (train > -10f && train < 120f && Mathf.Abs(train - Active.Position.x) < 8f) Remark(Speaker.Duck, "WHERE'S EVERYBODY GOING?");
        }

        bool lit, first = true;

        protected override bool Advice()
        {
            float x = Active.Position.x;
            if (!free && x > 53f && x < 72f)
            {
                if (Active == Moose) Text.Hint("TAB: THE DUCK COULD GET INTO THAT PEN");
                else Text.Hint(Duck.Position.z > Pen.z + 0.3f ? "STAND ON THE BLUE PLATE" : "HOLD SHIFT: TURN SIDEWAYS, THEN WALK THROUGH THE GAP");
                return true;
            }
            if (free && !thrown && x > 53f && x < 90f)
            {
                if (Active == Duck && Duck.Position.z > Pen.z) Text.Hint("HOLD SHIFT: SLIP BACK OUT   TAB: MOOSE");
                else Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE BIG SWITCH" : "TAB: THE MOOSE CAN THROW THE SWITCH");
                return true;
            }
            if (!thrown && x > 82f)
            {
                Text.Hint("THE WAY IS BLOCKED. LOOK FOR THE RED SIGNAL");
                return true;
            }
            return false;
        }

        protected override int Part(Vector3 p) { return p.x > 54.8f && p.x < 63.2f && p.z > Pen.z ? 1 : 0; }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "THIS WAY! I KNOW A SHORTCUT!");
            yield return Say(Speaker.Moose, "THE SIGN SAYS NORTH.");
            yield return Say(Speaker.Duck, "SIGNS DON'T KNOW EVERYTHING.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Moose, "SIXTY TICKETS. ALL GOING THE SAME WAY.");
            yield return Say(Speaker.Duck, "AND WE'RE WALKING. IT'S GOOD FOR US.");
        }
    }
}
