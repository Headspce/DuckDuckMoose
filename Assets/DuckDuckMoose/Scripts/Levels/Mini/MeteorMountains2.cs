using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The Long Climb. Straight up. Meteors heat the vents, the hot air lifts the duck to the next shelf, and up there
    /// is the winch that brings the moose up after it.
    /// </summary>
    public class MeteorMountains2 : MiniLevel
    {
        protected override int World { get { return 3; } }
        protected override int Level { get { return 2; } }
        protected override string Title { get { return "THE LONG CLIMB"; } }

        const float Floor = 12f, GapLeft = 31f, GapRight = 36f, Beat = 8f;
        // Where the vents are, one for each shelf except the last.
        static readonly Vector3[] Vents = { new Vector3(45.4f, 0f, 1f), new Vector3(4.4f, 12f, 1f), new Vector3(42f, 24f, 1.4f) };
        static readonly float[] LiftX = { 40.6f, 9.2f, 47.4f };
        static readonly Vector3 PineAt = new Vector3(29f, 24f, -0.6f), Crater = new Vector3(70f, 36f, 2f);

        readonly Mover[] lifts = new Mover[3];
        readonly Plate[] winches = new Plate[3];
        readonly Transform[] ropes = new Transform[3];
        readonly float[] heat = new float[3];
        Meteor meteor;
        Transform pine;
        Solid log;
        Snowfall snow;
        LostDuck cinder;
        Birds eagles;
        float fall, wait = 2f;
        bool felled;

        protected override void Setup()
        {
            Peaks.Light(Light);
            Light.Sun = new Color(0.6f, 0.62f, 0.78f);
            SkyName = "SkyMountains";
            SkyHorizon = 0.29f;
            Haze = Look.Hex(0x47508A);
            HazeRange = new Vector2(34f, 150f);
            HazeStrength = 0.75f;
            Earth = Look.Hex(0xDDE6F7);
            Soil = Surface.Snow;
            Dust = Look.Hex(0xF2F6FF);
            Stage.Left = -3f;
            Stage.Right = 82f;
            Stage.Front = -5.4f;
            Stage.Back = 6f;
            Stage.Height = (x, z) => 0f;
            VistaAim = new Vector3(36f, 21f, 6f);
            VistaAway = new Vector3(-14f, -2f, -60f);
        }

        static float Drawn(float x, float z)
        {
            float back = Mathf.Clamp01((z - 8f) / 12f);
            return 0.07f * Sculpt.Fbm(new Vector3(x * 0.35f, 0f, z * 0.4f), 2) + back * (0.5f + 3.4f * Sculpt.Fbm(new Vector3(x * 0.05f, 3f, z * 0.06f), 3));
        }

        protected override void Build()
        {
            Keepsake iron = Finds.Iron(), lenses = Finds.IceLenses(), echoes = Finds.Echoes();
            Patch(iron, new Vector3(9.4f, 0f, -2.2f));
            Patch(lenses, new Vector3(18f, 0f, 2.4f), Needs.Moose);
            Patch(echoes, new Vector3(29f, 2.2f, 3.4f), Needs.Duck);
            Hotspot under = Patch(iron, new Vector3(26.5f, 12f, 0.8f), Needs.Anyone, 1.8f);
            Patch(echoes, new Vector3(18.6f, 12f, -2f));
            Patch(lenses, new Vector3(13.4f, 14.2f, 3.6f), Needs.Duck);
            Patch(lenses, new Vector3(20.4f, 24f, -2.4f), Needs.Moose);
            Patch(echoes, new Vector3(38.6f, 24f, 2.8f));
            Patch(iron, new Vector3(60.6f, 38.2f, 3.4f), Needs.Duck);
            var ball = new MeshKit { Surface = Surface.Snow };
            ball.Ball(Vector3.zero, new Vector3(1.12f, 1.06f, 1.12f), 18, 11, (u, v) => Look.Tone(Look.Hex(0xEFF4FF), 0.94f + 0.12f * Sculpt.Noise(new Vector3(u * 12f, v * 9f, 1f))));
            Heavy snowball = Heavy.Make("Snowball", ball, 1.05f, true, Stage, Root, Light, new Vector3(26.5f, 12f, 0.8f));
            snowball.Ground = Floor;
            Cover(under, snowball);
            Leave(new Vector3(77.4f, 36f, -0.6f));
            cinder = Hide("CINDER", Crater + new Vector3(0f, -0.15f, 0f), 270f);
            cinder.Asleep = true;

            Land.Ground(Drawn, Peaks.Paint, Surface.Snow, -46f, 126f, -5.4f, 120f, new[] { Look.Hex(0xD9E4F6), Look.Hex(0x7D7A92), Look.Hex(0x5E5B74), Look.Hex(0x4A475E) }, null, -4f, 0.9f);
            Shelves();
            Machines();
            Steps();
            Peaks.Distance(Land, Drawn, -36f, 112f, 15f, 1.1f);

            meteor = new Meteor(Root, Light, 1.1f);
            meteor.Landed += at =>
            {
                for (int i = 0; i < 3; i++) if ((Behind(i) - at).magnitude < 0.5f) heat[i] = 5.4f;
                Shake(0.45f * Mathf.Clamp01(1.3f - (Active.Position - at).magnitude * 0.06f));
                Sand.Burst(at + Vector3.up * 0.3f, 12, 3f, 5f, 0.3f, 7f);
            };
            snow = new Snowfall(Root, Light, 60);
            eagles = new Birds(Root, Light, 3, new Vector3(40f, 31f, 22f), new Vector3(24f, 2f, 9f), 2.2f, Look.Hex(0x2A2A3C), 0.2f);
        }

        /// <summary>Meteors come down on the hot stones just behind a vent, clear of anyone standing in it.</summary>
        static Vector3 Behind(int vent) { return Vents[vent] + new Vector3(0f, 0.2f, 3f); }

        void Shelf(float left, float right, float top, int seed)
        {
            MeshKit kit = Land.Near((left + right) / 2f);
            Props.Ledge(kit, left, right, -5.4f, 7.5f, top, top - 2.6f, Look.Hex(0x8C89A0), Peaks.Snow, seed, Surface.Snow, 1.25f, true);
            var s = Solid.Box(left, right, -8f, 9f, top);
            s.Bottom = top - 2f;
            Stage.Solids.Add(s);
        }

        void Shelves()
        {
            Shelf(2f, 38.4f, 12f, 3);
            Shelf(11.4f, GapLeft, 24f, 5);
            Shelf(GapRight, 49.8f, 24f, 6);
            Shelf(49.6f, 82f, 36f, 7);
            // The mountain they grow out of: three great ribs, with open sky in between.
            Props.Crag(Land.Near(14f), new Vector3(14f, -1f, 13.5f), 9f, 30f, 3, Peaks.Groove, Peaks.Rib, 0.9f, 16f, 30, 14, 0.55f);
            Props.Crag(Land.Near(41f), new Vector3(41f, -1f, 14f), 8f, 34f, 9, Peaks.Groove, Peaks.Rib, 0.9f, 22f, 30, 14, 0.6f);
            Props.Crag(Land.Near(67f), new Vector3(67f, -1f, 12f), 13f, 37f, 5, Peaks.Groove, Peaks.Rib, 0.95f, 24f, 34, 16, 0.8f);
            for (int i = 0; i < 26; i++)
            {
                // Icicles under the lips of the shelves.
                float x = Land.Dice.Range(3f, 80f), top = x < 38f ? (i % 2 == 0 ? 12f : 24f) : x > 50f ? 36f : 24f;
                if (top == 24f && (x < 12.5f || x > GapLeft - 1f && x < GapRight + 1f) || top == 12f && x > 37f) continue;
                MeshKit kit = Land.Near(x);
                kit.Glow = 0.4f;
                kit.Tube(new Vector3(x, top - 0.5f, -5.5f), new Vector3(x, top - Land.Dice.Range(1.2f, 2.4f), -5.45f), 0.16f, 0.01f, 5, Look.Hex(0xBFE4FF), Look.Hex(0xF2FBFF));
            }
        }

        void Machines()
        {
            Color iron = Look.Hex(0x4A4C5E), wood = Look.Hex(0x8A6242);
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = Vents[i];
                MeshKit kit = Land.Near(v.x);
                kit.Surface = Surface.Rock;
                for (int k = 0; k < 11; k++)
                {
                    float a = k * Mathf.PI * 2f / 11f;
                    if (Mathf.Sin(a) < -0.75f) continue;
                    kit.Rock(v + new Vector3(Mathf.Cos(a) * 1.7f, 0.1f, Mathf.Sin(a) * 1.7f), new Vector3(0.5f, 0.38f, 0.45f), Look.Hex(0x4A3F4C), Land.Dice, 8);
                }
                kit.Rock(Behind(i) + Vector3.down * 0.1f, new Vector3(1.3f, 0.5f, 0.9f), Look.Hex(0x3A2E38), Land.Dice, 10);
                kit.Surface = Surface.Plain;
                kit.Glow = 0.85f;
                kit.Tube(v + Vector3.up * 0.02f, v + Vector3.up * 0.05f, 1.35f, 1.3f, 16, Look.Hex(0x9E3A24), Look.Hex(0xD96A34));
                kit.Glow = 0f;
                Land.KeepClear(v.x, v.z + 1f, 3f);
                Drafts.Add(new Updraft(v, 1.75f, v.y + Floor + 4.4f, Root, Light, Look.Hex(0xFFC98A, 0.7f), 40 + i) { Lift = 6.4f });

                // The lift: a timber platform on ropes.
                var cage = new MeshKit { Surface = Surface.Boards };
                cage.Box(new Vector3(0f, -0.14f, 0f), new Vector3(3.3f, 0.28f, 3.6f), wood);
                cage.Surface = Surface.Wood;
                for (int a = -1; a <= 1; a += 2)
                    for (int b = -1; b <= 1; b += 2) cage.Tube(new Vector3(a * 1.55f, 0f, b * 1.7f), new Vector3(0f, 5.4f, 0f), 0.04f, Look.Hex(0xC9AE84), 4);
                Vector3 low = new Vector3(LiftX[i], v.y + 0.15f, 0f), high = new Vector3(LiftX[i], v.y + Floor, 0f);
                lifts[i] = new Mover(cage.Spawn("Lift", Root, Land.Solid, Light.Ink()), Solid.Box(-2.02f, 2.02f, -1.8f, 1.8f, 0f), low, high, 0f, 0.3f, Stage) { Speed = 0.24f };
                lifts[i].Model.localScale = new Vector3(1.22f, 1f, 1f);
                Land.KeepClear(LiftX[i], 0f, 2.8f);
                // The gallows it hangs from, and the winch.
                float shelf = i == 1 ? 1f : i == 0 ? -1f : 1f;
                Vector3 post = new Vector3(LiftX[i] + shelf * 2.6f, v.y + Floor, 3.2f);
                kit = Land.Near(post.x);
                kit.Surface = Surface.Wood;
                kit.Tube(post + Vector3.down * 0.3f, post + Vector3.up * 6.4f, 0.24f, 0.2f, 8, Look.Hex(0x5E432E), wood);
                kit.Tube(post + new Vector3(0f, 6.1f, 0f), new Vector3(LiftX[i], v.y + Floor + 6.1f, 0f), 0.17f, wood, 7);
                kit.Tube(post + new Vector3(0f, 3.8f, 0f), Vector3.Lerp(post + new Vector3(0f, 6.1f, 0f), new Vector3(LiftX[i], v.y + Floor + 6.1f, 0f), 0.5f), 0.12f, wood, 6);
                kit.Surface = Surface.Plain;
                Land.KeepClear(post.x, post.z, 1f);
                var rope = new MeshKit();
                rope.Tube(Vector3.zero, Vector3.down, 0.05f, Look.Hex(0xC9AE84), 5);
                ropes[i] = rope.Spawn("Rope", Root, Land.Solid);
                ropes[i].localPosition = new Vector3(LiftX[i], v.y + Floor + 6.1f, 0f);
                Vector3 at = new Vector3(LiftX[i] + shelf * 4.6f, v.y + Floor, -1.6f);
                winches[i] = new Plate(at, Root, Light, Look.Hex(0xF2A93B));
                Land.KeepClear(at.x, at.z, 1.5f);
                int which = i;
                winches[i].Pressed += () => Play(Wind(which));
            }
        }

        void Rock(float x, float z, float radius, float floor, float top)
        {
            MeshKit kit = Land.Near(x);
            CrashBeach.FlatRock(kit, x, z, radius, floor + top, floor - 0.4f, Look.Hex(0x9592A8), Land.Dice);
            Stage.Solids.Add(new Solid { Center = new Vector3(x, 0f, z), Radius = radius, Top = floor + top, Bottom = floor - 0.5f });
            Land.KeepClear(x, z, radius + 0.6f);
            Land.Shade(new Vector3(x, floor, z), radius * 1.5f);
        }

        void Steps()
        {
            Rock(26.4f, 3.6f, 1.05f, 0f, 1.15f);
            Rock(29f, 3.5f, 1.5f, 0f, 2.2f);
            Rock(15.9f, 4f, 1f, 12f, 1.15f);
            Rock(13.4f, 3.8f, 1.4f, 12f, 2.2f);
            Rock(58.2f, 3.8f, 1f, 36f, 1.15f);
            Rock(60.6f, 3.6f, 1.45f, 36f, 2.2f);

            // The dead pine that would make a fine bridge.
            var kit = new MeshKit { Surface = Surface.Bark };
            Color bark = Look.Hex(0x6E5642);
            kit.Tube(Vector3.zero, new Vector3(0f, 8.6f, 0f), 0.62f, 0.5f, 10, bark, Look.Tone(bark, 1.2f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.2f;
                if (Mathf.Cos(a) < -0.5f || Mathf.Cos(a) > 0.8f) continue;
                kit.Tube(new Vector3(0f, 2.4f + i * 0.85f, 0f), new Vector3(Mathf.Cos(a) * 0.5f, 3f + i * 0.85f, Mathf.Abs(Mathf.Sin(a)) * 1.5f + 0.4f), 0.1f, 0.03f, 5, bark, bark);
            }
            pine = kit.Spawn("Dead pine", Root, Land.Solid, Light.Ink());
            pine.localPosition = PineAt;
            Land.KeepClear(PineAt.x, PineAt.z, 1.6f);
            pineSolid = Solid.Round(PineAt.x, PineAt.z, 0.65f, 60f);
            pineSolid.Bottom = 23f;
            Stage.Solids.Add(pineSolid);
            log = Solid.Box(GapLeft - 1.6f, GapRight + 1.2f, PineAt.z - 0.85f, PineAt.z + 0.85f, 24.14f);
            log.Bottom = 23f;
            log.Off = true;
            Stage.Solids.Add(log);

            // The crater at the top, still warm.
            kit = Land.Near(Crater.x);
            kit.Surface = Surface.Rock;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                if (Mathf.Sin(a) < -0.6f) continue;
                kit.Rock(Crater + new Vector3(Mathf.Cos(a) * 2.7f, 0.15f, Mathf.Sin(a) * 2.2f), new Vector3(0.75f, 0.6f, 0.65f), Look.Hex(0x54495A), Land.Dice, 9);
            }
            kit.Surface = Surface.Plain;
            kit.Glow = 0.6f;
            kit.Tube(Crater + Vector3.up * 0.01f, Crater + Vector3.up * 0.04f, 2.3f, 2.2f, 20, Look.Hex(0x7A3A34), Look.Hex(0x8E4636));
            kit.Glow = 1f;
            for (int i = 0; i < 6; i++) kit.Ball(Crater + new Vector3(Mathf.Cos(i * 1.1f) * 1.5f, 0.05f, Mathf.Sin(i * 1.1f) * 1.2f), 0.14f, Look.Hex(0xFF9A4A), 7);
            Land.KeepClear(Crater.x, Crater.z, 3.4f);
            // A cairn with a flag, to say this is the top.
            kit.Glow = 0f;
            kit.Surface = Surface.Rock;
            Vector3 cairn = new Vector3(64f, 36f, 4.6f);
            for (int i = 0; i < 5; i++) kit.Rock(cairn + Vector3.up * (0.25f + i * 0.42f), new Vector3(0.75f - i * 0.12f, 0.3f, 0.6f - i * 0.09f), Look.Hex(0x9592A8), Land.Dice, 9);
            kit.Surface = Surface.Plain;
            kit.Tube(cairn + Vector3.up * 2f, cairn + Vector3.up * 4.4f, 0.05f, Look.Hex(0xE6DCC8), 6);
            MeshKit flag = Land.Leaves(64f);
            for (int i = 0; i < 6; i++) flag.Quad(cairn + new Vector3(i * 0.25f, 3.6f, 0f), cairn + new Vector3((i + 1) * 0.25f, 3.6f, 0f), cairn + new Vector3((i + 1) * 0.25f, 4.35f, 0f), cairn + new Vector3(i * 0.25f, 4.35f, 0f), Vector3.back, i % 2 == 0 ? Look.Hex(0xF2A93B) : Look.Hex(0xE8743B), i % 2 == 0 ? Look.Hex(0xF2A93B) : Look.Hex(0xE8743B), i % 2 == 0 ? Look.Hex(0xF2A93B) : Look.Hex(0xE8743B), i % 2 == 0 ? Look.Hex(0xF2A93B) : Look.Hex(0xE8743B), i * 0.5f, (i + 1) * 0.5f, (i + 1) * 0.5f, i * 0.5f);
        }

        Solid pineSolid;

        static int Story(float y) { return Mathf.Clamp(Mathf.FloorToInt((y + 1.5f) / Floor), 0, 3); }

        protected override int Part(Vector3 p)
        {
            int story = Story(p.y);
            return story * 2 + (story == 2 && !felled && p.x > (GapLeft + GapRight) / 2f ? 1 : 0);
        }

        IEnumerator Wind(int lift)
        {
            LookAt = lifts[lift].Model.localPosition + new Vector3(0f, 2f, 0f);
            StandAt = new Vector3(0f, 3f, -17f);
            Shake(0.3f);
            yield return Wait(1.1f);
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Duck, lift == 0 ? "I FOUND A LIFT! ALL ABOARD, MOOSE!" : lift == 1 ? "GOING UP! AGAIN!" : "TOP FLOOR! STARS, SNOW AND MORE SNOW!");
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene || felled || new Vector2(at.x - PineAt.x, at.z - PineAt.z).magnitude > 2f || Story(at.y) != 2) return;
            Play(Fell());
        }

        IEnumerator Fell()
        {
            felled = true;
            LookAt = new Vector3(33f, 26f, 0f);
            StandAt = new Vector3(0f, 3f, -18f);
            // Nobody underneath.
            foreach (Walker w in new Walker[] { Duck, Moose })
                if (Story(w.Position.y) == 2 && w.Position.x > PineAt.x - 0.5f && w.Position.x < GapRight + 4f) w.Position = new Vector3(w.Position.x < GapRight ? PineAt.x - 2.4f : GapRight + 4.5f, 24f, w.Position.z);
            pineSolid.Off = true;
            for (; fall < 1f; fall += Time.deltaTime * (0.25f + fall * 2.2f))
            {
                pine.localRotation = Quaternion.Euler(0f, 0f, -90f * fall * fall);
                yield return null;
            }
            fall = 1f;
            pine.localRotation = Quaternion.Euler(0f, 0f, -90f);
            pine.localPosition = PineAt + new Vector3(0f, -0.34f, 0f);
            log.Off = false;
            Shake(1f);
            Sand.Burst(new Vector3(GapRight + 1f, 24.2f, PineAt.z), 14, 3f, 4f, 0.35f, 6f);
            yield return Wait(0.7f);
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Moose, "TIMBER.");
        }

        protected override void Live(float dt, bool playing)
        {
            snow.Tick(Clock, View.transform.position + new Vector3(0f, -3f, 16f));
            eagles.Tick(Clock);
            int story = Story(Duck.Position.y);
            // One meteor after another, always onto the vent of the shelf the duck is on.
            if (meteor.Left < 0f)
            {
                if (playing) wait -= dt;
                if (wait <= 0f && story < 3)
                {
                    wait = Beat - 2.2f;
                    meteor.Aim(Behind(story), 2.2f);
                }
            }
            meteor.Tick(Clock, dt);
            for (int i = 0; i < 3; i++)
            {
                heat[i] -= dt;
                Drafts[i].Strength = Mathf.MoveTowards(Drafts[i].Strength, heat[i] > 0f ? 1f : 0f, dt * 2f);
                winches[i].Tick(Clock, dt, playing && winches[i].Under(Duck.Position));
                if (playing && !InScene && winches[i].Done)
                {
                    // Up when the moose steps on, and back down when it is wanted below.
                    bool aboard = Moose.Standing == lifts[i].Solid || Duck.Standing == lifts[i].Solid && Active == Duck;
                    int at = Story(Moose.Position.y);
                    if (Moose.Standing == lifts[i].Solid || aboard) settle[i] += dt;
                    else
                    {
                        settle[i] = 0f;
                        lifts[i].Goal = at > i ? 1f : 0f;
                    }
                    if (settle[i] > 0.5f && settle[i] < 90f)
                    {
                        lifts[i].Goal = lifts[i].Now < 0.5f ? 1f : 0f;
                        settle[i] = 100f;
                    }
                }
                lifts[i].Tick(dt);
                ropes[i].localScale = new Vector3(1f, Mathf.Max(0.1f, Vents[i].y + Floor + 0.7f - lifts[i].Model.localPosition.y), 1f);
            }
            if (!playing) return;
            if (Duck.Gliding && Duck.Velocity.y > 3f) Remark(Speaker.Duck, "WHEEEEE! IT'S LIKE FLYING! IT IS FLYING!");
            else if (story == 3 && Active.Position.x > 63f && !cinder.Found) Remark(Speaker.Moose, "SOMETHING'S SNORING IN THAT CRATER.");
            else if (story == 2 && Active.Position.x > 13f && Active == Moose) Remark(Speaker.Moose, "DON'T LOOK DOWN. I LOOKED DOWN.");
        }

        readonly float[] settle = new float[3];
        

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            int story = Story(p.y);
            if (story < 3 && Active == Duck && !winches[story].Done)
            {
                Vector3 d = p - Vents[story];
                if (new Vector2(d.x, d.z).magnitude < 2.6f)
                {
                    Text.Hint(heat[story] > 0f ? "HOLD SPACE: RIDE THE HOT AIR" : "WAIT FOR A METEOR TO HEAT THE VENT");
                    return true;
                }
                if (Mathf.Abs(p.x - LiftX[story]) < 5f)
                {
                    Text.Hint("THE LIFT IS STUCK. THE WINCH IS UP ABOVE");
                    return true;
                }
            }
            if (story > 0 && Active == Duck && !winches[story - 1].Done)
            {
                Text.Hint("STAND ON THE GOLD PLATE TO FREE THE WINCH");
                return true;
            }
            if (Active == Moose && story < 3 && winches[story].Done && Mathf.Abs(p.x - LiftX[story]) < 6f)
            {
                Text.Hint(Moose.Standing == lifts[story].Solid ? "GOING UP" : "WALK ONTO THE LIFT");
                return true;
            }
            if (Active == Moose && story < 3 && !winches[story].Done && Mathf.Abs(p.x - LiftX[story]) < 5f)
            {
                Text.Hint("TAB: THE DUCK CAN GET UP TO THE WINCH");
                return true;
            }
            if (story == 2 && !felled && p.x > 24f && p.x < 34f)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE DEAD PINE" : "TAB: THE MOOSE COULD KNOCK THAT PINE OVER");
                return true;
            }
            return false;
        }

        protected override void Follow(Walker other)
        {
            // Nobody steps onto a lift by accident, and the log is crossed in single file.
            if (other.Standing != null && (other.Standing == lifts[0].Solid || other.Standing == lifts[1].Solid || other.Standing == lifts[2].Solid))
            {
                if (other == Moose && Active == Duck) return;
            }
            if (Story(other.Position.y) == 2 && felled && Story(Active.Position.y) == 2 && other.Position.x > GapLeft - 3f && other.Position.x < GapRight + 2f && Mathf.Abs(Active.Position.x - other.Position.x) > 2f)
            {
                float off = PineAt.z - other.Position.z;
                bool over = other.Position.x > GapLeft - 0.8f && other.Position.x < GapRight + 0.8f;
                other.Haste = 1.5f;
                other.Controls.Direction = Vector2.ClampMagnitude(new Vector2(Mathf.Sign(Active.Position.x - other.Position.x) * (Mathf.Abs(off) < 0.35f || over ? 1f : 0.05f), off * 2f), 1f);
                return;
            }
            base.Follow(other);
        }

        protected override Vector3 Aim(Vector3 p) { return new Vector3(p.x + 0.8f, p.y + 2f, p.z * 0.5f - 0.3f); }

        protected override Vector3 Away(Vector3 p) { return new Vector3(0f, 3f, -17.6f); }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "THE FASTEST WAY SOUTH IS OVER THE TOP!");
            yield return Say(Speaker.Moose, "HOW DO YOU KNOW WHICH WAY IS SOUTH?");
            yield return Say(Speaker.Duck, "IT'S ALWAYS THE HARD WAY.");
        }

        protected override IEnumerator Reunion()
        {
            yield return Say(Speaker.Friend, "FIVE MORE MINUTES. IT'S SO WARM IN HERE.");
            yield return Say(Speaker.Duck, "CINDER! THERE YOU ARE!");
            yield return Say(Speaker.Friend, "I FOLLOWED A FALLING STAR. TURNS OUT THEY LAND.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "WE'RE SO HIGH UP, I CAN SEE THE TOPS OF THE CLOUDS.");
            yield return Say(Speaker.Moose, "GOOD. THAT'S THE ONLY WAY DOWN.");
        }
    }
}
