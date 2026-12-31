using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>The child or Gramps. Walks around the house and up and down its stairs, and can find the way anywhere.</summary>
    public class HousePerson : Walker
    {
        // Rows of the drawings from the bottom up. The second and third differ: the child reaches and crouches,
        // and Gramps peers and covers his eyes.
        public const int SitRow = 0, ReachRow = 1, PeerRow = 1, CrouchRow = 2, CountRow = 2, SecondStepRow = 3, FirstStepRow = 4, StandRow = 5;

        readonly StoryHouse house;
        readonly Stage stage;
        readonly Queue<Vector3> route = new Queue<Vector3>();
        readonly float radius, pace, stepsPerUnit, waddle;
        int level = -1;
        float stuck;

        public override float Radius { get { return radius; } }
        protected override float Speed { get { return pace * Hurry; } }
        protected override float Step { get { return 0.3f; } }
        /// <summary>Multiplies the walking speed.</summary>
        public float Hurry = 1f;
        /// <summary>For scenes: below 1 squeezes down to fit under something.</summary>
        public float Tuck = 1f;
        public bool Travelling { get { return route.Count > 0 || WalkTo.HasValue; } }
        public int Level { get { return StoryHouse.LevelOf(Position.y); } }

        HousePerson(StoryHouse house, Stage stage, Transform parent, PaperFigure figure, float radius, float pace, float stepsPerUnit, float waddle)
            : base(stage, parent, house.Warm, figure, radius * 1.15f)
        {
            this.house = house;
            this.stage = stage;
            this.radius = radius;
            this.pace = pace;
            this.stepsPerUnit = stepsPerUnit;
            this.waddle = waddle;
            stage.Height = (x, z) => StoryHouse.FloorAt(Position.y, x, z);
        }

        public static HousePerson Child(StoryHouse house, Transform parent)
        {
            return new HousePerson(house, new Stage(), parent, new PaperFigure("Child", "ChildPaper", 80, 6, 10f, 0.0255f, 0.06f, false), 0.3f, 3.7f, 2.9f, 6f);
        }

        public static HousePerson Gramps(StoryHouse house, Transform parent)
        {
            return new HousePerson(house, new Stage(), parent, new PaperFigure("Gramps", "GrampsPaper", 128, 6, 13f, 0.0245f, 0.09f, false), 0.36f, 2.7f, 1.7f, 3f);
        }

        /// <summary>Walks somewhere, using the stairs when it is on another floor.</summary>
        public void Travel(Vector3 to)
        {
            route.Clear();
            WalkTo = null;
            stuck = 0f;
            const float low = StoryHouse.StairLow - 0.42f, high = StoryHouse.StairHigh + 0.55f, lane = 1.62f, aisle = StoryHouse.Aisle;
            int now = Level, goal = StoryHouse.LevelOf(to.y);
            bool onStairs = Position.z > StoryHouse.StairFront && Position.x > StoryHouse.StairLow && Position.x < StoryHouse.StairHigh;
            if (onStairs)
            {
                // Finish the staircase it is already on.
                bool up = goal * StoryHouse.Storey > Position.y;
                float climb = (Position.x - StoryHouse.StairLow) / (StoryHouse.StairHigh - StoryHouse.StairLow);
                int bottom = Mathf.RoundToInt(Position.y / StoryHouse.Storey - climb);
                now = up ? bottom + 1 : bottom;
                route.Enqueue(new Vector3(up ? high : low, 0f, lane));
                route.Enqueue(new Vector3(up ? high : low, 0f, aisle));
            }
            else if (Mathf.Abs(Position.x - to.x) > 0.9f || now != goal) route.Enqueue(new Vector3(Position.x, 0f, aisle));
            for (; now != goal; now += goal > now ? 1 : -1)
            {
                float start = goal > now ? low : high, end = goal > now ? high : low;
                bool there = route.Count == 1 && Position.z > aisle + 0.15f && Mathf.Abs(Position.x - start) < 0.3f;
                if (there) route.Clear();
                else route.Enqueue(new Vector3(start, 0f, aisle));
                route.Enqueue(new Vector3(start, 0f, lane));
                route.Enqueue(new Vector3(end, 0f, lane));
                route.Enqueue(new Vector3(end, 0f, aisle));
            }
            if (route.Count > 0) route.Enqueue(new Vector3(to.x, 0f, aisle));
            route.Enqueue(to);
        }

        public void Stop()
        {
            route.Clear();
            WalkTo = null;
        }

        public override void Tick(float time, float dt, float cameraYaw)
        {
            if (Puppet)
            {
                Draw(dt, cameraYaw, StandRow, 0f, 0f, Tuck + Mathf.Sin(time * 2f) * 0.01f, 0f);
                return;
            }
            if (Level != level)
            {
                level = Level;
                house.Enter(stage, level);
            }
            if (!WalkTo.HasValue && route.Count > 0) WalkTo = route.Dequeue();
            Vector3 was = Position;
            Move(dt, Speed);
            Position = stage.Clear(Position, Radius, Step);
            Velocity.y -= 16.5f * dt;
            Settle(dt);

            // Never let the story stall because someone is caught on a chair leg.
            if (WalkTo.HasValue)
            {
                stuck = (Position - was).magnitude < 0.2f * dt ? stuck + dt : 0f;
                if (stuck > 0.6f)
                {
                    stuck = 0f;
                    WalkTo = null;
                }
            }

            float speed = new Vector2(Velocity.x, Velocity.z).magnitude;
            int row = StandRow;
            float lean = 0f;
            if (speed > 0.4f)
            {
                row = Mathf.FloorToInt(Stride * stepsPerUnit) % 2 == 0 ? FirstStepRow : SecondStepRow;
                lean = Mathf.Sin(Stride * stepsPerUnit * Mathf.PI) * waddle;
            }
            Draw(dt, cameraYaw, row, lean, Mathf.Sin(time * 1.3f) * 0.01f, 1f + Mathf.Sin(time * 2.4f) * 0.01f, 0f);
        }
    }
}
