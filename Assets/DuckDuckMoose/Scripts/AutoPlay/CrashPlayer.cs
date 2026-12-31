using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Demo mode's route through The Crash.</summary>
    class CrashPlayer : WalkingPlayer
    {
        protected override DuckWalker D { get { return G<DuckWalker>("duck"); } }
        protected override MooseWalker M { get { return G<MooseWalker>("moose"); } }
        protected override Walker A { get { return G<Walker>("active"); } }
        protected override Hotspot Spot(int n) { return G<Hotspot[]>("hotspots")[n]; }
        BeachBall Ball { get { return G<BeachBall>("ball"); } }

        public override void GiveUp() { AutoPlay.Finish(0); }

        public override IEnumerable<int> Route()
        {
            AutoPlay.Arrive(0);
            return Timed(Cat(
                // Alone on the beach
                Scene(), Idle(1.2f), Harvest(0), Go(-0.6f, -3f), Idle(0.2f), Hop(1f, -3.5f), Idle(0.3f), Hop(2.9f, -3.2f), Idle(0.5f), Harvest(3, false),
                // Through the driftwood to the moose
                Go(1f, -0.7f), Idle(1.6f), Slip(1f, -0.7f, 1.6f), Harvest(6), Go(3f, 2.5f), Go(7.3f, 2.3f), Go(9f, 1f, 0.6f), Scene(),
                Check(() => G<bool>("together"), "met the moose"),
                // The sand castle, and the ball into the pool
                Idle(1f), Be(false), Go(14.3f, -2.7f), Idle(0.8f), Go(14.4f, -2.8f, 0.2f), Butt(16f, -2.8f), Idle(1.2f), Harvest(7), Go(16.2f, 0.6f, 0.35f), PushBall(),
                // Across on the ball
                Idle(1.5f), Be(true), Go(20.2f, -0.6f), Idle(0.6f), Go(21.4f, -0.6f, 0.2f), Later(() => Hop(Ball.Position.x, Ball.Position.z)), Idle(1.1f),
                Check(() => D.Standing == Ball.Solid, "the duck on the ball"), Hop(26.1f, 2.3f), Idle(0.8f), Harvest(4, false), Hop(29.4f, 0.6f), Idle(0.4f),
                // Up the ledges
                Go(33f, -2f), Go(50f, 1.4f), Hop(51.6f, 2.4f), Idle(0.3f), Hop(53.8f, 3.6f), Idle(0.3f), Hop(56.2f, 3.4f), Idle(0.4f), Harvest(1, false),
                Go(58.6f, 0f), Go(66f, -1f), Be(false),
                // The rowing boat, the wreck and the boulder
                Go(77f, -2.6f), Shift(5), Harvest(5), Go(81f, 0.8f), Go(106f, -1.6f), Go(108.8f, -1.4f), Harvest(2), Go(108.8f, -1.4f), Go(131f, 0.6f), Shift(8), Harvest(8),
                // Along the dock
                Go(137f, -3f), Go(153f, -1f, 0.5f), Go(184f, -1f, 0.4f), Be(true), Idle(0.2f), Go(187.6f, -1f), Idle(0.4f), StepOn(() => G<Puck>("exit"))));
        }

        /// <summary>The moose walks into the heavy thing on a hotspot until it is off.</summary>
        IEnumerable<int> Shift(int spot)
        {
            Doing("moose pushing");
            float t = Now;
            while (Spot(spot).Hidden)
            {
                if (Now - t > 8f) throw new Stuck("couldn't uncover " + Pos(Spot(spot).Position));
                Toward(M, M.Position.x + 3f, Spot(spot).Position.z);
                yield return 0;
            }
            foreach (int i in Idle(0.8f)) yield return 0;
        }

        /// <summary>Gets behind the beach ball, from wherever it has rolled, and pushes it into the pool.</summary>
        IEnumerable<int> PushBall()
        {
            Doing("moose pushing the ball");
            bool up = false;
            float t = Now;
            while (!Ball.Floating)
            {
                if (Now - t > 20f) throw new Stuck("couldn't get the ball into the pool from " + Pos(Ball.Position));
                Vector3 b = Ball.Position, m = M.Position;
                if (up || (Mathf.Abs(b.x - 16.2f) < 2.6f && b.z < -1.2f && b.x > 16.2f && !G<bool>("castleDown")))
                {
                    // Out from beside the castle first.
                    up = b.z < 0f;
                    if (m.z > b.z - 1f)
                    {
                        Toward(M, b.x + 1.9f, b.z - 1.9f);
                        if (m.z > b.z + 0.5f && m.x < b.x + 1.6f) Toward(M, b.x + 2f, m.z);
                    }
                    else if (Mathf.Abs(m.x - b.x) > 0.3f) Toward(M, b.x, m.z);
                    else Toward(M, b.x, b.z + 2f);
                }
                else if (m.x > b.x - 1f) Toward(M, b.x - 2.2f, m.z > b.z ? b.z + 1.9f : b.z - 1.9f);
                else if (Mathf.Abs(m.z - b.z) > 0.35f && m.x > b.x - 1.9f) Toward(M, m.x - 1f, b.z);
                else Toward(M, b.x + 2f, b.z + (b.z - m.z) * 1.5f);
                yield return 0;
            }
        }
    }
}
