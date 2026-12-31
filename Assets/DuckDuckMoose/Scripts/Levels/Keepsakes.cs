using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>One kind of thing to harvest: how a single one looks on the sand, and its picture on screen.</summary>
    public class Keepsake
    {
        public readonly string Plural;
        /// <summary>Draws one of them, about a hand wide, at the kit's current place.</summary>
        public readonly Action<MeshKit, int> Draw;
        public readonly MeshKit Icon;

        Keepsake(string plural, Action<MeshKit, int> draw, string[] icon)
        {
            Plural = plural;
            Draw = draw;
            Icon = Art(0.062f, icon);
        }

        /// <summary>A kind whose picture on screen is simply a bigger one of itself, tipped up to face the player.</summary>
        public Keepsake(string plural, Action<MeshKit, int> draw, float tip = -62f, float grow = 2.1f)
        {
            Plural = plural;
            Draw = draw;
            Icon = new MeshKit { Glow = 0.25f };
            Icon.Place(Vector3.zero, Quaternion.Euler(tip, 0f, 0f), grow);
            draw(Icon, 0);
        }

        public static Keepsake Seashell() { return new Keepsake("SEASHELLS", DrawShell, ShellArt); }
        public static Keepsake BottleCap() { return new Keepsake("BOTTLE CAPS", DrawCap, CapArt); }
        public static Keepsake SandDollar() { return new Keepsake("SAND DOLLARS", DrawDollar, DollarArt); }

        /// <summary>A scallop: ribs fanning out from the hinge, highest in the middle.</summary>
        static void DrawShell(MeshKit kit, int n)
        {
            Color[] tints = { Look.Hex(0xF08C84), Look.Hex(0xF6B98A), Look.Hex(0xE07C98), Look.Hex(0xFBE3CF) };
            Color rib = tints[n % tints.Length], groove = Color.Lerp(rib, Look.Hex(0xFFF1E0), 0.45f), under = Look.Hex(0xFFF1E0);
            Vector3 hinge = new Vector3(0f, 0.03f, -0.13f);
            const int ribs = 7;
            for (int i = 0; i < ribs; i++)
            {
                float a0 = Mathf.Lerp(-1.25f, 1.25f, (float)i / ribs), a1 = Mathf.Lerp(-1.25f, 1.25f, (i + 1f) / ribs), am = (a0 + a1) / 2f;
                Color c = i % 2 == 0 ? rib : groove;
                Vector3 m0 = Ray(a0, 0.17f, 0.1f), m1 = Ray(a1, 0.17f, 0.1f);
                Vector3 e0 = Ray(a0, 0.29f, 0f), e1 = Ray(a1, 0.29f, 0f), tip = Ray(am, 0.32f, 0.01f);
                kit.Triangle(hinge, m0, m1, Vector3.up, Look.Tone(c, 0.92f));
                kit.Quad(m0, m1, e1, e0, Vector3.up, c);
                kit.Triangle(e0, e1, tip, Vector3.up, c);
                // The pale inside, seen when it is picked up.
                kit.Quad(hinge, e0, tip, e1, Vector3.down, under);
            }
            for (int side = -1; side <= 1; side += 2)
                kit.Triangle(hinge, Ray(1.25f * side, 0.17f, 0.1f), Ray(1.25f * side, 0.29f, 0f), new Vector3(side, 0f, -1f), Look.Tone(rib, 0.85f));
            kit.Box(new Vector3(0f, 0.03f, -0.14f), new Vector3(0.16f, 0.05f, 0.05f), rib);
        }

        static Vector3 Ray(float angle, float length, float up)
        {
            return new Vector3(Mathf.Sin(angle) * length, up, Mathf.Cos(angle) * length - 0.13f);
        }

        static void DrawCap(MeshKit kit, int n)
        {
            Color[] paints = { Look.Hex(0xD9303A), Look.Hex(0x2F6FB5), Look.Hex(0xD9303A), Look.Hex(0xE9A62B) };
            Color paint = paints[n % paints.Length];
            kit.Tube(Vector3.zero, new Vector3(0f, 0.08f, 0f), 0.17f, 0.135f, 12, Look.Tone(paint, 0.75f), paint);
            kit.Tube(new Vector3(0f, 0.075f, 0f), new Vector3(0f, 0.09f, 0f), 0.09f, 0.085f, 10, Look.Hex(0xF8F1E2), Look.Hex(0xF8F1E2));
        }

        static void DrawDollar(MeshKit kit, int n)
        {
            Color shell = Look.Tone(Look.Hex(0xF7EEDC), 1f - 0.04f * (n % 3)), mark = Look.Hex(0xA98B66);
            kit.Tube(Vector3.zero, new Vector3(0f, 0.055f, 0f), 0.19f, 0.165f, 14, Look.Tone(shell, 0.85f), shell);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.4f;
                Vector3 outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new Vector3(outward.z, 0f, -outward.x) * 0.028f, up = Vector3.up * 0.06f;
                kit.Quad(up + outward * 0.03f, up + outward * 0.08f + side, up + outward * 0.135f, up + outward * 0.08f - side, Vector3.up, mark);
            }
        }

        /// <summary>Pixel art with a little thickness. Each letter stands for a colour.</summary>
        static MeshKit Art(float size, string[] rows)
        {
            var kit = new MeshKit();
            int wide = rows[0].Length, high = rows.Length;
            kit.Voxels(new Vector3Int(0, 0, 0), new Vector3Int(wide - 1, high - 1, 1), size, new Vector3((wide - 1) / 2f, (high - 1) / 2f, 0.5f),
                (x, y, z) => rows[high - 1 - y][x] == '.' ? Color.clear : Paint(rows[high - 1 - y][x]));
            return kit;
        }

        static readonly string[] ShellArt =
        {
            "...pppppp..", "..pcpccpcp.", ".pcpcpcpcpp", "pcpcpcpcpcp", "pcpcpcpcpcp", "pcpcpcpcpcp", ".pcpcpcpcp.", "..pcpcpcp..", "...pcpcp...", "...ppppp...", "..ppppppp..",
        };
        static readonly string[] CapArt =
        {
            "...rrrrr...", ".rrrrrrrrr.", ".rrwwwwwrr.", "rrwwwwwwwrr", "rrwwrrrwwrr", "rrwwrrrwwrr", "rrwwrrrwwrr", "rrwwwwwwwrr", ".rrwwwwwrr.", ".rrrrrrrrr.", "...rrrrr...",
        };
        static readonly string[] DollarArt =
        {
            "...sssss...", ".sssssssss.", ".ssssdssss.", "sssddsddsss", "ssdsddddsds", "ssddsddsdds", "sssdddddsss", "sssdsdsdsss", ".ssdsssdss.", ".sssssssss.", "...sssss...",
        };

        static Color Paint(char c)
        {
            switch (c)
            {
                case 'r': return Look.Hex(0xD9303A);
                case 'w': return Look.Hex(0xF8F1E2);
                case 'p': return Look.Hex(0xEE8F8C);
                case 'c': return Look.Hex(0xFFE9D6);
                case 'd': return Look.Hex(0xA98B66);
                default: return Look.Hex(0xEADBC0);
            }
        }
    }

    /// <summary>Who can harvest a hotspot. The duck gets up high, and the moose digs up what is buried.</summary>
    public enum Needs { Anyone, Duck, Moose }

    /// <summary>A patch of one kind of thing. Every tap takes one, until the patch is bare.</summary>
    public class Hotspot
    {
        const float Spread = 0.7f, Reach = 1.05f, FlyTime = 0.32f;

        public readonly Keepsake Kind;
        public readonly Vector3 Position;
        public readonly Needs Needs;
        public int Left { get; private set; }
        /// <summary>Still inside something, so nobody can see it.</summary>
        public bool Hidden { get; private set; }

        struct Flight
        {
            public Vector3 From;
            public float Age;
            public Transform Model;
        }

        /// <summary>How tall the thing on top of it is, for the sign.</summary>
        readonly float cover;
        readonly int size;
        readonly Transform pile, bed, star, duckFace, mooseFace;
        readonly MeshFilter shape;
        readonly Flight[] flights = new Flight[4];
        readonly float beat;
        Walker taker;
        int next;
        float pop, jolt, height, lift, turn;
        bool showing;

        readonly Color earth = Look.Hex(0xC79F66);
        readonly Surface ground = Surface.Sand;

        /// <param name="earth">The colour of the ground heaped over it, if someone has to dig.</param>
        public Hotspot(Keepsake kind, Vector3 at, int amount, Transform parent, Look light, Needs needs, float cover, Color earth, Surface ground)
            : this(kind, at, amount, parent, light, needs, cover)
        {
            this.earth = earth;
            this.ground = ground;
            if (needs != Needs.Moose) return;
            UnityEngine.Object.Destroy(shape.sharedMesh);
            shape.sharedMesh = Pile().Build(kind.Plural);
        }

        public Hotspot(Keepsake kind, Vector3 at, int amount, Transform parent, Look light, Needs needs = Needs.Anyone, float cover = 0f)
        {
            Kind = kind;
            Needs = needs;
            Position = at;
            size = Left = Mathf.Max(1, amount);
            Hidden = cover > 0f;
            this.cover = cover;
            beat = at.x;

            bed = Look.Spot(0.95f, 0.22f).Spawn("Hollow", parent, light.Glass());
            bed.localPosition = at + Vector3.up * 0.04f;
            pile = Pile().Spawn(kind.Plural, parent, light.Solid(), light.Ink(0.7f));
            pile.localPosition = at;
            shape = pile.GetComponent<MeshFilter>();

            star = Token().Spawn("Star", parent, light.Solid(), light.Ink());
            duckFace = Face(DuckHead).Spawn("Duck face", star, light.Solid());
            mooseFace = Face(MooseHead).Spawn("Moose face", star, light.Solid());
            height = Buried;
            star.gameObject.SetActive(false);

            for (int i = 0; i < flights.Length; i++)
            {
                var one = new MeshKit();
                one.Place(Vector3.zero, Quaternion.identity, 1.15f);
                kind.Draw(one, i);
                flights[i] = new Flight { Age = 1f, Model = one.Spawn("Picked up", parent, light.Solid(), light.Ink(0.7f)) };
                flights[i].Model.gameObject.SetActive(false);
            }
            bed.gameObject.SetActive(!Hidden);
            pile.gameObject.SetActive(!Hidden);
        }

        /// <summary>The way the camera looks, so the star can turn its face to it.</summary>
        public static float Facing;

        const float Buried = -1.3f;

        static readonly string[] DuckHead = { "...ggggg...", "..ggggggg..", ".ggggggggg.", ".ggkggggggg", "yyggggggggg", "yyygggggggg", ".yyggggggg.", "...ggggggg.", "...wwwwwww.", "...nnnnnnn." };
        static readonly string[] MooseHead = { "a..a..a...a..a..a", "a..a..a...a..a..a", "aaaaaaa...aaaaaaa", ".aaaaaa...aaaaaa.", "..aaaaannnaaaaa..", ".....annnnna.....", "......knnnk......", "......nnnnn......", "......nnnnn......", "......ttttt......", "......tktkt......", ".......ttt......." };

        /// <summary>A chunky yellow star, raised toward the middle, like a token from an old 3D platformer.</summary>
        static MeshKit Token()
        {
            var kit = new MeshKit { Glow = 0.7f };
            Color gold = Look.Hex(0xFFD52E), shade = Look.Hex(0xF2A51E), light = Look.Hex(0xFFE873);
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = Corner(i), b = Corner(i + 1), middle = (a + b) / 2f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 rim = new Vector3(0f, 0f, 0.09f * side), dome = new Vector3(0f, 0f, 0.17f * side);
                    kit.Quad(a + rim, b + rim, b * 0.72f + dome, a * 0.72f + dome, new Vector3(middle.x, middle.y, side * 2f), i % 2 == 0 ? gold : light);
                    kit.Triangle(dome, a * 0.72f + dome, b * 0.72f + dome, new Vector3(0f, 0f, side), gold);
                }
                kit.Quad(a + Vector3.back * 0.09f, b + Vector3.back * 0.09f, b + Vector3.forward * 0.09f, a + Vector3.forward * 0.09f, middle, shade);
            }
            return kit;
        }

        static Vector3 Corner(int i)
        {
            float a = i * Mathf.PI / 5f, r = i % 2 == 0 ? 1.02f : 0.62f;
            return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f);
        }

        /// <summary>A pixel face for the middle of the star, on both sides of it.</summary>
        static MeshKit Face(string[] rows)
        {
            int wide = rows[0].Length, high = rows.Length;
            var kit = new MeshKit { Glow = 1f };
            for (int side = -1; side <= 1; side += 2)
            {
                kit.Place(new Vector3(0f, -0.02f, 0.19f * side));
                kit.Voxels(new Vector3Int(-1, -1, 0), new Vector3Int(wide, high, 0), 0.9f / (wide + 1), new Vector3((wide - 1) / 2f, (high - 1) / 2f, 0f), (x, y, z) =>
                {
                    char c = At(rows, x, y);
                    bool edge = c == '.' && (At(rows, x - 1, y) != '.' || At(rows, x + 1, y) != '.' || At(rows, x, y - 1) != '.' || At(rows, x, y + 1) != '.');
                    return edge ? Look.Hex(0x3A2415) : SignColor(c);
                });
            }
            return kit;
        }

        static char At(string[] rows, int x, int y)
        {
            return y < 0 || y >= rows.Length || x < 0 || x >= rows[0].Length ? '.' : rows[rows.Length - 1 - y][x];
        }

        static Color SignColor(char c)
        {
            switch (c)
            {
                case 'y': return Look.Hex(0xF07F1C);
                case 'w': return Color.white;
                case 'g': return Look.Hex(0x1A9457);
                case 'k': return Look.Hex(0x14121C);
                case 'n': return Look.Hex(0x7A4C2E);
                case 'a': return Look.Hex(0xF3D9A4);
                case 't': return Look.Hex(0xB9A79A);
                default: return Color.clear;
            }
        }

        /// <summary>Where one of them lies, counted from the middle of the patch outward.</summary>
        Vector3 Place(int i)
        {
            float a = i * 2.39996f + beat, r = Spread * Mathf.Sqrt((i + 0.4f) / size);
            float up = Needs == Needs.Moose ? Mound(r) - 0.02f : 0.03f + 0.05f * (1f - r / Spread);
            return new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
        }

        /// <summary>Height of the packed sand over a buried patch, which sinks as it is dug out.</summary>
        float Mound(float r)
        {
            float t = Mathf.Clamp01(1f - r * r / 0.81f);
            return (0.06f + 0.3f * Left / size) * Mathf.Sqrt(t);
        }

        MeshKit Pile()
        {
            var kit = new MeshKit();
            if (Needs == Needs.Moose)
            {
                Color damp = earth;
                kit.Surface = ground;
                kit.Ball(Vector3.zero, new Vector3(0.9f, 0.06f + 0.3f * Left / size, 0.9f), 20, 10, (u, v) => damp);
                kit.Surface = Surface.Plain;
            }
            // Buried things stick up out of the sand at steep angles.
            float tilt = Needs == Needs.Moose ? 38f : 8f;
            for (int i = 0; i < Left; i++)
            {
                kit.Place(Place(i), Quaternion.Euler(Mathf.Sin(i * 4.1f) * tilt, i * 77f, Mathf.Cos(i * 2.7f) * tilt), 0.88f);
                Kind.Draw(kit, i);
            }
            return kit;
        }

        /// <summary>Whether someone is at its height, so a star never pops up through a ledge overhead.</summary>
        bool SameLevel(Walker who)
        {
            return who.Position.y > Position.y - 5.5f && who.Position.y < Position.y + 6f;
        }

        /// <summary>Jumps out of its hiding place.</summary>
        public void Reveal()
        {
            if (!Hidden) return;
            Hidden = false;
            pop = 1f;
            bed.gameObject.SetActive(true);
            pile.gameObject.SetActive(true);
        }

        public bool Suits(Walker who)
        {
            return Needs == Needs.Anyone || (Needs == Needs.Duck) == (who is DuckWalker);
        }

        /// <summary>Whether someone stands next to this patch who will never be able to harvest it.</summary>
        public bool Defeats(Walker who)
        {
            Vector3 d = who.Position - Position;
            return Left > 0 && !Suits(who) && SameLevel(who) && new Vector2(d.x, d.z).magnitude < Reach + who.Radius + (Hidden ? 0.9f : 0.3f);
        }

        /// <summary>Whether someone who could dig here stands by whatever is on top.</summary>
        public bool Covered(Walker who)
        {
            Vector3 d = who.Position - Position;
            return Hidden && Suits(who) && SameLevel(who) && new Vector2(d.x, d.z).magnitude < 3.2f;
        }

        public bool Reaches(Walker who)
        {
            if (Hidden || Left == 0 || pop > 0.3f || !who.Grounded || !Suits(who)) return false;
            Vector3 d = who.Position - Position;
            return new Vector2(d.x, d.z).magnitude < Reach + who.Radius * 0.4f && Mathf.Abs(d.y) < 0.6f;
        }

        /// <summary>Takes one from the outside of the patch. It flies to whoever picked it up.</summary>
        public void TakeOne(Walker who)
        {
            Left--;
            taker = who;
            jolt = 1f;
            flights[next].From = Position + Place(Left);
            flights[next].Age = 0f;
            next = (next + 1) % flights.Length;
            UnityEngine.Object.Destroy(shape.sharedMesh);
            shape.sharedMesh = Pile().Build(Kind.Plural);
            if (Left == 0) pile.gameObject.SetActive(false);
        }

        /// <summary>How far the active character is, on the ground.</summary>
        float Distance(Walker who)
        {
            return new Vector2(who.Position.x - Position.x, who.Position.z - Position.z).magnitude;
        }

        /// <summary>Whether the star is up, or on its way up.</summary>
        public bool Showing { get { return showing; } }

        /// <summary>The star shoots up out of the ground when someone comes near, settles, and floats. It dives back down when they leave.</summary>
        void MoveStar(float time, float dt, Walker who)
        {
            // It lets go a little later than it appears, so it never flickers at the edge.
            showing = who != null && Left > 0 && SameLevel(who) && Distance(who) < (showing ? 4f : 3.3f);
            bool isDuck = who is DuckWalker;
            if (showing)
            {
                float top = Mathf.Max(isDuck ? 2.35f : 4f, Hidden ? cover + 1.2f : 0f);
                // A springy rise: it overshoots, sinks back a little and comes to rest.
                lift += ((top - height) * 130f - lift * 13f) * dt;
                height += lift * dt;
                duckFace.gameObject.SetActive(Needs == Needs.Duck || (Needs == Needs.Anyone && isDuck));
                mooseFace.gameObject.SetActive(Needs == Needs.Moose || (Needs == Needs.Anyone && !isDuck));
            }
            else
            {
                lift = Mathf.Min(lift, 0f) - 45f * dt;
                height = Mathf.Max(Buried, height + lift * dt);
                if (height <= Buried) lift = 0f;
            }
            star.gameObject.SetActive(height > Buried);
            // One quick spin on the way up, then it only sways so the face can be read.
            turn = height <= Buried ? 360f : Mathf.Lerp(turn, 0f, 1f - Mathf.Exp(-6f * dt));
            star.localPosition = Position + Vector3.up * (height + (showing ? Mathf.Sin(time * 1.9f) * 0.13f : 0f));
            star.localRotation = Quaternion.Euler(0f, Facing + turn + Mathf.Sin(time * 1.3f) * 22f, 0f);
            star.localScale = Vector3.one * 0.92f;
        }

        /// <param name="who">Whoever the player is steering, or nobody during a scene.</param>
        public void Tick(float time, float dt, Walker who)
        {
            pop = Mathf.MoveTowards(pop, 0f, dt * 1.6f);
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 6f);
            pile.localPosition = Position + Vector3.up * Mathf.Sin(pop * Mathf.PI) * 1.1f;
            pile.localScale = new Vector3(1f + jolt * 0.04f, 1f - jolt * 0.14f, 1f + jolt * 0.04f);

            MoveStar(time, dt, who);

            for (int i = 0; i < flights.Length; i++)
            {
                Flight f = flights[i];
                if (f.Age < 1f) f.Age += dt / FlyTime;
                f.Model.gameObject.SetActive(f.Age < 1f);
                if (f.Age < 1f)
                {
                    float a = taker.Figure.Heading * Mathf.Deg2Rad;
                    Vector3 to = taker.Position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * taker.Radius + Vector3.up * (taker.Radius * 0.9f + 0.3f);
                    f.Model.localPosition = Vector3.Lerp(f.From, to, f.Age * f.Age) + Vector3.up * Mathf.Sin(f.Age * Mathf.PI) * 1.1f;
                    f.Model.localRotation = Quaternion.Euler(f.Age * 420f - 40f, f.Age * 200f, 0f);
                    f.Model.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.5f, f.Age * f.Age);
                }
                flights[i] = f;
            }
        }
    }

    /// <summary>Short-lived puffs of sand, spray and feathers.</summary>
    public class Puffs
    {
        struct Bit
        {
            public Vector3 Position, Velocity;
            public float Life, Size, Fall;
        }

        readonly Transform[] models;
        readonly Bit[] bits;
        readonly Dice dice = new Dice(5);
        int next;

        public Puffs(string name, Transform parent, Look light, Color color, int count)
        {
            var kit = new MeshKit();
            kit.Ball(Vector3.zero, 0.5f, color, 8);
            Material material = light.Solid();
            models = new Transform[count];
            bits = new Bit[count];
            for (int i = 0; i < count; i++)
            {
                models[i] = kit.Spawn(name, parent, material);
                models[i].gameObject.SetActive(false);
            }
        }

        public void Burst(Vector3 at, int count, float speed, float lift, float size, float fall = 9f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = dice.Range(0f, Mathf.PI * 2f);
                bits[next] = new Bit
                {
                    Position = at,
                    Velocity = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * speed * dice.Range(0.4f, 1f) + Vector3.up * lift * dice.Range(0.5f, 1f),
                    Life = 1f, Size = size * dice.Range(0.5f, 1.2f), Fall = fall,
                };
                models[next].gameObject.SetActive(true);
                next = (next + 1) % bits.Length;
            }
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < bits.Length; i++)
            {
                if (bits[i].Life <= 0f) continue;
                bits[i].Life -= dt * 1.5f;
                bits[i].Velocity.y -= bits[i].Fall * dt;
                bits[i].Position += bits[i].Velocity * dt;
                models[i].localPosition = bits[i].Position;
                models[i].localScale = Vector3.one * Mathf.Max(0.001f, bits[i].Size * Mathf.Clamp01(bits[i].Life * 1.6f));
                if (bits[i].Life <= 0f) models[i].gameObject.SetActive(false);
            }
        }
    }
}
