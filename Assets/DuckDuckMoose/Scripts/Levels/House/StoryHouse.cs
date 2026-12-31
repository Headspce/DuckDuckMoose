using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>A place to hide: where to stand to use it, where the child ends up, and what Gramps says there.</summary>
    public class HidingSpot
    {
        public string Name;
        public Vector3 Stand, Hide;
        /// <summary>What Gramps says when he looks here and nobody is home.</summary>
        public string Wrong;
        /// <summary>The two places he tries first when the child is really here.</summary>
        public int[] Decoys;
    }

    public enum Room { Entryway, Garage, Kitchen, GrampsRoom, Attic }

    /// <summary>
    /// Gramps' house, cut in half like a dollhouse. Entryway and garage at the bottom, kitchen and Gramps' bedroom
    /// above them, and the child's attic at the top. This part is the building; StoryRooms.cs furnishes it.
    /// </summary>
    public partial class StoryHouse
    {
        /// <summary>From one floor to the next.</summary>
        public const float Storey = 3.3f;
        public const float Left = -8f, Right = 8f, Front = -2.2f, Back = 2.2f;
        /// <summary>The wall between the two halves of the lower floors.</summary>
        public const float Middle = 2.1f;
        /// <summary>Both staircases climb from left to right along the back wall, one above the other.</summary>
        public const float StairLow = -3.2f, StairHigh = 0.7f, StairFront = 1.05f;
        /// <summary>Everyone walks between places along this line, so it is kept clear of furniture.</summary>
        public const float Aisle = -0.4f;
        public const float DriveEnd = 15.6f;
        const float Slab = 0.24f, Eave = 8.55f, Ridge = 5.4f;

        public static readonly Vector3 Door = new Vector3(-6.7f, 0f, 1.2f);
        public static readonly Vector3 Shelf = new Vector3(2.7f, Storey * 2f, 1.35f);
        public static readonly Vector3 ChildSeat = new Vector3(4.15f, Storey * 2f + 0.33f, 0.72f);
        public static readonly Vector3 GrampsSeat = new Vector3(5.0f, Storey * 2f + 0.12f, 0.72f);

        public readonly Look Warm = new Look { SunDirection = new Vector3(0.42f, -0.72f, 0.55f), Sun = new Color(0.6f, 0.5f, 0.36f), Above = new Color(0.7f, 0.62f, 0.56f), Below = new Color(0.5f, 0.38f, 0.36f) };
        public readonly Look Night = new Look { SunDirection = new Vector3(0.5f, -0.7f, 0.5f), Sun = new Color(0.3f, 0.34f, 0.5f), Above = new Color(0.4f, 0.44f, 0.62f), Below = new Color(0.27f, 0.26f, 0.4f) };

        public readonly List<HidingSpot> Spots = new List<HidingSpot>();
        readonly List<Solid>[] solids = { new List<Solid>(), new List<Solid>(), new List<Solid>() };

        readonly Transform root;
        readonly Dice dice = new Dice(41);
        readonly Material ink, thinInk, nightSolid, nightCalm, nightInk;
        /// <summary>One set for each room, and a last one for what belongs to the whole house.</summary>
        readonly Lighting[] rooms = new Lighting[6];
        const int Shared = 5;
        int building;

        /// <summary>What one room is drawn with, so that its light can go out by itself.</summary>
        class Lighting
        {
            public Material Solid, Fine, Calm, Glass;
            /// <summary>Lampshades and bulbs, glowing and not.</summary>
            public Carpentry Lit = new Carpentry(), Unlit = new Carpentry();
            public Transform LitModel, UnlitModel;
            public float Light = 1f;
        }

        // The materials of the room that is being built.
        Material solid { get { return rooms[building].Solid; } }
        Material fine { get { return rooms[building].Fine; } }
        Material calm { get { return rooms[building].Calm; } }
        Material glass { get { return rooms[building].Glass; } }
        readonly Transform[] fronts = new Transform[2];
        Transform pendulum, mobile, twinkle, bookOnShelf;
        Material twinkleMaterial;

        public StoryHouse(Transform parent)
        {
            root = new GameObject("House").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < rooms.Length; i++)
            {
                rooms[i] = new Lighting { Solid = Warm.Solid(), Fine = Warm.Solid(), Calm = Warm.Solid(), Glass = Warm.Glass() };
                rooms[i].Solid.SetVector("_Finish", new Vector4(0.6f, 0.8f, -100f, 0f));
                rooms[i].Fine.SetVector("_Finish", new Vector4(0.75f, 0.85f, -100f, 0f));
                // Sawn edges, painted trim and concrete, where heavy grain would look like noise.
                rooms[i].Calm.SetVector("_Finish", new Vector4(0.45f, 0.5f, -100f, 0f));
            }
            ink = Warm.Ink();
            thinInk = Warm.Ink(0.7f);
            nightInk = Night.Ink();
            nightCalm = Night.Solid();
            nightCalm.SetVector("_Finish", new Vector4(0.45f, 0.55f, -100f, 0f));
            nightSolid = Night.Solid();

            building = Shared;
            BuildGarden();
            BuildShell();
            BuildShade();
            BuildFront();
            BuildStairs();
            building = (int)Room.Entryway;
            BuildEntryway();
            building = (int)Room.Garage;
            BuildGarage();
            building = Shared;
            BuildDriveway();
            building = (int)Room.Kitchen;
            BuildKitchen();
            building = (int)Room.GrampsRoom;
            BuildGrampsRoom();
            building = (int)Room.Attic;
            BuildRoof();
            BuildAttic();
            for (building = 0; building < Shared; building++)
            {
                rooms[building].LitModel = rooms[building].Lit.Spawn("Lamps, on", root, fine, ink);
                rooms[building].UnlitModel = rooms[building].Unlit.Spawn("Lamps, off", root, fine, ink);
                SetLight((Room)building, 1f);
            }
        }

        /// <summary>Turns one room's light down, from 1 to 0. The ending puts them out one at a time.</summary>
        public void SetLight(Room room, float light)
        {
            Dim(rooms[(int)room], light);
            rooms[(int)room].LitModel.gameObject.SetActive(light > 0.3f);
            rooms[(int)room].UnlitModel.gameObject.SetActive(light <= 0.3f);
            if (room == Room.Attic) Look.Fade(twinkleMaterial, light);
            // The bare edges of the house get darker with every room that does.
            float all = 0f;
            for (int i = 0; i < Shared; i++) all += rooms[i].Light / Shared;
            Dim(rooms[Shared], all);
        }

        void Dim(Lighting room, float light)
        {
            room.Light = light;
            foreach (Material m in new[] { room.Solid, room.Fine, room.Calm })
            {
                m.SetVector("_SunColor", Color.Lerp(Look.Tone(Night.Sun, 0.45f), Warm.Sun, light));
                m.SetVector("_SkyColor", Color.Lerp(Look.Tone(Night.Above, 0.5f), Warm.Above, light));
                m.SetVector("_GroundColor", Color.Lerp(Look.Tone(Night.Below, 0.5f), Warm.Below, light));
            }
            if (room != rooms[Shared]) Look.Fade(room.Glass, light);
        }

        // ---------------------------------------------------------------- What it feels like

        public static int LevelOf(float y)
        {
            return Mathf.Clamp(Mathf.RoundToInt(y / Storey), 0, 2);
        }

        /// <summary>The floor under someone. Rooms and stairs are stacked, so it needs to know how high they are now.</summary>
        public static float FloorAt(float y, float x, float z)
        {
            if (z < StairFront || x <= StairLow || x >= StairHigh) return LevelOf(y) * Storey;
            float climb = (x - StairLow) / (StairHigh - StairLow) * Storey;
            return Mathf.Abs(y - climb) < Mathf.Abs(y - climb - Storey) ? climb : climb + Storey;
        }

        /// <summary>Sets a stage up for one floor. Each person has their own stage.</summary>
        public void Enter(Stage stage, int level)
        {
            stage.Solids.Clear();
            foreach (Solid s in solids[level]) stage.Solids.Add(s);
            stage.Left = level == 2 ? -5.1f : Left + 0.05f;
            stage.Right = level == 2 ? 5.1f : level == 1 ? Right - 0.05f : DriveEnd;
            stage.Front = Front + 0.15f;
            stage.Back = Back;
        }

        void Wall(int level, float left, float right, float front, float back)
        {
            solids[level].Add(Solid.Box(left, right, front, back, 1000f));
        }

        void Spot(string name, Vector3 stand, Vector3 hide, string wrong, params int[] decoys)
        {
            Spots.Add(new HidingSpot { Name = name, Stand = stand, Hide = hide, Wrong = wrong, Decoys = decoys });
        }

        // ---------------------------------------------------------------- Building

        static Color Paint(int rgb) { return Look.Hex(rgb); }

        /// <summary>The colour of sawn edges where the house was cut open.</summary>
        static readonly Color Cut = Look.Hex(0xD9BC88);

        void BuildShell()
        {
            // One kit for each lower room.
            var walls = new Carpentry[4];
            var floors = new Carpentry[5];
            for (int i = 0; i < walls.Length; i++) walls[i] = new Carpentry { Surface = Surface.Snow };
            for (int i = 0; i < floors.Length; i++) floors[i] = new Carpentry { Surface = Surface.Boards };
            // Back walls, one colour per room.
            Color hall = Paint(0x9DB08C), garage = Paint(0xA9A6A2), kitchen = Paint(0xF0CF7E), gramps = Paint(0x7F93A8);
            Back1(walls[0], Left, Middle, 0, hall);
            Back1(walls[1], Middle, Right, 0, garage);
            Back1(walls[2], Left, Middle, 1, kitchen);
            Back1(walls[3], Middle, Right, 1, gramps);
            // Side walls, thick enough to show where they were cut.
            for (int level = 0; level < 2; level++)
            {
                float low = level * Storey, high = low + Storey - Slab;
                Carpentry left = walls[level * 2], right = walls[level * 2 + 1];
                left.Slab(Left - 0.25f, Left, low, high, Front, Back, level == 0 ? hall : kitchen, 0f);
                if (level == 1) right.Slab(Right, Right + 0.25f, low, high, Front, Back, gramps, 0f);
                else
                {
                    // The garage is open to the driveway.
                    right.Slab(Right, Right + 0.25f, 2.55f, high, Front, Back, garage, 0f);
                    right.Slab(Right, Right + 0.25f, low, high, 1.75f, Back, garage, 0f);
                    Wall(0, Right - 0.05f, Right + 0.3f, 1.7f, Back);
                }
                // The middle wall has a wide doorway, open at the cut.
                left.Slab(Middle - 0.09f, Middle + 0.09f, low, high, 0.6f, Back, level == 0 ? hall : kitchen, 0f);
                left.Slab(Middle - 0.09f, Middle + 0.09f, low + 2.45f, high, Front, 0.6f, level == 0 ? hall : kitchen, 0f);
                Wall(level, Middle - 0.09f, Middle + 0.09f, 0.6f, Back);
            }
            for (building = 0; building < walls.Length; building++) walls[building].Spawn("Walls", root, solid, ink);
            building = Shared;

            var edge = new Carpentry { Surface = Surface.WoodSideways };
            Color white = Paint(0xF4EBD6), oak = Paint(0xB97A45), pine = Paint(0xD39A5C);
            for (int level = 0; level < 2; level++)
            {
                float low = level * Storey;
                edge.Slab(Middle - 0.14f, Middle + 0.14f, low, low + 2.5f, 0.5f, 0.62f, white, 0.02f);
                edge.Slab(Middle - 0.14f, Middle + 0.14f, low + 2.4f, low + 2.52f, Front, 0.62f, white, 0.02f);
                foreach (float[] run in new[] { new[] { Left, Middle - 0.09f }, new[] { Middle + 0.09f, Right } })
                {
                    if (level == 0 && run[0] > 0f) continue;
                    edge.Slab(run[0], run[1], low, low + 0.17f, Back - 0.05f, Back, white, 0.015f);
                    edge.Slab(run[0], run[1], low + Storey - Slab - 0.12f, low + Storey - Slab, Back - 0.07f, Back, white, 0.02f);
                }
            }
            // Floors above the stairs leave a hole for them.
            for (int level = 1; level <= 2; level++)
            {
                float top = level * Storey;
                Color board = level == 1 ? oak : pine;
                Carpentry trim = floors[level * 2], beside = floors[level == 1 ? 3 : 4];
                // The attic is one room, so its boards run right across.
                float seam = level == 1 ? Middle : Right + 0.25f;
                trim.Slab(Left - 0.25f, seam, top - Slab, top, Front, StairFront, board, 0f);
                if (level == 1) beside.Slab(Middle, Right + 0.25f, top - Slab, top, Front, StairFront, board, 0f);
                trim.Slab(Left - 0.25f, StairLow, top - Slab, top, StairFront, Back + 0.2f, board, 0f);
                trim.Slab(StairHigh, seam, top - Slab, top, StairFront, Back + 0.2f, board, 0f);
                if (level == 1) beside.Slab(Middle, Right + 0.25f, top - Slab, top, StairFront, Back + 0.2f, board, 0f);
                edge.Slab(Left - 0.27f, Right + 0.27f, top - Slab - 0.02f, top + 0.015f, Front - 0.07f, Front, Cut, 0.02f);
            }
            // Sawn edges down the sides.
            foreach (float x in new[] { Left - 0.125f, Right + 0.125f })
                edge.Slab(x - 0.15f, x + 0.15f, x > 0f ? 2.5f : 0f, Storey * 2f - Slab, Front - 0.07f, Front, Cut, 0.02f);
            edge.Slab(Left - 0.27f, Middle, -0.22f, 0.015f, Front - 0.07f, Front, Cut, 0.02f);
            floors[0].Slab(Left - 0.25f, Middle, -0.22f, 0f, Front, Back + 0.2f, Paint(0x9C6237), 0f);
            for (building = 0; building < floors.Length; building++)
                if (building != (int)Room.Garage) floors[building].Spawn("Floor", root, solid, ink);
            building = Shared;
            edge.Spawn("Trim", root, calm, ink);

            // Checked tiles over the kitchen boards.
            var tiles = new Carpentry { Surface = Surface.Snow };
            const float tile = 0.55f;
            for (float x = Left; x < Middle - 0.2f; x += tile)
            {
                int row = 0;
                for (float z = Front; z < Back - 0.05f; z += tile, row++)
                {
                    if (z > StairFront - 0.6f && x > StairLow - 0.6f && x < StairHigh) continue;
                    float x1 = Mathf.Min(x + tile, Middle - 0.09f), z1 = Mathf.Min(z + tile, Back);
                    bool light = (Mathf.RoundToInt((x - Left) / tile) + row) % 2 == 0;
                    float y = Storey + 0.012f;
                    tiles.Quad(new Vector3(x, y, z), new Vector3(x1, y, z), new Vector3(x1, y, z1), new Vector3(x, y, z1), Vector3.up, light ? Paint(0xF3E8CF) : Paint(0xC2553F));
                }
            }
            building = (int)Room.Kitchen;
            tiles.Spawn("Tiles", root, solid);
            building = (int)Room.Garage;

            var smooth = new Carpentry { Surface = Surface.Snow };
            for (int i = 0; i < 3; i++) smooth.Slab(Middle + i * 2.05f, Middle + (i + 1) * 2.05f, -0.22f, 0f, Front, Back + 0.2f, Look.Tone(Paint(0xA3A09A), 1f - 0.03f * (i % 2)), 0.02f);
            smooth.Spawn("Garage floor", root, calm, ink);
            building = Shared;
            var concrete = new Carpentry { Surface = Surface.Rock };
            for (int i = 0; i < 17; i++)
            {
                float x = Left - 0.3f + i * 1f;
                concrete.Block(new Vector3(x + 0.5f, -0.42f, Front - 0.02f), new Vector3(0.94f + dice.Range(-0.05f, 0.05f), 0.4f, 0.25f), Look.Tone(Paint(0x8D8377), dice.Range(0.85f, 1.12f)), 0.05f);
            }
            concrete.Spawn("Foundation", root, solid, ink);
        }

        void Back1(Carpentry kit, float left, float right, int level, Color color)
        {
            // All the way up, so there is wall behind the holes for the stairs.
            float low = level * Storey, high = low + Storey;
            Color down = Look.Tone(color, 0.9f);
            kit.Quad(new Vector3(left, low, Back), new Vector3(right, low, Back), new Vector3(right, high, Back), new Vector3(left, high, Back), Vector3.back, down, down, color, color, 0f, 0f, 0f, 0f);
        }

        /// <summary>How high the attic's slanted ceiling is.</summary>
        static float RoofAt(float x)
        {
            return Storey * 2f + Ridge * (1f - Mathf.Abs(x) / Eave);
        }

        void BuildRoof()
        {
            const float floor = Storey * 2f, knee = 6.1f;
            var wall = new Carpentry { Surface = Surface.Boards };
            // Painted boards on the attic's back wall.
            const float board = 0.46f;
            for (float y = floor; y < floor + Ridge; y += board)
            {
                float top = Mathf.Min(y + board, floor + Ridge - 0.02f), w0 = Eave * (1f - (y - floor) / Ridge), w1 = Eave * (1f - (top - floor) / Ridge);
                Color c = Look.Tone(Paint(0x86AFA9), dice.Range(0.99f, 1.01f));
                wall.Quad(new Vector3(-w0, y, Back), new Vector3(w0, y, Back), new Vector3(w1, top, Back), new Vector3(-w1, top, Back), Vector3.back, c);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                float high = RoofAt(knee);
                wall.Slab(Mathf.Min(s * knee, s * (knee + 0.1f)), Mathf.Max(s * knee, s * (knee + 0.1f)), floor, high, Front, Back, Paint(0x9CC0B8), 0f);
                wall.Triangle(new Vector3(s * (knee + 0.1f), floor, Front + 0.04f), new Vector3(s * Eave, floor, Front + 0.04f), new Vector3(s * (knee + 0.1f), high, Front + 0.04f), Vector3.back, Paint(0xC58F58));
            }
            wall.Spawn("Attic walls", root, solid, ink);

            var roof = new Carpentry { Surface = Surface.WoodSideways };
            var sawn = new Carpentry { Surface = Surface.WoodSideways };
            float slope = Mathf.Atan2(Ridge, Eave) * Mathf.Rad2Deg, length = Mathf.Sqrt(Ridge * Ridge + Eave * Eave) + 0.75f;
            foreach (float s in new[] { -1f, 1f })
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, -s * slope);
                Vector3 mid = new Vector3(s * Eave / 2f, floor + Ridge / 2f, 0f) + turn * new Vector3(s * 0.36f, 0f, 0f);
                roof.Place(mid, turn);
                roof.Slab(-length / 2f, length / 2f, 0.02f, 0.14f, Front - 0.02f, Back + 0.3f, Paint(0xB88350), 0f);
                sawn.Place(mid, turn);
                sawn.Slab(-length / 2f, length / 2f, 0f, 0.16f, Front - 0.09f, Front - 0.02f, Cut, 0.02f);
                // Rafters under it.
                for (int i = 0; i < 4; i++)
                    roof.Slab(-length / 2f + 0.7f, length / 2f - 0.1f, -0.16f, 0.02f, -1.75f + i * 1.15f, -1.6f + i * 1.15f, Paint(0x99632F), 0.02f);
                // Shingles on top.
                roof.Surface = Surface.Rock;
                int rows = 20;
                for (int i = 0; i < rows; i++)
                {
                    float x = -length / 2f + length * (s > 0f ? rows - 1 - i : i) / rows;
                    for (int k = 0; k < 8; k++)
                    {
                        float z = Front - 0.18f + k * 0.63f + (i % 2) * 0.12f;
                        roof.Block(new Vector3(x + length / rows / 2f, 0.19f + dice.Range(0f, 0.025f), z + 0.3f), new Vector3(length / rows + 0.1f, 0.08f, 0.6f), Look.Tone(Paint(0x8E3F38), dice.Range(0.82f, 1.14f)), 0.02f);
                    }
                }
                roof.Surface = Surface.WoodSideways;
            }
            roof.Place(Vector3.zero);
            // Ridge cap, tie beam and chimney.
            roof.Slab(-0.22f, 0.22f, floor + Ridge + 0.13f, floor + Ridge + 0.36f, Front - 0.2f, Back + 0.35f, Paint(0x75322E), 0.06f);
            roof.Slab(-2.05f, 2.05f, floor + 3.95f, floor + 4.12f, 0.3f, 0.5f, Paint(0x99632F), 0.03f);
            roof.Surface = Surface.Rock;
            for (int i = 0; i < 6; i++)
                for (int k = 0; k < 2; k++)
                    roof.Block(new Vector3(-4.95f + k * 0.42f + (i % 2) * 0.05f, floor + 2.65f + i * 0.26f, 1.4f), new Vector3(0.41f, 0.25f, 0.8f), Look.Tone(Paint(0xA6583F), dice.Range(0.85f, 1.15f)), 0.03f);
            roof.Slab(-5.25f, -4.2f, floor + 4.1f, floor + 4.24f, 0.92f, 1.88f, Paint(0x8D8377), 0.03f);
            roof.Spawn("Roof", root, solid, ink);
            sawn.Spawn("Roof edge", root, calm, ink);
        }

        void BuildStairs()
        {
            Carpentry entry = new Carpentry { Surface = Surface.WoodSideways }, upper = new Carpentry { Surface = Surface.WoodSideways }, kit;
            const int steps = 12;
            const float run = (StairHigh - StairLow) / steps, rise = Storey / steps;
            for (int level = 0; level < 2; level++)
            {
                Color tread = level == 0 ? Paint(0xB97A45) : Paint(0xD39A5C), riser = Paint(0xF4EBD6), rail = Paint(0x8A4F2A);
                float low = level * Storey;
                kit = level == 0 ? entry : upper;
                for (int i = 0; i < steps; i++)
                {
                    float x = StairLow + i * run, y = low + (i + 1) * rise;
                    kit.Slab(x - 0.03f, x + run, y - 0.07f, y, StairFront - 0.06f, Back, tread, 0.015f);
                    kit.Slab(x, x + 0.04f, y - rise, y - 0.06f, StairFront, Back, riser, 0f);
                    // Carpet runner, spindles.
                    kit.Slab(x - 0.045f, x + run, y - 0.055f, y + 0.012f, StairFront + 0.24f, Back - 0.24f, level == 0 ? Paint(0x9C3B3B) : Paint(0x3E6E8E), 0.01f);
                    kit.Tube(new Vector3(x + run * 0.5f, y, StairFront - 0.01f), new Vector3(x + run * 0.5f, y + 0.72f, StairFront - 0.01f), 0.022f, riser, 6);
                }
                Vector3 from = new Vector3(StairLow + run * 0.5f, low + rise + 0.72f, StairFront - 0.01f), to = new Vector3(StairHigh - run * 0.5f, low + Storey + 0.72f, StairFront - 0.01f);
                kit.Tube(from, to, 0.045f, rail, 8);
                foreach (Vector3 post in new[] { from, to })
                {
                    kit.Slab(post.x - 0.06f, post.x + 0.06f, post.y - 0.78f, post.y + 0.1f, post.z - 0.06f, post.z + 0.06f, rail, 0.02f);
                    kit.Ball(post + Vector3.up * 0.16f, 0.08f, rail, 10);
                }
                // A slanted board that hides the ends of the steps.
                float thick = 0.17f;
                kit.Quad(new Vector3(StairLow, low, StairFront - 0.02f), new Vector3(StairLow + 0.35f, low, StairFront - 0.02f), new Vector3(StairHigh, low + Storey - thick - 0.12f, StairFront - 0.02f), new Vector3(StairHigh, low + Storey, StairFront - 0.02f), Vector3.back, riser);
            }
            building = (int)Room.Kitchen;
            upper.Spawn("Stairs to the attic", root, calm, thinInk);
            kit = new Carpentry { Surface = Surface.WoodSideways };
            // Railings where the floors open for the stairs.
            float attic = Storey * 2f;
            foreach (float y in new[] { attic })
            {
                for (int i = 0; i <= 14; i++)
                {
                    float x = StairLow + (StairHigh - 0.1f - StairLow) * i / 14f;
                    kit.Tube(new Vector3(x, y, StairFront - 0.04f), new Vector3(x, y + 0.72f, StairFront - 0.04f), 0.02f, Paint(0xF4EBD6), 6);
                }
                kit.Tube(new Vector3(StairLow, y + 0.74f, StairFront - 0.04f), new Vector3(StairHigh - 0.1f, y + 0.74f, StairFront - 0.04f), 0.045f, Paint(0x8A4F2A), 8);
                kit.Tube(new Vector3(StairLow, y + 0.74f, StairFront), new Vector3(StairLow, y + 0.74f, Back), 0.045f, Paint(0x8A4F2A), 8);
                for (int i = 1; i < 5; i++) kit.Tube(new Vector3(StairLow, y, StairFront + i * 0.23f), new Vector3(StairLow, y + 0.72f, StairFront + i * 0.23f), 0.02f, Paint(0xF4EBD6), 6);
            }

            building = (int)Room.Attic;
            kit.Spawn("Railings", root, calm, thinInk);
            kit = entry;

            // The cupboard under the stairs, with its door left open.
            Color panel = Paint(0xE4D6B6);
            const float open = -0.62f, shut = 0.32f, doorTop = 1.45f, z0 = StairFront - 0.015f;
            System.Func<float, float> under = x => (x - StairLow - 0.35f) / (StairHigh - StairLow - 0.35f) * (Storey - 0.29f);
            kit.Quad(new Vector3(StairLow + 0.35f, 0f, z0), new Vector3(open, 0f, z0), new Vector3(open, under(open), z0), new Vector3(StairLow + 0.35f, 0f, z0), Vector3.back, panel);
            kit.Quad(new Vector3(open, doorTop, z0), new Vector3(shut, doorTop, z0), new Vector3(shut, under(shut), z0), new Vector3(open, under(open), z0), Vector3.back, panel);
            kit.Quad(new Vector3(shut, 0f, z0), new Vector3(StairHigh, 0f, z0), new Vector3(StairHigh, under(StairHigh), z0), new Vector3(shut, under(shut), z0), Vector3.back, panel);
            kit.Slab(StairHigh - 0.05f, StairHigh, 0f, Storey - Slab, StairFront, Back, panel, 0f);
            foreach (float x in new[] { open, shut }) kit.Slab(x - 0.04f, x + 0.04f, 0f, doorTop + 0.06f, z0 - 0.04f, z0 + 0.02f, Paint(0xF4EBD6), 0.01f);
            kit.Slab(open - 0.04f, shut + 0.04f, doorTop, doorTop + 0.08f, z0 - 0.04f, z0 + 0.02f, Paint(0xF4EBD6), 0.01f);
            kit.Quad(new Vector3(open - 0.3f, 0f, Back - 0.3f), new Vector3(shut + 0.3f, 0f, Back - 0.3f), new Vector3(shut + 0.3f, 2f, Back - 0.3f), new Vector3(open - 0.3f, 2f, Back - 0.3f), Vector3.back, Paint(0x3A2A2C));
            kit.Place(new Vector3(open, 0f, z0 - 0.02f), Quaternion.Euler(0f, 112f, 0f));
            kit.Slab(0f, 0.9f, 0.02f, doorTop, -0.03f, 0.03f, Paint(0xB6C39C), 0.02f);
            kit.Slab(0.12f, 0.78f, 0.15f, 0.65f, -0.05f, 0.05f, Paint(0xA6B48B), 0.02f);
            kit.Slab(0.12f, 0.78f, 0.78f, 1.3f, -0.05f, 0.05f, Paint(0xA6B48B), 0.02f);
            kit.Place(Vector3.zero);
            // Things that live in there.
            kit.Tube(new Vector3(0.18f, 0f, 1.7f), new Vector3(0.22f, 1.3f, 1.8f), 0.025f, Paint(0xD9A05B), 6);
            kit.Block(new Vector3(0.18f, 0.1f, 1.7f), new Vector3(0.3f, 0.2f, 0.14f), Paint(0xD9B24A), 0.04f);
            building = (int)Room.Entryway;
            kit.Spawn("Stairs", root, calm, thinInk);

            for (int level = 0; level < 3; level++) Wall(level, StairLow + 0.3f, StairHigh - 0.25f, StairFront - 0.1f, StairFront + 0.06f);
            Wall(0, StairHigh - 0.1f, StairHigh + 0.02f, StairFront - 0.1f, Back);
            Wall(2, StairLow - 0.06f, StairLow + 0.02f, StairFront - 0.1f, Back);
        }

        /// <summary>Soft dark corners and warm light, painted on in see-through layers.</summary>
        void BuildShade()
        {
            var kit = new Carpentry { Glow = 1f };
            var rooms = new[] { new[] { Left, Middle - 0.09f, 0f }, new[] { Middle + 0.09f, Right, 0f }, new[] { Left, Middle - 0.09f, Storey }, new[] { Middle + 0.09f, Right, Storey } };
            foreach (float[] r in rooms)
            {
                float z = Back - 0.012f, top = r[2] + Storey - Slab, low = r[2] + 0.02f;
                kit.Shade(new Vector3(r[0], top, z), new Vector3(r[1], top, z), Vector3.down * 1.1f, Vector3.back, 0.42f);
                kit.Shade(new Vector3(r[0], low, z), new Vector3(r[1], low, z), Vector3.up * 0.55f, Vector3.back, 0.3f);
                kit.Shade(new Vector3(r[0], low, z), new Vector3(r[0], top, z), Vector3.right * 0.9f, Vector3.back, 0.32f);
                kit.Shade(new Vector3(r[1], low, z), new Vector3(r[1], top, z), Vector3.left * 0.9f, Vector3.back, 0.32f);
            }
            float attic = Storey * 2f;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 inward = new Vector3(-s * 0.55f, -0.85f, 0f);
                kit.Shade(new Vector3(s * 6.1f, RoofAt(6.1f), Back - 0.012f), new Vector3(0f, RoofAt(0f), Back - 0.012f), inward, Vector3.back, 0.45f);
            }
            kit.Shade(new Vector3(-6.1f, attic + 0.02f, Back - 0.012f), new Vector3(6.1f, attic + 0.02f, Back - 0.012f), Vector3.up * 0.6f, Vector3.back, 0.32f);
            kit.Spawn("Shade", root, glass);
        }

        void Lamplight(Vector3 at, float wide, float high, float strength, int color = 0xFFD58A)
        {
            var kit = new Carpentry { Glow = 1f };
            kit.Halo(at, wide, high, Paint(color), strength);
            kit.Spawn("Lamplight", root, glass);
        }

        /// <summary>A window on a back wall, with the evening outside.</summary>
        void Window(Carpentry kit, Vector3 at, float wide, float high, Color frame)
        {
            kit.Surface = Surface.Plain;
            kit.Glow = 1f;
            Color up = Paint(0x27345E), down = Paint(0x7A6A92);
            kit.Quad(at + new Vector3(-wide / 2f, -high / 2f, -0.02f), at + new Vector3(wide / 2f, -high / 2f, -0.02f), at + new Vector3(wide / 2f, high / 2f, -0.02f), at + new Vector3(-wide / 2f, high / 2f, -0.02f), Vector3.back, down, down, up, up, 0f, 0f, 0f, 0f);
            for (int i = 0; i < 5; i++)
                kit.Block(at + new Vector3(dice.Range(-0.45f, 0.45f) * wide, dice.Range(0f, 0.45f) * high, -0.024f), Vector3.one * 0.022f, Paint(0xFFF3C9), 0f);
            kit.Glow = 0f;
            kit.Surface = Surface.WoodSideways;
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Block(at + new Vector3(s * wide / 2f, 0f, -0.05f), new Vector3(0.1f, high + 0.1f, 0.1f), frame, 0.02f);
                kit.Block(at + new Vector3(0f, s * high / 2f, -0.05f), new Vector3(wide + 0.1f, 0.1f, 0.1f), frame, 0.02f);
            }
            kit.Block(at + Vector3.back * 0.04f, new Vector3(0.05f, high, 0.05f), frame, 0.01f);
            kit.Block(at + Vector3.back * 0.04f, new Vector3(wide, 0.05f, 0.05f), frame, 0.01f);
            kit.Block(at + new Vector3(0f, -high / 2f - 0.07f, -0.1f), new Vector3(wide + 0.3f, 0.07f, 0.22f), frame, 0.02f);
        }

        void Curtains(Carpentry kit, Vector3 at, float wide, float high, Color cloth)
        {
            kit.Surface = Surface.Snow;
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                {
                    float x = at.x + s * (wide / 2f + 0.17f - i * 0.1f);
                    kit.Tube(new Vector3(x, at.y - high / 2f - 0.22f, at.z - 0.15f), new Vector3(x - s * i * 0.03f, at.y + high / 2f + 0.16f, at.z - 0.12f), 0.075f, 0.05f, 7, Look.Tone(cloth, 0.9f + 0.1f * (i % 2)), cloth);
                }
            kit.Tube(new Vector3(at.x - wide / 2f - 0.35f, at.y + high / 2f + 0.17f, at.z - 0.13f), new Vector3(at.x + wide / 2f + 0.35f, at.y + high / 2f + 0.17f, at.z - 0.13f), 0.03f, Paint(0x6B4428), 6);
        }

        // ---------------------------------------------------------------- The front that swings away

        void BuildFront()
        {
            const float attic = Storey * 2f, z0 = Front - 0.32f;
            Color boards = Paint(0xFFD089), white = Paint(0xF4EBD6), glow = Paint(0xFFD27A);
            for (int half = 0; half < 2; half++)
            {
                float s = half == 0 ? -1f : 1f;
                var hinge = new GameObject(half == 0 ? "Front, left" : "Front, right").transform;
                hinge.SetParent(root, false);
                hinge.localPosition = new Vector3(s * 8.3f, 0f, z0);
                fronts[half] = hinge;
                // Everything below is measured from the hinge toward the middle of the house.
                var kit = new Carpentry { Surface = Surface.WoodSideways };
                System.Func<float, float> X = d => -s * d;
                System.Action<float, float, float, float, float, float, Color> put = (a, b, low, high, f, k, c) => kit.Slab(Mathf.Min(X(a), X(b)), Mathf.Max(X(a), X(b)), low, high, f, k, c, 0.02f);
                const float board = 0.3f;
                for (float y = 0f; y < attic - 0.01f; y += board)
                    put(0f, 8.3f, y, y + board, -0.05f, 0.05f, Look.Tone(boards, dice.Range(0.94f, 1.06f)));
                for (float y = attic; y < attic + Ridge - 0.3f; y += board)
                    put(8.3f * (y + board * 0.5f - attic) / Ridge, 8.3f, y, y + board, -0.05f, 0.05f, Look.Tone(boards, dice.Range(0.94f, 1.06f)));
                put(-0.1f, 0.12f, 0f, attic, -0.12f, 0.06f, white);
                put(0f, 8.3f, attic - 0.1f, attic + 0.1f, -0.12f, 0.06f, white);
                put(0f, 8.3f, Storey - 0.08f, Storey + 0.08f, -0.1f, 0.06f, white);
                // Windows with someone home behind them.
                foreach (float[] w in new[] { new[] { 2.3f, 1.55f }, new[] { 2.3f, 4.9f }, new[] { 5.9f, 4.9f }, half == 1 ? new[] { 5.9f, 1.55f } : null })
                {
                    if (w == null) continue;
                    kit.Glow = 1f;
                    kit.Surface = Surface.Plain;
                    put(w[0] - 0.65f, w[0] + 0.65f, w[1] - 0.75f, w[1] + 0.75f, -0.08f, 0f, glow);
                    kit.Glow = 0f;
                    kit.Surface = Surface.WoodSideways;
                    foreach (float e in new[] { -0.7f, 0f, 0.7f }) put(w[0] + e - (e == 0f ? 0.03f : 0.07f), w[0] + e + (e == 0f ? 0.03f : 0.07f), w[1] - 0.82f, w[1] + 0.82f, -0.14f, 0f, white);
                    foreach (float e in new[] { -0.8f, 0f, 0.8f }) put(w[0] - 0.77f, w[0] + 0.77f, w[1] + e - (e == 0f ? 0.03f : 0.07f), w[1] + e + (e == 0f ? 0.03f : 0.07f), -0.14f, 0f, white);
                    foreach (float e in new[] { -1f, 1f }) put(w[0] + e * 0.98f - 0.2f, w[0] + e * 0.98f + 0.2f, w[1] - 0.82f, w[1] + 0.82f, -0.13f, 0f, Paint(0x3F6F62));
                }
                if (half == 0)
                {
                    put(5.2f, 6.6f, 0f, 2.6f, -0.14f, 0f, white);
                    put(5.35f, 6.45f, 0f, 2.42f, -0.18f, 0f, Paint(0xA8412F));
                    put(5.5f, 6.3f, 1.35f, 2.2f, -0.2f, 0f, Paint(0xBF5540));
                    put(5.5f, 6.3f, 0.2f, 1.15f, -0.2f, 0f, Paint(0xBF5540));
                    kit.Ball(new Vector3(X(6.3f), 1.2f, -0.24f), 0.06f, Paint(0xE9B23A), 10);
                }
                hinge.gameObject.SetActive(true);
                // Painted boards along the roof line.
                kit.Place(new Vector3(X(4.15f), attic + Ridge / 2f - 0.12f, -0.09f), Quaternion.Euler(0f, 0f, -s * Mathf.Atan2(Ridge, 8.3f) * Mathf.Rad2Deg));
                kit.Slab(-5.05f, 4.95f, -0.17f, 0.17f, -0.05f, 0.05f, white, 0.02f);
                kit.Spawn("Boards", hinge, nightCalm, nightInk);
            }
        }

        /// <summary>0 is a closed house. 1 has the front swung wide and out of the way.</summary>
        public void OpenFront(float open)
        {
            float swing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open / 0.7f)), slide = Mathf.Clamp01((open - 0.45f) / 0.55f);
            for (int half = 0; half < 2; half++)
            {
                float s = half == 0 ? -1f : 1f;
                fronts[half].gameObject.SetActive(open < 1f);
                fronts[half].localRotation = Quaternion.Euler(0f, -s * 112f * swing, 0f);
                fronts[half].localPosition = new Vector3(s * (8.3f + slide * slide * 9f), 0f, Front - 0.32f - slide * slide * 16f);
            }
        }

        public void TakeBook()
        {
            bookOnShelf.gameObject.SetActive(false);
        }

        public Vector3 BookPlace { get { return bookOnShelf.position; } }

        public void Tick(float time)
        {
            pendulum.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 3.1f) * 11f);
            mobile.localRotation = Quaternion.Euler(0f, time * 16f, Mathf.Sin(time * 0.9f) * 3f);
            Look.Fade(twinkleMaterial, rooms[(int)Room.Attic].Light * (0.8f + 0.2f * Mathf.Sin(time * 2.3f)));
        }
    }
}
