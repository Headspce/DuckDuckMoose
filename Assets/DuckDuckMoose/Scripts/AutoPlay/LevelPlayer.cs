using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Demo mode's routes through the eleven levels after The Crash, and through open Cozy Cove with its gem cave.
    /// Go walks to x and z, Harvest collects a hotspot by its number in the level's list, Be(true) takes over the duck and
    /// Be(false) the moose.
    /// </summary>
    class LevelPlayer : WalkingPlayer
    {
        MiniLevel L { get { return (MiniLevel)Scenery; } }
        protected override DuckWalker D { get { return G<DuckWalker>("Duck"); } }
        protected override MooseWalker M { get { return G<MooseWalker>("Moose"); } }
        protected override Walker A { get { return G<Walker>("Active"); } }
        protected override Hotspot Spot(int n) { return G<List<Hotspot>>("Spots")[n]; }
        Puck Out { get { return G<Puck>("Exit"); } }
        List<Heavy> Heavies { get { return G<List<Heavy>>("Heavies"); } }
        protected override float Yaw { get { return L is OpenLevel ? G<float>("Yaw") : 0f; } }
        int Place { get { return AutoPlay.Place(L.WorldNumber, L.LevelNumber); } }

        public override IEnumerable<int> Route()
        {
            if (!(L is OpenLevel)) AutoPlay.Arrive(Place);
            return Timed(Cat(Scene(), Path()));
        }

        public override void GiveUp()
        {
            if (L is OpenLevel) AutoPlay.OpenDone = true;
            else AutoPlay.Finish(Place);
        }

        IEnumerable<int> Path()
        {
            if (Scenery is CozyCove2) return TidePools();
            if (Scenery is CozyCove3) return ShellArch();
            if (Scenery is DismalDesert1) return Railroad();
            if (Scenery is DismalDesert2) return TumbleweedPass();
            if (Scenery is MeteorMountains1) return Foothills();
            if (Scenery is MeteorMountains2) return LongClimb();
            if (Scenery is CrescentClouds1) return SoftSteps();
            if (Scenery is CrescentClouds2) return JoinTheStars();
            if (Scenery is CrescentClouds3) return MoonBoat();
            if (Scenery is GaleGrasslands1) return OpenField();
            if (Scenery is GaleGrasslands2) return Windmill();
            if (Scenery is OpenCove) return OpenBay();
            throw new Stuck("there is no route for " + Scenery.GetType().Name + " yet. Add one to LevelPlayer.cs");
        }

        // ---------------------------------------------------------------- The routes

        IEnumerable<int> TidePools()
        {
            return Cat(
                Harvest(0), Be(true), Until(() => Sea < -1.3f, "tide out"), Harvest(1), Go(28f, 1f),
                Until(() => D.Floating && Sea > 0.74f, "tide in"), Harvest(2), Be(false), Until(() => M.Position.x > 20, "moose follows"),
                Harvest(3), Uncover(0, 4, 60, 2.2f), Harvest(4), Be(true), Until(() => D.Floating && Sea > 0.74f, "tide in"), Harvest(5),
                Go(62f, -5.4f), Until(() => Sea > 0.7f, "tide in again"), Go(72.5f, -5.3f), Until(() => Sea < -1.2f, "tide out"),
                Go(73.4f, -2f), Scene(), Check(() => G<Mover>("gate").Goal == 1, "gate opened"), Harvest(6), Be(false), Go(78f, 0f),
                Butt(82f, 0), Scene(), Check(() => G<bool>("awake"), "turtle woke"), Until(() => Sea > -0.5f, "wet"), Go(82f, 0f, 0.5f),
                Until(() => G<float>("turtleAt") > 96f, "ferried"), Go(100f, -1f), Check(() => M.Position.y > 0.9f, "moose ashore"),
                Harvest(7), Be(true), Later(() => D.Position.x > 97 ? Idle(0f) : Cat(Until(() => Sea > 0.6f, "tide"), Go(100f, -1f, 0.4f, 30))),
                Go(104.6f, 1.2f), Go(105.4f, 2.2f), Hop(107.2f, 3.2f), Idle(0.2f), Hop(111.2f, 3.6f), Idle(0.2f), Harvest(8), Go(113f, 0f),
                Leave());
        }

        IEnumerable<int> ShellArch()
        {
            return Cat(
                Harvest(0), Be(false), Harvest(1), Go(21f, -1.6f), Butt(21f, 1f), Harvest(2), Be(true), Go(25.4f, 1f), Hop(26.6f, 3.6f),
                Idle(0.2f), Hop(29.5f, 3f), Idle(0.2f), Harvest(3), Go(32f, -3f), Be(false), Go(38.4f, -2f), Butt(38.6f, 2.4f), Scene(),
                Be(true), Go(31.4f, -0.6f), Hop(33.2f, 0.4f), Idle(0.2f), Hop(35f, 1f), Idle(0.2f), Hop(36.4f, 3.4f), Idle(0.2f),
                Hop(38.6f, 2.4f), Idle(0.2f), Until(() => G<float>("blow") > 2.8f && G<float>("blow") < 3.4f, "blowhole"), Rise(38.6f, 2.4f, 13.5f),
                Glide(50f, 2.6f), Check(() => D.Position.y > 10.9f, "on the arch"), Harvest(5), Go(57.4f, 2.5f), Scene(), Go(63.6f, 2.6f),
                Hop(74f, 2.7f), Idle(0.2f), Harvest(6), Go(77f, 0f), Be(false), Go(54f, 0f), Harvest(4), Go(54f, -1.5f), Go(76f, -1f),
                Uncover(0, 7, 90, 1.2f), Harvest(7), Harvest(8), Leave());
        }

        IEnumerable<int> Railroad()
        {
            return Cat(
                Harvest(0), Go(24.4f, 1f), Hop(25.8f, 3f), Idle(0.2f), Hop(28f, 3.6f), Idle(0.2f), Hop(31f, 3.5f), Idle(0.2f), Harvest(2),
                Hop(41.2f, 3.4f), Idle(0.2f), Harvest(3), Go(41.2f, 2.1f), Go(41.2f, 0f), Go(51f, 0f), Harvest(5), Slip(59f, 1f, 2.6f),
                Harvest(4), Go(61.2f, 4f), Scene(), Slip(59f, 2.7f, 0.8f), Be(false), Harvest(1), Go(64f, -3f), Go(66.5f, -2.6f),
                Butt(66.5f, 0), Scene(), Check(() => G<bool>("clear"), "line cleared"), Uncover(0, 6, 90, -3f), Harvest(6), Harvest(7),
                Harvest(8), Leave());
        }

        IEnumerable<int> TumbleweedPass()
        {
            return Cat(
                Harvest(0), Be(false), Harvest(1), Go(20f, -1f), Go(37.4f, 0.4f), Idle(1f),
                Check(() => D.Position.x > 33, "duck kept behind the moose"), Be(true), Go(36.2f, 1.2f), Hop(36.4f, 3.2f), Idle(0.2f),
                Harvest(2), Go(36.2f, 1.4f), Be(false), Harvest(3), Go(56f, -1f), Go(60f, 1f), Idle(0.6f),
                Check(() => D.Position.x > 54, "duck through the wind"), Harvest(4), Go(59.5f, -1f), Butt(62.5f, -1f), Scene(), Be(true),
                Go(65.4f, -1.4f), Hop(68.6f, -1.4f), Idle(0.2f), Hop(72.2f, -1.4f), Idle(0.2f), Hop(76f, -1.4f), Idle(0.2f), Harvest(5),
                Hop(79.8f, -1.4f), Idle(0.2f), Hop(84.4f, 0.6f), Idle(0.2f), Go(85f, 3.2f), Scene(), Be(false), Go(64f, 3.4f), Go(86f, 3.4f),
                Go(89f, -2.4f), Uncover(0, 6, 99, -2.4f), Harvest(6), Be(true), Go(98.6f, 1f), Hop(100.4f, 3.2f), Idle(0.2f),
                Hop(102.7f, 3.8f), Idle(0.2f), Hop(105.6f, 3.4f), Idle(0.2f), Harvest(7), Go(110f, -1f), Harvest(8), Be(false), Go(118.6f, 1f),
                Butt(121f, 2f), Go(120f, 1f, 1f), Scene(), Leave());
        }

        IEnumerable<int> Foothills()
        {
            return Cat(
                Harvest(0), Be(false), Harvest(1), Push(() => Lode.Position, 1f, 31f, 0f, () => Lode.Position.x > 30f), Go(24f, -1f),
                Until(() => G<bool>("geodeOpen"), "geode"), Idle(1f), Harvest(2), Harvest(4),
                Push(() => Lode.Position, 1f, 60f, 0f, () => Lode.Position.x > 45.4f), Go(40f, -1f), Until(() => G<bool>("iceGone"), "ice"),
                Be(true), Go(36f, 2.4f), Hop(37.2f, 4.2f), Idle(0.2f), Hop(39.6f, 4.1f), Idle(0.2f), Harvest(3), Go(44f, 0f), Harvest(5),
                Go(58.4f, 2.2f), Hop(59.6f, 3.6f), Idle(0.2f), Hop(61.9f, 4.3f), Idle(0.2f), Hop(64.6f, 3.9f), Idle(0.2f), Harvest(6),
                Go(68f, 1f), Be(false), Uncover(0, 7, 60, -2.6f), Harvest(7), Go(50f, 1f),
                Push(() => Lode.Position, 1f, 90f, 0f, () => Lode.Position.x > 74.6f), Go(68f, 1f),
                Until(() => G<bool>("rockGone"), "rocks"), Go(84f, 0f), Harvest(8), Leave());
        }

        IEnumerable<int> LongClimb()
        {
            return Cat(
                Harvest(0), Go(25f, 1.4f), Hop(26.4f, 3.6f), Idle(0.2f), Hop(29f, 3.5f), Idle(0.2f), Harvest(2), Be(false), Harvest(1),
                Be(true), Go(33f, 0f), Vent(0, 45.4f, 1f, 15.6f, 36.6f, 0f), Go(36f, -1.6f), Scene(), Be(false), Go(37f, 0f),
                Go(40.6f, 0f, 0.4f), Until(() => M.Position.y > 11.9f, "lift 1"), Go(36.4f, 0f), Uncover(0, 3, 34f, 0.8f), Harvest(3),
                Harvest(4), Be(true), Go(17f, 2.2f), Hop(15.9f, 4f), Idle(0.2f), Hop(13.4f, 3.8f), Idle(0.2f), Harvest(5), Go(12f, 0f),
                Vent(1, 4.4f, 1f, 27.6f, 13.6f, 0f), Go(13.8f, -1.6f), Scene(), Be(false), Go(12.8f, 0f), Go(9.2f, 0f, 0.4f),
                Until(() => M.Position.y > 23.9f, "lift 2"), Go(13f, 0f), Harvest(6), Go(26.4f, -0.6f), Butt(29f, -0.6f), Scene(),
                Go(28.5f, -0.6f), Go(38f, -0.6f), Harvest(7), Be(true), Until(() => D.Position.x > 36.5f, "duck over the log", 20),
                Vent(2, 42f, 1.4f, 39.6f, 51.6f, 0f), Go(52f, -1.6f), Scene(), Be(false), Go(44f, 0f), Go(47.4f, 0f, 0.4f),
                Until(() => M.Position.y > 35.9f, "lift 3"), Go(51.6f, 0f), Be(true), Go(57f, 2f), Hop(58.2f, 3.8f), Idle(0.2f),
                Hop(60.6f, 3.6f), Idle(0.2f), Harvest(8), Go(64f, 0f), Go(69.4f, 1f), Scene(), Go(72f, -2f), Leave());
        }

        IEnumerable<int> SoftSteps()
        {
            return Cat(
                Harvest(0), Be(false), Harvest(1), Be(true), Go(15.2f, 0.3f), On(0), On(1), On(2), Bounce(() => Cloud(2).At, () => Rainbow(0)),
                Scene(), Again(2), Drift(33.9f, 3.5f, () => D.Grounded && D.Position.y > 2.3f), Harvest(2), Hop(42f, 0f), Harvest(3),
                Be(false), Go(14f, 0f), Go(41f, 0f), Uncover(0, 5, 57, 3.4f), Harvest(5), Be(true), Go(51f, 1f), Hop(53f, 2.6f), Idle(0.4f),
                Check(() => D.Standing == Cloud(4).Solid, "duck on the little cloud"), Be(false), Go(50f, 2f),
                Check(() => D.Standing == Cloud(4).Solid, "duck stays on it"), Butt(53f, 2.6f), Drift(63.6f, 1.6f, () => D.Grounded), Harvest(4),
                Drift(71.4f, 2.8f, () => Cloud(5).Bounces > 0), Bounce(() => Cloud(5).At, () => Rainbow(1)), Scene(), Again(5),
                Drift(88f, 0f, () => D.Grounded && D.Position.x > 86.5f, 20), Be(false), Go(55f, 0f), Go(88f, 0f), Harvest(6), Be(true),
                Go(95f, 1.6f), Hop(96.2f, 3.8f), Idle(0.2f), Hop(98.4f, 3.7f), Idle(0.2f), Harvest(7), Harvest(8), Leave());
        }

        IEnumerable<int> JoinTheStars()
        {
            return Cat(
                Harvest(0), Be(false), Harvest(1), Be(true), Go(17.2f, 0.3f), On(0), Star(0, 24.5f, 0.6f), On(1), Star(1, 33.4f, 2.2f), Idle(0.8f),
                Drift(36.9f, 4f, () => D.Grounded && D.Position.y > 2.9f), Harvest(2), Drift(38.4f, 0.6f, () => Cloud(2).Bounces > 0),
                Star(2, 43f, -0.4f), Idle(1.5f), Go(53f, 0f), Harvest(3), Be(false), Go(33.4f, 2.2f), Go(43f, -0.4f), Go(53.5f, 0f),
                Uncover(0, 4, 60, 5f), Harvest(4), Go(59f, 1f), Butt(61.2f, 1f), Idle(1.5f), Be(true), Go(63.2f, 0.3f), On(3),
                Star(3, 69.8f, 0.6f), On(4), Star(4, 79f, 2.2f), Idle(0.8f), Drift(82.8f, 4.2f, () => D.Grounded && D.Position.y > 3.2f),
                Harvest(5), Drift(84.4f, 0.4f, () => Cloud(5).Bounces > 0), Star(5, 89.6f, -0.8f), On(6), Star(6, 98f, 0.8f), Scene(), Go(105f, 0f),
                Be(false), Go(79f, 2.2f), Go(89.6f, -0.8f), Go(98f, 0.8f), Go(105.5f, 0f), Harvest(6), Be(true), Go(111.6f, 1.4f),
                Hop(112.9f, 3.8f), Idle(0.2f), Hop(115.2f, 3.7f), Idle(0.2f), Harvest(7), Harvest(8), Leave());
        }

        IEnumerable<int> MoonBoat()
        {
            return Cat(
                Harvest(0), Be(false), Harvest(1), Go(13.8f, 2.6f), Butt(16.2f, 2.6f), Idle(0.5f), Go(16.5f, 0f),
                Seat(M, -1f, () => At(M, Boat - 1f, 0f, 0.3f)), Be(true), Go(17f, 0f), Seat(D, 3.9f, () => At(D, Boat + 3.9f, 0f, 0.3f)), Be(false),
                Seat(M, -3.4f, () => At(M, Boat - 3.4f, 0f, 0.3f)), Idle(1f), Be(true), Hop(29.4f, 3.7f), Idle(0.2f), Harvest(2), Hop(26f, 0f),
                Idle(0.3f), Be(false), Seat(M, 3f, () => Boat > 40f), Seat(M, 0f, () => At(M, Boat, 0f, 0.2f)), Idle(1.2f), Be(true),
                Seat(D, 0.5f, () => At(D, Boat + 0.5f, 0f, 0.3f)), Later(() => Hop(45f, 3.9f)), Idle(0.2f), Harvest(3), Later(() => Hop(Boat, 0f)),
                Idle(0.3f), Seat(D, -3.9f, () => At(D, Boat - 3.9f, 0f, 0.3f)), Be(false),
                Seat(M, 3.4f, () => Boat > 67.1f && At(M, Boat + 3.4f, 0f, 0.3f)), Idle(1f), Be(true), Hop(60.6f, 3.7f), Idle(0.2f), Harvest(4),
                Hop(64f, 0f), Go(74f, 0f), Be(false), Go(74f, 0f), Uncover(0, 5, 83, 3f), Harvest(5), Harvest(6), Be(true), Go(83.6f, 1.6f),
                Hop(85.1f, 3.8f), Idle(0.2f), Hop(87.4f, 3.7f), Idle(0.2f), Harvest(7), Harvest(8), Go(74f, 0f), Go(68.6f, 0.2f), Scene(),
                Go(74f, 0f), Leave());
        }

        IEnumerable<int> OpenField()
        {
            return Cat(
                Harvest(0), Go(14.6f, 0f), Until(() => !Spot(1).Hidden, "grass blown flat", 9), Harvest(1), Creek(23.4f, 34f),
                Go(35.4f, 1.4f), Hop(36.6f, 3.6f), Idle(0.2f), Hop(39.2f, 3.4f), Idle(0.2f), Harvest(2), Creek(43.4f, 54.4f),
                Until(() => !Spot(3).Hidden, "grass blown flat", 9), Harvest(3), Go(63f, 0f), Go(64f, 0f, 0.4f), Scene(),
                Check(() => D.Position.x < 67f, "before the wind"), Do(() => Stick = new Vector2(1, 0)), Shove(5f),
                Check(() => D.Position.x < 69f, "the wind holds the duck"), Be(false), Go(70f, -2f), Harvest(4),
                Check(() => D.Position.x > 70f, "duck in the lee"), Uncover(0, 5, 92, 2.4f), Harvest(5), Go(97f, 0f),
                Check(() => D.Position.x > 93f, "duck still in the lee"), Go(100.6f, 1.4f), Butt(102.6f, 1.4f), Idle(1.6f), Go(105.6f, -1f),
                Harvest(7), Be(true), Go(107f, -0.8f), Hop(107.2f, 1.4f), Idle(0.2f), Hop(109.7f, 0.9f), Idle(0.2f), Hop(112.6f, 0.2f),
                Idle(0.2f), Harvest(6), Be(false), Harvest(8), Leave());
        }

        IEnumerable<int> Windmill()
        {
            return Cat(
                Harvest(0), Harvest(1), Go(29f, 0f), Be(false), Until(() => M.Position.x > 15f, "moose follows"), Harvest(2),
                Uncover(0, 3, 30f, 3.4f), Harvest(3), Go(36.4f, 1.2f), Butt(39f, 1.2f), Idle(0.6f), Go(36.4f, 1.2f), Butt(39f, 1.2f),
                Idle(0.6f), Go(36.4f, 1.2f), Butt(39f, 1.2f), Scene(), Be(true), Go(44.5f, -5.4f), Hop(44.6f, -3.5f), Idle(0.2f),
                Hop(46.6f, -3.4f), Idle(0.2f), Board(), Until(() => D.Position.y > 11.5f && D.Position.x > 54f, "up the side", 20),
                Hop(51.6f, 1.2f), Idle(0.2f), Check(() => D.Position.y > 8.9f && D.Position.y < 9.3f, "on the balcony"), Harvest(4),
                Slip(48f, 1.6f, 3.6f), Check(() => D.Position.z > 3f, "through the gears"), Go(48f, 4.8f, 0.3f), Scene(),
                Slip(48f, 3.9f, 1.7f), Go(52f, 1.3f), Until(() => D.Position.y > 13.6f, "hoist", 12), Go(50.8f, 1.3f), Harvest(5),
                Go(48.2f, 1.6f, 0.8f), Scene(), Hop(56f, -3f), Until(() => D.Grounded, "down", 15), Go(62f, 0f), Harvest(6), Harvest(8),
                Be(false), Harvest(7), Leave());
        }

        IEnumerable<int> OpenBay()
        {
            return Cat(
                Check(() => !G<bool>("Together"), "moose still sunbathing"), Harvest(0), Far(-1.6f, -8.4f, 20f), Scene(),
                Check(() => G<bool>("Together"), "met the moose"), Harvest(6), Far(25f, -13.2f), Far(44f, -10f), Far(47f, -2f),
                Far(49f, -1.2f), Hop(50.4f, 0f), Idle(0.2f), Hop(52.8f, -0.6f), Idle(0.2f), Hop(54.6f, 1.6f), Idle(0.2f), Hop(57.6f, 3f),
                Idle(0.2f), Harvest(2), Be(false), Go(50f, -26f, 0.5f, 60), Uncover(1, 8, 70, -28), Harvest(8), Far(40f, -36f),
                Harvest(5), Far(12f, -34f), Harvest(4), Be(true), Dive(), Be(false), Far(-42f, -20f), Uncover(0, 7, -70, -14f), Harvest(7),
                Be(true), Far(-50f, 2f), Harvest(1), Far(-51f, 20f), Check(() => D.Position.x > -55, "through the arch"), Far(-30f, 35f),
                Harvest(3), Far(-10f, 30f), Far(10f, 14f), Far(30f, 0f), Far(38f, -2f), Far(38f, 4f), Far(38f, 20f),
                Check(() => D.Standing != null, "on the dock"), Check(() => !Out.Locked, "the puck is open"), Far(38f, Out.Ground.z - 1.9f),
                Idle(0.3f), Hop(Out.Ground.x, Out.Ground.z, false), Idle(0.3f), Do(() => AutoPlay.OpenDone = true), Farewell());
        }

        IEnumerable<int> Dive()
        {
            return Cat(
                Far(28f, -24f, 30), Check(() => D.Floating, "floating on the lagoon"), Idle(0.5f), Press(Key.Act), Scene(),
                Check(() => InCave, "in the cave"), In(8f, 4.2f), Gems(1), In(7f, -4.4f), Gems(2), In(12f, 3f), In(18.4f, 6.2f),
                Hop(420.4f, 4.6f), Idle(0.4f), Gems(3), In(22f, 13.2f), Gems(4), In(32f, 12.4f), Gems(5), Be(false), In(28.4f, 3.6f),
                Butt(430f, 1.4f), Gems(6), In(26f, -3f), In(25f, -12f), In(26.2f, -20.4f), Butt(427.6f, -22.6f), Gems(7), Be(true),
                In(19f, -20.6f), Gems(8), In(30f, -14f), In(44.8f, -8.4f), Gems(9), In(46.4f, -3f), Hop(448.2f, -3.6f), Idle(0.3f),
                Hop(450.4f, -5f), Idle(0.4f), Gems(10), In(43.4f, 8.4f), Gems(11), Be(false), In(54f, 9f), Butt(456f, 11.4f), Scene(),
                Gems(12), Check(() => Cave.Heart.Awake, "heart awake"), Be(true), In(40f, 3f), In(27f, 7f), In(8f, 1f), In(1f, 0f, 1f),
                Idle(0.4f), Press(Key.Act), Scene(), Check(() => !InCave && D.Position.x < 50, "back at the lagoon"), Far(22f, -12f));
        }

        // ---------------------------------------------------------------- Steps some levels need

        IEnumerable<int> Leave() { return StepOn(() => Out); }

        IEnumerable<int> Press(Key k)
        {
            Tap(k);
            yield return 0;
        }

        /// <summary>Gets behind a heavy thing and pushes it toward a place until something is true.</summary>
        IEnumerable<int> Push(Func<Vector3> thing, float r, float x, float z, Func<bool> done, float limit = 30f)
        {
            Doing("moose pushing");
            float t = Now;
            while (!done())
            {
                Vector3 b = thing(), m = M.Position;
                if (Now - t > limit) throw new Stuck("couldn't push the thing at " + Pos(b) + ", moose at " + Pos(m));
                Vector2 w = new Vector2(x - b.x, z - b.z).normalized;
                // How far along the push the moose stands, and how far off to the side.
                float along = (m.x - b.x) * w.x + (m.z - b.z) * w.y, off = (m.x - b.x) * -w.y + (m.z - b.z) * w.x;
                if (along < -r * 0.4f && Mathf.Abs(off) < 0.4f) Toward(M, b.x + w.x * 3f + w.y * off * 2f, b.z + w.y * 3f - w.x * off * 2f);
                else if (along > -(r + 0.9f) && Mathf.Abs(off) < r + 1.1f)
                {
                    // In the way, so walk around it.
                    float s = off >= 0f ? 1f : -1f, back = along > -(r + 0.3f) ? 1f : 0f;
                    if (Mathf.Abs(off) < r + 0.85f && along > -(r + 0.2f)) Toward(M, b.x - w.y * s * (r + 1.6f) + w.x * along, b.z + w.x * s * (r + 1.6f) + w.y * along);
                    else Toward(M, b.x - w.x * (r + 1.6f) - w.y * s * (r + 1.3f) * back, b.z - w.y * (r + 1.6f) + w.x * s * (r + 1.3f) * back);
                }
                else Toward(M, b.x - w.x * (r + 1.3f), b.z - w.y * (r + 1.3f));
                yield return 0;
            }
            yield return 0;
        }

        /// <summary>Pushes a heavy thing off a hotspot.</summary>
        IEnumerable<int> Uncover(int heavy, int spot, float x, float z)
        {
            return Cat(Push(() => Heavies[heavy].Position, Heavies[heavy].Solid.Radius, x, z, () => !Spot(spot).Hidden), Idle(1f));
        }

        /// <summary>Rides rising air up to a height with the wings out.</summary>
        IEnumerable<int> Rise(float x, float z, float height, float limit = 8f)
        {
            Doing("duck riding the air");
            Tap(Key.Act);
            yield return 0;
            float t = Now;
            while (D.Position.y < height)
            {
                if (Now - t > limit) throw new Stuck("couldn't rise at " + Pos(D.Position));
                Toward(D, x, z);
                if (At(D, x, z, 0.2f)) Stick = Vector2.zero;
                Hold(Key.Act);
                yield return 0;
            }
        }

        IEnumerable<int> Glide(float x, float z, float limit = 12f)
        {
            Doing("duck gliding");
            float t = Now;
            while (!D.Grounded)
            {
                if (Now - t > limit) throw new Stuck("still gliding at " + Pos(D.Position));
                Toward(D, x, z);
                if (At(D, x, z, 0.12f)) Stick = Vector2.zero;
                if (!At(D, x, z, 0.5f)) Hold(Key.Act);
                yield return 0;
            }
            yield return 0;
        }

        // Meteor Mountains
        Heavy Lode { get { return G<Heavy>("stone"); } }

        IEnumerable<int> Vent(int k, float x, float z, float top, float toX, float toZ)
        {
            return Cat(Go(x, z), Until(() => G<float[]>("heat")[k] > 4.4f, "meteor on the vent"), Rise(x, z, top), Glide(toX, toZ));
        }

        // Cozy Cove
        float Sea { get { return G<Stage>("Stage").Sea; } }

        // Crescent Clouds
        Bouncer Cloud(int i) { return G<List<Bouncer>>("clouds")[i]; }

        bool Rainbow(int i)
        {
            object bow = G<Array>("bows").GetValue(i);
            return (bool)bow.GetType().GetField("On").GetValue(bow);
        }

        int Lit { get { return G<int>("lit"); } }
        /// <summary>Where the middle of the boat is.</summary>
        float Boat { get { return G<float>("at"); } }

        /// <summary>Keeps bouncing on a cloud until something is true.</summary>
        IEnumerable<int> Bounce(Func<Vector3> at, Func<bool> done, float limit = 15f)
        {
            Doing("duck bouncing");
            float t = Now;
            while (!done())
            {
                if (Now - t > limit) throw new Stuck("bounced for too long at " + Pos(D.Position));
                Vector3 p = at();
                Toward(D, p.x, p.z);
                if (At(D, p.x, p.z, 0.15f)) Stick = Vector2.zero;
                yield return 0;
            }
        }

        /// <summary>From a bounce, holds the wings out and drifts to the next place.</summary>
        IEnumerable<int> Drift(float x, float z, Func<bool> done, float limit = 12f)
        {
            Doing("duck gliding");
            float t = Now;
            while (!done())
            {
                if (Now - t > limit) throw new Stuck("couldn't drift to " + x + ", " + z + " from " + Pos(D.Position));
                Toward(D, x, z);
                if (At(D, x, z, 0.15f)) Stick = Vector2.zero;
                if (!At(D, x, z, 0.7f))
                {
                    Hold(Key.Act);
                    if (D.Grounded) Tap(Key.Act);
                }
                yield return 0;
            }
            yield return 0;
        }

        /// <summary>Drifts onto a cloud.</summary>
        IEnumerable<int> On(int i, float limit = 12f)
        {
            return Later(() =>
            {
                Bouncer cloud = Cloud(i);
                int bounces = cloud.Bounces;
                return Drift(cloud.At.x, cloud.At.z, () => cloud.Bounces > bounces || D.Standing == cloud.Solid, limit);
            });
        }

        /// <summary>One more bounce on a cloud.</summary>
        IEnumerable<int> Again(int i)
        {
            Bouncer cloud = Cloud(i);
            int bounces = cloud.Bounces;
            float t = Now;
            while (cloud.Bounces == bounces)
            {
                if (Now - t > 8f) throw new Stuck("no bounce at " + Pos(D.Position));
                Toward(D, cloud.At.x, cloud.At.z);
                if (At(D, cloud.At.x, cloud.At.z, 0.15f)) Stick = Vector2.zero;
                if (D.Velocity.y < -2f) Hold(Key.Act);
                yield return 0;
            }
        }

        /// <summary>Drifts to the next star and lights it.</summary>
        IEnumerable<int> Star(int n, float x, float z) { return Drift(x, z, () => Lit > n && D.Grounded, 14f); }

        /// <summary>Walks to a place measured along the boat and stays there until something is true.</summary>
        IEnumerable<int> Seat(Walker w, float along, Func<bool> done, float limit = 25f)
        {
            Doing("sailing the moon boat");
            float t = Now;
            while (!done())
            {
                if (Now - t > limit) throw new Stuck("couldn't stay at " + along + " along the boat, standing at " + Pos(w.Position));
                Toward(w, Boat + along, 0f);
                if (At(w, Boat + along, 0f, 0.15f)) Stick = Vector2.zero;
                yield return 0;
            }
            yield return 0;
        }

        // Gale Grasslands
        float Gust { get { return G<float>("gust"); } }

        /// <summary>Waits for the wind to turn up and rides it over a creek.</summary>
        IEnumerable<int> Creek(float from, float to)
        {
            return Cat(Go(from, 0f), Until(() => Gust < 0.05f, "calm", 9f), Until(() => Gust > 0.9f, "gust", 9f), Hop(to, 0f), Idle(0.1f),
                Check(() => D.Position.x > to - 2.5f, "over the creek"));
        }

        /// <summary>Leans on the wind to show that it holds the duck back.</summary>
        IEnumerable<int> Shove(float seconds)
        {
            float t = Now;
            while (Now - t < seconds)
            {
                Stick = new Vector2(1f, 0f);
                yield return 0;
            }
        }

        /// <summary>Waits on the step for one of the windmill's baskets and hops in.</summary>
        IEnumerable<int> Board()
        {
            Doing("waiting for a basket");
            Solid[] baskets = G<Solid[]>("baskets");
            float t = Now;
            while (Array.IndexOf(baskets, D.Standing) < 0 || D.Standing == null)
            {
                if (Now - t > 40f) throw new Stuck("no basket to get into at " + Pos(D.Position));
                if (D.Grounded && D.Position.y < 0.5f)
                {
                    // Missed it and dropped to the grass, so back up the steps.
                    foreach (int i in Cat(Go(42.4f, -1.8f), Go(42.4f, -5.4f), Go(44.5f, -5.4f), Hop(44.6f, -3.5f), Idle(0.2f), Hop(46.6f, -3.4f), Idle(0.2f))) yield return 0;
                }
                Solid coming = null;
                foreach (Solid b in baskets) if (b.Top < 4f && b.Center.x < 48.3f && b.Center.x > 46.8f) coming = b;
                if (coming == null && D.Grounded)
                {
                    Toward(D, 48f, -2.75f);
                    if (At(D, 48f, -2.75f, 0.2f)) Stick = Vector2.zero;
                }
                else if (D.Grounded)
                {
                    Tap(Key.Act);
                    Stick = new Vector2(0f, 1f);
                }
                else if (coming != null) Toward(D, coming.Center.x + 0.2f, -0.9f);
                yield return 0;
            }
            yield return 0;
        }

        // Open Cozy Cove
        GemCave Cave { get { return G<GemCave>("cave"); } }
        bool InCave { get { return G<bool>("inside"); } }

        IEnumerable<int> Far(float x, float z, float limit = 60f) { return Go(x, z, 0.5f, limit); }

        /// <summary>To a place in the cave, which lies far off to the side of the bay.</summary>
        IEnumerable<int> In(float x, float z, float r = 0.5f) { return Go(400f + x, z, r, 40f); }

        IEnumerable<int> Gems(int awake) { return Check(() => Cave.Awake == awake, awake + " gems awake"); }

        /// <summary>On a long walk in the open, now and then it swings the camera round and back, as a player would.</summary>
        protected override void LookAround(float left)
        {
            if (!(L is OpenLevel) || left < 7f) return;
            float beat = Mathf.Repeat(Now, 9f);
            if (beat > 2.4f) return;
            Doing("looking around");
            float swing = Mathf.Sin(beat / 2.4f * Mathf.PI * 2f) * (Mathf.Repeat(Now, 18f) < 9f ? 1f : -1f);
            AutoPlay.Pressed.Look = new Vector2(swing * 75f, -Mathf.Sin(beat / 2.4f * Mathf.PI * 2f) * 14f) * Mathf.Min(Time.deltaTime, 0.05f);
        }
    }
}
