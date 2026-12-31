using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Demo mode's way through the opening: hide, giggle, get found, climb to the attic and pick the book. It hides somewhere else each time.</summary>
    class HousePlayer : AutoPlayer
    {
        static int turn;

        HousePerson Child { get { return G<HousePerson>("child"); } }
        bool Free { get { return G<bool>("free"); } }

        public override IEnumerable<int> Route()
        {
            AutoPlay.StartOver();
            return Timed(Play());
        }

        IEnumerable<int> Play()
        {
            Doing("story");
            while (!Free) yield return 0;
            List<HidingSpot> spots = new List<HidingSpot>(G<StoryHouse>("house").Spots);
            HidingSpot spot = spots[(4 + 3 * turn++) % spots.Count];
            Doing("hiding: " + spot.Name);
            foreach (int i in Go(spot.Stand)) yield return 0;
            foreach (int i in Idle(0.2f)) yield return 0;
            Tap(Key.Act);
            yield return 0;
            yield return 0;
            if (G<HidingSpot>("hidden") != spot) throw new Stuck("couldn't hide: " + spot.Name);
            AutoPlay.Log("hid: " + spot.Name);
            while (Free) yield return 0;
            foreach (int i in Idle(5f)) yield return 0;
            Doing("giggling");
            Tap(Key.Act);
            yield return 0;
            while (!Free) yield return 0;
            Doing("up to the attic");
            foreach (int i in Go(StoryHouse.Shelf)) yield return 0;
            foreach (int i in Idle(0.4f)) yield return 0;
            Tap(Key.Act);
            yield return 0;
            yield return 0;
            if (!G<bool>("atShelf")) throw new Stuck("couldn't pick the book");
            Doing("opening the book");
            foreach (int i in Idle(90f)) yield return 0;
        }

        IEnumerable<int> To(float x, float z)
        {
            float t = Now;
            while (true)
            {
                Vector3 at = Child.Position;
                var d = new Vector2(x - at.x, z - at.z);
                if (d.magnitude <= 0.18f) yield break;
                if (Now - t > 14f) throw new Stuck("couldn't get to " + x + ", " + z + " from " + Pos(at));
                Stick = d.normalized;
                yield return 0;
            }
        }

        /// <summary>Anywhere in the house, by the stairs if it is on another floor.</summary>
        IEnumerable<int> Go(Vector3 to)
        {
            const float Front = -0.4f, Stairs = 1.62f, Left = -3.62f, Right = 1.25f;
            int goal = StoryHouse.LevelOf(to.y);
            foreach (int i in To(Child.Position.x, Front)) yield return 0;
            while (Child.Level != goal)
            {
                bool up = goal > Child.Level;
                float from = up ? Left : Right, there = up ? Right : Left;
                foreach (int i in Cat(To(from, Front), To(from, Stairs), To(there, Stairs), To(there, Front))) yield return 0;
            }
            foreach (int i in Cat(To(to.x, Front), To(to.x, to.z))) yield return 0;
        }
    }
}
