using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Demo mode on the level select screen. The first time, it flies through all five worlds and tries a locked puck.
    /// Then it flies to the next level and starts it. After all twelve levels comes open Cozy Cove, then the house again.
    /// </summary>
    class SelectPlayer : AutoPlayer
    {
        LevelSelectScreen Screen { get { return (LevelSelectScreen)Scenery; } }

        public override IEnumerable<int> Route() { return Timed(Play()); }

        IEnumerable<int> Play()
        {
            Doing("level select");
            foreach (int i in Idle(1.5f)) yield return 0;
            int next = AutoPlay.NextLevel();
            if (!AutoPlay.Toured && next == 0)
            {
                Doing("looking at the worlds");
                foreach (int i in Fly(AutoPlay.Levels - 1)) yield return 0;
                AutoPlay.Choose = true;
                foreach (int i in Idle(2f)) yield return 0;
                foreach (int i in Fly(0)) yield return 0;
            }
            AutoPlay.Toured = true;
            if (next < 0)
            {
                foreach (int i in Idle(3f)) yield return 0;
                AutoPlay.Load(AutoPlay.OpenDone ? "House" : "OpenCove");
                foreach (int i in Idle(30f)) yield return 0;
                yield break;
            }
            Doing("next level");
            foreach (int i in Fly(next)) yield return 0;
            foreach (int i in Idle(0.8f)) yield return 0;
            AutoPlay.Choose = true;
            foreach (int i in Idle(30f)) yield return 0;
        }

        /// <summary>From puck to puck, one press at a time.</summary>
        IEnumerable<int> Fly(int goal)
        {
            float t = Now;
            while (Screen.Current != goal)
            {
                Vector2 way;
                if (Now - t > 90f || !Screen.WayTo(goal, out way)) throw new Stuck("couldn't fly to puck " + (goal + 1) + " from puck " + (Screen.Current + 1));
                int from = Screen.Current;
                float pressed = Now;
                while (Screen.Current == from && Now - pressed < 0.5f)
                {
                    Stick = way;
                    yield return 0;
                }
                foreach (int i in Idle(0.3f)) yield return 0;
                while (Screen.Flying) yield return 0;
                foreach (int i in Idle(0.35f)) yield return 0;
            }
        }
    }
}
