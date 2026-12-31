using System;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Too heavy for a duck. The moose pushes it into the pool, where it floats and makes a stepping stone.</summary>
    public class BeachBall
    {
        const float Radius = 0.9f;

        public Vector3 Position;
        public bool Floating { get; private set; }
        public readonly Solid Solid;
        public event Action<Vector3> Splashed;

        readonly Stage stage;
        readonly Transform ball, shade;
        readonly Vector3 rest;
        readonly float shore;
        Vector3 velocity;
        float dip, dipSpeed;

        /// <param name="shore">Where the sand ends, on the way to the right.</param>
        /// <param name="rest">Where it floats once it is in the water.</param>
        public BeachBall(Stage stage, Transform parent, Look light, Vector3 start, float shore, Vector3 rest)
        {
            this.stage = stage;
            this.shore = shore;
            this.rest = rest;
            Position = start + Vector3.up * Radius;
            Solid = Solid.Round(start.x, start.z, Radius * 0.85f, 1.7f);
            stage.Solids.Add(Solid);
            ball = Model(Radius).Spawn("Beach ball", parent, light.Solid(), light.Ink());
            Material dark = light.Glass();
            dark.renderQueue = 2990;
            shade = Look.Spot(0.85f, 0.4f).Spawn("Ball shade", parent, dark);
        }

        /// <summary>The same striped ball that sits on the level select screen.</summary>
        static MeshKit Model(float r)
        {
            Color[] stripes = { Look.Hex(0xF2433D), Look.Hex(0xFFFFFF), Look.Hex(0xFFD43B), Look.Hex(0xFFFFFF), Look.Hex(0x3B9BF0), Look.Hex(0xFFFFFF) };
            var kit = new MeshKit();
            for (int s = 0; s < 6; s++)
                for (int i = 0; i < 10; i++)
                    for (int k = 0; k < 32; k++)
                    {
                        float a0 = (s + i / 10f) * Mathf.PI / 3f, a1 = (s + (i + 1) / 10f) * Mathf.PI / 3f;
                        float b0 = (k / 32f - 0.5f) * Mathf.PI, b1 = ((k + 1) / 32f - 0.5f) * Mathf.PI;
                        Vector3 p = Around(a0, b0), q = Around(a1, b0), u = Around(a1, b1), v = Around(a0, b1);
                        kit.Quad(p * r, q * r, u * r, v * r, p + q + u + v, k < 2 || k > 29 ? Color.white : stripes[s]);
                    }
            return kit;
        }

        static Vector3 Around(float a, float b)
        {
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
        }

        public void Butt(Vector3 at, Vector3 ahead)
        {
            Vector3 d = Position - at;
            d.y = 0f;
            if (!Floating && d.magnitude < Radius + 0.75f) velocity = (ahead + d.normalized * 0.4f).normalized * 7.5f;
        }

        /// <summary>Lets the moose push it. A moose nobody is steering walks around it instead.</summary>
        void Push(MooseWalker moose, bool steered)
        {
            Vector3 way;
            float speed, gap;
            if (Floating || !steered || !moose.Leans(Position, Solid.Radius, out way, out speed, out gap)) return;
            // Rolls along with the antlers instead of being knocked ahead. A headbutt still sends it flying.
            float ahead = Vector3.Dot(velocity, way);
            if (ahead < speed || gap < 0.15f) velocity += way * (speed - ahead);
        }

        public void Tick(float time, float dt, MooseWalker moose, bool steered, DuckWalker duck)
        {
            Push(moose, steered);
            Vector3 was = Position;
            if (Floating)
            {
                velocity.x += ((rest.x - Position.x) * 2.2f - velocity.x * 1.9f) * dt;
                velocity.z += ((rest.z - Position.z) * 2.2f - velocity.z * 1.9f) * dt;
                Position += new Vector3(velocity.x, 0f, velocity.z) * dt;
                bool loaded = duck.Standing == Solid;
                dipSpeed += ((loaded ? -0.13f : 0f) - dip) * 60f * dt - dipSpeed * 5f * dt;
                dip += dipSpeed * dt;
                float level = stage.Sea + 0.5f + dip + Look.Wave(Position.x, Position.z, time) * 0.05f;
                Position.y = Mathf.Lerp(Position.y, level, 1f - Mathf.Exp(-6f * dt));
                Solid.Radius = 0.72f;
                Solid.Top = Position.y + 0.76f;
            }
            else
            {
                if (!moose.Pushing) velocity *= Mathf.Exp(-1.6f * dt);
                // The sand slopes in a little at the edges, so the ball never gets stuck where the moose can't reach.
                if (Position.z > stage.Back - 1.9f) velocity.z -= 3.5f * dt;
                if (Position.z < stage.Front + 1.9f) velocity.z += 3.5f * dt;
                if (Position.x < 9.6f) velocity.x += 3.5f * dt;
                Position += velocity * dt;
                Vector3 flat = new Vector3(Position.x, 0f, Position.z);
                Vector3 clear = stage.Clear(flat, Radius, 0f, Solid);
                if ((clear - flat).sqrMagnitude > 1e-6f)
                {
                    Vector3 n = (clear - flat).normalized;
                    velocity -= n * Mathf.Min(0f, Vector3.Dot(velocity, n)) * 1.4f;
                    Position = new Vector3(clear.x, Position.y, clear.z);
                }
                Position.y = Mathf.Max(stage.Height(Position.x, Position.z), stage.Sea) + Radius;
                if (Position.x > shore)
                {
                    Floating = true;
                    velocity.x = Mathf.Max(velocity.x, 1.5f);
                    if (Splashed != null) Splashed(new Vector3(Position.x + 0.6f, stage.Sea, Position.z));
                }
            }
            Solid.Center = new Vector3(Position.x, 0f, Position.z);

            Vector3 moved = (Position - was) * (Mathf.Rad2Deg / Radius * (Floating ? 0.35f : 1f));
            ball.localRotation = Quaternion.Euler(moved.z, 0f, -moved.x) * ball.localRotation;
            ball.localPosition = Position;
            shade.localPosition = new Vector3(Position.x, stage.Height(Position.x, Position.z) + 0.05f, Position.z);
        }
    }
}
