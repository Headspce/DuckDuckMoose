using System;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Something big lying on top of a hotspot. Only the moose can push it out of the way.</summary>
    public class Heavy
    {
        public Vector3 Position;
        public readonly Solid Solid;
        /// <summary>Raised once, when what was underneath is clear.</summary>
        public event Action Cleared;

        readonly Stage stage;
        readonly Vector3 home;
        readonly Transform model, shade;
        readonly bool rolls;
        Vector3 velocity;
        float rocking;
        bool clear;

        Heavy(string name, MeshKit shape, float radius, bool rolls, Stage stage, Transform parent, Look light, Vector3 at)
        {
            this.stage = stage;
            this.rolls = rolls;
            home = Position = at;
            Solid = Solid.Round(at.x, at.z, radius, 99f);
            stage.Solids.Add(Solid);
            model = shape.Spawn(name, parent, light.Solid(), light.Ink());
            Material dark = light.Glass();
            dark.renderQueue = 2990;
            shade = Look.Spot(radius * 1.35f, 0.42f).Spawn(name + " shade", parent, dark);
        }

        /// <summary>Anything else that should be too heavy for a duck. Balls roll, and the rest slides.</summary>
        /// <param name="middle">For something that rolls, how high its middle sits above the ground.</param>
        public static Heavy Make(string name, MeshKit shape, float radius, bool rolls, Stage stage, Transform parent, Look light, Vector3 at, float middle = 0.95f)
        {
            return new Heavy(name, shape, radius, rolls, stage, parent, light, at) { middle = middle, turn = 0f };
        }

        /// <summary>The height it lies at, for something on a shelf above the ground.</summary>
        public float Ground = -1000f;
        /// <summary>Whether it stays put on its way to a place, such as over the edge of a cliff.</summary>
        public Func<Vector3, bool> Stops;
        public Transform Model { get { return model; } }
        public Vector3 Velocity { get { return velocity; } set { velocity = value; } }
        float middle = 0.95f, turn = 18f;

        public static Heavy Boulder(Stage stage, Transform parent, Look light, Vector3 at)
        {
            var kit = new MeshKit { Surface = Surface.Rock };
            kit.Rock(Vector3.zero, new Vector3(1.25f, 1.2f, 1.25f), Look.Hex(0x9A9286), new Dice(12), 16);
            return new Heavy("Boulder", kit, 1.1f, true, stage, parent, light, at);
        }

        /// <summary>A rowing boat lying upside down.</summary>
        public static Heavy Boat(Stage stage, Transform parent, Look light, Vector3 at)
        {
            var kit = new MeshKit { Surface = Surface.Wood };
            const int along = 18, around = 12;
            var p = new Vector3[along + 1, around + 1];
            var c = new Color[along + 1, around + 1];
            for (int i = 0; i <= along; i++)
            {
                float t = i * 2f / along - 1f, wide = 0.92f * Mathf.Pow(Mathf.Max(0f, 1f - t * t), 0.55f), high = 0.95f * (1f - 0.3f * t * t);
                for (int k = 0; k <= around; k++)
                {
                    float a = Mathf.PI * k / around, up = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f);
                    p[i, k] = new Vector3(t * 1.75f, 0.02f + high * up * Mathf.Min(1f, wide * 4f + 0.35f), -Mathf.Cos(a) * wide);
                    c[i, k] = up < 0.5f ? Look.Hex(0xF4EAD2) : Look.Hex(0xC9483C);
                }
            }
            kit.Sheet(p, c, Vector3.up);
            kit.Box(new Vector3(0f, 0.97f, 0f), new Vector3(2.7f, 0.12f, 0.1f), Look.Hex(0x8C5A3A));
            return new Heavy("Rowing boat", kit, 1.2f, false, stage, parent, light, at);
        }

        public void Butt(Vector3 at, Vector3 ahead)
        {
            Vector3 d = Position - at;
            d.y = 0f;
            if (d.magnitude < Solid.Radius + 0.9f) velocity = ahead * 5f;
        }

        public void Tick(float dt, MooseWalker moose, bool steered)
        {
            Vector3 way;
            float speed, gap;
            if (steered && moose.Leans(Position, Solid.Radius, out way, out speed, out gap)) velocity = way * speed;
            else velocity *= Mathf.Exp(-5f * dt);

            Vector3 was = Position;
            // It rolls back in from the edges, so it never ends up where the moose can't get behind it.
            if (rolls && velocity.magnitude < 6f)
            {
                float back = (stage.Shoreline == null ? stage.Back : stage.Shoreline(Position.x)) - Solid.Radius - 1.6f, front = stage.Front + Solid.Radius + 1.6f;
                if (Position.z > back) velocity.z -= 6f * dt;
                if (Position.z < front) velocity.z += 6f * dt;
            }
            Vector3 to = stage.Clear(Position + velocity * dt, Solid.Radius, 0f, Solid);
            if (Stops != null && Stops(to))
            {
                to = Position;
                velocity = Vector3.zero;
            }
            Position = new Vector3(to.x, Mathf.Max(Ground, stage.Height(to.x, to.z)), to.z);
            Solid.Center = new Vector3(Position.x, 0f, Position.z);
            Vector3 moved = Position - was;
            if (rolls) model.localRotation = Quaternion.Euler(moved.z * 48f, 0f, -moved.x * 48f) * model.localRotation;
            else
            {
                rocking += moved.magnitude;
                model.localRotation = Quaternion.Euler(Mathf.Sin(rocking * 7f) * 3f, turn, Mathf.Sin(rocking * 5f) * 3f);
            }
            model.localPosition = Position + Vector3.up * (rolls ? middle : 0f);
            shade.localPosition = Position + Vector3.up * 0.05f;

            if (clear || (Position - home).magnitude < Solid.Radius + 0.95f) return;
            clear = true;
            if (Cleared != null) Cleared();
        }
    }
}
