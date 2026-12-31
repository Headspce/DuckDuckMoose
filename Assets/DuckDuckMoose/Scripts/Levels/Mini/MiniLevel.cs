using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DuckDuckMoose
{
    /// <summary>
    /// What every mini level after The Crash shares: the duck and the moose, swapping, harvesting, the camera,
    /// the talk, the exit puck and the lost ducks. Each level adds its own land and its own idea on top.
    /// Put one of the levels on an empty object and press Play.
    /// </summary>
    public abstract class MiniLevel : MonoBehaviour
    {
        [Tooltip("Start playing at once, without the opening view and talk.")]
        public bool skipOpening;
        [Tooltip("How many things lie in each hotspot. There are three hotspots of each kind, so 20 here means 60 of each.")]
        [Range(1, 40)] public int perHotspot = 20;

        // ---------------------------------------------------------------- What a level fills in

        protected abstract int World { get; }
        protected abstract int Level { get; }
        protected abstract string Title { get; }
        internal int WorldNumber { get { return World; } }
        internal int LevelNumber { get { return Level; } }

        /// <summary>The light, the sky and the edges of the stage. Runs before anything is built.</summary>
        protected abstract void Setup();
        /// <summary>The land, the scenery, the hotspots and the exit.</summary>
        protected abstract void Build();
        /// <summary>The level's own workings, every frame. <paramref name="playing"/> is false during a scene.</summary>
        protected virtual void Live(float dt, bool playing) { }
        /// <summary>Hints that belong to this level. Returns true if it gave one.</summary>
        protected virtual bool Advice() { return false; }
        /// <summary>What is said once the opening view has settled on the pair.</summary>
        protected virtual IEnumerator Greeting() { yield break; }
        /// <summary>What is said on the exit puck.</summary>
        /// <summary>Changes how the one left behind walks up to the exit puck at the end.</summary>
        protected virtual void Arrive(Walker other) { }
        protected virtual IEnumerator Farewell() { yield break; }
        /// <summary>Something to do when a headbutt connects.</summary>
        protected virtual void Butted(Vector3 at, Vector3 ahead) { }
        /// <summary>Which stretch of the level a place belongs to. Someone left behind only catches up within one stretch.</summary>
        protected virtual int Part(Vector3 p) { return 0; }
        /// <summary>Where the camera looks when the player is at a place.</summary>
        protected virtual Vector3 Aim(Vector3 p)
        {
            return new Vector3(p.x + 0.8f, 1.9f + Mathf.Max(0f, p.y) * 0.75f + Mathf.Min(0f, p.y) * 0.4f, p.z * 0.55f - 0.3f);
        }
        /// <summary>Where the camera stands, measured from what it looks at. Lower and further back shows more sky.</summary>
        protected virtual Vector3 Away(Vector3 p) { return Wide; }

        /// <summary>The opening view: what it looks at, and from where.</summary>
        protected Vector3 VistaAim = new Vector3(60f, 5f, 8f), VistaAway = new Vector3(-9f, 7f, -30f);
        protected string SkyName = "SkyCove";
        /// <summary>How far down the painting its horizon lies, from 0 at the top to 1 at the bottom.</summary>
        protected float SkyHorizon = 0.22f;
        protected Color SkyTint = Color.white, Haze = Look.Hex(0xDDEBF3);
        protected Vector2 HazeRange = new Vector2(38f, 150f);
        protected float HazeStrength = 0.92f;
        /// <summary>The ground heaped over things the moose digs up.</summary>
        protected Color Earth = Look.Hex(0xC79F66);
        protected Surface Soil = Surface.Sand;
        protected Color Dust = Look.Hex(0xE8D5AE);
        protected Vector3 DuckStart = new Vector3(2.2f, 0f, -1.6f), MooseStart = new Vector3(-0.6f, 0f, -0.4f);
        /// <summary>Falling below this puts anyone back where they last stood safely.</summary>
        protected float Pit = -5f;
        /// <summary>Whether the moose is here from the start.</summary>
        protected bool Together = true;

        // ---------------------------------------------------------------- What an open level changes

        /// <summary>Whether the camera turns and the player can go any way they like.</summary>
        protected virtual bool Roam { get { return false; } }
        /// <summary>How wide the camera sees, in degrees from top to bottom.</summary>
        protected virtual float Lens { get { return Flat; } }
        /// <summary>Turns what the player asks for into a direction in the level.</summary>
        protected virtual PlayerControls Steered(PlayerControls c) { return c; }
        /// <summary>Somewhere a walker may not go, on top of walls and edges.</summary>
        protected virtual bool OutOfBounds(Walker who, Vector3 to) { return false; }
        /// <summary>Remembers that the level is done.</summary>
        protected virtual void Record() { LevelProgress.Finish(World, Level); }
        /// <summary>The way the camera looks, for whatever has to turn with it.</summary>
        protected Quaternion Facing { get { return Roam ? Quaternion.Euler(0f, View.transform.eulerAngles.y, 0f) : Quaternion.identity; } }
        /// <summary>Set while the one who follows stands too close to the camera to be drawn.</summary>
        protected bool Unseen;
        const float Flat = 34f;
        /// <summary>Holds everything written on screen, so that it keeps its size through any lens.</summary>
        protected Transform Glass;

        // ---------------------------------------------------------------- What a level can use

        protected static readonly Vector3 Wide = new Vector3(0f, 3.7f, -16.6f);
        protected Stage Stage;
        protected Look Light;
        protected DuckWalker Duck;
        protected MooseWalker Moose;
        protected Walker Active;
        protected StoryText Text;
        protected Puck Exit;
        protected Transform Root;
        protected Camera View;
        protected PlayerControls Controls;
        protected Puffs Sand, Spray, Fluff;
        protected float Clock;
        protected Scenery Land;
        protected readonly List<Hotspot> Spots = new List<Hotspot>();
        protected readonly List<Heavy> Heavies = new List<Heavy>();
        /// <summary>Rising air that carries a duck with its wings out.</summary>
        protected readonly List<Updraft> Drafts = new List<Updraft>();
        /// <summary>For scenes: looks here instead of at the player.</summary>
        protected Vector3? LookAt;
        /// <summary>For scenes: the camera stands here instead, measured from what it looks at.</summary>
        protected Vector3? StandAt;
        /// <summary>Set by a level when its last puzzle is still in the way of leaving.</summary>
        protected string Unfinished = "";

        protected bool InScene { get { return scene.Count > 0; } }
        protected bool HaveAll { get { foreach (Hotspot h in Spots) if (h.Left > 0) return false; return true; } }
        public bool Finished { get; private set; }

        readonly Stack<IEnumerator> scene = new Stack<IEnumerator>();
        readonly List<Keepsake> kinds = new List<Keepsake>();
        readonly HashSet<string> said = new HashSet<string>();
        int[] collected;
        Solid exitSolid;
        Transform marker, sky, bundle;
        Material skySkin, curtainMaterial;
        Vector3 aim, away;
        float remarkLeft, curtain, shake, held, dust, skyWide;
        Vector2 heading;
        Vector3 duckSafe, mooseSafe;
        float safeWait;
        LostDuck lost;
        readonly List<PaperFigure> riders = new List<PaperFigure>();

        void Awake()
        {
            Look.Tune();
            Stage = new Stage();
            Light = new Look();
            Root = transform;
            Setup();
            Stage.Refuses = Refuses;
            Stage.Breeze = Air;
            Shader.SetGlobalVector("_DDMHaze", new Vector4(Haze.r, Haze.g, Haze.b, HazeStrength));
            Shader.SetGlobalVector("_DDMHazeRange", new Vector4(HazeRange.x, HazeRange.y, 0f, 0f));
            Land = new Scenery(Root, Light, Stage);

            Duck = new DuckWalker(Stage, Root, Light);
            Moose = new MooseWalker(Stage, Root, Light);
            Sand = new Puffs("Dust", Root, Light, Dust, 40);
            Spray = new Puffs("Spray", Root, Light, Look.Hex(0xDDF6FF), 40);
            Fluff = new Puffs("Fluff", Root, Light, Look.Hex(0xFFFFFF), 24);
            Build();
            Land.Finish();

            Duck.Place(OnGround(DuckStart), 90f);
            Moose.Place(OnGround(MooseStart), 90f);
            duckSafe = Duck.Position;
            mooseSafe = Moose.Position;
            Duck.Landed += on =>
            {
                if (on == exitSolid && on != null) Exit.Press();
                Landed(on);
            };
            Duck.Splashed += at => Spray.Burst(new Vector3(at.x, Stage.Sea, at.z), 14, 2.2f, 4f, 0.18f);
            Moose.Butted += (at, ahead) =>
            {
                foreach (Heavy h in Heavies) h.Butt(Moose.Position + ahead * 0.7f, ahead);
                Butted(at, ahead);
            };
            Active = Duck;
            Moose.Show(Together);

            for (int world = 1; world <= 5; world++) if (LevelProgress.FoundDuck(world) && world != World) AddRider();
            MakeMarker();
            MakeBundle();
            CreateCamera();
            Glass = new GameObject("On screen").transform;
            Glass.SetParent(View.transform, false);
            float grow = Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Flat * 0.5f * Mathf.Deg2Rad);
            Glass.localScale = new Vector3(grow, grow, 1f);
            Text = new StoryText(Glass);
            var icons = new List<MeshKit>();
            foreach (Keepsake k in kinds) icons.Add(k.Icon);
            collected = new int[kinds.Count];
            Text.Tally(icons);
            for (int i = 0; i < kinds.Count; i++) Text.Count(i, 0, PerKind(i));
            Text.ShowTally(false);
            if (skipOpening) BeginPlay();
            else scene.Push(Opening());
            MoveCamera(100f);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_DDMHaze", new Vector4(0f, 0f, 0f, 0f));
        }

        Vector3 Air(Walker who)
        {
            Vector3 air = Wind(who);
            if (who == Duck) foreach (Updraft d in Drafts) air.y = Mathf.Max(air.y, d.At(who.Position));
            return air;
        }

        /// <summary>Wind that pushes someone along. Rising air is added to it.</summary>
        protected virtual Vector3 Wind(Walker who) { return Vector3.zero; }

        /// <summary>What to do when the duck comes down on something.</summary>
        protected virtual void Landed(Solid on)
        {
            if (on == null) Sand.Burst(Duck.Position, 4, 1.1f, 0.8f, 0.12f, 4f);
        }

        protected Vector3 OnGround(Vector3 at)
        {
            Solid on;
            at.y = Stage.Floor(new Vector3(at.x, Mathf.Max(at.y, 0f) + 0.2f, at.z), 0.3f, out on);
            return at;
        }

        // ---------------------------------------------------------------- Building blocks

        protected Hotspot Patch(Keepsake kind, Vector3 at, Needs needs = Needs.Anyone, float cover = 0f)
        {
            if (!kinds.Contains(kind)) kinds.Add(kind);
            var spot = new Hotspot(kind, at, perHotspot, Root, Light, needs, cover, Earth, Soil);
            Spots.Add(spot);
            Land.KeepClear(at.x, at.z, 1.9f);
            return spot;
        }

        /// <summary>Something heavy on top of a hotspot. Moving it shows what is underneath.</summary>
        protected Heavy Cover(Hotspot spot, Heavy thing)
        {
            thing.Cleared += spot.Reveal;
            thing.Stops = p => { Solid on; return Stage.Floor(new Vector3(p.x, thing.Position.y + 0.1f, p.z), 0.1f, out on) < thing.Position.y - 1f; };
            Heavies.Add(thing);
            return thing;
        }

        protected void Leave(Vector3 at)
        {
            Exit = new Puck(World - 1, Level - 1, at, Root, Light, false);
            Exit.SetLocked(true);
            Exit.Tick(0f, 0f);
            exitSolid = Solid.Round(at.x, at.z, 0.78f, Exit.Seat.y);
            exitSolid.Bottom = at.y - 1f;
            Stage.Solids.Add(exitSolid);
            Land.KeepClear(at.x, at.z, 2.2f);
        }

        /// <summary>Hides this world's lost duck. The way out stays shut until it is found.</summary>
        protected LostDuck Hide(string name, Vector3 at, float heading)
        {
            StoryText.FriendName = name;
            lost = new LostDuck(name, at, heading, Root, Light);
            Land.KeepClear(at.x, at.z, 1.6f);
            return lost;
        }

        /// <summary>What the lost duck and the pair say when they meet.</summary>
        protected virtual IEnumerator Reunion() { yield break; }

        /// <summary>Shakes the camera, from 0 to 1.</summary>
        protected void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        int PerKind(int kind)
        {
            int spots = 0;
            foreach (Hotspot h in Spots) if (h.Kind == kinds[kind]) spots++;
            return spots * Mathf.Max(1, perHotspot);
        }

        void MakeMarker()
        {
            var arrow = new MeshKit { Glow = 1f };
            string[] shape = { "yyyyyyy", ".yyyyy.", "..yyy..", "...y..." };
            arrow.Voxels(new Vector3Int(0, 0, 0), new Vector3Int(6, 3, 0), 0.06f, new Vector3(3f, 0f, 0f), (x, y, z) => shape[3 - y][x] == 'y' ? Look.Hex(0xFFD84D) : Color.clear);
            marker = arrow.Spawn("Marker", Root, Light.Solid(true), Light.Ink());
        }

        /// <summary>The beach towel, tied up around everything they are bringing home. It grows as they go.</summary>
        void MakeBundle()
        {
            var kit = new MeshKit();
            Color[] stripes = { Look.Hex(0xF7D154), Look.Hex(0xFBF6E8), Look.Hex(0x47B5A6), Look.Hex(0xFBF6E8) };
            kit.Ball(new Vector3(0f, 0.32f, 0f), new Vector3(0.52f, 0.37f, 0.34f), 16, 9, (u, v) => stripes[Mathf.FloorToInt(u * 15.99f) % 4]);
            kit.Tube(new Vector3(0f, 0.62f, 0f), new Vector3(0f, 0.74f, 0f), 0.1f, 0.06f, 8, stripes[1], stripes[0]);
            kit.Tube(new Vector3(0f, 0.72f, 0f), new Vector3(-0.2f, 0.92f, 0f), 0.05f, 0.09f, 6, stripes[2], stripes[0]);
            kit.Tube(new Vector3(0f, 0.72f, 0f), new Vector3(0.2f, 0.9f, 0f), 0.05f, 0.09f, 6, stripes[1], stripes[2]);
            bundle = kit.Spawn("Bundle", Root, Light.Solid(), Light.Ink());
        }

        void AddRider()
        {
            var one = new PaperFigure("Found duck", DuckDuckMoose.Duck.Drawings, DuckDuckMoose.Duck.Cell, DuckDuckMoose.Duck.Rows, DuckDuckMoose.Duck.FeetAt, 0.0125f, 0.04f, false);
            one.Root.SetParent(Root, false);
            riders.Add(one);
        }

        void CreateCamera()
        {
            View = Camera.main;
            if (View == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                View = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            View.orthographic = false;
            View.fieldOfView = Lens;
            View.nearClipPlane = 0.5f;
            View.farClipPlane = 340f;
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = Haze;

            HangSky();
            curtainMaterial = new Look().Glass(true, 0f, 0f, 0f);
            curtainMaterial.renderQueue = 3500;
            var page = new MeshKit { Glow = 1f };
            page.Quad(new Vector3(-3f, -1.5f, 0f), new Vector3(3f, -1.5f, 0f), new Vector3(3f, 1.5f, 0f), new Vector3(-3f, 1.5f, 0f), Vector3.back, Look.Hex(0xFBF6E8));
            page.Spawn("Page", View.transform, curtainMaterial).localPosition = new Vector3(0f, 0f, 1f);
        }

        protected virtual void HangSky()
        {
            var sheet = new MeshKit { Glow = 1f };
            // Taller than the painting, whose top edge carries on upward as plain sky.
            sheet.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 1.6f, 0f), new Vector3(-0.5f, 1.6f, 0f), Vector3.back, Color.white);
            skySkin = new Material(Resources.Load<Shader>("DDM_Clouds"));
            Texture2D painting = Look.Picture(SkyName, TextureWrapMode.Clamp);
            skySkin.SetTexture("_From", painting);
            skySkin.SetTexture("_To", painting);
            skySkin.SetVector("_FromTint", SkyTint);
            skySkin.SetVector("_ToTint", SkyTint);
            skyWide = (float)painting.width / painting.height;
            skySkin.SetVector("_Shape", new Vector4(skyWide, skyWide, 0f, 0f));
            sky = sheet.Spawn("Sky", View.transform, skySkin);
        }

        // ---------------------------------------------------------------- Story

        protected IEnumerator Wait(float seconds)
        {
            while (seconds > 0f)
            {
                seconds -= Time.deltaTime;
                yield return null;
            }
        }

        protected IEnumerator Say(Speaker who, string words)
        {
            Text.Talk(who, words);
            float left = StoryText.ReadingTime(words), age = 0f;
            while (left > 0f && !(Controls.Act && age > 0.25f))
            {
                left -= Time.deltaTime;
                age += Time.deltaTime;
                yield return null;
            }
            Text.Hush();
        }

        /// <summary>Starts a scene. Play waits until it is over.</summary>
        protected void Play(IEnumerator story) { scene.Push(story); }

        /// <summary>A line said in passing while the game goes on. Each one is only ever said once.</summary>
        protected bool Remark(Speaker who, string words)
        {
            if (InScene || remarkLeft > 0f || !said.Add(words)) return false;
            Text.Talk(who, words);
            remarkLeft = StoryText.ReadingTime(words);
            return true;
        }

        protected bool First(string thing) { return said.Add(thing); }

        /// <summary>Looks at something for a while and then lets go.</summary>
        protected IEnumerator Watch(Vector3 what, Vector3 from, float seconds)
        {
            LookAt = what;
            StandAt = from;
            yield return Wait(seconds);
            LookAt = null;
            StandAt = null;
        }

        IEnumerator Opening()
        {
            // The whole place at a glance, then down to the pair.
            LookAt = aim = VistaAim;
            StandAt = away = VistaAway;
            curtain = 1f;
            Text.Banner(Title, 3.4f);
            for (float t = 0f; t < 4.4f && !(Controls.Act && t > 0.4f); t += Time.deltaTime)
            {
                curtain = Mathf.Clamp01(1f - t * 1.4f);
                float s = Mathf.SmoothStep(0f, 1f, (t - 1.1f) / 3.3f);
                Vector3 home = Active.Position;
                LookAt = aim = Vector3.Lerp(VistaAim, Aim(home), s);
                StandAt = away = Vector3.Lerp(VistaAway, Away(home), s);
                yield return null;
            }
            curtain = 0f;
            LookAt = null;
            StandAt = null;
            yield return Greeting();
            BeginPlay();
        }

        void BeginPlay()
        {
            curtain = 0f;
            Text.ShowTally(true);
        }

        /// <summary>The moose joins in, for a level that starts without it.</summary>
        protected void Join(Vector3 at)
        {
            Together = true;
            Moose.Show(true);
            Moose.Place(OnGround(at), 90f);
            mooseSafe = Moose.Position;
        }

        IEnumerator Meet()
        {
            LookAt = lost.At + Vector3.up * 1.1f;
            StandAt = new Vector3(0f, 2.4f, -9f);
            yield return Wait(0.5f);
            lost.Wake();
            Fluff.Burst(lost.At + Vector3.up * 0.6f, 12, 1.8f, 3f, 0.12f, 2f);
            yield return Wait(0.5f);
            Duck.Face(lost.At);
            yield return Reunion();
            // Up into the antlers.
            Vector3 from = lost.At;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.1f)
            {
                Vector3 to = Moose.Position + Vector3.up * 2.9f;
                lost.Fly(Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2f, to.x - from.x, Clock, Time.deltaTime, View.transform.eulerAngles.y);
                LookAt = Vector3.Lerp(from, to, t) + Vector3.up * 0.6f;
                yield return null;
            }
            lost.Hide();
            AddRider();
            Text.Banner(lost.Name + " FOUND!", 2.4f);
            LookAt = null;
            StandAt = null;
            CheckDone();
        }

        IEnumerator Ending()
        {
            Finished = true;
            Vector3 at = Exit.Ground;
            LookAt = at + new Vector3(-1f, 1.5f, 0f);
            StandAt = new Vector3(0f, 2.6f, -10.5f);
            Walker[] both = { Duck, Moose };
            foreach (Walker w in both)
            {
                if (w == Duck || !Together) continue;
                if (new Vector2(w.Position.x - at.x, w.Position.z - at.z).magnitude > 9f || Mathf.Abs(w.Position.y - at.y) > 1.5f)
                {
                    float side = Stage.Height(at.x - 6f, at.z) > at.y - 1f || StandsAt(at + new Vector3(-6f, 0f, 0f)) ? -1f : 1f;
                    w.Place(OnLevel(at + new Vector3(6f * side, 0f, -0.6f)), -90f * side);
                }
                w.Haste = 1.4f;
                w.WalkTo = at + new Vector3(Mathf.Sign(w.Position.x - at.x) * 2.7f, 0f, -0.5f);
                Arrive(w);
                for (float t = 0f; t < 4f && w.WalkTo.HasValue; t += Time.deltaTime) yield return null;
                w.WalkTo = null;
                w.Face(at);
            }
            if (Together) Duck.Face(Moose.Position);
            yield return Farewell();
            Record();
            yield return Cheer();
            yield return Go(NextScene);
        }

        /// <summary>A little dance on the puck once the level is done.</summary>
        protected virtual IEnumerator Cheer()
        {
            Text.Banner("LEVEL COMPLETE!", 5f);
            for (int i = 0; i < 3; i++)
            {
                Duck.Velocity.y = 4.6f;
                Duck.Controls.Act = true;
                Fluff.Burst(Duck.Position + Vector3.up, 6, 1.6f, 2.6f, 0.1f, 2f);
                yield return Wait(0.62f);
            }
            yield return Wait(1f);
        }

        /// <summary>
        /// Leads whoever is following along something narrow, such as a bridge, between two places.
        /// Returns false if they are nowhere near it, so that ordinary following can take over.
        /// </summary>
        protected bool Lane(Walker other, float left, float right, float z, float room = 0.4f) { return Lane(other, left, right, x => z, room); }

        /// <summary>The same along something that winds: the middle of it is at path(x).</summary>
        protected bool Lane(Walker other, float left, float right, System.Func<float, float> path, float room = 0.4f)
        {
            float x = other.Position.x, to = Active.Position.x;
            if (x < left - 3f || x > right + 3f || (x < left && to < left) || (x > right && to > right)) return false;
            if (Mathf.Abs(to - x) < 2.2f) return true;
            float off = path(Mathf.Clamp(x + Mathf.Sign(to - x) * 0.5f, left, right)) - other.Position.z;
            bool over = x > left - 0.6f && x < right + 0.6f;
            other.Haste = 1.9f;
            other.Controls.Direction = Vector2.ClampMagnitude(new Vector2(Mathf.Sign(to - x) * (over || Mathf.Abs(off) < room ? 1f : 0.04f), off * 2f), 1f);
            return true;
        }

        bool StandsAt(Vector3 p)
        {
            Solid on;
            return Stage.Floor(p + Vector3.up * 0.2f, 0.3f, out on) > p.y - 1f;
        }

        Vector3 OnLevel(Vector3 p)
        {
            Solid on;
            p.y = Stage.Floor(p + Vector3.up * 0.3f, 0.3f, out on);
            return p;
        }

        /// <summary>Where the exit leads.</summary>
        protected virtual string NextScene { get { return "LevelSelect"; } }

        /// <summary>The page turns white, then the next scene comes up.</summary>
        IEnumerator Go(string next)
        {
            for (; curtain < 1f; curtain += Time.deltaTime * 1.6f) yield return null;
            curtain = 1f;
            if (Application.CanStreamedLevelBeLoaded(next)) SceneManager.LoadScene(next);
            else if (Application.CanStreamedLevelBeLoaded("LevelSelect")) SceneManager.LoadScene("LevelSelect");
            yield return Wait(30f);
        }

        // ---------------------------------------------------------------- Play

        void Update()
        {
            // A long hitch should not throw anyone through a wall.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Clock += dt;
            Shader.SetGlobalFloat("_DDMTime", Clock);
            AutoPlay.Tick(this, View);
            Controls = PlayerControls.Read();
            Duck.Controls = Moose.Controls = new PlayerControls();
            bool playing = !InScene;
            TouchPad.ActWord = !playing ? "GO" : Active == Duck ? "HOP" : "BUTT";
            TouchPad.CanCollect = playing;
            TouchPad.CanSwap = playing && Together;
            TouchPad.CanThin = playing && Active == Duck && Stage.Slots.Count > 0;

            if (InScene) RunScene();
            else Steer(dt);
            Live(dt, !InScene);
            foreach (Updraft d in Drafts) d.Tick(Clock);

            float yaw = View.transform.eulerAngles.y;
            foreach (Heavy h in Heavies) h.Tick(dt, Moose, !InScene && Active == Moose);
            if (Together) Moose.Tick(Clock, dt, yaw);
            Duck.Tick(Clock, dt, yaw);
            Rescue(dt);
            Exit.Tick(Clock, dt);
            exitSolid.Top = Exit.Seat.y;
            foreach (Hotspot h in Spots) h.Tick(Clock, dt, InScene ? null : Active);
            if (lost != null) lost.Tick(Clock, dt, yaw);
            Sand.Tick(dt);
            Spray.Tick(dt);
            Fluff.Tick(dt);
            Carry(yaw, dt);

            bool show = Together && !InScene && !NearStar();
            marker.gameObject.SetActive(show);
            marker.localRotation = Facing;
            marker.localPosition = Active.Position + Vector3.up * ((Active == Duck ? 1.75f : 3.35f) + Mathf.Sin(Clock * 4f) * 0.08f);
            Look.Fade(curtainMaterial, curtain * curtain);
            MoveCamera(dt);
            Text.Tick(Clock, dt, Flat, Mathf.Max(View.aspect, 0.3f));
        }

        void RunScene()
        {
            if (remarkLeft > 0f)
            {
                remarkLeft = 0f;
                Text.Hush();
            }
            Text.Hint("");
            IEnumerator top = scene.Peek();
            if (top.MoveNext())
            {
                var inner = top.Current as IEnumerator;
                if (inner != null) scene.Push(inner);
            }
            // A scene may have started another one before it ended.
            else if (scene.Peek() == top) scene.Pop();
        }

        bool NearStar()
        {
            foreach (Hotspot h in Spots) if (h.Showing) return true;
            return false;
        }

        void Steer(float dt)
        {
            if (remarkLeft > 0f)
            {
                remarkLeft -= dt;
                if (remarkLeft <= 0f) Text.Hush();
            }
            if (Controls.Leave)
            {
                Play(Go("LevelSelect"));
                return;
            }
            if (Controls.Swap && Together) Swap();
            Controls = Steered(Controls);
            Active.Controls = Controls;
            Run(dt);
            if (Together) Follow(Active == Duck ? (Walker)Moose : Duck);

            Hotspot spot = Here();
            if (spot != null && Controls.Collect) Collect(spot);
            // Feet stay put for the first half of a peck.
            if (Active.Collecting) Active.Controls.Direction = Vector2.zero;

            if (lost != null && !lost.Found && lost.Ready && Together)
            {
                Vector3 d = Active.Position - lost.At;
                if (new Vector2(d.x, d.z).magnitude < 1.9f && Mathf.Abs(d.y) < 1.2f && Active.Grounded)
                {
                    lost.Found = true;
                    Play(Meet());
                    return;
                }
            }
            if (!Finished && Duck.Standing == exitSolid && Active == Duck)
            {
                if (!Exit.Locked)
                {
                    Play(Ending());
                    return;
                }
                if (remarkLeft <= 0f)
                {
                    if (First("rattle")) Exit.Rattle();
                    Remark(Speaker.Moose, !HaveAll ? "LOCKED. WE'RE NOT LEAVING ANYTHING BEHIND." : Unfinished != "" ? Unfinished : "LOCKED. SOMEBODY'S STILL HIDING AROUND HERE.");
                }
            }
            Hints();
        }

        protected void Swap()
        {
            Active = Active == Duck ? (Walker)Moose : Duck;
            held = 0f;
        }

        /// <summary>Holding one direction for a moment turns a walk into a run.</summary>
        void Run(float dt)
        {
            Vector2 way = Controls.Direction;
            bool open = Active.Grounded && !Duck.Floating && !Duck.Sideways && !NearStar() && !Moose.HeadDown && (Roam || Active.Position.x < Exit.Ground.x - 4f);
            bool steady = way.magnitude > 0.7f && Vector2.Dot(way.normalized, heading) > 0.7f;
            heading = way.normalized;
            held = steady && (open || !Active.Grounded) ? held + dt : 0f;
            float run = Mathf.Clamp01((held - 0.7f) / 0.6f);
            Active.Haste = Mathf.MoveTowards(Active.Haste, Mathf.Lerp(1f, 6.8f / (Active == Duck ? 4.3f : 3.5f), Active.Grounded ? run : 0f), dt * (run > 0f ? 2f : 6f));
            if (run < 1f || !Active.Grounded) return;
            dust -= dt;
            if (dust > 0f) return;
            dust = 0.16f;
            Sand.Burst(Active.Position + Vector3.up * 0.05f, 2, 0.8f, 1.3f, 0.12f, 4f);
        }

        /// <summary>The patch the active character stands at, if any.</summary>
        Hotspot Here()
        {
            if (Active == Moose && Moose.HeadDown) return null;
            foreach (Hotspot h in Spots) if (h.Reaches(Active)) return h;
            return null;
        }

        /// <summary>One tap, one thing picked up.</summary>
        void Collect(Hotspot spot)
        {
            int kind = kinds.IndexOf(spot.Kind), all = PerKind(kind);
            spot.TakeOne(Active);
            Active.PickUp(spot.Position + (Active == Moose ? Vector3.back * 0.3f : Vector3.zero));
            if (spot.Needs == Needs.Moose) Sand.Burst(spot.Position + Vector3.up * 0.2f, 6, 2f, 3f, 0.16f, 7f);
            else Fluff.Burst(spot.Position + Vector3.up * 0.08f, 1, 1.2f, 1.5f, 0.06f, 5f);
            Text.Count(kind, ++collected[kind], all);
            if (spot.Left > 0) return;

            Fluff.Burst(spot.Position + Vector3.up * 0.3f, 8, 1.8f, 2.4f, 0.1f, 3f);
            int spotsLeft = 0;
            foreach (Hotspot h in Spots) if (h.Kind == spot.Kind && h.Left > 0) spotsLeft++;
            if (HaveAll) CheckDone();
            else if (spotsLeft == 0) Text.Note("ALL " + all + " " + spot.Kind.Plural + "!", 3f);
            else Text.Note("PICKED CLEAN! " + spotsLeft + (spotsLeft == 1 ? " MORE SPOT OF " : " MORE SPOTS OF ") + spot.Kind.Plural, 3f);
        }

        /// <summary>Opens the way out once nothing is left to do.</summary>
        protected void CheckDone()
        {
            if (!Exit.Locked || !HaveAll) return;
            if (Unfinished != "") return;
            if (lost != null && !lost.Found)
            {
                Text.Note("THAT'S EVERYTHING! NOW, WHO'S HIDING?", 3.5f);
                return;
            }
            Text.Note("THE PUCK IS OPEN!", 3.5f);
            Exit.SetLocked(false);
            Exit.Press();
        }

        void Hints()
        {
            if (Advice()) return;
            if (Here() != null)
            {
                Text.Hint("TAP E: COLLECT");
                return;
            }
            foreach (Hotspot h in Spots)
            {
                if (!Together || !h.Defeats(Active)) continue;
                if (Active == Duck) Text.Hint(h.Hidden ? "TAB: THE MOOSE CAN MOVE IT" : "TAB: THE MOOSE CAN DIG THIS UP");
                else Text.Hint("TAB: THE DUCK CAN GET UP THERE");
                return;
            }
            foreach (Hotspot h in Spots)
            {
                if (!Together || !h.Covered(Active)) continue;
                Text.Hint("WALK INTO IT: PUSH IT OUT OF THE WAY");
                return;
            }
            if (Active == Moose) Text.Hint("TAB: DUCK   SPACE: HEADBUTT");
            else if (Duck.Floating) Text.Hint((Together ? "TAB: MOOSE   " : "") + "ARROWS: PADDLE");
            else Text.Hint((Together ? "TAB: MOOSE   " : "ARROWS: WALK   ") + "SPACE: HOP, HOLD TO GLIDE");
        }

        // ---------------------------------------------------------------- Staying on the map

        /// <summary>Nobody walks up a wall, and only a duck the player is steering goes over an edge.</summary>
        bool Refuses(Walker who, Vector3 to)
        {
            if (OutOfBounds(who, to)) return true;
            Vector3 step = to - who.Position;
            step.y = 0f;
            Vector3 ahead = to + step.normalized * 0.3f;
            if (Stage.Height(ahead.x, ahead.z) > to.y + (who.Position.y < Stage.Sea - 0.3f ? Stage.Heave : 0.55f)) return true;
            if (!who.Grounded || (who == Duck && (Active == Duck || Duck.Floating))) return false;
            if (step.sqrMagnitude < 1e-8f) return false;
            Solid on;
            Vector3 edge = to + step.normalized * (who == Moose ? 0.45f : 0.2f);
            float floor = Stage.Floor(edge, 0.35f, out on);
            return floor < to.y - 1.15f && !(who == Duck && Stage.Sea > floor);
        }

        void Rescue(float dt)
        {
            safeWait -= dt;
            if (safeWait <= 0f)
            {
                safeWait = 0.25f;
                duckSafe = Safe(Duck, duckSafe);
                mooseSafe = Safe(Moose, mooseSafe);
            }
            if (Duck.Position.y < Pit) PutBack(Duck, duckSafe);
            if (Together && Moose.Position.y < Pit) PutBack(Moose, mooseSafe);
        }

        /// <summary>Whether a place is somewhere to be put back to after a fall. Things that move are not.</summary>
        protected virtual bool Steady(Walker who) { return who.Standing == null || who.Standing.Bottom < -900f || who.Standing.Radius <= 0f; }

        Vector3 Safe(Walker who, Vector3 old)
        {
            if (!who.Grounded || !Steady(who) || who.Position.y < Pit + 1f) return old;
            // Not right on the brink.
            Solid on;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = who.Position + new Vector3(i == 0 ? 0.6f : i == 1 ? -0.6f : 0f, 0f, i == 2 ? 0.6f : i == 3 ? -0.6f : 0f);
                if (Stage.Floor(p, 0.3f, out on) < who.Position.y - 1f && Stage.Sea < Pit) return old;
            }
            return who.Position;
        }

        /// <summary>A gentle mistake: a puff of feathers, and back to the last safe place.</summary>
        protected void PutBack(Walker who, Vector3 safe)
        {
            Fluff.Burst(new Vector3(who.Position.x, Mathf.Max(who.Position.y, Pit + 1f), who.Position.z), 10, 2f, 5f, 0.12f, 2f);
            who.Place(safe + Vector3.up * 0.05f, who.Figure.Heading);
            Fluff.Burst(safe + Vector3.up * 0.6f, 8, 1.6f, 2.4f, 0.1f, 2f);
        }

        protected void SetSafe(Walker who, Vector3 at)
        {
            if (who == Duck) duckSafe = at;
            else mooseSafe = at;
        }

        /// <summary>Whoever is not being steered keeps up within the same stretch of the level.</summary>
        protected virtual void Follow(Walker other)
        {
            Vector3 at = other.Position, target = Active.Position;
            int part = Part(target);
            if (part != Part(at) || !Active.Grounded) return;
            Vector3 d = target - at;
            var flat = new Vector2(d.x, d.z);
            float behind = Mathf.Abs(d.x);
            other.Haste = Mathf.Lerp(1f, 2.3f, (behind - 3f) / 4f);
            if (behind > 15f || (flat.magnitude > 5f && Mathf.Abs(d.y) > 2.5f && Active.Standing == null && Mathf.Abs(d.y) < 20f && stuck > 2f))
            {
                CatchUp(other, part);
                return;
            }
            float near = other == Duck ? 1.7f : 2.4f;
            if (flat.magnitude < near) return;
            // Someone who gets nowhere for a while turns up again just off the page.
            stuck = (at - followedFrom).magnitude < 0.02f && flat.magnitude > 6f ? stuck + Time.deltaTime : 0f;
            followedFrom = at;
            if (stuck > 1.6f)
            {
                CatchUp(other, part);
                return;
            }
            float hurry = Mathf.Clamp01((flat.magnitude - near) * 1.5f + 0.35f);
            Vector2 way = Vector2.ClampMagnitude(new Vector2(flat.x * 100f, flat.y * 100f), 1f);
            // Nobody leans on heavy things by accident.
            foreach (Heavy h in Heavies)
            {
                Vector3 b = h.Position - at;
                b.y = 0f;
                if (b.magnitude > h.Solid.Radius + other.Radius + 0.5f || h.Solid.Off || Vector3.Dot(b, d) < 0f) continue;
                Vector3 around = new Vector3(-b.z, 0f, b.x).normalized;
                if (Vector3.Dot(around, d) < 0f) around = -around;
                way = new Vector2(around.x, around.z);
            }
            other.Controls.Direction = new Vector2(way.x * hurry, way.y * hurry);
        }

        float stuck;
        Vector3 followedFrom;

        /// <summary>Puts a companion down again near the player, just out of sight if there is room for it.</summary>
        void CatchUp(Walker other, int part)
        {
            Vector3 target = Active.Position;
            float side = target.x > other.Position.x ? -1f : 1f;
            float[] distances = { 11f, 9f, 7f, 5f, 3.5f, 2.4f };
            foreach (float far in distances)
            {
                for (int turn = 0; turn < 2; turn++)
                {
                    float s = turn == 0 ? side : -side;
                    if (turn == 1 && far > 5f) continue;
                    Vector3 p = new Vector3(target.x + s * far, target.y, target.z);
                    p = Stage.Clear(p, other.Radius, 0.3f);
                    Solid on;
                    float floor = Stage.Floor(p + Vector3.up * 0.5f, 0.3f, out on);
                    // A moose never turns up on top of something it could not have climbed.
                    if (other == Moose && on != null && floor > other.Position.y + 1f) continue;
                    if (Part(new Vector3(p.x, floor, p.z)) != part || Mathf.Abs(floor - target.y) > 1.6f || (on != null && on.Bottom > -900f && on.Radius > 0f)) continue;
                    if (Stage.Blocked(new Vector3(p.x, floor, p.z), other.Radius * 0.9f, 0.3f)) continue;
                    p.y = floor;
                    other.Place(p, s < 0f ? 90f : 270f);
                    stuck = 0f;
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- Drawing

        /// <summary>The bundle on the moose's back and the found ducks in its antlers.</summary>
        void Carry(float yaw, float dt)
        {
            bundle.gameObject.SetActive(Together && !(Unseen && Active == Duck));
            Quaternion face = Facing;
            float a = Moose.Figure.Seen * Mathf.Deg2Rad, side = Mathf.Sin(a), toward = Mathf.Cos(a);
            float all = 0f, have = 0f;
            for (int i = 0; i < collected.Length; i++)
            {
                all += PerKind(i);
                have += collected[i];
            }
            float bob = Mathf.Sin(Clock * 2.1f) * 0.02f;
            float dip = Moose.HeadDown || Moose.Collecting ? 0.75f : 0f;
            headDip = Mathf.Lerp(headDip, dip, 1f - Mathf.Exp(-12f * dt));
            Vector3 foot = Moose.Figure.Root.localPosition;
            bundle.localPosition = foot + face * new Vector3(-side * 0.65f, 1.92f + bob, 0.1f);
            bundle.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.6f, (LevelProgressShare() + (all > 0f ? have / all : 0f)) / 12f);
            bundle.localRotation = face * Quaternion.Euler(0f, side * 90f, Mathf.Sin(Clock * 3f) * 3f);
            for (int i = 0; i < riders.Count; i++)
            {
                riders[i].Root.gameObject.SetActive(Together && !(Unseen && Active == Duck));
                float seat = (i - (riders.Count - 1) / 2f) * 0.42f;
                // Along the antlers when the moose looks sideways, and across them when it faces the camera.
                Vector3 at = foot + face * new Vector3(side * (1.1f + headDip * 0.5f) + seat * (0.55f + 0.45f * Mathf.Abs(toward)), 3.02f - headDip * 1.7f + bob + 0.12f * Mathf.Abs(Mathf.Sin(i * 2.1f)), 0.06f - 0.05f * i);
                riders[i].Root.localPosition = at;
                riders[i].Face((side < -0.3f ? 270f : 90f) + (Roam ? yaw : 0f));
                riders[i].Pose(dt, yaw, Moose.Velocity.magnitude > 5f && i % 2 == 0 ? DuckDuckMoose.Duck.Flap(Clock + i * 0.1f) : DuckDuckMoose.Duck.StandRow, Mathf.Sin(Clock * 2.3f + i) * 5f);
            }
        }

        float headDip;

        /// <summary>How many of the levels before this one are done, for the size of the bundle.</summary>
        int LevelProgressShare()
        {
            int[] before = { 0, 3, 5, 7, 10 };
            return before[World - 1] + Level - 1;
        }

        /// <summary>How far the picture is knocked about just now.</summary>
        protected Vector3 Rattle(float dt)
        {
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            return new Vector3(Mathf.Sin(Clock * 47f), Mathf.Sin(Clock * 61f + 1f), 0f) * (0.16f * shake * shake);
        }

        protected virtual void MoveCamera(float dt)
        {
            Vector3 wantAim = LookAt ?? Aim(Active.Position) + new Vector3((Active.Haste - 1f) * Active.Velocity.x * 0.45f, 0f, 0f);
            Vector3 wantAway = StandAt ?? Away(Active.Position);
            aim = Vector3.Lerp(aim, wantAim, 1f - Mathf.Exp(-4.2f * dt));
            away = Vector3.Lerp(away, wantAway, 1f - Mathf.Exp(-2.4f * dt));
            float aspect = Mathf.Max(View.aspect, 0.3f);
            Vector3 offset = away * Mathf.Max(1f, 1.4f / aspect);
            Vector3 rattle = Rattle(dt);
            View.transform.position = aim + offset + rattle;
            View.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);

            // The painting hangs so that its horizon meets the real one, wherever the camera points.
            const float far = 300f;
            float pitch = Mathf.Atan2(offset.y, new Vector2(offset.x, offset.z).magnitude);
            float tall = far * 0.9f, wide = 2f * far * Mathf.Tan(View.fieldOfView * 0.5f * Mathf.Deg2Rad) * aspect * 1.1f;
            sky.localPosition = new Vector3(0f, far * Mathf.Tan(pitch) + tall * (SkyHorizon - 0.5f), far);
            sky.localScale = new Vector3(wide, tall, 1f);
            float turn = Mathf.Atan2(-offset.x, -offset.z);
            skySkin.SetVector("_View", new Vector4(wide / tall, aim.x * 0.0012f + turn * 0.9f + Clock * 0.0015f, 1f, 0f));
        }
    }

    /// <summary>One of the flock, playing hide and seek without telling anybody.</summary>
    public class LostDuck
    {
        public readonly string Name;
        public Vector3 At;
        public bool Found;
        /// <summary>Whether it can be found yet.</summary>
        public bool Ready = true;
        /// <summary>Curled up asleep, or standing very still.</summary>
        public bool Asleep;

        readonly PaperFigure figure;
        bool awake, gone;

        public LostDuck(string name, Vector3 at, float heading, Transform parent, Look light)
        {
            Name = name;
            At = at;
            figure = new PaperFigure(name, Duck.Drawings, Duck.Cell, Duck.Rows, Duck.FeetAt, 0.022f, 0.06f, false);
            figure.Root.SetParent(parent, false);
            figure.Face(heading);
        }

        /// <summary>Hangs something on it, such as the shell it wears as a disguise.</summary>
        public void Wear(MeshKit thing, Material skin) { hat = thing.Spawn(Name + "'s disguise", figure.Root, skin); }
        Transform hat;

        public void Show(bool show) { figure.Root.gameObject.SetActive(show && !gone); }
        public void Wake() { awake = true; Show(true); }

        public void Hide()
        {
            gone = true;
            figure.Root.gameObject.SetActive(false);
        }

        bool flying;

        public void Fly(Vector3 to, float way, float time, float dt, float yaw)
        {
            flying = true;
            At = to;
            figure.Face(way < 0f ? 270f : 90f);
            figure.Root.localPosition = At;
            figure.Pose(dt, yaw, Duck.Flap(time), 0f, Mathf.Sin(time * 14f) * 0.1f);
        }

        public void Tick(float time, float dt, float yaw)
        {
            if (gone || flying) return;
            if (hat != null) hat.gameObject.SetActive(!awake);
            float hop = awake ? Mathf.Abs(Mathf.Sin(time * 7f)) * 0.22f : 0f;
            figure.Root.localPosition = At + Vector3.up * hop;
            // Asleep it lies low and breathes slowly. Awake it can't stand still.
            if (Asleep && !awake) figure.Pose(dt, yaw, Duck.PeckRow, 0f, 0f, 0.72f + Mathf.Sin(time * 1.4f) * 0.03f);
            else figure.Pose(dt, yaw, awake && hop > 0.12f ? 1 : Duck.StandRow, awake ? Mathf.Sin(time * 9f) * 6f : 0f);
        }
    }
}
