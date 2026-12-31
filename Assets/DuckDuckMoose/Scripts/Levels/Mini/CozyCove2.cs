using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Tide Pools. The sea breathes in and out. When it is out, the reef lies bare and both can walk it. When it is
    /// in, the duck floats up to the stacks and through the narrow channel, and a sleepy turtle swims the moose across.
    /// </summary>
    public class CozyCove2 : MiniLevel
    {
        protected override int World { get { return 1; } }
        protected override int Level { get { return 2; } }
        protected override string Title { get { return "TIDE POOLS"; } }

        const float Sand = 1f, Reef = -1.1f, Low = -1.45f, High = 0.8f, Turn = 20f;
        const float WallLeft = 64f, WallRight = 70f, Channel = 84.6f, Far = 96.4f;
        const float ShellLow = 0.05f, Shell = 4.2f;

        Transform water, turtle;
        readonly Transform[] flippers = new Transform[4];
        Solid shell;
        Mover gate;
        Plate plate;
        Birds gulls;
        Material seaSkin;
        float tide = Turn * 0.07f, turtleAt = 81.9f, stir;
        bool awake;

        protected override void Setup()
        {
            Light.SunDirection = new Vector3(0.5f, -0.62f, 0.5f);
            Light.Sun = new Color(0.72f, 0.58f, 0.4f);
            Light.Above = new Color(0.56f, 0.6f, 0.66f);
            Light.Below = new Color(0.42f, 0.36f, 0.36f);
            SkyName = "SkyCove";
            SkyHorizon = 0.22f;
            Haze = Look.Hex(0xE9E3D6);
            Stage.Left = -4f;
            Stage.Right = 124f;
            Stage.Front = -6f;
            Stage.Back = 6.5f;
            Stage.Height = Ground;
            VistaAim = new Vector3(66f, 4f, 10f);
            VistaAway = new Vector3(-22f, 11f, -50f);
            DuckStart = new Vector3(2.4f, Sand, -1.6f);
            MooseStart = new Vector3(-0.4f, Sand, -0.3f);
            Pit = -9f;
        }

        static float Ground(float x, float z)
        {
            float h = Mathf.Lerp(Sand, Reef, Mathf.Clamp01((x - 10f) / 7f));
            if (x > Channel) h = Mathf.Lerp(Reef, -4.5f, Mathf.Clamp01((x - Channel) / 0.8f));
            if (x > Far - 0.8f) h = Mathf.Lerp(-4.5f, 0.15f, Mathf.Clamp01((x - Far + 0.8f) / 0.8f));
            if (x > Far) h = Mathf.Lerp(0.15f, Sand, Mathf.Clamp01((x - Far) / 2.6f));
            // Behind the walk it all slopes away into the open sea, except the headland at the end.
            float land = Mathf.Clamp01((x - 100f) / 8f) + Mathf.Clamp01((4f - x) / 10f);
            float drop = Mathf.Clamp01((z - 8f - land * 26f) / 10f);
            return Mathf.Lerp(h, -5f, drop * drop);
        }

        static float Drawn(float x, float z)
        {
            float reef = Mathf.Clamp01((x - 13f) / 4f) * Mathf.Clamp01((98f - x) / 2f);
            float h = Ground(x, z) + 0.05f * Sculpt.Fbm(new Vector3(x * 0.5f, 0f, z * 0.5f), 2);
            // Dimples that hold water when the tide is out.
            h -= reef * 0.16f * Mathf.Clamp01(Sculpt.Fbm(new Vector3(x * 0.32f, 4f, z * 0.42f), 2) * 2.4f - 0.35f);
            if (z > 7f) h += (1f - reef) * 1.6f * Mathf.Clamp01((z - 7f) / 9f) * Mathf.Clamp01(1f - (z - 30f) / 8f) * (0.7f + Sculpt.Fbm(new Vector3(x * 0.12f, 1f, z * 0.12f), 2));
            return h;
        }

        static Color Paint(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.5f, 7f, z * 0.5f), 2);
            Color sand = Look.Tone(Look.Hex(0xE6CFA0), 0.95f + 0.18f * grain);
            Color rock = Color.Lerp(Look.Hex(0x7C7568), Look.Hex(0x9C9077), Mathf.Clamp01(0.5f + grain));
            Color weed = Color.Lerp(rock, Look.Hex(0x6F8A4C), Mathf.Clamp01(Sculpt.Fbm(new Vector3(x * 0.28f, 2f, z * 0.3f), 2) * 2.2f));
            Color c = Color.Lerp(sand, weed, Mathf.Clamp01((0.35f - y) * 2.2f));
            if (z > 9f && y > 1.1f) c = Color.Lerp(c, Color.Lerp(Look.Hex(0xB99B4A), Look.Hex(0x8D9A4B), 0.5f + grain), Mathf.Clamp01((y - 1.1f) * 2.5f));
            return Color.Lerp(c, Look.Hex(0x2E6E86), Mathf.Clamp01((-1.7f - y) * 0.5f));
        }

        protected override void Build()
        {
            Keepsake glass = Finds.SeaGlass(), floats = Finds.Floats(), knots = Finds.Knots();
            Patch(glass, new Vector3(8.2f, Sand, -2.2f));
            Patch(knots, new Vector3(24f, Reef, 1.2f));
            Patch(floats, new Vector3(31f, 0.6f, 2.6f), Needs.Duck);
            Patch(glass, new Vector3(41f, Reef, -2.4f), Needs.Moose);
            Hotspot under = Patch(floats, new Vector3(49f, Reef, 2.2f), Needs.Anyone, 1.3f);
            Patch(glass, new Vector3(56f, 0.6f, 0.8f), Needs.Duck);
            Patch(knots, new Vector3(77.2f, Reef, 3.6f));
            Patch(knots, new Vector3(104.5f, Sand, -2.4f), Needs.Moose);
            Patch(floats, new Vector3(111.2f, 3.1f, 3.6f), Needs.Duck);
            Cover(under, Heavy.Boat(Stage, Root, Light, new Vector3(49f, Reef, 2.2f)));
            Leave(new Vector3(119f, Sand, -0.6f));
            Land.KeepClear(73.4f, -2f, 1.6f);
            Land.KeepClear(82f, 0f, 3.6f);

            Land.Ground(Drawn, Paint, Surface.Sand, -46f, 150f, -6f, 46f, new[] { Look.Hex(0xDDBE86), Look.Hex(0xB08F62), Look.Hex(0x8F7A5E), Look.Hex(0x6E5F50) }, null, -5.5f, 0.6f);
            Rocks();
            Wall();
            Life();
            Distance();

            seaSkin = Light.Sea();
            seaSkin.SetVector("_Shallow", new Vector4(0.42f, 0.82f, 0.74f, 1f));
            seaSkin.SetVector("_Middle", new Vector4(0.16f, 0.6f, 0.76f, 1f));
            seaSkin.SetVector("_Deep", new Vector4(0.07f, 0.4f, 0.66f, 1f));
            water = Props.SeaSheet(Root, seaSkin, Ground, -46f, 150f, -6.02f, 11f);

            turtle = CozyCove.MakeTurtle(Root, Light, Land.Solid, flippers);
            turtle.localScale = Vector3.one * Shell;
            turtle.localRotation = Quaternion.Euler(0f, 90f, 0f);
            shell = Solid.Round(turtleAt, 0f, 2f, ShellLow);
            Stage.Solids.Add(shell);
            gulls = new Birds(Root, Light, 7, new Vector3(62f, 13f, 34f), new Vector3(48f, 3f, 14f), 1.5f, Look.Hex(0xF7F8FA));
            MoveSea(0f);
        }

        void Stack(float x, float z, float radius, float top)
        {
            CrashBeach.FlatRock(Land.Near(x), x, z, radius, top, Reef - 0.4f, Look.Hex(0x8B8478), Land.Dice);
            Stage.Solids.Add(Solid.Round(x, z, radius, top));
            Land.KeepClear(x, z, radius + 0.6f);
        }

        void Rocks()
        {
            Stack(31f, 2.6f, 1.45f, 0.6f);
            Stack(36.2f, 3.9f, 0.9f, 0.6f);
            Stack(56f, 0.8f, 1.5f, 0.6f);
            Stack(60f, 3.4f, 1f, 0.6f);
            // Steps up to the lighthouse rock.
            Stack(107.2f, 3.2f, 1.2f, 2.1f);
            Stack(111.2f, 3.6f, 1.7f, 3.1f);
            Props.Boulder(Land, new Vector3(19f, Reef, 5.6f), 0.9f, Look.Hex(0x7D776C));
            Props.Boulder(Land, new Vector3(45f, Reef, 5.8f), 1.1f, Look.Hex(0x8A8172));
            Props.Boulder(Land, new Vector3(27.4f, Reef, -4.9f), 0.6f, Look.Hex(0x7D776C));
            Props.Pebbles(Land, Drawn, 13f, 84f, -5.6f, 9f, 150, 0.3f, Look.Hex(0x837B6D), Look.Hex(0x9B917E), Look.Hex(0x655F57));
            Props.Pebbles(Land, Drawn, -8f, 12f, -5.6f, 8f, 26, 0.16f, Look.Hex(0xC9B08A), Look.Hex(0x9B917E));
            Props.Pebbles(Land, Drawn, 98f, 126f, -5.6f, 8f, 34, 0.18f, Look.Hex(0xC9B08A), Look.Hex(0x9B917E));
        }

        /// <summary>A ridge across the reef, with a channel along its front that only a duck fits through, and an old sluice gate.</summary>
        void Wall()
        {
            MeshKit kit = Land.Near(66f);
            Color stone = Look.Hex(0x857C6D), lid = Look.Hex(0x7F8F58);
            Props.Ledge(kit, WallLeft, WallRight, 1.6f, 9.5f, 3.4f, Reef - 0.5f, stone, lid, 3);
            Props.Ledge(kit, WallLeft + 0.2f, WallRight - 0.2f, -4.75f, -1.9f, 0.75f, Reef - 0.5f, stone, lid, 8, Surface.Rock, 0.7f);
            // The sill of the channel, too high to hop onto from the bare reef.
            Props.Ledge(kit, WallLeft + 0.8f, WallRight - 0.8f, -6f, -4.7f, 0.5f, Reef - 0.5f, Look.Hex(0x9A8F7C), Look.Hex(0xA79B82), 5, Surface.Rock, 0.6f);
            Stage.Solids.Add(Solid.Box(WallLeft, WallRight, 1.6f, 10f, 3.4f));
            Stage.Solids.Add(Solid.Box(WallLeft, WallRight, -4.75f, -1.9f, 2.2f));
            Stage.Solids.Add(Solid.Box(WallLeft + 0.8f, WallRight - 0.8f, -9f, -4.75f, 0.5f));

            var door = new MeshKit { Surface = Surface.Boards };
            Color wood = Look.Hex(0x8A6A48);
            door.Box(new Vector3(0f, 1.5f, 0f), new Vector3(0.5f, 3f, 3.45f), wood);
            door.Surface = Surface.Plain;
            for (int i = 0; i < 3; i++) door.Box(new Vector3(-0.28f, 0.5f + i, 0f), new Vector3(0.1f, 0.22f, 3.45f), Look.Hex(0x5C4A3A));
            for (int i = 0; i < 2; i++) door.Tube(new Vector3(0f, 3f, -0.9f + i * 1.8f), new Vector3(0f, 3.5f, -0.9f + i * 1.8f), 0.07f, Look.Hex(0xA25B36), 6);
            Transform model = door.Spawn("Sluice gate", Root, Land.Solid, Light.Ink());
            gate = new Mover(model, Solid.Box(0f, 0.6f, -1.75f, 1.75f, 3f), new Vector3(67f, Reef, -0.15f), new Vector3(67f, Reef - 2.95f, -0.15f), 3f, 0f, Stage) { Speed = 0.45f };
            for (int s = -1; s <= 1; s += 2)
            {
                kit = Land.Near(66f);
                kit.Surface = Surface.Wood;
                kit.Tube(new Vector3(67f, Reef - 0.3f, -0.15f + s * 1.95f), new Vector3(67f, 3.1f, -0.15f + s * 1.95f), 0.22f, 0.2f, 8, Look.Hex(0x6E573F), Look.Hex(0x8D7354));
            }
            kit.Tube(new Vector3(67f, 3f, -2.4f), new Vector3(67f, 3f, 2.1f), 0.16f, Look.Hex(0x7A6148), 7);
            kit.Surface = Surface.Plain;
            plate = new Plate(new Vector3(73.4f, Reef, -2f), Root, Light, Look.Hex(0xF2B84B));
            plate.Pressed += () => Play(Open());
        }

        void Life()
        {
            Dice dice = Land.Dice;
            Color[] bright = { Look.Hex(0xE8743B), Look.Hex(0xB54A8C), Look.Hex(0xF2B84B), Look.Hex(0xD9483B) };
            for (int i = 0; i < 46; i++)
            {
                float x = dice.Range(16f, 83f), z = dice.Range(-5.7f, 7.5f);
                if (!Land.Free(x, z) || (x > 62.5f && x < 71.5f)) continue;
                var at = new Vector3(x, Drawn(x, z), z);
                if (i % 3 == 0) Props.Seaweed(Land.Leaves(x), at, dice.Range(0.5f, 1.1f), 5, dice, Look.Hex(0x3F5B2C), Look.Hex(0x8FAE48));
                else if (i % 3 == 1)
                {
                    // Anemones: a ring of soft fingers.
                    MeshKit kit = Land.Leaves(x);
                    Color c = dice.Pick(bright);
                    for (int k = 0; k < 11; k++)
                    {
                        float a = k * 0.57f, r = 0.2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        kit.Blade(at + d * r * 0.4f, new Vector3(-d.z, 0f, d.x) * 0.05f, at + d * r + Vector3.up * 0.26f, Look.Tone(c, 0.7f), Look.Tone(c, 1.25f), 0.4f);
                    }
                }
                else
                {
                    MeshKit kit = Land.Near(x);
                    kit.Place(at, Quaternion.Euler(0f, i * 50f, 0f), 1.25f);
                    Finds.Star(kit, 5, dice.Pick(bright), Look.Hex(0xFFE2B0), 0f, 0.24f);
                }
            }
            // Dune grass on the dry land.
            Props.Grass(Land, Drawn, -10f, 10f, 3.6f, 14f, 60, 6, 0.8f, Look.Hex(0x7A7A3C), Look.Hex(0xD9BE68));
            Props.Grass(Land, Drawn, 101f, 128f, 4.8f, 16f, 80, 6, 0.8f, Look.Hex(0x7A7A3C), Look.Hex(0xD9BE68));
        }

        void Distance()
        {
            Color groove = Look.Hex(0x7A6A60), rib = Look.Hex(0xC2AC92);
            Color[] autumn = { Look.Hex(0xD9622B), Look.Hex(0xE8A130), Look.Hex(0xB93A2A), Look.Hex(0xC98A2E) };
            // Sea stacks with autumn woods on top, standing in the bay.
            float[,] stacks = { { 12f, 34f, 5f, 10f }, { 33f, 50f, 8f, 17f }, { 54f, 30f, 4.2f, 8.5f }, { 74f, 58f, 11f, 21f }, { 92f, 38f, 5.5f, 12f } };
            for (int i = 0; i < stacks.GetLength(0); i++)
            {
                float x = stacks[i, 0], z = stacks[i, 1], r = stacks[i, 2], h = stacks[i, 3];
                Props.Crag(Land.Far(x), new Vector3(x, -5f, z), r * 1.25f, h + 5f, i + 3, groove, rib, 0.86f, 1000f, 22, 8, 0.75f);
                float top = -5f + (h + 5f) * 0.86f;
                Props.Woods(Land.Far(x), new Vector3(x, top - 0.3f, z), r * 0.78f, r * 0.6f, 0.9f + r * 0.13f, 24, Land.Dice, autumn);
            }
            // Woods on the shores at both ends.
            for (int i = 0; i < 9; i++)
            {
                float x = i < 4 ? -14f + i * 6.4f : 100f + (i - 4) * 7.4f, z = 10f + (i * 37 % 7);
                if (Drawn(x, z) < 1f) continue;
                Props.Tree(Land.Near(x), Land.Leaves(x), new Vector3(x, Drawn(x, z), z), 5.2f + i % 3, Land.Dice.Pick(autumn), i % 2 == 0, Land.Dice, 110);
            }
            Props.Lighthouse(Land.Near(117f), new Vector3(117f, Drawn(117f, 9.5f) - 0.2f, 9.5f), 15f, 1.7f);
        }

        IEnumerator Open()
        {
            LookAt = new Vector3(67.5f, 0.8f, -0.5f);
            StandAt = new Vector3(3f, 5f, -14f);
            yield return Wait(0.7f);
            gate.Goal = 1f;
            Shake(0.5f);
            Spray.Burst(new Vector3(67f, Stage.Sea, -1.6f), 12, 2f, 4f, 0.2f);
            yield return Wait(1.7f);
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Moose, "FINALLY. A DOOR MY SIZE.");
        }

        IEnumerator Stir()
        {
            LookAt = new Vector3(turtleAt + 1f, 1f, 0f);
            StandAt = new Vector3(3f, 3f, -11f);
            Shake(0.4f);
            awake = true;
            yield return Wait(1.2f);
            yield return Say(Speaker.Moose, "SORRY. I TOOK YOU FOR A ROCK.");
            yield return Say(Speaker.Duck, "ASK IF IT'S GOING OUR WAY!");
            LookAt = null;
            StandAt = null;
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (awake || InScene || Mathf.Abs(at.x - turtleAt) > 3.6f || Mathf.Abs(at.z) > 3f) return;
            Play(Stir());
        }

        bool Aboard { get { return Moose.Standing == shell; } }

        void MoveSea(float dt)
        {
            // In for a while, out for a while. It waits for a turtle with a passenger.
            float s = Mathf.Clamp(Mathf.Sin(tide * Mathf.PI * 2f / Turn) * 1.5f, -1f, 1f);
            bool hold = Aboard && s > 0.96f && turtleAt < 95.9f;
            if (!hold) tide += dt;
            Stage.Sea = Mathf.Lerp(Low, High, s * 0.5f + 0.5f);
            water.localPosition = new Vector3(0f, Stage.Sea, 0f);
            Stage.Heave = Moose.Position.x > 76f ? 2.6f : 0.9f;

            float deep = Mathf.Max(Stage.Sea + 0.34f, turtleAt > Channel - 1.4f && turtleAt < 95.5f ? -3f : ShellLow);
            bool afloat = Stage.Sea > 0.2f;
            float goal = turtleAt;
            if (awake && afloat && !InScene)
            {
                bool far = Moose.Position.x > 97.5f;
                if (Aboard) goal = 96.1f;
                else if (Moose.Grounded && !far) goal = 81.9f;
            }
            float was = turtleAt;
            turtleAt = Mathf.MoveTowards(turtleAt, goal, dt * 3f);
            bool swims = Mathf.Abs(was - turtleAt) > 0.0001f;
            stir += dt * (swims ? 5f : awake ? 1.6f : 0.5f);
            shell.Center = new Vector3(turtleAt, 0f, 0f);
            shell.Top = deep + (afloat ? Mathf.Sin(Clock * 1.1f) * 0.03f : 0f);
            turtle.localPosition = new Vector3(turtleAt, shell.Top - 0.27f * Shell, 0f);
            turtle.localRotation = Quaternion.Euler(0f, 90f, afloat ? Mathf.Sin(Clock * 1.3f) * 2f : 0f);
            float beat = Mathf.Sin(stir) * (swims ? 32f : awake ? 10f : 3f);
            for (int i = 0; i < 4; i++) flippers[i].localRotation = Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * (swims ? Mathf.Cos(stir) * 14f : 0f), (i % 2 == 0 ? 1f : -1f) * beat * (i < 2 ? 1f : 0.5f));
        }

        protected override void Live(float dt, bool playing)
        {
            MoveSea(dt);
            gate.Tick(dt);
            plate.Tick(Clock, dt, playing && (plate.Under(Duck.Position) && Duck.Grounded && !Duck.Floating || plate.Under(Moose.Position)));
            gulls.Tick(Clock);
            if (!playing) return;
            if (Duck.Floating && Duck.Position.x < 60f) Remark(Speaker.Duck, "LOOK! THE SEA'S CARRYING ME!");
            else if (Active == Moose && Moose.Position.x > 60f && Moose.Position.x < 64f && gate.Goal < 1f) Remark(Speaker.Moose, "I'M NOT GOING TO FIT THROUGH THERE.");
            else if (Active == Moose && Aboard && Stage.Sea < 0f) Remark(Speaker.Moose, "SO. COME HERE OFTEN?");
        }

        protected override bool Advice()
        {
            float x = Active.Position.x;
            bool isIn = Stage.Sea > 0.5f;
            foreach (Hotspot h in Spots)
            {
                Vector3 d = h.Position - Active.Position;
                if (h.Left == 0 || h.Needs != Needs.Duck || h.Position.y > 1f || Mathf.Abs(d.x) > 5f || Active != Duck || Duck.Position.y > 0.55f && !Duck.Floating) continue;
                Text.Hint(isIn ? "ARROWS: PADDLE ONTO THE ROCK" : "TOO HIGH. WAIT FOR THE TIDE TO COME IN");
                return true;
            }
            if (Duck.Floating && Active == Duck)
            {
                foreach (Hotspot h in Spots)
                {
                    if (h.Left == 0 || h.Position.y > -1f || Mathf.Abs(h.Position.x - x) > 3f || h.Needs == Needs.Moose) continue;
                    Text.Hint("IT'S UNDER WATER. WAIT FOR THE TIDE TO GO OUT");
                    return true;
                }
            }
            if (gate.Goal < 1f && x > 58f && x < 72f)
            {
                if (Active == Moose) Text.Hint("TAB: THE DUCK CAN FIT THROUGH AT THE FRONT");
                else if (x > 69f) Text.Hint("STAND ON THE GOLD PLATE");
                else Text.Hint(isIn ? "FLOAT THROUGH THE GAP AT THE FRONT" : "WAIT FOR THE TIDE, THEN FLOAT THROUGH THE GAP");
                return true;
            }
            if (Active == Moose && x > 76f && x < 97f)
            {
                if (!awake) Text.Hint("SPACE: HEADBUTT THAT ODD ROCK");
                else if (Aboard) Text.Hint(turtleAt > 95f ? "ARROWS: WALK ASHORE" : isIn ? "HOLD ON!" : "WAIT FOR THE TIDE");
                else Text.Hint(Stage.Sea > -0.8f ? "CLIMB ONTO THE TURTLE" : "WAIT FOR THE TIDE, THEN CLIMB ON");
                return true;
            }
            return false;
        }

        static int Side(float x) { return x < 67f ? 0 : 1; }

        protected override void Follow(Walker other)
        {
            if (gate.Goal < 1f && Side(other.Position.x) != Side(Active.Position.x)) return;
            // The moose needs the turtle to get over the channel.
            if (other == Moose && (Aboard || Moose.Position.x < 97f && Active.Position.x > 80f)) return;
            base.Follow(other);
        }

        protected override Vector3 Away(Vector3 p)
        {
            bool closed = p.x > 58f && p.x < 74f;
            return closed ? new Vector3(0f, 6.2f, -17f) : new Vector3(0f, 3.5f, -16.8f);
        }

        protected override Vector3 Aim(Vector3 p)
        {
            Vector3 a = base.Aim(p);
            // The camera does not bob with the tide.
            a.y = Mathf.Lerp(1.2f, 2.6f, Mathf.Clamp01(p.y / 1f)) + Mathf.Max(0f, p.y - 1f) * 0.75f;
            return a;
        }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Moose, "YOU'RE BRINGING ALL THAT?");
            yield return Say(Speaker.Duck, "THEY'LL WANT TO SEE WHAT THEY MISSED.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "THE SEA CAME ALL THIS WAY TO SEE US.");
            yield return Say(Speaker.Moose, "IT DOES THAT TWICE A DAY.");
        }
    }
}
