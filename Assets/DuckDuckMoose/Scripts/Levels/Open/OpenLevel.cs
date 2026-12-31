using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// A level you can walk in any direction. The camera follows close behind and turns with the player, the sky goes
    /// all the way round, a compass points at whatever is left to find, and feet leave prints.
    /// Everything else (harvesting, swapping, the exit puck) works as in the other mini levels.
    /// </summary>
    public abstract class OpenLevel : MiniLevel
    {
        [Tooltip("How far behind the duck the camera stands. The moose gets half as much again.")]
        [Range(3f, 12f)] public float distance = 5.6f;
        [Tooltip("How quickly the camera swings round by itself when the player walks sideways, in degrees per second. 0 leaves it alone.")]
        [Range(0f, 140f)] public float swing = 62f;

        protected override bool Roam { get { return true; } }
        protected override float Lens { get { return 54f; } }

        /// <summary>The way the camera looks: 0 is north, 90 is east.</summary>
        protected float Yaw;
        /// <summary>Which part of the sky painting is north, from 0 to 1.</summary>
        protected float SkyTurn;
        /// <summary>Places the compass always shows, with a colour for each.</summary>
        protected readonly List<KeyValuePair<Func<Vector3?>, Color>> Landmarks = new List<KeyValuePair<Func<Vector3?>, Color>>();

        float pitch = 9f, room = 1f, since = 10f, size = 1f;
        Vector3 focus;
        bool placed;
        Transform dome;
        Compass compass;
        Prints webbed, hooves;

        // ---------------------------------------------------------------- Steering

        protected override PlayerControls Steered(PlayerControls c)
        {
            since = c.Look.sqrMagnitude > 0.0001f ? 0f : since + Time.deltaTime;
            Yaw += c.Look.x;
            pitch = Mathf.Clamp(pitch - c.Look.y, -4f, 48f);
            // Walking sideways brings the camera round, so one thumb is enough to go anywhere.
            if (since > 0.8f && !Active.Collecting) Yaw += c.Direction.x * swing * (c.Direction.y < -0.3f ? 0.5f : 1f) * Mathf.Min(Time.deltaTime, 0.05f);
            Yaw = Mathf.Repeat(Yaw, 360f);
            c.Direction = Turned(c.Direction, Yaw);
            return c;
        }

        static Vector2 Turned(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s);
        }

        // ---------------------------------------------------------------- Camera

        protected override Vector3 Aim(Vector3 p) { return p + Vector3.up * (Active == Moose ? 2.3f : 1.35f); }

        protected override Vector3 Away(Vector3 p)
        {
            return Quaternion.Euler(pitch, Yaw, 0f) * new Vector3(0f, 0f, -distance * size);
        }

        protected override void MoveCamera(float dt)
        {
            PaperFigure.Around = Yaw;
            size = Mathf.Lerp(size, Active == Moose ? 1.5f : 1f, 1f - Mathf.Exp(-3f * dt));
            Vector3 want = LookAt ?? Aim(Active.Position), away = StandAt ?? Away(Active.Position);
            if (!placed || InScene)
            {
                float settle = placed ? 1f - Mathf.Exp(-5f * dt) : 1f;
                focus = Vector3.Lerp(focus, want, settle);
                stand = Vector3.Lerp(stand, away, settle);
                placed = true;
            }
            else
            {
                // Close on the heels sideways, and softer up and down so that hops do not shake the view.
                float flat = 1f - Mathf.Exp(-11f * dt), tall = 1f - Mathf.Exp(-5f * dt);
                focus = new Vector3(Mathf.Lerp(focus.x, want.x, flat), Mathf.Lerp(focus.y, want.y, tall), Mathf.Lerp(focus.z, want.z, flat));
                stand = Vector3.Lerp(stand, away, 1f - Mathf.Exp(-16f * dt));
            }
            float free = LookAt.HasValue ? 1f : Room(focus, stand);
            // In quickly when something is in the way, out again slowly.
            room = free < room ? Mathf.Lerp(room, free, 1f - Mathf.Exp(-14f * dt)) : Mathf.Lerp(room, free, 1f - Mathf.Exp(-2.5f * dt));
            // Never inside the rock, not even for a moment.
            for (int i = 0; i < 12 && !LookAt.HasValue && Walled(focus + stand * room); i++) room *= 0.85f;
            Vector3 eye = focus + stand * room;
            if (!Apart) eye.y = Mathf.Max(eye.y, Mathf.Max(Stage.Height(eye.x, eye.z), Stage.Sea) + 0.55f);
            View.transform.position = eye + Rattle(dt);
            View.transform.rotation = Quaternion.LookRotation(focus - eye, Vector3.up);
            if (InScene && !LookAt.HasValue) Yaw = Mathf.Repeat(View.transform.eulerAngles.y, 360f);
            PaperFigure.Around = View.transform.eulerAngles.y;
            Hotspot.Facing = View.transform.eulerAngles.y;
            dome.position = View.transform.position;

            Step(dt);
            // Whoever is following gets out of the way of the camera when it comes too close.
            Walker other = Active == Duck ? (Walker)Moose : Duck;
            Vector3 between = other.Position + Vector3.up * (other == Duck ? 0.8f : 1.6f) - View.transform.position;
            Unseen = !InScene && Together && between.magnitude < (Unseen ? 3.1f : 2.7f);
            if (Together) Moose.Show(!(Unseen && other == Moose));
            Duck.Show(!(Unseen && other == Duck));
            compass.Show(!InScene);
            if (!InScene) Point();
        }

        Vector3 stand;

        /// <summary>Whether the camera would be inside a wall or a roof here.</summary>
        protected virtual bool Walled(Vector3 p) { return false; }
        /// <summary>Cuts straight to the player instead of gliding there, after they have been moved far away.</summary>
        protected void Cut(float yaw)
        {
            placed = false;
            Yaw = yaw;
            room = 1f;
        }
        /// <summary>Somewhere of its own, where the compass shows only landmarks.</summary>
        protected virtual bool Apart { get { return false; } }

        /// <summary>How much of the way back from the player is clear, from 0.3 to 1.</summary>
        float Room(Vector3 from, Vector3 back)
        {
            const int steps = 12;
            for (int i = 2; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector3 p = from + back * t;
                if (Walled(p)) return Mathf.Max(0.2f, t - 1.4f / steps);
                foreach (Solid s in Stage.Solids)
                {
                    // Posts and tree trunks are too thin to matter.
                    if (s.Off || p.y > s.Top || p.y < s.Bottom || (s.Radius > 0f && s.Radius < 0.5f)) continue;
                    if (s.Under(p, 0.25f)) return Mathf.Max(0.3f, t - 1.2f / steps);
                }
            }
            return 1f;
        }

        protected override void HangSky()
        {
            var ball = new MeshKit { Glow = 1f };
            ball.Ball(Vector3.zero, Vector3.one * 300f, 24, 12, (u, v) => Color.white);
            var skin = new Material(Resources.Load<Shader>("DDM_Dome"));
            skin.SetTexture("_Painting", Look.Picture(SkyName, TextureWrapMode.Clamp));
            skin.SetVector("_Tint", SkyTint);
            skin.SetVector("_Turn", new Vector4(SkyTurn, 0.0004f, 0f, 0f));
            dome = ball.Spawn("Sky", Root, skin);
            webbed = new Prints(Root, Light, true, 26);
            hooves = new Prints(Root, Light, false, 26);
            compass = new Compass(View.transform, Lens);
            TouchPad.CanLook = true;
        }

        void OnDisable()
        {
            // The other scenes look at everything from the front.
            Shader.SetGlobalFloat("_DDMDark", 0f);
            PaperFigure.Around = null;
            Hotspot.Facing = 0f;
            TouchPad.CanLook = false;
        }

        // ---------------------------------------------------------------- Finding the way

        void Point()
        {
            TouchPad.CanLook = true;
            compass.Begin(Yaw);
            if (!Apart) foreach (Hotspot h in Spots) if (h.Left > 0) compass.Mark(h.Position - Active.Position, Look.Hex(0xFFC62E), 0.75f);
            foreach (KeyValuePair<Func<Vector3?>, Color> mark in Landmarks)
            {
                Vector3? at = mark.Key();
                if (at.HasValue) compass.Mark(at.Value - Active.Position, mark.Value, 1.25f);
            }
            if (!Exit.Locked && !Apart) compass.Mark(Exit.Ground - Active.Position, Look.Hex(0xE3141E), 1.5f);
            compass.End();
        }

        // ---------------------------------------------------------------- Footprints

        void Step(float dt)
        {
            webbed.Tick(dt, Duck, Marks(Duck) && !Duck.Floating, Stage, 0.42f, 0.13f);
            hooves.Tick(dt, Moose, Together && Marks(Moose), Stage, 0.8f, 0.3f);
        }

        /// <summary>Whether the ground here takes a print.</summary>
        protected virtual bool Marks(Walker who) { return who.Grounded && who.Standing == null && who.Position.y > Stage.Sea; }

        // ---------------------------------------------------------------- Company

        float stuck, detour, side = 1f;
        Vector3 lastSeen;

        protected override void Follow(Walker other)
        {
            // It walks beside the one in front, on whichever side it already is, and never between them and the camera.
            Vector3 right = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right, ahead = new Vector3(-right.z, 0f, right.x), from = other.Position - Active.Position;
            float aside = Vector3.Dot(from, right);
            if (Mathf.Abs(aside) > 0.8f) side = Mathf.Sign(aside);
            Vector3 beside = Active.Position + right * (side * (other == Duck ? 2f : 3.4f)) + ahead * (other == Duck ? 0.5f : 1.8f);
            bool clear = !OutOfBounds(other, beside) && Mathf.Abs(Stage.Height(beside.x, beside.z) - Active.Position.y) < 2.2f && !Stage.Blocked(new Vector3(beside.x, Stage.Height(beside.x, beside.z), beside.z), other.Radius, 0.3f);
            // Where it is too narrow to walk abreast, it drops back behind the camera.
            bool behind = !clear && other == Moose && Vector3.Dot(from, ahead) < 0f;
            if (!clear) beside = behind ? Active.Position - ahead * (distance + 3.2f) : Active.Position;
            if (behind && OutOfBounds(other, beside)) { beside = Active.Position; behind = false; }
            Vector3 d = beside - other.Position;
            var flat = new Vector2(d.x, d.z);
            float far = flat.magnitude, near = clear || behind ? 0.9f : other == Duck ? 2.1f : 3.1f;
            // It waits on the shore while the duck swims.
            if (OutOfBounds(other, Active.Position) && far < 40f) return;
            other.Haste = Mathf.Lerp(1f, 2.4f, (far - 1.5f) / 5f);
            if (far < near) { stuck = 0f; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            stuck = (other.Position - lastSeen).magnitude < 0.3f * dt ? stuck + dt : Mathf.Max(0f, stuck - dt * 0.5f);
            lastSeen = other.Position;
            if (far > 26f || stuck > 2.2f)
            {
                Appear(other);
                return;
            }
            if (stuck > 0.4f && detour <= 0f) detour = 0.8f;
            detour -= dt;
            Vector2 way = flat.normalized;
            if (detour > 0f) way = Turned(way, stuck > 1.2f ? -75f : 75f);
            foreach (Heavy h in Heavies)
            {
                var b = new Vector2(h.Position.x - other.Position.x, h.Position.z - other.Position.z);
                if (h.Solid.Off || b.magnitude > h.Solid.Radius + other.Radius + 0.7f || Vector2.Dot(b, way) < 0f) continue;
                var around = new Vector2(-b.y, b.x).normalized;
                way = Vector2.Dot(around, way) < 0f ? new Vector2(-around.x, -around.y) : around;
            }
            other.Controls.Direction = way * Mathf.Clamp01((far - near) * 1.5f + 0.35f);
        }

        /// <summary>Someone left far behind turns up again just behind the camera, where nobody sees it happen.</summary>
        void Appear(Walker other)
        {
            float[] turns = { 180f, 150f, 210f, 125f, 235f };
            for (float far = 10f; far >= 4f; far -= 2f)
            {
                foreach (float turn in turns)
                {
                    Vector3 p = Active.Position + Quaternion.Euler(0f, Yaw + turn, 0f) * new Vector3(0f, 0f, far);
                    if (p.x < Stage.Left + 1f || p.x > Stage.Right - 1f || p.z < Stage.Front + 1f || p.z > Stage.Back - 1f) continue;
                    p.y = Stage.Height(p.x, p.z);
                    if (p.y < Stage.Sea - 0.2f || Mathf.Abs(p.y - Active.Position.y) > 3f || OutOfBounds(other, p) || Walled(p + Vector3.up) || Stage.Blocked(p, other.Radius, 0.1f)) continue;
                    other.Place(p, Yaw);
                    stuck = 0f;
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- Land

        /// <summary>One square of ground, with a point about every metre.</summary>
        protected void Tile(Func<float, float, float> h, Func<float, float, float, float, Color> paint, Surface surface, Material skin, float x0, float x1, float z0, float z1, float fine = 1f)
        {
            int across = Mathf.RoundToInt((x1 - x0) / fine), deep = Mathf.RoundToInt((z1 - z0) / fine);
            var p = new Vector3[across + 1, deep + 1];
            var n = new Vector3[across + 1, deep + 1];
            var c = new Color[across + 1, deep + 1];
            for (int i = 0; i <= across; i++)
            {
                for (int k = 0; k <= deep; k++)
                {
                    float x = Mathf.Lerp(x0, x1, (float)i / across), z = Mathf.Lerp(z0, z1, (float)k / deep), y = h(x, z);
                    float dx = (h(x + 0.3f, z) - h(x - 0.3f, z)) / 0.6f, dz = (h(x, z + 0.3f) - h(x, z - 0.3f)) / 0.6f;
                    p[i, k] = new Vector3(x, y, z);
                    n[i, k] = new Vector3(-dx, 1f, -dz).normalized;
                    c[i, k] = paint(x, z, y, Mathf.Sqrt(dx * dx + dz * dz));
                }
            }
            var kit = new MeshKit { Surface = surface };
            kit.Sheet(p, n, c);
            kit.Spawn("Ground", Root, skin);
        }
    }

    /// <summary>A compass at the top of the screen. It turns with the camera, and little beads show where to go.</summary>
    public class Compass
    {
        const float Far = 2.9f, Size = 0.15f;
        readonly Transform root, dial;
        readonly Transform[] letters = new Transform[4];
        readonly List<Transform> beads = new List<Transform>();
        readonly List<Color> colors = new List<Color>();
        int used;
        float yaw;

        public Compass(Transform camera, float lens)
        {
            float half = Far * Mathf.Tan(lens * 0.5f * Mathf.Deg2Rad), scale = half * 2f * Size * 0.5f;
            root = new GameObject("Compass").transform;
            root.SetParent(camera, false);
            root.localPosition = new Vector3(0f, half - scale * 1.45f, Far);
            root.localScale = Vector3.one * scale;

            // A paper face with a star of eight points, each half light and half dark.
            var kit = new MeshKit { Glow = 1f };
            Color ink = Look.Hex(0x12354A), paper = Look.Hex(0xFBF6E8), red = Look.Hex(0xE3141E);
            Ring(kit, 0f, 0.93f, paper, 0.01f);
            Ring(kit, 0.93f, 1.03f, ink, 0f);
            Ring(kit, 0.6f, 0.625f, ink, -0.002f);
            for (int layer = 0; layer < 2; layer++)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = (i + (layer == 0 ? 0.5f : 0f)) * Mathf.PI / 2f, reach = layer == 0 ? 0.42f : 0.62f;
                    Vector3 tip = Way(a) * reach, left = Way(a - Mathf.PI / 4f) * 0.15f, right = Way(a + Mathf.PI / 4f) * 0.15f, up = Vector3.back * (0.004f + layer * 0.004f);
                    kit.Triangle(up, left + up, tip + up, Vector3.back, i == 0 && layer == 1 ? red : ink);
                    kit.Triangle(up, right + up, tip + up, Vector3.back, i == 0 && layer == 1 ? Look.Tone(red, 0.7f) : Look.Hex(0xB9CBD2));
                }
            }
            dial = kit.Spawn("Dial", root, new Look().Solid(true));
            const string names = "NESW";
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Letter");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshRenderer>().sharedMaterial = new Look().Solid(true);
                go.AddComponent<MeshFilter>().sharedMesh = PixelFont.Line(names.Substring(i, 1), 0.032f, i == 0 ? red : ink);
                letters[i] = go.transform;
            }
        }

        static Vector3 Way(float a) { return new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f); }

        static void Ring(MeshKit kit, float inner, float outer, Color c, float z)
        {
            const int sides = 32;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Way(i * Mathf.PI * 2f / sides), b = Way((i + 1) * Mathf.PI * 2f / sides), d = Vector3.forward * z;
                if (inner <= 0f) kit.Triangle(d, a * outer + d, b * outer + d, Vector3.back, c);
                else kit.Quad(a * inner + d, b * inner + d, b * outer + d, a * outer + d, Vector3.back, c);
            }
        }

        public void Show(bool show) { root.gameObject.SetActive(show); }

        public void Begin(float turned)
        {
            yaw = turned;
            used = 0;
            dial.localRotation = Quaternion.Euler(0f, 0f, yaw);
            for (int i = 0; i < 4; i++) letters[i].localPosition = Way((i * 90f - yaw) * Mathf.Deg2Rad) * 0.77f + Vector3.back * 0.012f;
        }

        /// <summary>A bead on the rim toward something. It grows as you get close.</summary>
        public void Mark(Vector3 offset, Color color, float big)
        {
            // Each bead keeps the colour it was made with, so look for a spare one that matches.
            int at = used;
            while (at < beads.Count && !Same(colors[at], color)) at++;
            if (at == beads.Count)
            {
                var kit = new MeshKit { Glow = 1f };
                Ring(kit, 0f, 0.1f, Look.Hex(0x12354A), 0f);
                Ring(kit, 0f, 0.075f, color, -0.003f);
                beads.Add(kit.Spawn("Bead", root, dial.GetComponent<MeshRenderer>().sharedMaterial));
                colors.Add(color);
            }
            Transform bead = beads[at];
            beads[at] = beads[used];
            colors[at] = colors[used];
            beads[used] = bead;
            colors[used] = color;
            used++;
            float away = new Vector2(offset.x, offset.z).magnitude, a = Mathf.Atan2(offset.x, offset.z) - yaw * Mathf.Deg2Rad;
            bead.localPosition = Way(a) * 1.0f + Vector3.back * (0.02f + 0.001f * used);
            bead.localScale = Vector3.one * (big * Mathf.Lerp(1.7f, 0.85f, Mathf.Clamp01(away / 45f)));
        }

        static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f; }

        public void End()
        {
            for (int i = 0; i < beads.Count; i++) beads[i].gameObject.SetActive(i < used);
        }
    }

    /// <summary>Footprints that are pressed into the sand and slowly fill in again.</summary>
    public class Prints
    {
        const float Life = 7f;
        readonly Transform[] marks;
        readonly float[] ages;
        int next;
        bool left;
        Vector3 last;

        public Prints(Transform parent, Look light, bool webbed, int count)
        {
            var kit = new MeshKit { Glow = 1f };
            Color dent = Look.Hex(0x6B4A32, 0.42f), rim = Look.Hex(0xFFF6E6, 0.4f);
            if (webbed)
            {
                Vector3 heel = new Vector3(0f, 0f, -0.1f);
                Vector3[] toes = { new Vector3(-0.13f, 0f, 0.09f), new Vector3(0f, 0f, 0.15f), new Vector3(0.13f, 0f, 0.09f) };
                for (int i = 0; i < 2; i++)
                {
                    Vector3 web = (toes[i] + toes[i + 1]) * 0.42f;
                    kit.Triangle(heel, toes[i], web, Vector3.up, dent);
                    kit.Triangle(heel, web, toes[i + 1], Vector3.up, dent);
                }
            }
            else
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = new Vector3(s * 0.02f, 0f, -0.15f), b = new Vector3(s * 0.13f, 0f, -0.1f), c = new Vector3(s * 0.12f, 0f, 0.06f), d = new Vector3(s * 0.04f, 0f, 0.19f);
                    kit.Quad(a, b, c, d, Vector3.up, dent);
                    kit.Quad(b, b + new Vector3(s * 0.025f, 0f, 0f), c + new Vector3(s * 0.025f, 0f, 0f), c, Vector3.up, rim);
                }
            }
            Material skin = light.Glass();
            skin.renderQueue = 2986;
            marks = new Transform[count];
            ages = new float[count];
            for (int i = 0; i < count; i++)
            {
                marks[i] = kit.Spawn("Footprint", parent, skin);
                marks[i].gameObject.SetActive(false);
                ages[i] = Life;
            }
        }

        public void Tick(float dt, Walker who, bool pressing, Stage stage, float stride, float apart)
        {
            for (int i = 0; i < marks.Length; i++)
            {
                if (ages[i] >= Life) continue;
                ages[i] += dt;
                marks[i].localScale = Vector3.one * Mathf.Clamp01((Life - ages[i]) * 0.7f);
                if (ages[i] >= Life) marks[i].gameObject.SetActive(false);
            }
            Vector3 way = who.Position - last;
            way.y = 0f;
            if (way.magnitude < stride) return;
            Vector3 ahead = way.normalized;
            bool jumped = way.magnitude > stride * 3f;
            last = who.Position;
            if (!pressing || jumped) return;
            left = !left;
            Vector3 at = who.Position + new Vector3(ahead.z, 0f, -ahead.x) * (left ? -apart : apart);
            at.y = stage.Height(at.x, at.z);
            // Lies along the slope it is pressed into.
            float dx = stage.Height(at.x + 0.2f, at.z) - stage.Height(at.x - 0.2f, at.z), dz = stage.Height(at.x, at.z + 0.2f) - stage.Height(at.x, at.z - 0.2f);
            Vector3 up = new Vector3(-dx / 0.4f, 1f, -dz / 0.4f).normalized;
            Vector3 along = (ahead - up * Vector3.Dot(ahead, up)).normalized;
            marks[next].localPosition = at + up * 0.05f;
            marks[next].localRotation = Quaternion.LookRotation(along, up);
            marks[next].localScale = Vector3.one;
            marks[next].gameObject.SetActive(true);
            ages[next] = 0f;
            next = (next + 1) % marks.Length;
        }
    }
}
