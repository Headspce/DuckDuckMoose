using System;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>A column of rising air. A duck with its wings out rides it up.</summary>
    public class Updraft
    {
        public Vector3 Foot;
        public float Radius, Top, Lift = 5.2f;
        /// <summary>From 0, still, to 1, blowing.</summary>
        public float Strength;

        const int Copies = 3;
        readonly Transform[] streaks = new Transform[Copies];
        readonly Material[] skins = new Material[Copies];

        public Updraft(Vector3 foot, float radius, float top, Transform parent, Look light, Color color, int seed)
        {
            Foot = foot;
            Radius = radius;
            Top = top;
            for (int i = 0; i < Copies; i++)
            {
                var dice = new Dice(seed + i);
                var kit = new MeshKit { Glow = 1f };
                Color clear = color;
                clear.a = 0f;
                for (int s = 0; s < 7; s++)
                {
                    float a = s * 0.9f + i * 0.3f, r = radius * dice.Range(0.35f, 0.95f), y = dice.Range(0f, (top - foot.y) * 0.62f), tall = dice.Range(1.2f, 2.8f), w = dice.Range(0.03f, 0.07f);
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), side = Vector3.right * w, mid = p + Vector3.up * tall * 0.5f, end = p + Vector3.up * tall;
                    kit.Quad(p - side * 0.2f, p + side * 0.2f, mid + side, mid - side, Vector3.back, clear, clear, color, color, 0f, 0f, 0f, 0f);
                    kit.Quad(mid - side, mid + side, end + side * 0.2f, end - side * 0.2f, Vector3.back, color, color, clear, clear, 0f, 0f, 0f, 0f);
                }
                skins[i] = light.Glass();
                skins[i].renderQueue = 3030;
                streaks[i] = kit.Spawn("Rising air", parent, skins[i]);
            }
        }

        /// <summary>How fast it lifts at a place.</summary>
        public float At(Vector3 p)
        {
            if (Strength < 0.3f || p.y < Foot.y - 0.6f || p.y > Top) return 0f;
            float d = new Vector2(p.x - Foot.x, p.z - Foot.z).magnitude;
            return d > Radius ? 0f : Lift * Mathf.Clamp01((Top - p.y) * 1.5f + 0.1f);
        }

        public void Tick(float time)
        {
            for (int i = 0; i < Copies; i++)
            {
                float t = Mathf.Repeat(time * 0.75f + (float)i / Copies, 1f);
                bool show = Strength > 0.02f;
                streaks[i].gameObject.SetActive(show);
                if (!show) continue;
                streaks[i].localPosition = Foot + Vector3.up * t * (Top - Foot.y) * 0.38f;
                Look.Fade(skins[i], Mathf.Sin(t * Mathf.PI) * Strength);
            }
        }
    }

    /// <summary>Something solid that moves between two places: a gate, a lift or a stone rising out of the sand.</summary>
    public class Mover
    {
        public readonly Solid Solid;
        public readonly Transform Model;
        public Vector3 From, To;
        /// <summary>Where it is headed, from 0 to 1, and how fast.</summary>
        public float Goal, Speed = 0.5f;
        public float Now { get; private set; }

        readonly float top, thick;

        /// <param name="top">How far its top is above its own place.</param>
        /// <param name="thick">How far down it reaches from its top, or 0 for all the way to the ground.</param>
        public Mover(Transform model, Solid solid, Vector3 from, Vector3 to, float top, float thick, Stage stage)
        {
            Model = model;
            Solid = solid;
            From = from;
            To = to;
            this.top = top;
            this.thick = thick;
            stage.Solids.Add(solid);
            Put(0f);
        }

        public void Put(float at)
        {
            Now = at;
            Vector3 p = Vector3.Lerp(From, To, Mathf.SmoothStep(0f, 1f, at));
            Model.localPosition = p;
            Solid.Center = new Vector3(p.x, 0f, p.z);
            Solid.Top = p.y + top;
            Solid.Bottom = thick > 0f ? Solid.Top - thick : -1000f;
        }

        public void Tick(float dt) { Put(Mathf.MoveTowards(Now, Goal, dt * Speed)); }
    }

    /// <summary>A round plate that sinks when somebody stands on it.</summary>
    public class Plate
    {
        public readonly Vector3 At;
        public bool Down { get; private set; }
        /// <summary>Whether anybody has ever stood on it.</summary>
        public bool Done { get { return once; } }
        /// <summary>Raised the first time it is pressed.</summary>
        public event Action Pressed;
        readonly Transform model;
        readonly Material glow;
        float sink;
        bool once;

        public Plate(Vector3 at, Transform parent, Look light, Color color)
        {
            At = at;
            var kit = new MeshKit { Surface = Surface.Rock };
            kit.Tube(new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.07f, 0f), 1.02f, 1f, 24, Look.Hex(0x6E675E), Look.Hex(0x8D867A));
            kit.Surface = Surface.Plain;
            kit.Glow = 0.4f;
            kit.Tube(new Vector3(0f, 0.07f, 0f), new Vector3(0f, 0.13f, 0f), 0.78f, 0.74f, 24, Look.Tone(color, 0.8f), color);
            model = kit.Spawn("Plate", parent, light.Solid(), light.Ink());
            var ring = new MeshKit { Glow = 1f };
            Color clear = color;
            clear.a = 0f;
            for (int i = 0; i < 28; i++)
            {
                float a0 = i * Mathf.PI / 14f, a1 = (i + 1) * Mathf.PI / 14f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                ring.Quad(d0, d1, d1 * 1.5f, d0 * 1.5f, Vector3.up, color, color, clear, clear, 0f, 0f, 0f, 0f);
            }
            glow = light.Glass();
            ring.Spawn("Glow", parent, glow).localPosition = at + Vector3.up * 0.09f;
        }

        public bool Under(Vector3 p) { return new Vector2(p.x - At.x, p.z - At.z).magnitude < 1.05f && Mathf.Abs(p.y - At.y) < 0.6f; }

        public void Tick(float time, float dt, bool pressed)
        {
            Down = pressed;
            sink = Mathf.MoveTowards(sink, pressed || once ? 1f : 0f, dt * 5f);
            model.localPosition = At + Vector3.down * sink * 0.1f;
            Look.Fade(glow, once ? 0.15f : 0.45f + 0.3f * Mathf.Sin(time * 3f));
            if (!pressed || once) return;
            once = true;
            if (Pressed != null) Pressed();
        }
    }

    /// <summary>A rock with a burning tail, on its way to one spot. A ring of light on the ground shows where.</summary>
    public class Meteor
    {
        public Vector3 Target;
        /// <summary>Seconds until it lands. It is resting when this is below 0.</summary>
        public float Left = -1f;
        /// <summary>How many seconds before landing the ring shows up.</summary>
        public float Warning = 2.2f;
        public event Action<Vector3> Landed;

        static readonly Vector3 From = new Vector3(-0.5f, 1f, 0.45f);
        readonly Transform body, ring;
        readonly Material tail, ringSkin;

        public Meteor(Transform parent, Look light, float size = 1f)
        {
            var kit = new MeshKit { Glow = 0.6f, Surface = Surface.Rock };
            kit.Rock(Vector3.zero, Vector3.one * 0.55f * size, Look.Hex(0x9A4A33), new Dice(4), 9);
            kit.Surface = Surface.Plain;
            kit.Glow = 1f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.1f, y = Mathf.Sin(i * 2.3f);
                kit.Ball(new Vector3(Mathf.Cos(a), y * 0.7f, Mathf.Sin(a)) * 0.36f * size, 0.2f * size, i % 2 == 0 ? Look.Hex(0xFFB13B) : Look.Hex(0xFF6A2A), 6);
            }
            body = kit.Spawn("Meteor", parent, light.Solid());
            kit = new MeshKit { Glow = 1f };
            Color clear = Look.Hex(0xFF4A2A, 0f);
            kit.Tube(Vector3.zero, new Vector3(0f, 0f, 9f * size), 0.62f * size, 0.05f, 10, Look.Hex(0xFF5A22, 0.5f), clear);
            kit.Tube(Vector3.zero, new Vector3(0f, 0f, 5.5f * size), 0.4f * size, 0.04f, 8, Look.Hex(0xFFB43C, 0.8f), Look.Hex(0xFF8A2A, 0f));
            tail = light.Glass();
            kit.Spawn("Tail", body, tail);
            kit = new MeshKit { Glow = 1f };
            Color warm = Look.Hex(0xFFB24A, 0.85f), none = Look.Hex(0xFF6A2A, 0f);
            for (int i = 0; i < 30; i++)
            {
                float a0 = i * Mathf.PI / 15f, a1 = (i + 1) * Mathf.PI / 15f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                kit.Quad(d0 * 0.86f, d1 * 0.86f, d1, d0, Vector3.up, warm);
                kit.Quad(Vector3.zero, Vector3.zero, d1 * 0.86f, d0 * 0.86f, Vector3.up, none, none, Look.Hex(0xFF8A3A, 0.4f), Look.Hex(0xFF8A3A, 0.4f), 0f, 0f, 0f, 0f);
            }
            ringSkin = light.Glass();
            ringSkin.renderQueue = 2995;
            ring = kit.Spawn("Landing spot", parent, ringSkin);
            body.localRotation = Quaternion.LookRotation(From, Vector3.forward);
            Rest();
        }

        void Rest()
        {
            body.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
        }

        public void Aim(Vector3 target, float seconds)
        {
            Target = target;
            Left = seconds;
        }

        public void Tick(float time, float dt)
        {
            if (Left < 0f) return;
            Left -= dt;
            bool falling = Left < 1.1f;
            body.gameObject.SetActive(falling);
            body.localPosition = Target + From * (Left * 34f) + Vector3.up * 0.4f;
            ring.gameObject.SetActive(Left < Warning);
            float grow = Mathf.Clamp01(1f - Left / Warning);
            ring.localPosition = Target + Vector3.up * 0.1f;
            ring.localScale = Vector3.one * Mathf.Lerp(0.7f, 2.3f, grow);
            Look.Fade(ringSkin, (0.35f + 0.65f * grow) * (0.75f + 0.25f * Mathf.Sin(time * (8f + grow * 14f))));
            if (Left > 0f) return;
            Left = -1f;
            Rest();
            if (Landed != null) Landed(Target);
        }
    }

    /// <summary>A few birds going round in the distance. One small mesh each side of the wing beat, so they cost next to nothing.</summary>
    public class Birds
    {
        readonly Transform[] ups, downs;
        readonly Vector3 middle, reach;
        readonly float speed;
        readonly bool wedge;

        /// <param name="wedge">Fly in a V, like geese, instead of wandering in circles.</param>
        public Birds(Transform parent, Look light, int count, Vector3 middle, Vector3 reach, float size, Color color, float speed = 0.16f, bool wedge = false)
        {
            this.middle = middle;
            this.reach = reach;
            this.speed = speed;
            this.wedge = wedge;
            Material skin = light.Plants(Vector3.zero, 0f);
            MeshKit up = Shape(size, color, 0.42f), down = Shape(size, color, -0.2f);
            ups = new Transform[count];
            downs = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                ups[i] = up.Spawn("Bird", parent, skin);
                downs[i] = down.Spawn("Bird", parent, skin);
            }
        }

        static MeshKit Shape(float size, Color color, float lift)
        {
            var kit = new MeshKit { Glow = 0.5f };
            kit.Tube(new Vector3(0f, 0f, -0.3f) * size, new Vector3(0f, 0f, 0.35f) * size, 0.02f * size, 0.09f * size, 5, color, color);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = new Vector3(0f, 0.03f, 0.22f) * size, b = new Vector3(0f, 0.03f, -0.1f) * size, c = new Vector3(s * 0.5f, lift, 0.12f) * size, d = new Vector3(s * 0.5f, lift, 0.3f) * size, tip = new Vector3(s * 1.05f, lift * 0.7f, 0f) * size;
                kit.Quad(a, b, c, d, Vector3.up, color);
                kit.Triangle(d, c, tip, Vector3.up, Look.Tone(color, 0.7f));
            }
            return kit;
        }

        public void Tick(float time)
        {
            for (int i = 0; i < ups.Length; i++)
            {
                Vector3 at, way;
                if (wedge)
                {
                    float t = Mathf.Repeat(time * speed, 1f);
                    int row = (i + 1) / 2, side = i % 2 == 0 ? 1 : -1;
                    at = middle + new Vector3((t * 2f - 1f) * reach.x - row * 1.9f, Mathf.Sin(time * 0.7f + i) * 0.25f, reach.z * (t * 2f - 1f) + side * row * 1.6f);
                    way = new Vector3(reach.x, 0f, reach.z);
                }
                else
                {
                    float a = time * speed * (1f + 0.13f * (i % 3)) + i * 1.9f, r = 0.55f + 0.45f * Mathf.Sin(i * 2.7f);
                    at = middle + new Vector3(Mathf.Cos(a) * reach.x * r, reach.y * Mathf.Sin(a * 0.7f + i), Mathf.Sin(a) * reach.z * r);
                    way = new Vector3(-Mathf.Sin(a) * reach.x, 0f, Mathf.Cos(a) * reach.z);
                }
                bool glide = Mathf.Sin(time * 0.6f + i * 1.7f) > 0.35f && !wedge;
                bool up = glide || Mathf.Repeat(time * 2.6f + i * 0.37f, 1f) < 0.5f;
                Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
                ups[i].gameObject.SetActive(up);
                downs[i].gameObject.SetActive(!up);
                Transform now = up ? ups[i] : downs[i];
                now.localPosition = at;
                now.localRotation = turn;
            }
        }
    }

    /// <summary>Thin pale lines that show which way the wind blows, drifting through one stretch of a level.</summary>
    public class WindLines
    {
        /// <summary>From 0, calm, to 1, blowing hard.</summary>
        public float Strength;
        const int Copies = 3;
        readonly Transform[] sheets = new Transform[Copies];
        readonly Material[] skins = new Material[Copies];
        readonly float left, right;

        public WindLines(Transform parent, Look light, float left, float right, float front, float back, Color color, int each = 9)
        {
            this.left = left;
            this.right = right;
            for (int i = 0; i < Copies; i++)
            {
                var dice = new Dice(70 + i);
                var kit = new MeshKit { Glow = 1f };
                Color clear = color;
                clear.a = 0f;
                for (int s = 0; s < each; s++)
                {
                    Vector3 at = new Vector3(dice.Range(left, right), dice.Range(0.5f, 5f), dice.Range(front, back)), last = at;
                    float loop = dice.Chance(0.4f) ? dice.Range(0.4f, 0.8f) : 0f, wide = dice.Range(0.025f, 0.05f);
                    const int parts = 9;
                    for (int k = 1; k <= parts; k++)
                    {
                        float t = (float)k / parts, turn = Mathf.Clamp01((t - 0.55f) / 0.45f) * 5.2f;
                        Vector3 p = at + new Vector3(t * 4.5f + Mathf.Sin(turn) * loop * -0.9f, Mathf.Sin(t * 4f + s) * 0.14f + (1f - Mathf.Cos(turn)) * loop, 0f);
                        Color a = Color.Lerp(clear, color, Mathf.Sin((t - 1f / parts) * Mathf.PI)), b = Color.Lerp(clear, color, Mathf.Sin(t * Mathf.PI));
                        kit.Quad(last + Vector3.down * wide, p + Vector3.down * wide, p + Vector3.up * wide, last + Vector3.up * wide, Vector3.back, a, b, b, a, 0f, 0f, 0f, 0f);
                        last = p;
                    }
                }
                skins[i] = light.Glass();
                skins[i].renderQueue = 3020;
                sheets[i] = kit.Spawn("Wind", parent, skins[i]);
            }
        }

        /// <param name="way">1 blows to the right and -1 to the left.</param>
        public void Tick(float time, float way)
        {
            for (int i = 0; i < Copies; i++)
            {
                float t = Mathf.Repeat(time * 0.7f + (float)i / Copies, 1f);
                bool show = Strength > 0.03f;
                sheets[i].gameObject.SetActive(show);
                if (!show) continue;
                sheets[i].localPosition = new Vector3((t - 0.5f) * 13f * way, 0f, 0f);
                Look.Fade(skins[i], Mathf.Sin(t * Mathf.PI) * Strength);
            }
        }
    }

    /// <summary>A few heavy pieces that fly apart once and lie where they land.</summary>
    public class Burst
    {
        readonly Transform[] bits;
        readonly Vector3[] at, speed;
        readonly float ground;
        float left;

        public Burst(MeshKit shape, int count, Transform parent, Material skin, float ground = 0f)
        {
            this.ground = ground;
            bits = new Transform[count];
            at = new Vector3[count];
            speed = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                bits[i] = shape.Spawn("Piece", parent, skin);
                bits[i].gameObject.SetActive(false);
            }
        }

        public void Go(Vector3 from, float spread, float force, Vector3 push)
        {
            left = 2.6f;
            var dice = new Dice(8);
            for (int i = 0; i < bits.Length; i++)
            {
                float a = i * 2.4f;
                at[i] = from + new Vector3(Mathf.Cos(a) * spread, dice.Range(0f, spread * 1.5f), Mathf.Sin(a) * spread);
                speed[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * force * dice.Range(0.3f, 1f) + Vector3.up * force * dice.Range(0.6f, 1.4f) + push * dice.Range(0.4f, 1f);
                bits[i].localScale = Vector3.one * dice.Range(0.35f, 1f);
                bits[i].gameObject.SetActive(true);
            }
        }

        public void Tick(float dt)
        {
            if (left <= 0f) return;
            left -= dt;
            for (int i = 0; i < bits.Length; i++)
            {
                speed[i].y -= 14f * dt;
                at[i] += speed[i] * dt;
                if (at[i].y < ground) { at[i].y = ground; speed[i] = new Vector3(speed[i].x * 0.5f, Mathf.Abs(speed[i].y) * 0.3f, speed[i].z * 0.5f); }
                bits[i].localPosition = at[i];
                bits[i].localRotation = Quaternion.Euler(at[i].x * 90f, at[i].z * 60f, at[i].y * 80f);
                // Pieces sink away so that nothing is left to trip over.
                if (left < 0.7f) bits[i].localScale = bits[i].localScale * (1f - Mathf.Min(1f, dt * 5f));
                if (left <= 0f) bits[i].gameObject.SetActive(false);
            }
        }
    }

    /// <summary>Snow that drifts down around the camera: two small meshes, however long the level is.</summary>
    public class Snowfall
    {
        const float High = 15f;
        readonly Transform[] sheets = new Transform[2];

        public Snowfall(Transform parent, Look light, int flakes = 46)
        {
            var dice = new Dice(21);
            var kit = new MeshKit { Glow = 1f };
            for (int i = 0; i < flakes; i++)
            {
                Vector3 p = new Vector3(dice.Range(-15f, 15f), dice.Range(0f, High), dice.Range(-5f, 14f));
                float s = dice.Range(0.03f, 0.075f);
                kit.Quad(p + Vector3.left * s, p + Vector3.down * s, p + Vector3.right * s, p + Vector3.up * s, Vector3.back, Look.Hex(0xFFFFFF, 0.85f));
            }
            Material skin = light.Glass();
            skin.renderQueue = 3040;
            for (int i = 0; i < 2; i++) sheets[i] = kit.Spawn("Snow", parent, skin);
        }

        public void Tick(float time, Vector3 around)
        {
            // It hangs in the world, not on the glass, and wraps round as the camera moves on.
            float x = Mathf.FloorToInt(around.x / 15f) * 15f, y = around.y - 8f;
            for (int i = 0; i < 2; i++)
                sheets[i].localPosition = new Vector3(x + (i == 0 ? 0f : 15f) + Mathf.Sin(time * 0.5f + i) * 0.7f, y + Mathf.Repeat(-time * 0.8f - y + i * High * 0.5f, High) - High * 0.5f, 0f);
        }
    }

    /// <summary>A cloud that throws a duck back up, and dips when it does.</summary>
    public class Bouncer
    {
        public readonly Solid Solid;
        public readonly Transform Model;
        public Vector3 At;
        /// <summary>How fast it throws a duck up, and how fast if the player holds on.</summary>
        public float Up = 8.4f, High = 10.4f;
        /// <summary>How far and how fast it drifts from side to side.</summary>
        public Vector3 Drift;
        public float Pace = 0.5f;
        public int Bounces;
        float dip, speed, phase;

        public Bouncer(Vector3 at, float wide, float deep, Transform parent, Material skin, int seed, Color top, Color under, Stage stage)
        {
            At = at;
            phase = seed * 1.3f;
            Model = Props.Cloud(wide, deep, new Dice(seed), top, under).Spawn("Cloud", parent, skin);
            Solid = Solid.Box(-wide * 0.92f, wide * 0.92f, -deep * 0.92f, deep * 0.92f, at.y);
            stage.Solids.Add(Solid);
            Tick(0f, 0f);
        }

        public float Throw(bool held)
        {
            Bounces++;
            speed = -7f;
            return held ? High : Up;
        }

        public void Tick(float time, float dt)
        {
            speed += (-dip * 160f - speed * 9f) * dt;
            dip += speed * dt;
            Vector3 p = At + Drift * Mathf.Sin(time * Pace + phase) + Vector3.up * (0.08f * Mathf.Sin(time * 0.9f + phase));
            Solid.Center = new Vector3(p.x, 0f, p.z);
            Solid.Top = p.y;
            Solid.Bottom = p.y - 0.9f;
            Model.localPosition = p + Vector3.up * (dip + 0.05f);
            Model.localScale = new Vector3(1f - dip * 0.25f, 1f + dip * 0.6f, 1f - dip * 0.25f);
        }
    }
}
