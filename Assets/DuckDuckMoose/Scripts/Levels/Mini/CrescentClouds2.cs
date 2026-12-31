using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Join the Stars. The seven stars of the Plough hang between the islands. The duck lights them in order, each one
    /// draws a line from the last, and the lines are solid enough for a moose. Overhead the real one fills in as they go.
    /// </summary>
    public class CrescentClouds2 : MiniLevel
    {
        protected override int World { get { return 4; } }
        protected override int Level { get { return 2; } }
        protected override string Title { get { return "JOIN THE STARS"; } }

        const float AEnd = 18f, MStart = 52f, MEnd = 64f, EStart = 104f, Wide = 1.05f;
        static readonly Vector3 FallenAt = new Vector3(61.2f, 0f, 1f);

        /// <summary>The path: the edge of an island, the stars, the edge of the next. Joints that are not stars have number -1.</summary>
        static readonly Vector3[] Joints =
        {
            new Vector3(AEnd - 0.3f, 0f, 0f), new Vector3(24.5f, 1.1f, 0.6f), new Vector3(33.4f, 2.1f, 2.2f), new Vector3(43f, 1.1f, -0.4f), new Vector3(MStart + 0.3f, 0f, 0f),
            new Vector3(MEnd - 0.3f, 0f, 0f), new Vector3(69.8f, 1f, 0.6f), new Vector3(79f, 2.3f, 2.2f), new Vector3(89.6f, 2.2f, -0.8f), new Vector3(98f, 1f, 0.8f), new Vector3(EStart + 0.3f, 0f, 0f)
        };
        static readonly int[] StarOf = { -1, 0, 1, 2, -1, -1, 3, 4, 5, 6, -1 };
        /// <summary>The Plough as it is in the sky: the handle first, then around the bowl.</summary>
        static readonly Vector2[] Plough =
        {
            new Vector2(-9.4f, 3.4f), new Vector2(-5.6f, 4.1f), new Vector2(-2.7f, 2.4f), new Vector2(0.6f, 1.4f), new Vector2(1.6f, -2f), new Vector2(6.6f, -2.2f), new Vector2(7.6f, 1.9f)
        };

        readonly Transform[] stars = new Transform[7], links = new Transform[10], sky = new Transform[7];
        readonly Solid[] pads = new Solid[7];
        readonly float[] grown = new float[10];
        readonly List<Bouncer> clouds = new List<Bouncer>();
        Transform halo, pole;
        Material haloSkin;
        int lit;
        bool fallen = true;
        float flight = -1f;

        protected override void Setup()
        {
            Heavens.Light(Light);
            Light.Above = new Color(0.46f, 0.52f, 0.72f);
            SkyName = "SkyCrescent";
            SkyTint = new Color(0.82f, 0.84f, 1f);
            SkyHorizon = 0.24f;
            Haze = Look.Hex(0x7D93BD);
            HazeRange = new Vector2(36f, 150f);
            HazeStrength = 0.86f;
            Earth = Look.Hex(0x9FB3C4);
            Soil = Surface.Rock;
            Dust = Look.Hex(0xEAF2FF);
            Stage.Left = -4f;
            Stage.Right = 130f;
            Stage.Front = -5.6f;
            Stage.Back = 6f;
            Stage.Height = Ground;
            VistaAim = new Vector3(58f, 6f, 6f);
            VistaAway = new Vector3(-12f, 4.5f, -46f);
            Pit = -8f;
        }

        float Ground(float x, float z)
        {
            if (x < AEnd || x > MStart && x < MEnd || x > EStart) return 0f;
            for (int i = 0; i < links.Length; i++)
            {
                Vector3 a = Joints[i], b = Joints[i + 1];
                if (grown[i] < 0.95f || x < a.x || x > b.x) continue;
                Vector3 p = Vector3.Lerp(a, b, (x - a.x) / (b.x - a.x));
                if (Mathf.Abs(z - p.z) < Wide + 0.15f) return p.y;
            }
            return -60f;
        }

        static float Middle(float x)
        {
            for (int i = 0; i + 1 < Joints.Length; i++)
                if (x < Joints[i + 1].x) return Mathf.Lerp(Joints[i].z, Joints[i + 1].z, Mathf.Clamp01((x - Joints[i].x) / (Joints[i + 1].x - Joints[i].x)));
            return 0f;
        }

        protected override void Build()
        {
            Keepsake sparks = Finds.Sparks(), thread = Finds.Thread(), stones = Finds.Moonstones();
            Patch(sparks, new Vector3(8f, 0f, -2.4f));
            Patch(thread, new Vector3(13.6f, 0f, 3f), Needs.Moose);
            Patch(stones, new Vector3(36.9f, 3f, 4f), Needs.Duck);
            Patch(sparks, new Vector3(55.4f, 0f, -2.8f));
            Hotspot under = Patch(stones, new Vector3(56.2f, 0f, 3.6f), Needs.Anyone, 1.9f);
            Patch(thread, new Vector3(82.8f, 3.3f, 4.2f), Needs.Duck);
            Patch(sparks, new Vector3(110f, 0f, -2.4f), Needs.Moose);
            Patch(thread, new Vector3(115.2f, 2.2f, 3.6f), Needs.Duck);
            Patch(stones, new Vector3(119f, 0f, -1.8f));
            Cover(under, Heavy.Boulder(Stage, Root, Light, new Vector3(56.2f, 0f, 3.6f)));
            Leave(new Vector3(125f, 0f, -0.4f));

            Heavens.Island(Land, -9f, AEnd + 0.1f, -5.6f, 7f, 0f, 13);
            Heavens.Island(Land, MStart - 0.1f, MEnd + 0.1f, -5.6f, 7f, 0f, 15);
            Heavens.Island(Land, EStart - 0.1f, 138f, -5.6f, 7f, 0f, 19);
            Heavens.Islet(Land, Stage, new Vector3(36.9f, 3f, 4f), 1.5f, 4);
            Heavens.Islet(Land, Stage, new Vector3(82.8f, 3.3f, 4.2f), 1.5f, 5);
            Rock(112.9f, 3.8f, 1.05f, 1.15f);
            Rock(115.2f, 3.7f, 1.45f, 2.2f);
            Land.KeepClear(FallenAt.x, FallenAt.z, 1.8f);

            float[,] puffs = { { 21.3f, 0.3f, 0.4f }, { 28.9f, 1.2f, 1.2f }, { 38.4f, 1.3f, 0.6f }, { 67f, 0.2f, 0.4f }, { 74.4f, 1.3f, 1.4f }, { 84.4f, 1.7f, 0.4f }, { 93.8f, 1.2f, 0f } };
            for (int i = 0; i < puffs.GetLength(0); i++)
                clouds.Add(new Bouncer(new Vector3(puffs[i, 0], puffs[i, 1], puffs[i, 2]), 1.35f, 1.1f, Root, Land.Solid, 50 + i, Heavens.White, Heavens.Shade, Stage) { Up = 7.5f, High = 8.8f, Drift = Vector3.forward * (i % 2 == 0 ? 0f : 0.5f) });
            Stage.Spring = (who, on) =>
            {
                if (who != Duck) return 0f;
                foreach (Bouncer c in clouds) if (c.Solid == on) return c.Throw(Controls.ActHeld && Active == Duck);
                return 0f;
            };
            Stars();
            Overhead();
            foreach (float[] m in new[] { new[] { -5f, AEnd }, new[] { MStart, MEnd }, new[] { EStart, 130f } }) Heavens.Meadow(Land, m[0], m[1], 0f);
            Heavens.Lantern(Land, new Vector3(4.4f, 0f, 4.6f));
            Heavens.Lantern(Land, new Vector3(53.4f, 0f, 5.2f));
            Heavens.Lantern(Land, new Vector3(107f, 0f, 4.6f));
            Heavens.Lantern(Land, new Vector3(122f, 0f, 4.2f));
            Heavens.Distance(Land, Root, -20f, 134f, false);
        }

        void Rock(float x, float z, float radius, float top)
        {
            CrashBeach.FlatRock(Land.Near(x), x, z, radius, top, -0.4f, Heavens.Stone, Land.Dice);
            Stage.Solids.Add(Solid.Round(x, z, radius, top));
            Land.KeepClear(x, z, radius + 0.6f);
            Land.Shade(new Vector3(x, 0f, z), radius * 1.5f);
        }

        static MeshKit StarShape(float size, bool on)
        {
            var kit = new MeshKit { Glow = on ? 1f : 0.35f };
            kit.Place(Vector3.zero, Quaternion.identity, size / 0.3f);
            // Finds.Star lies flat, so it makes a platform as it is.
            Finds.Star(kit, 5, on ? Look.Hex(0xFFD85E) : Look.Hex(0x8D9CC8), on ? Look.Hex(0xFFFBE0) : Look.Hex(0xC4CFEC), on ? 1f : 0.35f, 0.3f);
            return kit;
        }

        void Stars()
        {
            for (int i = 0; i < Joints.Length; i++)
            {
                int s = StarOf[i];
                if (s < 0) continue;
                stars[s] = StarShape(1.5f, false).Spawn("Star", Root, Light.Plants(Vector3.zero, 0f), Light.Ink());
                stars[s].localPosition = Joints[i] + Vector3.down * 0.06f;
                pads[s] = Solid.Round(Joints[i].x, Joints[i].z, 1.15f, Joints[i].y);
                pads[s].Bottom = Joints[i].y - 0.5f;
                Stage.Solids.Add(pads[s]);
            }
            // One of them came down in the night.
            pads[3].Off = true;
            stars[3].localPosition = FallenAt + Vector3.up * 0.55f;
            stars[3].localRotation = Quaternion.Euler(0f, 0f, 18f);

            for (int i = 0; i < links.Length; i++)
            {
                if (i == 4) continue;
                Vector3 a = Joints[i], b = Joints[i + 1];
                float length = (b - a).magnitude;
                var kit = new MeshKit { Glow = 1f };
                Color edge = Look.Hex(0xFFF6CF, 0.95f), inside = Look.Hex(0xBFD6FF, 0.42f), bright = Look.Hex(0xE9F1FF, 0.62f);
                int planks = Mathf.RoundToInt(length / 0.85f);
                for (int k = 0; k < planks; k++)
                {
                    float x0 = length * k / planks + 0.04f, x1 = length * (k + 1f) / planks - 0.04f;
                    kit.Quad(new Vector3(x0, 0f, -Wide), new Vector3(x1, 0f, -Wide), new Vector3(x1, 0f, Wide), new Vector3(x0, 0f, Wide), Vector3.up, k % 2 == 0 ? inside : bright);
                    kit.Quad(new Vector3(x0, -0.16f, -Wide), new Vector3(x1, -0.16f, -Wide), new Vector3(x1, 0f, -Wide), new Vector3(x0, 0f, -Wide), Vector3.back, edge);
                }
                kit.Tube(new Vector3(0f, 0.02f, Wide), new Vector3(length, 0.02f, Wide), 0.05f, edge, 5);
                kit.Tube(new Vector3(0f, 0.02f, -Wide), new Vector3(length, 0.02f, -Wide), 0.06f, edge, 5);
                Material skin = Light.Glass();
                skin.renderQueue = 2980;
                links[i] = kit.Spawn("Line of light", Root, skin);
                links[i].localPosition = a;
                links[i].localRotation = Quaternion.Euler(0f, Mathf.Atan2(a.z - b.z, b.x - a.x) * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, new Vector2(b.x - a.x, b.z - a.z).magnitude) * Mathf.Rad2Deg);
                links[i].gameObject.SetActive(false);
            }
            // What shows which star is next.
            var ring = new MeshKit { Glow = 1f };
            for (int i = 0; i < 24; i++)
            {
                float a0 = i * Mathf.PI / 12f, a1 = (i + 0.62f) * Mathf.PI / 12f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Color c = Look.Hex(0xFFE88A, 0.9f), none = Look.Hex(0xFFE88A, 0f);
                ring.Quad(d0 * 1.25f, d1 * 1.25f, d1 * 1.42f, d0 * 1.42f, Vector3.up, c);
                ring.Quad(d0 * 1.3f, d1 * 1.3f, d1 * 1.3f + Vector3.up * 1.5f, d0 * 1.3f + Vector3.up * 1.5f, -d0, c, c, none, none, 0f, 0f, 0f, 0f);
            }
            haloSkin = Light.Glass();
            halo = ring.Spawn("Next star", Root, haloSkin);
        }

        static Vector3 High(Vector2 p) { return new Vector3(68f + p.x * 2.3f, 18f + p.y * 1.75f, 62f); }

        /// <summary>The Plough itself, dim to begin with, and the star it points at.</summary>
        void Overhead()
        {
            var kit = new MeshKit { Glow = 1f };
            Color dim = Look.Hex(0x9FB4DC), line = Look.Hex(0x6E84B4);
            for (int i = 0; i < 7; i++)
            {
                kit.Ball(High(Plough[i]), 0.36f, dim, 8);
                kit.Tube(High(Plough[i]), High(Plough[i == 6 ? 3 : i + 1]), 0.05f, line, 4);
            }
            kit.Spawn("Plough", Root, Land.Solid);
            for (int i = 0; i < 7; i++)
            {
                kit = new MeshKit { Glow = 1f };
                kit.Place(High(Plough[i]) + Vector3.back, Quaternion.Euler(-90f, 0f, 0f), 5f);
                Finds.Star(kit, 4, Look.Hex(0xFFF2B4), Color.white, 1f);
                kit.Place(Vector3.back * 0.6f);
                if (i > 0) kit.Tube(High(Plough[i - 1]), High(Plough[i]), 0.12f, Look.Hex(0xFFF0B8), 5);
                if (i == 6) kit.Tube(High(Plough[6]), High(Plough[3]), 0.12f, Look.Hex(0xFFF0B8), 5);
                kit.Place(Vector3.zero);
                sky[i] = kit.Spawn("Lit star", Root, Land.Solid);
                sky[i].gameObject.SetActive(false);
            }
            kit = new MeshKit { Glow = 1f };
            // Through the two at the end of the bowl, five times as far again.
            Vector3 north = High(new Vector2(10.6f, 7.4f));
            kit.Place(north, Quaternion.Euler(-90f, 0f, 0f), 8f);
            Finds.Star(kit, 4, Look.Hex(0xBFE4FF), Color.white, 1f);
            kit.Place(Vector3.zero);
            for (int i = 1; i < 9; i++) kit.Ball(Vector3.Lerp(High(Plough[6]), north, i / 9f), 0.13f, Look.Hex(0xDDF0FF), 6);
            pole = kit.Spawn("North star", Root, Land.Solid);
            pole.gameObject.SetActive(false);
        }

        Vector3 StarAt(int s) { for (int i = 0; i < StarOf.Length; i++) if (StarOf[i] == s) return Joints[i]; return Vector3.zero; }

        void Light7(int s)
        {
            lit = s + 1;
            Vector3 at = StarAt(s), was = stars[s].localPosition;
            Object.Destroy(stars[s].gameObject);
            stars[s] = StarShape(1.5f, true).Spawn("Lit star", Root, Light.Plants(Vector3.zero, 0f), Light.Ink());
            stars[s].localPosition = was;
            sky[s].gameObject.SetActive(true);
            Fluff.Burst(at + Vector3.up * 0.3f, 12, 2.6f, 3.6f, 0.14f, 3f);
            string[] tune = { "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN" };
            Text.Note(tune[s] + (s == 6 ? "! THAT'S ALL OF THEM!" : "!"), 1.6f);
            if (s == 6) Play(Whole());
        }

        IEnumerator Whole()
        {
            yield return Wait(1.2f);
            LookAt = new Vector3(74f, 18f, 62f);
            StandAt = new Vector3(6f, -13f, -66f);
            yield return Wait(1.2f);
            yield return Say(Speaker.Duck, "IT'S A GIANT SPOON!");
            pole.gameObject.SetActive(true);
            yield return Say(Speaker.Moose, "THE END OF IT IS POINTING AT SOMETHING.");
            yield return Say(Speaker.Duck, "SOUP, PROBABLY.");
            LookAt = null;
            StandAt = null;
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene || !fallen || flight >= 0f || new Vector2(at.x - FallenAt.x, at.z - FallenAt.z).magnitude > 2.5f) return;
            flight = 0f;
            Shake(0.5f);
            Fluff.Burst(FallenAt + Vector3.up * 0.6f, 12, 3f, 4f, 0.2f, 4f);
            Remark(Speaker.Moose, "SOMEBODY DROPPED THIS.");
        }

        /// <summary>Whether a line of light may be drawn yet: everything before it has to be lit.</summary>
        bool Drawn(int link)
        {
            if (link == 4) return false;
            int to = StarOf[link + 1], from = StarOf[link];
            return to >= 0 ? lit > to : lit > from;
        }

        protected override void Live(float dt, bool playing)
        {
            foreach (Bouncer c in clouds) c.Tick(Clock, dt);
            if (flight >= 0f && fallen)
            {
                flight = Mathf.Min(1f, flight + dt / 1.1f);
                Vector3 to = StarAt(3) + Vector3.down * 0.06f;
                stars[3].localPosition = Vector3.Lerp(FallenAt + Vector3.up * 0.55f, to, flight) + Vector3.up * Mathf.Sin(flight * Mathf.PI) * 4f;
                stars[3].localRotation = Quaternion.Euler(0f, flight * 720f, 18f * (1f - flight));
                if (flight >= 1f)
                {
                    fallen = false;
                    pads[3].Off = false;
                    Fluff.Burst(to, 10, 2f, 3f, 0.14f, 3f);
                }
            }
            for (int i = 0; i < links.Length; i++)
            {
                if (links[i] == null || grown[i] >= 1f || !Drawn(i)) continue;
                links[i].gameObject.SetActive(true);
                grown[i] = Mathf.Min(1f, grown[i] + dt * 1.5f);
                links[i].localScale = new Vector3(Mathf.SmoothStep(0f, 1f, grown[i]), 1f, 1f);
            }
            bool next = lit < 7;
            halo.gameObject.SetActive(next);
            if (next)
            {
                Vector3 at = lit == 3 && fallen ? stars[3].localPosition : StarAt(lit);
                halo.localPosition = at + Vector3.up * 0.05f;
                halo.localRotation = Quaternion.Euler(0f, Clock * 30f, 0f);
                Look.Fade(haloSkin, 0.6f + 0.4f * Mathf.Sin(Clock * 4f));
                if (playing && !(lit == 3 && fallen) && Duck.Grounded && (Duck.Position - at).magnitude < 1.5f) Light7(lit);
            }
            if (!playing) return;
            if (Active == Moose && lit == 0 && Moose.Position.x > 14f) Remark(Speaker.Moose, "THAT'S A LONG WAY DOWN.");
            if (lit == 1 && Active == Duck) Remark(Speaker.Duck, "IT'S LIKE JOINING THE DOTS!");
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            if (lit == 3 && fallen && p.x > MStart)
            {
                if (flight >= 0f || new Vector2(p.x - FallenAt.x, p.z - FallenAt.z).magnitude > 6f) return false;
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE STAR BACK UP" : "TAB: THE MOOSE CAN KNOCK IT BACK UP");
                return true;
            }
            if (lit < 7 && Mathf.Abs(p.x - StarAt(lit).x) < 9.5f && Here(p))
            {
                Text.Hint(Active == Duck ? "SPACE: HOP TO THE STAR WITH THE RING OF LIGHT" : "TAB: THE DUCK CAN LIGHT THE NEXT STAR");
                return true;
            }
            return false;
        }

        /// <summary>Away from the hotspots, so that their own hints come first.</summary>
        bool Here(Vector3 p)
        {
            foreach (Hotspot h in Spots) if (h.Left > 0 && (h.Position - p).magnitude < 3f) return false;
            return true;
        }

        protected override void Follow(Walker other)
        {
            float a = Joints[0].x, b = a, c = Joints[5].x, d = c;
            for (int i = 0; i < 4; i++) if (grown[i] >= 1f) b = Joints[i + 1].x;
            for (int i = 5; i < 10; i++) if (grown[i] >= 1f) d = Joints[i + 1].x;
            float x = other.Position.x, to = Active.Position.x;
            bool first = b > MStart, second = d > EStart;
            // As far as the light goes, and then wait there.
            if (!first && to > b - 1f && x < b + 1f) { Wait(other, a, b); return; }
            if (!second && to > d - 1f && x > MStart && x < d + 1f) { Wait(other, c, d); return; }
            if (b > a && Lane(other, a, b, Middle, 0.6f)) return;
            if (d > c && Lane(other, c, d, Middle, 0.6f)) return;
            int mine = x < 35f ? 0 : x < 84f ? 1 : 2, theirs = to < 35f ? 0 : to < 84f ? 1 : 2;
            if (mine < theirs && (mine == 0 ? !first : !second)) return;
            if (other.Position.y > 2.6f || Active.Position.y > 2.6f) return;
            base.Follow(other);
        }

        void Wait(Walker other, float left, float right)
        {
            float x = other.Position.x, goal = right - 0.9f;
            // One place short of the end, so the duck has room to land.
            if (Mathf.Abs(goal - x) < 0.8f || x > goal) return;
            float off = Middle(Mathf.Clamp(x + 0.5f, left, right)) - other.Position.z;
            other.Haste = 1.5f;
            other.Controls.Direction = Vector2.ClampMagnitude(new Vector2(x > left - 0.6f || Mathf.Abs(off) < 0.6f ? 1f : 0.04f, off * 2f), 1f);
        }

        protected override Vector3 Away(Vector3 p) { return new Vector3(0f, 2.9f, -17.6f); }

        protected override Vector3 Aim(Vector3 p) { return new Vector3(p.x + 0.8f, 2.2f + Mathf.Max(0f, p.y) * 0.8f + Mathf.Min(0f, p.y) * 0.3f, p.z * 0.5f - 0.3f); }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "SOMEBODY LEFT THE STARS OFF.");
            yield return Say(Speaker.Moose, "THEN SOMEBODY HAD BETTER TURN THEM ON.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Moose, "THAT BRIGHT ONE. SAILORS STEER BY IT.");
            yield return Say(Speaker.Duck, "DUCKS DON'T NEED TO. WE JUST KNOW.");
            yield return Say(Speaker.Moose, "HMM.");
        }
    }
}
