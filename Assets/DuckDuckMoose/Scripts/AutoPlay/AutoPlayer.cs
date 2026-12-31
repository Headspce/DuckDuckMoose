using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The hands of demo mode for one scene. A route is a list of steps, each of which presses the controls for as
    /// many frames as it needs. Places are x and z in the level. The level is only looked at, never changed: everything
    /// that happens, happens because a button was pressed. When a level's layout changes, change its route to match.
    /// </summary>
    abstract class AutoPlayer
    {
        /// <summary>Thrown when a step can't be done, with what went wrong.</summary>
        public class Stuck : Exception { public Stuck(string words) : base(words) { } }

        protected enum Key { Act, Collect, Swap, Thin, Leave }

        /// <summary>Everything the scene needs pressing, from its first moment until the next scene loads.</summary>
        public abstract IEnumerable<int> Route();
        /// <summary>Called when the route has failed too often.</summary>
        public virtual void GiveUp() { }

        /// <summary>The scene itself.</summary>
        protected MonoBehaviour Scenery;
        /// <summary>Seconds of play since the route began. A slow frame counts for no more than it does in the game.</summary>
        protected float Now { get; private set; }

        public static AutoPlayer For(MonoBehaviour level)
        {
            AutoPlayer p = level is LevelSelectScreen ? new SelectPlayer()
                : level is HouseLevel ? new HousePlayer()
                : level is CrashLevel ? new CrashPlayer()
                : level is MiniLevel ? (AutoPlayer)new LevelPlayer() : null;
            if (p != null) p.Scenery = level;
            return p;
        }

        // ---------------------------------------------------------------- Looking

        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();

        /// <summary>One of the level's own fields, by name. Renaming a field in a level means renaming it in the route too.</summary>
        protected T G<T>(string name)
        {
            FieldInfo field;
            if (!fields.TryGetValue(name, out field))
            {
                for (Type t = Scenery.GetType(); t != null && field == null; t = t.BaseType) field = t.GetField(name, Any);
                if (field == null) throw new Stuck("there is no field called " + name + " in " + Scenery.GetType().Name);
                fields[name] = field;
            }
            return (T)field.GetValue(Scenery);
        }

        protected static string Pos(Vector3 p) { return p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0"); }

        // ---------------------------------------------------------------- Pressing

        /// <summary>The stick. It goes back to the middle every frame.</summary>
        protected Vector2 Stick
        {
            get { return AutoPlay.Pressed.Direction; }
            set { AutoPlay.Pressed.Direction = value; }
        }

        protected void Tap(Key k)
        {
            if (k == Key.Act) AutoPlay.Pressed.Act = AutoPlay.Pressed.ActHeld = true;
            if (k == Key.Collect) AutoPlay.Pressed.Collect = true;
            if (k == Key.Swap) AutoPlay.Pressed.Swap = true;
            if (k == Key.Leave) AutoPlay.Pressed.Leave = true;
        }

        protected void Hold(Key k)
        {
            if (k == Key.Act) AutoPlay.Pressed.ActHeld = true;
            if (k == Key.Thin) AutoPlay.Pressed.Sideways = true;
        }

        protected static void Doing(string words) { AutoPlay.Doing = words.ToUpperInvariant(); }

        // ---------------------------------------------------------------- Steps

        /// <summary>One after another.</summary>
        protected static IEnumerable<int> Cat(params IEnumerable<int>[] steps) { return steps.SelectMany(s => s); }

        /// <summary>A step that is only worked out when its turn comes.</summary>
        protected static IEnumerable<int> Later(Func<IEnumerable<int>> step) { foreach (int i in step()) yield return 0; }

        protected static IEnumerable<int> Do(Action act) { act(); yield break; }

        /// <summary>Something that should be true by now. Only written to the log if it isn't.</summary>
        protected IEnumerable<int> Check(Func<bool> test, string what)
        {
            if (!test()) Debug.LogWarning("[AutoPlay] not as expected in " + Scenery.GetType().Name + ": " + what);
            yield break;
        }

        protected IEnumerable<int> Idle(float seconds)
        {
            float t = Now;
            while (Now - t < seconds) yield return 0;
        }

        protected IEnumerable<int> Until(Func<bool> test, string what, float limit = 40f)
        {
            float t = Now;
            if (!test()) Doing("waiting: " + what);
            while (!test())
            {
                if (Now - t > limit) throw new Stuck("gave up waiting for: " + what);
                yield return 0;
            }
        }

        /// <summary>Keeps the clock while a route runs.</summary>
        protected IEnumerable<int> Timed(IEnumerable<int> steps)
        {
            foreach (int i in steps)
            {
                yield return 0;
                Now += Mathf.Min(Time.deltaTime, 0.05f);
            }
        }
    }

    /// <summary>What The Crash and the other levels have in common: a duck, a moose and things to collect.</summary>
    abstract class WalkingPlayer : AutoPlayer
    {
        protected abstract DuckWalker D { get; }
        protected abstract MooseWalker M { get; }
        /// <summary>Whoever is being steered.</summary>
        protected abstract Walker A { get; }
        protected abstract Hotspot Spot(int n);
        /// <summary>Which way the camera faces, in degrees.</summary>
        protected virtual float Yaw { get { return 0f; } }
        /// <summary>Called on every frame of a long walk.</summary>
        protected virtual void LookAround(float left) { }

        protected bool DuckOn { get { return A is DuckWalker; } }
        protected bool Busy { get { return G<ICollection>("scene").Count > 0; } }

        protected void Toward(Walker w, float x, float z)
        {
            var d = new Vector2(x - w.Position.x, z - w.Position.z);
            if (d.magnitude < 0.05f)
            {
                Stick = Vector2.zero;
                return;
            }
            d = d.normalized;
            float c = Mathf.Cos(Yaw * Mathf.Deg2Rad), s = Mathf.Sin(Yaw * Mathf.Deg2Rad);
            Stick = new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
        }

        protected static bool At(Walker w, float x, float z, float r = 0.3f) { return new Vector2(x - w.Position.x, z - w.Position.z).magnitude < r; }

        protected IEnumerable<int> Go(float x, float z, float r = 0.3f, float limit = 25f)
        {
            Doing(DuckOn ? "duck walking" : "moose walking");
            float t = Now;
            while (!At(A, x, z, r))
            {
                if (Now - t > limit) throw new Stuck("couldn't get to " + x + ", " + z + " from " + Pos(A.Position));
                Toward(A, x, z);
                LookAround(new Vector2(x - A.Position.x, z - A.Position.z).magnitude);
                yield return 0;
            }
            yield return 0;
        }

        /// <summary>Lets people talk, tapping them along at reading speed.</summary>
        protected IEnumerable<int> Scene()
        {
            yield return 0;
            yield return 0;
            float t = Now;
            if (Busy) Doing("story");
            while (Busy)
            {
                if (Now - t > 1.6f)
                {
                    t = Now;
                    Tap(Key.Act);
                }
                yield return 0;
            }
            yield return 0;
        }

        /// <summary>Hops toward a place, gliding until above it.</summary>
        protected IEnumerable<int> Hop(float x, float z, bool glide = true, float limit = 9f)
        {
            Doing("duck hopping");
            Toward(D, x, z);
            Tap(Key.Act);
            yield return 0;
            float t = Now;
            while (!D.Grounded && Now - t < limit)
            {
                Toward(D, x, z);
                if (At(D, x, z, 0.12f)) Stick = Vector2.zero;
                if (glide && !At(D, x, z, 0.5f)) Hold(Key.Act);
                yield return 0;
            }
            yield return 0;
        }

        /// <summary>Takes over the duck, or the moose.</summary>
        protected IEnumerable<int> Be(bool duck)
        {
            if (DuckOn == duck) yield break;
            Tap(Key.Swap);
            yield return 0;
            yield return 0;
            if (DuckOn != duck) throw new Stuck("couldn't swap to the " + (duck ? "duck" : "moose"));
        }

        /// <summary>Goes to a hotspot and picks up everything, about six taps a second.</summary>
        protected IEnumerable<int> Harvest(int n, bool go = true)
        {
            Hotspot h = Spot(n);
            if (go) foreach (int i in Go(h.Position.x, h.Position.z, 0.35f)) yield return 0;
            foreach (int i in Idle(0.15f)) yield return 0;
            Doing("collecting " + h.Kind.Plural);
            float t = Now;
            int taps = 0;
            while (h.Left > 0)
            {
                if (Now - t > 20f) throw new Stuck("couldn't collect the " + h.Kind.Plural + " at " + Pos(h.Position) + ", standing at " + Pos(A.Position));
                if (Now - t >= taps / 6f)
                {
                    taps++;
                    Tap(Key.Collect);
                }
                yield return 0;
            }
            AutoPlay.Log("collected the " + h.Kind.Plural.ToLowerInvariant() + " at " + Pos(h.Position) + " as the " + (DuckOn ? "duck" : "moose"));
            foreach (int i in Idle(0.35f)) yield return 0;
        }

        /// <summary>The moose turns toward a place and headbutts.</summary>
        protected IEnumerable<int> Butt(float x, float z)
        {
            Doing("moose headbutt");
            float t = Now;
            while (Now - t < 0.12f)
            {
                Toward(M, x, z);
                yield return 0;
            }
            Tap(Key.Act);
            yield return 0;
            foreach (int i in Idle(0.8f)) yield return 0;
        }

        /// <summary>The duck turns edge-on and slips through a gap from one side to the other.</summary>
        protected IEnumerable<int> Slip(float x, float from, float to)
        {
            foreach (int i in Go(x, from, 0.3f)) yield return 0;
            Doing("duck slipping sideways");
            float t = Now;
            while ((to - from) * (to - D.Position.z) > 0f)
            {
                if (Now - t > 8f) throw new Stuck("couldn't slip through at " + Pos(D.Position));
                Hold(Key.Thin);
                if (Now - t > 0.4f) Stick = new Vector2(0f, Mathf.Sign(to - from));
                yield return 0;
            }
            yield return 0;
        }

        /// <summary>Waits for the next scene to come up.</summary>
        protected IEnumerable<int> Farewell()
        {
            Doing("level finished");
            foreach (int i in Idle(60f)) yield return 0;
        }

        /// <summary>Steps onto the red puck.</summary>
        protected IEnumerable<int> StepOn(Func<Puck> exit)
        {
            return Cat(Be(true), Check(() => !exit().Locked, "the exit puck is open"),
                Later(() => Go(exit().Ground.x - 1.9f, exit().Ground.z, 0.25f)), Idle(0.3f), Later(() => Hop(exit().Ground.x, exit().Ground.z, false)), Farewell());
        }
    }
}
