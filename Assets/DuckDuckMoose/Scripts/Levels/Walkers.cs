using System;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>A character that walks around a stage. Tell it what to do with Controls, then call Tick.</summary>
    public abstract class Walker
    {
        public PlayerControls Controls;
        public Vector3 Position;
        public Vector3 Velocity;
        public bool Grounded { get; protected set; }
        public Solid Standing { get; protected set; }
        public PaperFigure Figure { get; protected set; }
        /// <summary>For scenes: when set, this replaces the usual drawing.</summary>
        public int? ForcedRow;
        public float ForcedLean;
        /// <summary>For scenes: held in place by the story, so it is only drawn.</summary>
        public bool Puppet;
        /// <summary>For scenes: walks here by itself until it arrives.</summary>
        public Vector3? WalkTo;

        public abstract float Radius { get; }
        protected abstract float Speed { get; }
        protected abstract float Step { get; }

        protected readonly Stage Stage;
        protected float Stride;
        /// <summary>1 just after picking something up, falling to 0.</summary>
        protected float Peck;
        int pecks;
        /// <summary>Busy enough with picking something up that it stands still.</summary>
        public bool Collecting { get { return Peck > 0.5f; } }

        /// <summary>One dip of the head for one thing picked up. Fast tapping just restarts it.</summary>
        public void PickUp(Vector3 over)
        {
            Over = over;
            Peck = 1f;
            pecks++;
        }

        /// <summary>A little rock from side to side, so every tap looks different from the last.</summary>
        protected float PeckLean { get { return (pecks % 2 == 0 ? 1f : -1f) * Mathf.Sin(Peck * Mathf.PI) * 5f; } }
        /// <summary>The body dips at the start of each tap.</summary>
        protected float PeckDip { get { return Mathf.Sin(Mathf.Clamp01(Peck * 1.6f - 0.6f) * Mathf.PI) * 0.13f; } }

        /// <summary>Where it stands while it picks things up.</summary>
        public Vector3 Over;
        /// <summary>Makes it walk faster, so a companion can catch up.</summary>
        public float Haste = 1f;

        void SettlePeck(float dt)
        {
            Peck = Mathf.MoveTowards(Peck, 0f, dt / 0.3f);
            if (!Collecting) return;
            float slide = 1f - Mathf.Exp(-14f * dt);
            Position.x = Mathf.Lerp(Position.x, Over.x, slide);
            Position.z = Mathf.Lerp(Position.z, Over.z, slide);
        }
        float drawnHeight;
        readonly Transform shade;
        readonly Material shadeMaterial;

        protected Walker(Stage stage, Transform parent, Look light, PaperFigure figure, float shadeSize)
        {
            Stage = stage;
            Figure = figure;
            figure.Root.SetParent(parent, false);
            shadeMaterial = light.Glass();
            // Before the sea, so that shadows on the seabed stay under water.
            shadeMaterial.renderQueue = 2990;
            shade = Look.Spot(shadeSize, 0.36f).Spawn("Shade", parent, shadeMaterial);
        }

        public void Place(Vector3 at, float heading)
        {
            Position = at;
            Velocity = Vector3.zero;
            drawnHeight = at.y;
            Figure.Face(heading);
        }

        public void Face(Vector3 target)
        {
            Vector3 d = target - Position;
            if (Mathf.Abs(d.x) + Mathf.Abs(d.z) > 0.01f) Figure.Face(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        }

        protected void Move(float dt, float speed)
        {
            speed *= Haste;
            SettlePeck(dt);
            Vector2 want = Controls.Direction;
            if (WalkTo.HasValue)
            {
                Vector3 d = WalkTo.Value - Position;
                want = new Vector2(d.x, d.z);
                if (want.magnitude < 0.12f)
                {
                    WalkTo = null;
                    want = Vector2.zero;
                }
                else want = Vector2.ClampMagnitude(new Vector2(d.x * 100f, d.z * 100f), 1f);
            }
            if (want.magnitude > 0.25f) Figure.Face(Mathf.Atan2(want.x, want.y) * Mathf.Rad2Deg);
            float grip = 1f - Mathf.Exp(-(Grounded ? 14f : 6f) * dt);
            Velocity.x = Mathf.Lerp(Velocity.x, want.x * speed, grip);
            Velocity.z = Mathf.Lerp(Velocity.z, want.y * speed, grip);
            Position.x += Velocity.x * dt;
            Position.z += Velocity.z * dt;
            air = Stage.Breeze == null ? Vector3.zero : Stage.Breeze(this);
            Position.x += air.x * dt;
            Position.z += air.z * dt;
            Stride += new Vector2(Velocity.x, Velocity.z).magnitude * dt;
        }

        /// <summary>The wind where it stands.</summary>
        protected Vector3 air;

        Solid carrier;
        Vector3 carrierWas;

        /// <summary>How far the thing under its feet moved, such as the floating ball.</summary>
        protected Vector3 Carried()
        {
            if (Standing == null)
            {
                carrier = null;
                return Vector3.zero;
            }
            Vector3 moved = carrier == Standing ? Standing.Center - carrierWas : Vector3.zero;
            carrier = Standing;
            carrierWas = Standing.Center;
            moved.y = 0f;
            return moved.magnitude < 0.5f ? moved : Vector3.zero;
        }

        /// <summary>Slides along the edge of anywhere it will not go.</summary>
        protected Vector3 Keep(Vector3 was, Vector3 to)
        {
            // Judged from where it stood before this step.
            Position = was;
            if (Stage.Refuses == null || !Stage.Refuses(this, to)) return to;
            Vector3 x = new Vector3(to.x, to.y, was.z), z = new Vector3(was.x, to.y, to.z);
            if (!Stage.Refuses(this, x)) return x;
            return !Stage.Refuses(this, z) ? z : new Vector3(was.x, to.y, was.z);
        }

        /// <summary>A lowest height to stand at, for something that floats.</summary>
        protected float Afloat = -100f;

        protected void Settle(float dt)
        {
            Solid on;
            float floor = Mathf.Max(Stage.Floor(Position, Step, out on), Afloat);
            if (Grounded && Position.y - floor < 0.25f && Velocity.y <= 0f)
            {
                // Follow slopes and small steps without leaving the ground.
                Position.y = floor;
                Velocity.y = 0f;
                Standing = on;
                return;
            }
            Position.y += Velocity.y * dt;
            Grounded = Position.y <= floor && Velocity.y <= 0f;
            Standing = Grounded ? on : null;
            if (!Grounded) return;
            Position.y = floor;
            Velocity.y = 0f;
            float up = Stage.Spring == null ? 0f : Stage.Spring(this, on);
            if (up <= 0f) return;
            Velocity.y = up;
            Grounded = false;
            Standing = null;
        }

        protected void Draw(float dt, float cameraYaw, int row, float lean, float bend, float squash, float edgeOn)
        {
            // Tall steps are felt at once but drawn as a quick climb.
            drawnHeight = Position.y > drawnHeight + 0.02f && Grounded ? Mathf.Lerp(drawnHeight, Position.y, 1f - Mathf.Exp(-13f * dt)) : Position.y;
            Figure.Root.localPosition = new Vector3(Position.x, drawnHeight, Position.z);
            Figure.Pose(dt, cameraYaw, ForcedRow ?? row, lean + ForcedLean, bend, squash, edgeOn);
            Solid on;
            float floor = Stage.Floor(Position, Step, out on);
            shade.localPosition = new Vector3(Position.x, floor + 0.05f, Position.z);
            shade.localScale = Vector3.one * Mathf.Clamp(1f - (Position.y - floor) * 0.16f, 0.35f, 1f);
            Look.Fade(shadeMaterial, (1f - edgeOn * 0.7f) * Mathf.Clamp01(1.3f - (Position.y - floor) * 0.12f));
        }

        /// <summary>For somebody who is not there yet.</summary>
        public void Show(bool here)
        {
            Figure.Root.gameObject.SetActive(here);
            shade.gameObject.SetActive(here);
        }

        public abstract void Tick(float time, float dt, float cameraYaw);
    }

    /// <summary>Light and quick. Hops, glides on its wings, floats on water,
    /// and turns edge-on to slip through narrow gaps.</summary>
    public class DuckWalker : Walker
    {
        const float Pixel = 0.026f;
        const float HopSpeed = 6.7f, Gravity = 16.5f, GlideFall = 1.5f;

        /// <summary>Raised when the duck drops into water, with the place it went in.</summary>
        public event Action<Vector3> Splashed;
        public event Action<Solid> Landed;

        public override float Radius { get { return edgeOn > 0.5f ? 0.1f : 0.42f; } }
        protected override float Speed { get { return Floating ? 3f : edgeOn > 0.5f ? 2.4f : 4.3f; } }
        protected override float Step { get { return 0.18f; } }
        public bool Sideways { get { return edgeOn > 0.5f; } }
        /// <summary>Sitting on water. It can paddle, but not hop, until it is back on land.</summary>
        public bool Floating { get; private set; }
        public bool Gliding { get; private set; }

        // How deep a floating duck sits: the legs are under, the body is not.
        const float Draught = 0.3f;

        readonly Ripples ripples;
        float edgeOn, landing, paddle;

        public DuckWalker(Stage stage, Transform parent, Look light)
            : base(stage, parent, light, new PaperFigure("Mallard", Duck.Drawings, Duck.Cell, Duck.Rows, Duck.FeetAt, Pixel, 0.07f, false), 0.5f)
        {
            ripples = new Ripples(parent, light);
        }

        public override void Tick(float time, float dt, float cameraYaw)
        {
            if (Puppet)
            {
                Draw(dt, cameraYaw, Duck.StandRow, 0f, Mathf.Sin(time * 14f) * 0.06f, 1f, 0f);
                return;
            }
            // It cannot open up again while it is still inside a gap.
            bool thin = Controls.Sideways || (Sideways && Stage.Blocked(Position, 0.36f, Step));
            edgeOn = Mathf.MoveTowards(edgeOn, thin ? 1f : 0f, dt * 7f);

            Vector3 was = Position;
            Move(dt, Speed);
            if (Sideways) FindSlot(dt);
            Position = Keep(was, Position);
            Position += Carried();
            Position = Stage.Clear(Position, Radius, Step);

            bool overWater = Stage.Height(Position.x, Position.z) < Stage.Sea - Draught;
            Afloat = overWater ? Stage.Sea - Draught + Look.Wave(Position.x, Position.z, time) * 0.04f : -100f;

            if (Controls.Act && Grounded && !Floating)
            {
                Velocity.y = HopSpeed;
                Grounded = false;
            }
            bool wasUp = !Grounded;
            Velocity.y -= Gravity * dt;
            // Rising air carries it up for as long as its wings are out.
            bool rising = air.y > 0f && !Grounded && Controls.ActHeld && !Sideways;
            bool gliding = rising || (!Grounded && Controls.ActHeld && !Sideways && Velocity.y < 0f);
            Gliding = gliding;
            if (rising) Velocity.y = Mathf.MoveTowards(Velocity.y + Gravity * dt, air.y, 26f * dt);
            else if (gliding) Velocity.y = Mathf.Max(Velocity.y, -GlideFall);
            Settle(dt);
            bool wasFloating = Floating;
            Floating = Grounded && overWater && Standing == null;
            if (Floating && !wasFloating && Splashed != null) Splashed(Position);
            if (Grounded && wasUp && !Floating)
            {
                landing = 1f;
                if (Landed != null) Landed(Standing);
            }

            landing = Mathf.MoveTowards(landing, 0f, dt * 5f);
            float pace = new Vector2(Velocity.x, Velocity.z).magnitude;
            int row = Duck.StandRow;
            paddle += dt * (pace > 0.4f ? 2.6f : 0.8f);
            float lean = 0f, bend = Mathf.Sin(time * 1.6f) * 0.03f, squash = 1f + Mathf.Sin(time * 3.2f) * 0.014f - landing * 0.16f;
            if (!Grounded)
            {
                // Wings held wide on a glide, with a lazy beat now and then.
                row = !gliding ? Duck.Flap(time) : GlideRow(Mathf.Repeat(time * 2.2f, 1f));
                bend = Mathf.Sin(time * 14f) * 0.1f;
                lean = -Mathf.Clamp(Velocity.y, -3f, 4f) * 3f * -Mathf.Sin(Figure.Seen * Mathf.Deg2Rad);
            }
            else if (Floating)
            {
                // The feet push back in turn, slowly at rest and fast when it is going somewhere.
                float kick = Mathf.Repeat(paddle, 1f);
                row = kick < 0.4f ? Duck.FirstKickRow : kick < 0.5f ? Duck.StandRow : kick < 0.9f ? Duck.SecondKickRow : Duck.StandRow;
                lean = Mathf.Sin(time * 2f) * 3f + (pace > 0.4f ? Mathf.Sin(time * 7f) * 3f : 0f);
            }
            else if (Peck > 0f)
            {
                row = Duck.PeckRow;
                lean = PeckLean;
                squash -= PeckDip;
            }
            else if (pace > 0.5f)
            {
                row = Mathf.FloorToInt(Stride * 3.6f) % 2 == 0 ? Duck.FirstStepRow : Duck.SecondStepRow;
                lean = Mathf.Sin(Stride * 3.6f * Mathf.PI) * 7f; // waddle
            }
            ripples.Tick(dt, new Vector3(Position.x, Stage.Sea + 0.07f, Position.z), Floating, pace);
            Draw(dt, cameraYaw, row, lean, bend, squash, edgeOn);
        }

        static int GlideRow(float beat)
        {
            return beat < 0.6f ? 2 : beat < 0.72f ? 1 : beat < 0.88f ? 0 : 1;
        }

        /// <summary>Throws it into the air, for clouds that spring and wind that lifts.</summary>
        public void Launch(float up)
        {
            Velocity.y = up;
            Grounded = false;
            Standing = null;
        }

        /// <summary>Lines the duck up with a gap it is walking into, so nobody has to be pixel perfect.</summary>
        void FindSlot(float dt)
        {
            foreach (Slot slot in Stage.Slots)
            {
                if (Mathf.Abs(Position.x - slot.X) > 1f || Mathf.Abs(Position.z - slot.Z) > 1.2f || Mathf.Abs(Controls.Direction.y) < 0.3f) continue;
                Position.x = Mathf.MoveTowards(Position.x, slot.X, dt * 3.5f);
            }
        }

    }

    /// <summary>Rings that spread out around a floating duck.</summary>
    public class Ripples
    {
        const int Count = 4;
        readonly Transform[] rings = new Transform[Count];
        readonly Material[] materials = new Material[Count];
        readonly float[] ages = new float[Count];
        float wait;
        int next;

        public Ripples(Transform parent, Look light)
        {
            var kit = new MeshKit { Glow = 1f };
            Color line = Look.Hex(0xF2FCFF, 0.75f), clear = Look.Hex(0xF2FCFF, 0f);
            const int sides = 32;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0) * 0.8f), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1) * 0.8f);
                kit.Quad(d0 * 0.8f, d1 * 0.8f, d1 * 0.93f, d0 * 0.93f, Vector3.up, clear, clear, line, line, 0f, 0f, 0f, 0f);
                kit.Quad(d0 * 0.93f, d1 * 0.93f, d1, d0, Vector3.up, line, line, clear, clear, 0f, 0f, 0f, 0f);
            }
            for (int i = 0; i < Count; i++)
            {
                materials[i] = light.Glass();
                materials[i].renderQueue = 3010; // on top of the water
                rings[i] = kit.Spawn("Ripple", parent, materials[i]);
                rings[i].gameObject.SetActive(false);
                ages[i] = 1f;
            }
        }

        public void Tick(float dt, Vector3 at, bool floating, float pace)
        {
            wait -= dt;
            if (floating && wait <= 0f)
            {
                rings[next].localPosition = at;
                rings[next].gameObject.SetActive(true);
                ages[next] = 0f;
                next = (next + 1) % Count;
                wait = pace > 0.4f ? 0.36f : 0.9f;
            }
            for (int i = 0; i < Count; i++)
            {
                if (ages[i] >= 1f) continue;
                ages[i] += dt / 1.35f;
                rings[i].localScale = Vector3.one * Mathf.Lerp(0.45f, 1.5f, ages[i]);
                Look.Fade(materials[i], Mathf.Clamp01(1f - ages[i]));
                if (ages[i] >= 1f) rings[i].gameObject.SetActive(false);
            }
        }
    }

    /// <summary>Heavy and strong. Pushes, headbutts and wades. Cut from thicker card than the duck.</summary>
    public class MooseWalker : Walker
    {
        public const string Drawings = "MoosePaper";
        public const int Cell = 168, Rows = 8, FeetAt = 18;
        // Rows of the drawings from the bottom up.
        public const int SunbatheRow = 0, ButtRow = 1, SecondStepRow = 2, FirstStepRow = 3, StandRow = 4, GrazeRow = 5, FirstPushRow = 6, SecondPushRow = 7;
        const float ButtTime = 0.55f;

        /// <summary>Raised at the moment a headbutt connects, with the point just in front of the antlers.</summary>
        public event Action<Vector3, Vector3> Butted;

        public override float Radius { get { return 0.7f; } }
        protected override float Speed { get { return Pushing ? 2.3f : 3.5f; } }
        // Out of the water it can heave itself over a ledge that stops the duck.
        protected override float Step { get { return Position.y < Stage.Sea - 0.3f ? Stage.Heave : 0.3f; } }
        /// <summary>Whether it is leaning into something. Whatever is being pushed calls Push every frame.</summary>
        public bool Pushing { get { return pushing > 0f; } }
        public bool HeadDown { get { return Pushing || Butting; } }

        public void Push()
        {
            // Holds a moment past the last contact, so the head never bobs while the thing rolls.
            pushing = 0.18f;
        }

        /// <summary>Whether it is walking into something heavy and round. Holds the push if it is.</summary>
        public bool Leans(Vector3 at, float radius, out Vector3 way, out float speed, out float gap)
        {
            way = at - Position;
            way.y = 0f;
            gap = way.magnitude - radius - Radius;
            way = way.normalized;
            speed = Velocity.x * way.x + Velocity.z * way.z;
            float wish = Controls.Direction.x * way.x + Controls.Direction.y * way.z;
            // Once they touch, a little daylight between them does not count as letting go.
            if (gap > (Pushing ? 0.3f : 0.06f) || wish < 0.3f || speed < 0.1f) return false;
            Push();
            return true;
        }

        public bool Butting { get { return butt > 0f; } }

        float butt, pushing;
        bool struck;

        public MooseWalker(Stage stage, Transform parent, Look light)
            : base(stage, parent, light, new PaperFigure("Moose", Drawings, Cell, Rows, FeetAt, 0.026f, 0.17f, false, 3f), 1.05f)
        {
        }

        /// <summary>The direction it faces, on the ground.</summary>
        public Vector3 Ahead
        {
            get { float a = Figure.Heading * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); }
        }

        public override void Tick(float time, float dt, float cameraYaw)
        {
            if (Puppet)
            {
                Draw(dt, cameraYaw, StandRow, 0f, 0f, 1f + Mathf.Sin(time * 1.6f) * 0.012f, 0f);
                return;
            }
            if (Controls.Act && butt <= 0f && Grounded)
            {
                butt = 1f;
                struck = false;
            }
            pushing -= dt;
            if (Controls.Direction.magnitude < 0.25f && !WalkTo.HasValue) pushing = 0f;
            float lunge = 0f;
            if (butt > 0f)
            {
                butt = Mathf.MoveTowards(butt, 0f, dt / ButtTime);
                Controls.Direction = Vector2.zero;
                lunge = butt > 0.7f ? -0.6f : butt > 0.4f ? 6f : 0f;
                if (!struck && butt < 0.5f)
                {
                    struck = true;
                    if (Butted != null) Butted(Position + Ahead * 1.35f, Ahead);
                }
            }
            Vector3 was = Position;
            Move(dt, Speed);
            Position += Ahead * lunge * dt;
            Position = Keep(was, Position);
            Position += Carried();
            Position = Stage.Clear(Position, Radius, Step);
            Velocity.y -= 16.5f * dt;
            Settle(dt);

            float pace = new Vector2(Velocity.x, Velocity.z).magnitude;
            int row = StandRow;
            float lean = 0f, squash = 1f + Mathf.Sin(time * 2.1f) * 0.01f;
            if (Butting) row = ButtRow;
            else if (pace > 0.4f)
            {
                bool first = Mathf.FloorToInt(Stride * 1.9f) % 2 == 0;
                row = Pushing ? (first ? FirstPushRow : SecondPushRow) : first ? FirstStepRow : SecondStepRow;
                lean = Mathf.Sin(Stride * 1.9f * Mathf.PI) * (Pushing ? 0.8f : 2.2f);
            }
            else if (Pushing) row = ButtRow;
            if (Peck > 0f && !HeadDown)
            {
                row = GrazeRow;
                lean = PeckLean * 0.5f;
                squash -= PeckDip * 0.6f;
            }
            Draw(dt, cameraYaw, row, lean, Mathf.Sin(time * 1.1f) * 0.006f, squash, 0f);
        }
    }
}
