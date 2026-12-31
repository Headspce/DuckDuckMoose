using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Something in the way: a cylinder, or a box when Radius is 0. Low ones can be stood on.</summary>
    public class Solid
    {
        public Vector3 Center;
        public float Radius;
        public Vector2 Half;
        public float Top;
        /// <summary>Its underside, for something that hangs in the air and can be walked under.</summary>
        public float Bottom = -1000f;
        public bool Off;

        public static Solid Round(float x, float z, float radius, float top)
        {
            return new Solid { Center = new Vector3(x, 0f, z), Radius = radius, Top = top };
        }

        public static Solid Box(float left, float right, float front, float back, float top)
        {
            return new Solid { Center = new Vector3((left + right) / 2f, 0f, (front + back) / 2f), Half = new Vector2((right - left) / 2f, (back - front) / 2f), Top = top };
        }

        /// <summary>The way out for a circle that overlaps this, or zero if it does not.</summary>
        public Vector3 Push(Vector3 p, float radius)
        {
            float x = p.x - Center.x, z = p.z - Center.z;
            if (Radius <= 0f)
            {
                float overX = Half.x - Mathf.Abs(x), overZ = Half.y - Mathf.Abs(z);
                if (overX > 0f && overZ > 0f)
                {
                    // Its middle is inside the box, so leave by the nearest side.
                    return overX < overZ ? new Vector3(Mathf.Sign(x) * (overX + radius), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(z) * (overZ + radius));
                }
                x -= Mathf.Clamp(x, -Half.x, Half.x);
                z -= Mathf.Clamp(z, -Half.y, Half.y);
            }
            float far = Mathf.Sqrt(x * x + z * z), reach = Radius + radius;
            if (far >= reach) return Vector3.zero;
            return far < 0.001f ? new Vector3(0f, 0f, -reach) : new Vector3(x, 0f, z) * ((reach - far) / far);
        }

        public bool Under(Vector3 p, float margin)
        {
            return Push(p, margin).sqrMagnitude > 0f;
        }
    }

    /// <summary>A narrow gap that only a paper-thin character fits through, by walking toward or away from the camera.</summary>
    public struct Slot
    {
        public float X, Z;
    }

    /// <summary>The shape of a level as the characters feel it. Uses no Unity physics, so it plays the same everywhere.</summary>
    public class Stage
    {
        public Func<float, float, float> Height = (x, z) => 0f;
        public float Sea = -100f;
        public float Left, Right, Front, Back;
        /// <summary>For a beach that is wider in some places: how far back it goes at each point. Back is used if this is empty.</summary>
        public Func<float, float> Shoreline;
        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Slot> Slots = new List<Slot>();

        /// <summary>Wind and warm air at a walker's place: x and z push it along, and y is how fast it lifts a gliding duck.</summary>
        public Func<Walker, Vector3> Breeze;
        /// <summary>How fast something springy throws a walker back up when it lands. 0 for solid ground.</summary>
        public Func<Walker, Solid, float> Spring;
        /// <summary>Places a walker will not set foot, such as the edge of a cliff.</summary>
        public Func<Walker, Vector3, bool> Refuses;
        /// <summary>How high a wading moose can heave itself out of the water.</summary>
        public float Heave = 2.2f;

        /// <summary>Moves a circle out of everything too tall to step on.</summary>
        public Vector3 Clear(Vector3 p, float radius, float step, Solid ignore = null)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (Solid s in Solids)
                {
                    if (s.Off || s == ignore || p.y + step >= s.Top || p.y + 1.1f < s.Bottom) continue;
                    p += s.Push(p, radius);
                }
            }
            p.x = Mathf.Clamp(p.x, Left + radius, Right - radius);
            p.z = Mathf.Clamp(p.z, Front + radius, (Shoreline == null ? Back : Shoreline(p.x)) - radius);
            return p;
        }

        public bool Blocked(Vector3 p, float radius, float step)
        {
            foreach (Solid s in Solids)
            {
                if (!s.Off && p.y + step < s.Top && p.y + 1.1f >= s.Bottom && s.Push(p, radius).sqrMagnitude > 0f) return true;
            }
            return false;
        }

        /// <summary>The highest thing to stand on below these feet, and which solid it is, if any.</summary>
        public float Floor(Vector3 p, float step, out Solid on)
        {
            on = null;
            float floor = Height(p.x, p.z);
            foreach (Solid s in Solids)
            {
                if (s.Off || s.Top > p.y + step || s.Top <= floor || !s.Under(p, 0.12f)) continue;
                floor = s.Top;
                on = s;
            }
            return floor;
        }
    }
}
