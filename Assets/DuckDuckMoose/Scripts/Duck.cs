using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>The mallard on the level select screen. It flies from puck to puck.</summary>
    public class Duck
    {
        public const string Drawings = "MallardPaper";
        public const int Cell = 76;           // pixels in one drawing
        public const int FeetAt = 10;         // pixels between the bottom of a drawing and the feet
        public const int Rows = 9;
        // Rows of the drawings from the bottom up: wings down, level, raised, then standing, two steps, two kicks for swimming, and a peck.
        static readonly int[] FlapRows = { 2, 1, 0, 1 };
        public const int StandRow = 3, FirstStepRow = 4, SecondStepRow = 5, FirstKickRow = 6, SecondKickRow = 7, PeckRow = 8;

        public Transform Root { get { return figure.Root; } }
        public bool Flying { get { return flight < 1f; } }

        readonly PaperFigure figure;
        float flight = 1f, flightTime = 1f, arc;
        Vector3 from;
        Puck seat;
        float hop;

        public Duck()
        {
            figure = new PaperFigure("Mallard", Drawings, Cell, Rows, FeetAt, 0.043f, 0.07f, true);
        }

        /// <summary>Turns to the nearest of 8 directions. 0 is away from the camera, 90 is right.</summary>
        public void Face(float towards)
        {
            figure.Face(towards);
        }

        public void SitOn(Puck puck)
        {
            seat = puck;
            flight = 1f;
            Root.position = puck.Seat;
        }

        public void FlyTo(Puck puck)
        {
            from = Root.position;
            seat = puck;
            float distance = Vector3.Distance(from, puck.Seat);
            flight = 0f;
            flightTime = 0.5f + distance * 0.055f;
            arc = Mathf.Min(0.9f + distance * 0.1f, 1.9f);
        }

        /// <summary>A happy jump on the spot, for choosing a level.</summary>
        public void Hop()
        {
            hop = 1f;
        }

        public void Tick(float time, float dt, float cameraYaw)
        {
            int row = StandRow;
            float lean = 0f, bend, squash = 1f;
            if (Flying)
            {
                flight = Mathf.Min(1f, flight + dt / flightTime);
                float ease = flight * flight * (3f - 2f * flight);
                Root.position = Vector3.Lerp(from, seat.Seat, ease) + Vector3.up * Mathf.Sin(flight * Mathf.PI) * arc;
                row = Flap(time);
                // Nose up on the way up and down on the way down, seen from the side.
                float side = Mathf.Sin(figure.Heading * Mathf.Deg2Rad);
                lean = Mathf.Cos(flight * Mathf.PI) * 16f * side;
                bend = Mathf.Sin(time * 16f) * 0.09f;
                if (flight >= 1f)
                {
                    seat.Press();
                    row = StandRow;
                }
            }
            else
            {
                hop = Mathf.MoveTowards(hop, 0f, dt * 1.5f);
                float jump = Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2f));
                Root.position = seat.Seat + Vector3.up * jump * 0.55f;
                if (jump > 0.15f) row = Flap(time);
                bend = Mathf.Sin(time * 1.6f) * 0.025f + jump * 0.08f;
                squash = 1f + Mathf.Sin(time * 3.2f) * 0.018f;
            }

            figure.Pose(dt, cameraYaw, row, lean, bend, squash);
        }

        /// <summary>The wing drawing to show at this moment of a flap.</summary>
        public static int Flap(float time)
        {
            return FlapRows[Mathf.FloorToInt(time * 16f) % FlapRows.Length];
        }
    }
}
