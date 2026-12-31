using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DuckDuckMoose
{
    /// <summary>
    /// Cozy Cove, mini level 1: the crash. Put this on an empty object and press Play.
    /// The duck lands, slips through the driftwood, meets the moose, and the two of them get across the pool.
    /// </summary>
    public class CrashLevel : MonoBehaviour
    {
        const int World = 1, Level = 1;

        [Tooltip("Start on the beach, without the storm.")]
        public bool skipOpening;
        [Tooltip("What the child says from the bedroom when the moose first stands up. Leave it empty for nothing.")]
        public string childLine = "HE SOUNDS LIKE YOU.";
        [Tooltip("What Gramps answers. Leave it empty for nothing.")]
        public string grampsLine = "HANDSOME FELLA, THEN.";

        [Tooltip("How many things lie in each hotspot. There are three hotspots of each kind, so 20 here means 60 of each.")]
        [Range(1, 40)] public int perHotspot = 20;

        Stage stage;
        CrashBeach beach;
        DuckWalker duck;
        MooseWalker moose;
        Walker active;
        BeachBall ball;
        Puck exit;
        Solid exitSolid;
        Keepsake[] kinds;
        int[] collected;
        Hotspot[] hotspots;
        Hotspot underCastle;
        Heavy[] heavies;
        StoryText text;
        Puffs sand, spray, feathers;
        Transform marker;

        // The story runs as steps that can wait for each other.
        readonly Stack<IEnumerator> scene = new Stack<IEnumerator>();
        bool together, castleDown, finished;
        float remarkLeft, time, castleShake;
        readonly HashSet<string> said = new HashSet<string>();
        PlayerControls controls;

        Camera view;
        Material sky, rainMaterial, curtainMaterial;
        Transform rain, stormClouds;
        Vector3 aim, away;
        Vector3? lookAt;
        float storm, flash, curtain, closeUp;
        readonly List<PaperFigure> flock = new List<PaperFigure>();
        static readonly Vector3 SkyStart = new Vector3(-6f, 34f, 0f);
        static readonly Vector3 WideView = new Vector3(0f, 7.5f, -11.7f), SkyView = new Vector3(0f, 1.6f, -13f), OpenView = new Vector3(0f, 6.3f, -15.6f);

        bool InScene { get { return scene.Count > 0; } }

        void Awake()
        {
            Look.Tune();
            stage = new Stage();
            beach = new CrashBeach(transform, stage);
            Look light = beach.Light;

            duck = new DuckWalker(stage, transform, light);
            duck.Place(CrashBeach.Crash, 90f);
            duck.Splashed += OnDuckSplash;
            duck.Landed += on =>
            {
                if (on == exitSolid) exit.Press();
                if (on == null) sand.Burst(duck.Position, 5, 1.1f, 0.8f, 0.13f, 4f);
            };

            moose = new MooseWalker(stage, transform, light);
            moose.Place(CrashBeach.Towel, 135f);
            moose.Puppet = true;
            moose.ForcedRow = MooseWalker.SunbatheRow;
            moose.Butted += OnButt;
            active = duck;

            ball = new BeachBall(stage, transform, light, CrashBeach.BallStart, CrashBeach.Shore + 0.35f, CrashBeach.BallRest);
            ball.Splashed += at =>
            {
                spray.Burst(at, 26, 3.4f, 5.5f, 0.24f);
            };

            Keepsake shells = Keepsake.Seashell(), caps = Keepsake.BottleCap(), dollars = Keepsake.SandDollar();
            kinds = new[] { shells, caps, dollars };
            collected = new int[kinds.Length];
            underCastle = Patch(dollars, CrashBeach.Castle + Vector3.up * 0.06f, Needs.Moose, 2.5f);
            Hotspot underBoat = Patch(caps, CrashBeach.Boat, Needs.Moose, 1.1f), underBoulder = Patch(dollars, CrashBeach.Boulder, Needs.Moose, 2.1f);
            hotspots = new[]
            {
                Patch(shells, new Vector3(-4.6f, 0f, -3.6f)), Patch(shells, CrashBeach.TopLedge, Needs.Duck), Patch(shells, CrashBeach.Wreck),
                Patch(caps, CrashBeach.CapRock, Needs.Duck), Patch(caps, CrashBeach.Island, Needs.Duck), underBoat,
                Patch(dollars, new Vector3(-3.5f, 0f, 3f)), underCastle, underBoulder,
            };
            heavies = new[] { Heavy.Boat(stage, transform, light, CrashBeach.Boat), Heavy.Boulder(stage, transform, light, CrashBeach.Boulder) };
            heavies[0].Cleared += underBoat.Reveal;
            heavies[1].Cleared += underBoulder.Reveal;

            exit = new Puck(World - 1, Level - 1, CrashBeach.Exit, transform, light, false);
            exit.SetLocked(true);
            exit.Tick(0f, 0f);
            exitSolid = Solid.Round(CrashBeach.Exit.x, CrashBeach.Exit.z, 0.78f, exit.Seat.y);
            stage.Solids.Add(exitSolid);

            sand = new Puffs("Sand puff", transform, light, Look.Hex(0xE8D5AE), 60);
            spray = new Puffs("Spray", transform, light, Look.Hex(0xDDF6FF), 60);
            feathers = new Puffs("Fluff", transform, light, Look.Hex(0xFFFFFF), 24);

            var arrow = new MeshKit { Glow = 1f };
            string[] shape = { "yyyyyyy", ".yyyyy.", "..yyy..", "...y..." };
            arrow.Voxels(new Vector3Int(0, 0, 0), new Vector3Int(6, 3, 0), 0.06f, new Vector3(3f, 0f, 0f), (x, y, z) => shape[3 - y][x] == 'y' ? Look.Hex(0xFFD84D) : Color.clear);
            marker = arrow.Spawn("Marker", transform, light.Solid(true), light.Ink());

            CreateCamera();
            text = new StoryText(view.transform);
            text.Tally(new[] { shells.Icon, caps.Icon, dollars.Icon });
            for (int i = 0; i < kinds.Length; i++) text.Count(i, 0, PerKind(i));
            text.ShowTally(false);

            if (skipOpening) BeginPlay();
            else
            {
                lookAt = SkyStart;
                scene.Push(Opening());
            }
            MoveCamera(10f);
        }

        Hotspot Patch(Keepsake kind, Vector3 at, Needs needs = Needs.Anyone, float cover = 0f)
        {
            return new Hotspot(kind, at, perHotspot, transform, beach.Light, needs, cover);
        }

        int PerKind(int kind)
        {
            int spots = 0;
            foreach (Hotspot h in hotspots) if (h.Kind == kinds[kind]) spots++;
            return spots * Mathf.Max(1, perHotspot);
        }

        void CreateCamera()
        {
            view = Camera.main;
            if (view == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                view = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            view.orthographic = false;
            view.fieldOfView = 34f;
            view.nearClipPlane = 0.5f;
            view.farClipPlane = 140f;
            view.clearFlags = CameraClearFlags.SolidColor;
            away = WideView;

            sky = new Material(Resources.Load<Shader>("DDM_Sky"));
            Screen().Spawn("Sky", view.transform, sky).localPosition = new Vector3(0f, 0f, 120f);

            var drops = new MeshKit { Glow = 1f };
            var dice = new Dice(3);
            for (int i = 0; i < 150; i++)
            {
                Vector3 at = new Vector3(dice.Range(-9f, 9f), dice.Range(0f, 9f), dice.Range(7f, 14f));
                // Two copies, one above the other, so the fall can loop.
                for (int k = 0; k < 2; k++)
                {
                    Vector3 p = at + Vector3.up * 9f * k;
                    Color c = Look.Hex(0xCFE4F5, 0.4f);
                    drops.Quad(p, p + Vector3.right * 0.018f, p + new Vector3(0.14f, 0.62f, 0f), p + new Vector3(0.122f, 0.62f, 0f), Vector3.back, c);
                }
            }
            rainMaterial = new Look().Glass(true);
            rain = drops.Spawn("Rain", view.transform, rainMaterial);

            var dark = new MeshKit { Glow = 0.5f };
            for (int i = 0; i < 9; i++)
            {
                Vector3 at = new Vector3(i * 6f - 18f, dice.Range(-4.5f, 4.5f), dice.Range(5f, 13f));
                for (int k = 0; k < 6; k++)
                    dark.Ball(at + new Vector3((k - 2.5f) * 1.2f, dice.Range(-0.3f, 0.7f), 0f), new Vector3(1.6f, 1.05f, 1f) * dice.Range(0.8f, 1.2f), 12, 7, (u, v) => Color.Lerp(Look.Hex(0x2F3854), Look.Hex(0x66718F), v));
            }
            stormClouds = dark.Spawn("Storm clouds", transform, new Look().Solid());
            stormClouds.gameObject.SetActive(false);

            curtainMaterial = new Look().Glass(true, 0f, 0f, 0f);
            curtainMaterial.renderQueue = 3500;
            Transform sheet = Screen().Spawn("Page", view.transform, curtainMaterial);
            sheet.localPosition = new Vector3(0f, 0f, 1f);
            sheet.localScale = new Vector3(6f, 3f, 1f);
        }

        static MeshKit Screen()
        {
            var kit = new MeshKit { Glow = 1f };
            kit.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), Vector3.back, Look.Hex(0xFBF6E8));
            return kit;
        }

        // ---------------------------------------------------------------- Story

        IEnumerator Wait(float seconds)
        {
            while (seconds > 0f)
            {
                seconds -= Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>Someone in the book speaks. The main button moves on early.</summary>
        IEnumerator Say(Speaker who, string words)
        {
            text.Talk(who, words);
            float left = StoryText.ReadingTime(words), age = 0f;
            while (left > 0f && !(controls.Act && age > 0.25f))
            {
                left -= Time.deltaTime;
                age += Time.deltaTime;
                yield return null;
            }
            text.Hush();
        }

        IEnumerator BedroomDone()
        {
            while (text.BedroomTalking) yield return null;
        }

        /// <summary>A line said in passing while the game goes on. Each one is only ever said once.</summary>
        bool Remark(Speaker who, string words)
        {
            if (InScene || remarkLeft > 0f || !said.Add(words)) return false;
            text.Talk(who, words);
            remarkLeft = StoryText.ReadingTime(words);
            return true;
        }

        IEnumerator Opening()
        {
            storm = 0.35f;
            beach.ShowClouds(false);
            Vector3 high = SkyStart;
            away = SkyView;
            stormClouds.gameObject.SetActive(true);
            for (int i = 0; i < 5; i++)
            {
                var other = new PaperFigure("Flock " + (i + 1), Duck.Drawings, Duck.Cell, Duck.Rows, Duck.FeetAt, 0.022f, 0.06f, false);
                other.Root.SetParent(transform, false);
                other.Face(90f);
                flock.Add(other);
            }
            duck.Puppet = true;
            duck.Figure.Face(90f);

            const float calm = 2.6f, struck = 5.4f, end = 7.6f;
            Vector3[] places = { new Vector3(2.8f, 0.3f, 0.6f), new Vector3(1.4f, 1.1f, 1.8f), new Vector3(1.3f, -0.7f, -0.6f), new Vector3(-0.2f, 1.9f, 3f), new Vector3(-0.2f, -1.7f, -1.7f) };
            Vector3 fallFrom = Vector3.zero;
            for (float t = 0f; t < end; t += Mathf.Min(Time.deltaTime, 0.05f))
            {
                storm = Mathf.Lerp(0.35f, 1f, (t - 1.4f) / 2.4f) * (1f - Mathf.Clamp01((t - struck - 0.9f) / 1.1f));
                if ((t > 3.7f && said.Add("flash")) || (t > struck && said.Add("flash again"))) flash = 1f;
                float rough = Mathf.Clamp01((t - calm) / 2f);
                Vector3 centre = high + new Vector3(0f, Mathf.Sin(t * 1.1f) * 0.25f, 0f);
                float gone = Mathf.Max(0f, t - struck);
                stormClouds.localPosition = high + new Vector3(6f - t * 3.4f, 0f, 0f);
                for (int i = 0; i < flock.Count; i++)
                {
                    Vector3 shake = new Vector3(Mathf.Sin(t * 5f + i * 2f), Mathf.Sin(t * 6.3f + i * 1.3f), 0f) * 0.22f * rough;
                    Vector3 blown = new Vector3(5f + i * 0.8f, 2.6f - i * 1.1f, 2f) * gone * gone * 1.1f;
                    flock[i].Root.localPosition = centre + places[i] + shake + blown;
                    flock[i].Pose(Time.deltaTime, 0f, Duck.Flap(time + i * 0.13f), Mathf.Sin(t * 7f + i) * 12f * rough, Mathf.Sin(time * 16f + i) * 0.1f);
                }
                Vector3 mine = centre + new Vector3(-1.9f, 0.1f, 0f) + new Vector3(Mathf.Sin(t * 5.7f), Mathf.Sin(t * 7f), 0f) * 0.3f * rough;
                duck.ForcedRow = Duck.Flap(time);
                if (t < struck)
                {
                    duck.Position = mine;
                    duck.ForcedLean = Mathf.Sin(t * 6f) * 16f * rough;
                    fallFrom = mine;
                    lookAt = centre + new Vector3(0.4f, 0.75f, 0f);
                }
                else
                {
                    float f = Mathf.Clamp01(gone / (end - struck));
                    Vector3 touch = CrashBeach.Crash + new Vector3(-3.4f, 0.25f, 0f);
                    duck.Position = Vector3.Lerp(fallFrom, touch, f) + Vector3.up * (1f - f) * f * 7f;
                    duck.Position.y = Mathf.Lerp(fallFrom.y, touch.y, f * f);
                    duck.ForcedLean = -f * 760f;
                    lookAt = duck.Position + new Vector3(0.6f * f, 0.9f, 0f);
                    away = Vector3.Lerp(SkyView, WideView, f);
                    if (storm < 0.25f) beach.ShowClouds(true);
                }
                yield return null;
            }

            foreach (PaperFigure other in flock) other.Root.gameObject.SetActive(false);
            stormClouds.gameObject.SetActive(false);
            beach.ShowClouds(true);
            storm = 0f;
            away = WideView;
            lookAt = null;

            // A long skid, face first.
            sand.Burst(duck.Position, 22, 3f, 4.2f, 0.3f);
            feathers.Burst(duck.Position + Vector3.up * 0.5f, 14, 1.8f, 3.2f, 0.11f, 1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.15f)
            {
                float slide = 1f - (1f - t) * (1f - t);
                duck.Position = CrashBeach.Crash + new Vector3(-3.4f * (1f - slide), 0.12f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.3f * (1f - t), 0f);
                duck.ForcedRow = 0;
                duck.ForcedLean = -78f;
                if (Mathf.FloorToInt(t * 14f) != Mathf.FloorToInt((t - Time.deltaTime * 1.15f) * 14f)) sand.Burst(duck.Position + Vector3.right * 0.5f, 4, 1.4f, 2f * (1.2f - t), 0.2f);
                yield return null;
            }
            yield return Wait(1.3f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 2.6f)
            {
                duck.ForcedLean = Mathf.Lerp(-78f, 0f, t) + Mathf.Sin(t * 30f) * 8f * (1f - t);
                duck.Position = CrashBeach.Crash + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.5f;
                yield return null;
            }
            feathers.Burst(duck.Position + Vector3.up * 0.7f, 6, 1f, 2f, 0.09f, 1.6f);
            duck.Figure.Face(180f);
            duck.ForcedLean = 0f;
            duck.ForcedRow = null;
            duck.Position = CrashBeach.Crash;
            yield return Wait(1.6f);
            yield return Say(Speaker.Duck, "...QUACK? GUYS? ANYBODY?");
            BeginPlay();
        }

        void BeginPlay()
        {
            duck.Puppet = false;
            storm = 0f;
            lookAt = null;
            away = WideView;
            text.ShowTally(true);
            text.Banner("THE CRASH", 2.6f);
        }

        IEnumerator Meeting()
        {
            duck.WalkTo = CrashBeach.Towel + new Vector3(-2.7f, 0f, -0.7f);
            lookAt = CrashBeach.Towel + new Vector3(-0.8f, 1f, 0f);
            closeUp = 1f;
            for (float t = 0f; t < 2.5f && duck.WalkTo.HasValue; t += Time.deltaTime) yield return null;
            duck.WalkTo = null;
            duck.Face(CrashBeach.Towel);
            yield return Say(Speaker.Moose, "YOU'RE IN MY SUN.");
            yield return Say(Speaker.Duck, "QUACK! THERE WAS A STORM! I LOST MY FLOCK, AND MY WING'S BENT, AND I HAVE TO GET SOUTH!");
            yield return Say(Speaker.Moose, "SOUTH'S THAT WAY.");
            yield return Say(Speaker.Duck, "...");
            yield return Say(Speaker.Moose, "HHHHH. LET ME GET MY TOWEL.");

            // Up he gets.
            sand.Burst(CrashBeach.Towel, 10, 1.6f, 1.4f, 0.2f, 4f);
            moose.ForcedRow = null;
            moose.Figure.Face(225f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 2.8f)
            {
                moose.Position = CrashBeach.Towel + new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.45f, -0.9f * t);
                yield return null;
            }
            moose.Position = CrashBeach.Towel + new Vector3(0f, 0f, -0.9f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.4f)
            {
                beach.FoldTowel(t);
                yield return null;
            }
            beach.FoldTowel(1f);
            // The only time the bedroom speaks in this level, and nobody in the book talks over it.
            if (childLine != "") text.Bedroom(Speaker.Child, childLine);
            if (grampsLine != "") text.Bedroom(Speaker.Gramps, grampsLine);
            yield return BedroomDone();
            yield return Wait(0.3f);
            yield return Say(Speaker.Moose, "WELL? I'M NOT GETTING ANY YOUNGER.");
            moose.Puppet = false;
            together = true;
            closeUp = 0f;
            lookAt = null;
            text.Banner("TAB: SWAP", 2.6f);
        }

        IEnumerator Ending()
        {
            finished = true;
            closeUp = 1f;
            lookAt = CrashBeach.Exit + new Vector3(-0.9f, 1.3f, 0f);
            // Whoever is not here yet hurries over.
            if (moose.Position.x < CrashBeach.FarShore + 0.5f) moose.WalkTo = new Vector3(CrashBeach.FarShore + 1f, 0f, -3f);
            for (float t = 0f; t < 6f && moose.WalkTo.HasValue; t += Time.deltaTime) yield return null;
            if (moose.Position.x < CrashBeach.Exit.x - 12f) moose.Place(new Vector3(CrashBeach.Exit.x - 11f, CrashBeach.DockTop, CrashBeach.DockZ), 90f);
            moose.WalkTo = CrashBeach.Exit + new Vector3(-2.7f, 0f, -0.4f);
            moose.Haste = duck.Haste = 1f;
            for (float t = 0f; t < 4f && moose.WalkTo.HasValue; t += Time.deltaTime) yield return null;
            moose.WalkTo = null;
            moose.Face(CrashBeach.Exit);
            duck.Face(moose.Position);
            yield return Say(Speaker.Moose, "SO. WHICH WAY DID THEY GO, THESE DUCKS OF YOURS?");
            yield return Say(Speaker.Duck, "I DON'T KNOW. WILL YOU HELP ME LOOK?");
            yield return Say(Speaker.Moose, "I WAS ONLY GETTING SUNBURNED ANYWAY.");
            LevelProgress.Finish(World, Level);
            text.Banner("LEVEL COMPLETE!", 5f);
            for (int i = 0; i < 3; i++)
            {
                duck.Velocity.y = 4.6f;
                duck.Controls.Act = true;
                feathers.Burst(duck.Position + Vector3.up, 6, 1.6f, 2.6f, 0.1f, 2f);
                yield return Wait(0.62f);
            }
            yield return Wait(1.6f);
            yield return Leave();
        }

        /// <summary>The page turns white, then the level select screen comes back.</summary>
        IEnumerator Leave()
        {
            for (; curtain < 1f; curtain += Time.deltaTime * 1.6f) yield return null;
            curtain = 1f;
            if (Application.CanStreamedLevelBeLoaded("LevelSelect"))
            {
                SceneManager.LoadScene("LevelSelect");
                yield return Wait(30f);
            }
            else yield return Wait(1f);
        }

        // ---------------------------------------------------------------- Play

        void OnDuckSplash(Vector3 at)
        {
            spray.Burst(new Vector3(at.x, CrashBeach.Sea, at.z), 18, 2.2f, 4f, 0.18f);
        }

        void OnButt(Vector3 at, Vector3 ahead)
        {
            ball.Butt(moose.Position + ahead * 0.7f, ahead);
            foreach (Heavy h in heavies) h.Butt(moose.Position + ahead * 0.7f, ahead);
            Vector3 d = CrashBeach.Castle - at;
            d.y = 0f;
            if (castleDown || d.magnitude > 1.7f) return;
            castleDown = true;
            beach.KnockDownCastle();
            underCastle.Reveal();
            sand.Burst(CrashBeach.Castle + Vector3.up * 0.6f, 34, 3.2f, 5f, 0.34f);
        }

        bool NearStar()
        {
            foreach (Hotspot h in hotspots) if (h.Showing) return true;
            return false;
        }

        /// <summary>
        /// Out on the long beach, holding one direction for a moment turns a walk into a run.
        /// Letting go, turning or coming near something to do brings back the walk at once.
        /// </summary>
        void Run(float dt)
        {
            Vector2 way = controls.Direction;
            bool open = active.Position.x > CrashBeach.FarShore + 2.5f && active.Position.x < CrashBeach.Exit.x - 5f && active.Grounded && !duck.Sideways && !NearStar() && !moose.HeadDown;
            bool steady = way.magnitude > 0.7f && Vector2.Dot(way.normalized, heading) > 0.7f;
            heading = way.normalized;
            held = open && steady ? held + dt : 0f;
            float run = Mathf.Clamp01((held - 0.7f) / 0.6f);
            const float runSpeed = 6.8f;
            active.Haste = Mathf.MoveTowards(active.Haste, Mathf.Lerp(1f, runSpeed / (active == duck ? 4.3f : 3.5f), run), dt * (run > 0f ? 2f : 6f));
            if (run < 1f) return;
            dust -= dt;
            if (dust > 0f) return;
            dust = 0.16f;
            if (active.Position.x < CrashBeach.SandEnd - 3f) sand.Burst(active.Position + Vector3.up * 0.05f, 2, 0.8f, 1.3f, 0.13f, 4f);
        }

        /// <summary>The patch the active character stands at, if any.</summary>
        Hotspot Here()
        {
            if (active == moose && moose.HeadDown) return null;
            foreach (Hotspot h in hotspots) if (h.Reaches(active)) return h;
            return null;
        }

        /// <summary>One tap, one thing picked up.</summary>
        void Collect(Hotspot spot)
        {
            int kind = System.Array.IndexOf(kinds, spot.Kind), all = PerKind(kind);
            spot.TakeOne(active);
            active.PickUp(spot.Position + (active == moose ? Vector3.back * 0.3f : Vector3.zero));
            if (spot.Needs == Needs.Moose) sand.Burst(spot.Position + Vector3.up * 0.2f, 7, 2f, 3f, 0.17f, 7f);
            else sand.Burst(spot.Position + Vector3.up * 0.08f, 3, 1.2f, 1.5f, 0.09f, 5f);
            text.Count(kind, ++collected[kind], all);
            if (spot.Left > 0) return;

            feathers.Burst(spot.Position + Vector3.up * 0.3f, 8, 1.8f, 2.4f, 0.1f, 3f);
            int spotsLeft = 0, everyLeft = 0;
            foreach (Hotspot h in hotspots)
            {
                everyLeft += h.Left;
                if (h.Kind == spot.Kind && h.Left > 0) spotsLeft++;
            }
            if (everyLeft == 0)
            {
                text.Note("THAT'S EVERYTHING! THE PUCK IS OPEN.", 3.5f);
                exit.SetLocked(false);
                exit.Press();
            }
            else if (spotsLeft == 0) text.Note("ALL " + all + " " + spot.Kind.Plural + "!", 3f);
            else text.Note("PICKED CLEAN! " + spotsLeft + (spotsLeft == 1 ? " MORE SPOT OF " : " MORE SPOTS OF ") + spot.Kind.Plural, 3f);
        }

        void Update()
        {
            // A long hitch should not throw anyone through a wall.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            Shader.SetGlobalFloat("_DDMTime", time);
            AutoPlay.Tick(this, view);
            controls = PlayerControls.Read();

            duck.Controls = moose.Controls = new PlayerControls();
            TouchPad.ActWord = InScene ? "GO" : active == duck ? "HOP" : "BUTT";
            TouchPad.CanCollect = !InScene;
            TouchPad.CanSwap = together && !InScene;
            TouchPad.CanThin = active == duck && !InScene;
            if (InScene) RunScene();
            else Play(dt);

            float yaw = view.transform.eulerAngles.y;
            ball.Tick(time, dt, moose, !InScene && active == moose, duck);
            foreach (Heavy h in heavies) h.Tick(dt, moose, !InScene && active == moose);
            moose.Tick(time, dt, yaw);
            duck.Tick(time, dt, yaw);
            exit.Tick(time, dt);
            exitSolid.Top = exit.Seat.y;
            foreach (Hotspot h in hotspots) h.Tick(time, dt, InScene ? null : active);
            sand.Tick(dt);
            spray.Tick(dt);
            feathers.Tick(dt);

            castleShake = Mathf.MoveTowards(castleShake, 0f, dt * 2f);
            if (!castleDown) beach.ShakeCastle(castleShake, time);
            // The star takes over from the arrow at a hotspot.
            bool show = together && !InScene && !NearStar();
            marker.gameObject.SetActive(show);
            marker.localPosition = active.Position + Vector3.up * ((active == duck ? 1.75f : 3.35f) + Mathf.Sin(time * 4f) * 0.08f);

            MoveCamera(dt);
            text.Tick(time, dt, view.fieldOfView, Mathf.Max(view.aspect, 0.3f));
        }

        void RunScene()
        {
            if (remarkLeft > 0f)
            {
                remarkLeft = 0f;
                text.Hush();
            }
            text.Hint("");
            IEnumerator top = scene.Peek();
            if (top.MoveNext())
            {
                var inner = top.Current as IEnumerator;
                if (inner != null) scene.Push(inner);
            }
            else scene.Pop();
        }

        void Play(float dt)
        {
            if (remarkLeft > 0f)
            {
                remarkLeft -= dt;
                if (remarkLeft <= 0f) text.Hush();
            }
            if (controls.Leave)
            {
                scene.Push(Leave());
                return;
            }
            if (controls.Swap && together) active = active == duck ? (Walker)moose : duck;
            active.Controls = controls;
            Run(dt);
            if (together) Follow(active == duck ? (Walker)moose : duck);

            Hotspot spot = Here();
            if (spot != null && controls.Collect) Collect(spot);
            // Feet stay put for the first half of a peck.
            if (active.Collecting) active.Controls.Direction = Vector2.zero;

            if (!together && duck.Position.x > 7.6f && Vector3.Distance(duck.Position, CrashBeach.Towel) < 4.2f)
            {
                scene.Push(Meeting());
                return;
            }
            if (!finished && duck.Standing == exitSolid)
            {
                if (!exit.Locked)
                {
                    scene.Push(Ending());
                    return;
                }
                if (remarkLeft <= 0f)
                {
                    exit.Rattle();
                    Remark(Speaker.Moose, "LOCKED. IT WANTS EVERY LAST SHELL, CAP AND SAND DOLLAR.");
                }
            }
            Hints();
        }

        void Hints()
        {
            Vector3 d = duck.Position;
            Vector3 gap = d - CrashBeach.Gap;
            if (!together && Mathf.Abs(gap.x) < 2f && gap.z < 0.4f && gap.z > -2.2f)
            {
                Remark(Speaker.Duck, "THAT GAP'S TOO THIN. GOOD THING I'M PAPER.");
                text.Hint(duck.Sideways ? "UP: SLIP THROUGH" : "HOLD SHIFT: TURN SIDEWAYS");
                return;
            }
            if (together && !castleDown && active == moose && Vector3.Distance(moose.Position, CrashBeach.Castle) < 3f)
            {
                Remark(Speaker.Moose, "SOMETHING'S RATTLING IN THAT CASTLE.");
                text.Hint("SPACE: HEADBUTT");
                return;
            }
            if (together && active == duck && !ball.Floating)
            {
                Vector3 b = ball.Position - d;
                b.y = 0f;
                if (b.magnitude < 1.4f && controls.Direction.magnitude > 0.4f && Vector3.Dot(b, new Vector3(controls.Direction.x, 0f, controls.Direction.y)) > 0.8f)
                    Remark(Speaker.Duck, "HNNGH! WON'T BUDGE. THIS NEEDS A MOOSE.");
                else if (d.x > CrashBeach.Shore - 1.4f)
                    Remark(Speaker.Moose, "YOU CAN FLOAT, BUT THAT FAR LEDGE IS TOO TALL FOR YOU. WONDER IF THE BALL FLOATS.");
            }
            if (Here() != null)
            {
                text.Hint("TAP E: COLLECT");
                return;
            }
            foreach (Hotspot h in hotspots)
            {
                if (!together || !h.Defeats(active)) continue;
                if (active == duck)
                {
                    if (h.Hidden) Remark(Speaker.Duck, "TOO HEAVY FOR A DUCK. SOMETHING'S UNDER THERE, THOUGH.");
                    else Remark(Speaker.Duck, "PACKED IN TIGHT. THIS NEEDS SOMEBODY WHO CAN DIG.");
                    text.Hint(h.Hidden ? "TAB: THE MOOSE CAN MOVE IT" : "TAB: THE MOOSE CAN DIG THIS UP");
                }
                else
                {
                    Remark(Speaker.Moose, "TOO HIGH FOR ME. THAT'S A JOB FOR THE DUCK.");
                    text.Hint("TAB: THE DUCK CAN GET UP THERE");
                }
                return;
            }
            foreach (Hotspot h in hotspots)
            {
                if (!together || !h.Covered(active)) continue;
                Remark(Speaker.Moose, "SOMEBODY LEFT THIS RIGHT ON TOP OF THE GOOD STUFF.");
                text.Hint("WALK INTO IT: PUSH IT OUT OF THE WAY");
                return;
            }
            if (active == moose)
            {
                text.Hint("TAB: DUCK   SPACE: HEADBUTT");
                return;
            }
            if (duck.Floating)
            {
                if (d.x > CrashBeach.FarShore - 1.6f) Remark(Speaker.Duck, "TOO TALL. I CAN'T HOP OFF WATER. I NEED TO COME AT IT FROM HIGHER UP.");
                text.Hint((together ? "TAB: MOOSE   " : "") + "ARROWS: PADDLE");
                return;
            }
            text.Hint((together ? "TAB: MOOSE   " : "ARROWS: WALK   ") + "SPACE: HOP, HOLD TO GLIDE");
        }

        /// <summary>Whoever is not being steered keeps up, but waits at places it can't cross.</summary>
        void Follow(Walker other)
        {
            // A duck left floating paddles back to the near shore by itself.
            const float poolLeft = CrashBeach.Shore - 0.7f, poolRight = CrashBeach.FarShore + 0.9f;
            Vector3 at = other.Position, target = active.Position;
            float behind = Mathf.Abs(target.x - at.x);
            other.Haste = Mathf.Lerp(1f, 2.3f, (behind - 3f) / 4f);
            // On the long beach, someone left far out of sight turns up again just off the page.
            if (behind > 16f && Mathf.Min(target.x, at.x) > CrashBeach.FarShore + 2f)
            {
                Vector3 back = new Vector3(target.x - Mathf.Sign(target.x - at.x) * 11f, 0f, target.z);
                back = stage.Clear(back, other.Radius, 0.3f);
                Solid under;
                back.y = stage.Floor(back, 0.3f, out under);
                other.Place(back, target.x > at.x ? 90f : 270f);
                return;
            }
            bool inPool = target.x > poolLeft && target.x < poolRight;
            float near = other == duck ? 1.7f : 2.3f;
            if (other == duck)
            {
                if (duck.Standing != null && at.x < poolRight) return;
                // The duck waits on its own side of the water.
                if (duck.Floating) near = 0.1f;
                target.x = at.x < poolRight ? Mathf.Min(target.x, poolLeft - 0.1f) : Mathf.Max(target.x, poolRight + 0.1f);
            }
            else
            {
                if (target.x < 9.2f) return;
                // It waits out in the open while the duck is up on the ledges.
                if (target.x > CrashBeach.FarShore + 2f && target.y > 0.5f) target.z = Mathf.Min(target.z, -0.5f);
                bool wading = at.x > poolLeft && at.x < poolRight;
                if (inPool && !wading) target.x = at.x < poolRight ? poolLeft - 0.3f : poolRight + 0.3f;
                bool crossing = (at.x <= poolLeft && target.x >= poolRight) || (at.x >= poolRight && target.x <= poolLeft) || wading;
                if (crossing)
                {
                    // Along the front of the pool, clear of the ball.
                    float side = wading && inPool ? 1f : Mathf.Sign(target.x - at.x);
                    target = new Vector3(at.x + side * 1.5f, 0f, -3.1f);
                    if (Mathf.Abs(at.z + 3.1f) > 1f && !wading) target.x = at.x;
                    near = 0.1f;
                }
            }
            Vector3 d = target - at;
            var flat = new Vector2(d.x, d.z);
            if (flat.magnitude < near) return;
            // Slide around the ball instead of leaning on it.
            Vector3 b = ball.Position - at;
            b.y = 0f;
            if (!ball.Floating && b.magnitude < 2f && Vector3.Dot(b, d) > 0f)
            {
                Vector3 around = new Vector3(-b.z, 0f, b.x).normalized;
                if (Vector3.Dot(around, d) < 0f) around = -around;
                d = d.normalized * 0.25f + around;
                flat = new Vector2(d.x, d.z);
            }
            float hurry = Mathf.Clamp01((new Vector2(target.x - at.x, target.z - at.z).magnitude - near) * 1.5f + 0.35f);
            other.Controls.Direction = Vector2.ClampMagnitude(new Vector2(flat.x * 100f, flat.y * 100f), 1f);
            other.Controls.Direction = new Vector2(other.Controls.Direction.x * hurry, other.Controls.Direction.y * hurry);
        }

        void MoveCamera(float dt)
        {
            Vector3 want;
            if (lookAt.HasValue) want = lookAt.Value;
            else
            {
                Vector3 p = active.Position;
                want = new Vector3(Mathf.Clamp(p.x + 0.7f + (active.Haste - 1f) * active.Velocity.x * 0.45f, 0.5f, CrashBeach.DockEnd - 4f), 0.9f + Mathf.Max(0f, p.y) * 0.35f, p.z * 0.6f - 0.2f);
            }
            bool falling = duck.Puppet && lookAt.HasValue;
            aim = Vector3.Lerp(aim, want, 1f - Mathf.Exp(-(falling ? 14f : 4.2f) * dt));
            zoom = Mathf.Lerp(zoom, closeUp, 1f - Mathf.Exp(-3f * dt));

            float aspect = Mathf.Max(view.aspect, 0.3f);
            // Out on the long beach the view opens up.
            Vector3 from = Vector3.Lerp(away, OpenView, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((aim.x - 30f) / 14f)));
            Vector3 offset = from * Mathf.Max(1f, 1.4f / aspect) * (1f - zoom * 0.34f);
            view.transform.position = aim + offset;
            view.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);

            flash = Mathf.MoveTowards(flash, 0f, dt * 2.4f);
            Color top = Color.Lerp(Look.Hex(0x4FB4E8), Look.Hex(0x232B45), storm), bottom = Color.Lerp(Look.Hex(0xE9F4EC), Look.Hex(0x6B7793), storm);
            float glare = flash * flash;
            sky.SetVector("_Top", Color.Lerp(top, Color.white, glare));
            sky.SetVector("_Bottom", Color.Lerp(bottom, Color.white, glare));
            sky.SetFloat("_Stars", 0f);
            view.backgroundColor = bottom;
            float height = 2f * 120f * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
            view.transform.Find("Sky").localScale = new Vector3(height * aspect, height, 1f);

            float wet = Mathf.Clamp01((storm - 0.4f) * 2.2f);
            rain.gameObject.SetActive(wet > 0f);
            rain.localPosition = new Vector3(0f, -9f - Mathf.Repeat(time * 13f, 9f) + 4.5f, 0f);
            Look.Fade(rainMaterial, wet);
            Look.Fade(curtainMaterial, curtain * curtain);
        }

        float zoom, held, dust;
        Vector2 heading;
    }
}
