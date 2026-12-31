using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DuckDuckMoose
{
    /// <summary>
    /// The level select screen. Put this on an empty object and press Play: it builds the five worlds,
    /// their pucks, the duck and the camera.
    /// </summary>
    public class LevelSelectScreen : MonoBehaviour
    {
        [Serializable]
        public class WorldSetup
        {
            public string title;
            [Tooltip("Pucks load scenes named after this, such as CozyCove_1.")]
            public string sceneName;
            [Tooltip("One puck per entry, measured from the middle of the block's top.")]
            public Vector3[] pucks;

            public WorldSetup(string title, string sceneName, params Vector3[] pucks)
            {
                this.title = title;
                this.sceneName = sceneName;
                this.pucks = pucks;
            }
        }

        const float Spacing = 27f;

        public WorldSetup cozyCove = new WorldSetup("Cozy Cove", "CozyCove",
            new Vector3(-3.7f, 0f, -2.9f), new Vector3(3.9f, 0f, -3.1f), new Vector3(4.1f, 0f, 3f));
        public WorldSetup dismalDesert = new WorldSetup("Dismal Desert", "DismalDesert",
            new Vector3(1.5f, 0.05f, -1.4f), new Vector3(3.3f, 0.05f, 2.9f));
        public WorldSetup meteorMountains = new WorldSetup("Meteor Mountains", "MeteorMountains",
            new Vector3(-3f, MeteorMountains.LowPeak, -1.9f), new Vector3(0.3f, MeteorMountains.PeakHeight, 1.3f));
        public WorldSetup crescentClouds = new WorldSetup("Crescent Clouds", "CrescentClouds",
            new Vector3(-2f, 0.3f, -2.7f), new Vector3(2.8f, CrescentClouds.LowLedge, -1.35f), new Vector3(-1.75f, CrescentClouds.HighLedge, 0.35f));
        public WorldSetup galeGrasslands = new WorldSetup("Gale Grasslands", "GaleGrasslands",
            new Vector3(-0.6f, 0.2f, -1f), new Vector3(3.2f, 0.4f, -0.6f));

        [Tooltip("Off: finishing a level unlocks the next puck. On: every level can be played, for testing.")]
        public bool everythingUnlocked;
        [Tooltip("Seconds between trains in Dismal Desert.")]
        public float trainEvery = 30f;

        readonly List<World> worlds = new List<World>();
        readonly List<Puck> pucks = new List<Puck>();
        WorldSetup[] setups;
        Duck duck;
        int current;
        float time;

        static readonly Color Paper = Look.Hex(0xFDFEFF), Gold = Look.Hex(0xFFE27A);
        static readonly string[] HelpLines =
        {
            "How to play", "Arrow keys or WASD: fly the duck", "Enter or Space: play that level", "Finish a level to open the next puck", "H or ?: close this"
        };

        /// <summary>How fast the clouds drift by themselves, in window heights a second.</summary>
        const float SkyDrift = 0.012f;

        Camera view;
        Material sky;
        Vector3 cameraTarget;
        World skyFrom, skyTo;
        float skyMix = 1f, scroll;
        float zoom;

        Vector2 lastDirection;
        float heldFor;
        bool moved;

        MeshFilter title, count, message;
        Transform padlock, left, right, question, help;
        float messageLeft, leftPush, rightPush;
        bool helpOpen;
        Material page;
        float pageLeft = 1f;
        string loading;
        float loadIn;

        void Awake()
        {
            Look.Tune();
            // The journey: from the beach across the desert, up the mountains, above them, and down to the grasslands.
            setups = new[] { cozyCove, dismalDesert, meteorMountains, crescentClouds, galeGrasslands };
            worlds.Add(new CozyCove());
            worlds.Add(new DismalDesert { TrainEvery = trainEvery });
            worlds.Add(new MeteorMountains());
            worlds.Add(new CrescentClouds());
            worlds.Add(new GaleGrasslands());

            // The pucks are the same red in every world, day or night.
            var puckLight = new Look();
            for (int w = 0; w < worlds.Count; w++)
            {
                worlds[w].Create(transform, setups[w].title, new Vector3(w * Spacing, 0f, 0f), setups[w].pucks);
                for (int p = 0; p < setups[w].pucks.Length; p++)
                {
                    pucks.Add(new Puck(w, p, setups[w].pucks[p], worlds[w].Root, puckLight));
                }
            }

            UpdateLocks();
            foreach (Puck puck in pucks) puck.Tick(0f, 0f);

            current = Mathf.Clamp(LevelProgress.LastPuck, 0, pucks.Count - 1);

            duck = new Duck();
            duck.Root.SetParent(transform, false);
            duck.SitOn(pucks[current]);

            CreateCamera();
            CreateText();
            ShowLabel();
            Say(Application.isMobilePlatform ? "Tap a puck to fly there. Tap again to play." : "Arrows: fly   Enter: play", 5f);
        }

        /// <summary>The first puck is always open. Each other one opens when the puck before it is finished, and a finished one stays open.</summary>
        void UpdateLocks()
        {
            for (int i = 0; i < pucks.Count; i++)
            {
                bool open = everythingUnlocked || i == 0 || Finished(pucks[i - 1]) || Finished(pucks[i]);
                pucks[i].SetLocked(!open);
            }
        }

        static bool Finished(Puck puck) => LevelProgress.IsFinished(puck.World + 1, puck.Number + 1);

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
            view.nearClipPlane = 0.5f;
            view.farClipPlane = 120f;
            view.clearFlags = CameraClearFlags.SolidColor;

            World home = worlds[pucks[current].World];
            cameraTarget = home.Center;
            skyFrom = skyTo = home;

            var kit = new MeshKit();
            kit.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), Vector3.back, Color.white);
            sky = new Material(Resources.Load<Shader>("DDM_Clouds"));
            foreach (World world in worlds) world.Sky = Look.Picture(world.SkyName, TextureWrapMode.Clamp);
            Transform backdrop = kit.Spawn("Sky", view.transform, sky);
            backdrop.localPosition = new Vector3(0f, 0f, 100f);

            // Levels and the storybook end on a white page. It clears here.
            var sheet = new MeshKit { Glow = 1f };
            sheet.Quad(new Vector3(-3f, -1.5f, 0f), new Vector3(3f, -1.5f, 0f), new Vector3(3f, 1.5f, 0f), new Vector3(-3f, 1.5f, 0f), Vector3.back, Look.Hex(0xFBF6E8));
            page = new Look().Glass(true);
            page.renderQueue = 3500;
            sheet.Spawn("Page", view.transform, page).localPosition = new Vector3(0f, 0f, 0.8f);
            MoveCamera(0f);
        }

        static float Shape(Texture painting) => (float)painting.width / painting.height;

        void MoveCamera(float dt)
        {
            World world = worlds[pucks[current].World];
            float follow = 1f - Mathf.Exp(-4.5f * dt);
            // Looks up a little when the duck sits high.
            cameraTarget = Vector3.Lerp(cameraTarget, world.Center + Vector3.up * (pucks[current].Ground.y * 0.12f), follow);
            // One sky melts into the next. Turning back halfway melts back the same way.
            if (world == skyFrom && world != skyTo)
            {
                skyFrom = skyTo;
                skyTo = world;
                skyMix = 1f - skyMix;
            }
            else if (world != skyTo && skyMix >= 1f)
            {
                skyFrom = skyTo;
                skyTo = world;
                skyMix = 0f;
            }
            skyMix = Mathf.MoveTowards(skyMix, 1f, dt / 1.1f);
            scroll += dt * SkyDrift;
            zoom = Mathf.MoveTowards(zoom, loading == null ? 0f : 1f, dt * 1.2f);

            const float fov = 34f;
            float aspect = Mathf.Max(view.aspect, 0.3f);
            // Tall or narrow windows move the camera back until the whole block fits.
            float back = Mathf.Max(1f, 1.32f / aspect);
            Vector3 aim = cameraTarget + new Vector3(0f, -0.95f, 0f);
            Vector3 away = new Vector3(4.9f, 13.4f, -22.6f) * back;
            aim = Vector3.Lerp(aim, duck.Root.position, zoom * zoom * 0.9f);
            away *= 1f - 0.6f * zoom * zoom;

            view.fieldOfView = fov;
            view.transform.position = aim + away;
            view.transform.rotation = Quaternion.LookRotation(-away, Vector3.up);
            view.backgroundColor = Color.white;

            sky.SetTexture("_From", skyFrom.Sky);
            sky.SetTexture("_To", skyTo.Sky);
            sky.SetVector("_FromTint", skyFrom.SkyTint);
            sky.SetVector("_ToTint", skyTo.SkyTint);
            sky.SetVector("_Shape", new Vector4(Shape(skyFrom.Sky), Shape(skyTo.Sky), 0f, 0f));
            sky.SetVector("_View", new Vector4(aspect, scroll + cameraTarget.x * 0.02f, Mathf.SmoothStep(0f, 1f, skyMix), 0f));
            float height = 2f * 100f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 1.02f;
            view.transform.Find("Sky").localScale = new Vector3(height * aspect, height, 1f);

            LayOutText(aspect);
        }

        void CreateText()
        {
            Material skin = SketchFont.Skin();
            title = Words("World name", skin);
            count = Words("Puck number", skin);
            message = Words("Message", skin);
            padlock = Mark("Padlock", '#', skin);
            left = Mark("Left arrow", '<', skin);
            right = Mark("Right arrow", '>', skin);
            question = Mark("Question button", '@', skin);
            CreateHelp();
        }

        MeshFilter Words(string name, Material skin, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent == null ? view.transform : parent, false);
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return go.AddComponent<MeshFilter>();
        }

        Transform Mark(string name, char mark, Material skin)
        {
            MeshFilter drawing = Words(name, skin);
            drawing.sharedMesh = SketchFont.Mark(mark, Paper);
            return drawing.transform;
        }

        void CreateHelp()
        {
            help = new GameObject("Help").transform;
            help.SetParent(view.transform, false);
            var shade = new MeshKit { Glow = 1f };
            shade.Quad(new Vector3(-9f, -5f, 0.01f), new Vector3(9f, -5f, 0.01f), new Vector3(9f, 5f, 0.01f), new Vector3(-9f, 5f, 0.01f), Vector3.back, Look.Hex(0x1B2A3A, 0.62f));
            Material dark = new Look().Glass(true);
            dark.renderQueue = 3400;
            shade.Spawn("Shade", help, dark);
            Material skin = SketchFont.Skin();
            skin.renderQueue = 3410;
            for (int i = 0; i < HelpLines.Length; i++)
            {
                MeshFilter line = Words("Line", skin, help);
                line.sharedMesh = SketchFont.Line(HelpLines[i], i == 0 ? 0.19f : 0.115f, i == 0 ? Gold : Paper);
                line.transform.localPosition = new Vector3(0f, i == 0 ? 0.42f : 0.36f - i * 0.2f, 0f);
            }
            help.gameObject.SetActive(false);
        }

        void LayOutText(float aspect)
        {
            if (title == null) return;
            const float distance = 3f;
            float top = distance * Mathf.Tan(17f * Mathf.Deg2Rad);
            float side = top * aspect;
            float size = Mathf.Min(1f, aspect / 1.35f);
            // The name and its padlock are centred together.
            float width = title.sharedMesh.bounds.size.x, lockRoom = padlock.gameObject.activeSelf ? 0.13f : 0f;
            Put(title.transform, new Vector3(lockRoom * size / 2f, -top + 0.195f * size, distance), size);
            Put(padlock, new Vector3((-width / 2f - lockRoom / 2f + 0.055f) * size, -top + 0.24f * size, distance), 0.1f * size);
            Put(count.transform, new Vector3(0f, -top + 0.065f * size, distance), size);
            Put(message.transform, new Vector3(0f, top - 0.16f * size, distance), size);
            float reach = Mathf.Min(side - 0.16f * size, 0.98f);
            Put(left, new Vector3(-reach - leftPush * 0.05f, 0.03f, distance), 0.17f * size * (1f + 0.15f * leftPush));
            Put(right, new Vector3(reach + rightPush * 0.05f, 0.03f, distance), 0.17f * size * (1f + 0.15f * rightPush));
            Put(question, new Vector3(side - 0.13f * size, top - 0.13f * size, distance), 0.17f * size);
            Put(help, new Vector3(0f, 0f, distance), Mathf.Min(1f, side / 1.25f));
        }

        static void Put(Transform t, Vector3 position, float size)
        {
            t.localPosition = position;
            t.localScale = Vector3.one * size;
        }

        static void SetText(MeshFilter text, string words, float size, Color color)
        {
            if (text.sharedMesh != null) Destroy(text.sharedMesh);
            text.sharedMesh = SketchFont.Line(words, size, color);
        }

        void ShowLabel()
        {
            Puck puck = pucks[current];
            WorldSetup setup = setups[puck.World];
            SetText(title, setup.title, 0.17f, Paper);
            SetText(count, "Puck " + (puck.Number + 1) + " of " + setup.pucks.Length + (puck.Locked ? " - Locked" : ""), 0.075f, Paper);
            // A world is locked until its first puck opens.
            padlock.gameObject.SetActive(pucks.Find(p => p.World == puck.World).Locked);
            left.gameObject.SetActive(puck.World > 0);
            right.gameObject.SetActive(puck.World < setups.Length - 1);
        }

        void Say(string words, float seconds = 1.8f)
        {
            SetText(message, words, seconds > 2f ? 0.085f : 0.15f, seconds > 2f ? Paper : Gold);
            messageLeft = seconds;
        }

        void ShowHelp(bool open)
        {
            helpOpen = open;
            help.gameObject.SetActive(open);
        }

        /// <summary>Clicks and taps on the arrows and the question button. Returns true if one was used.</summary>
        bool Click()
        {
            Vector2 pixel;
            if (!DuckInput.Click(out pixel)) return false;
            if (helpOpen)
            {
                ShowHelp(false);
                return true;
            }
            float top = 3f * Mathf.Tan(17f * Mathf.Deg2Rad);
            Vector2 at = new Vector2((pixel.x / Screen.width * 2f - 1f) * top * view.aspect, (pixel.y / Screen.height * 2f - 1f) * top);
            if (Hit(question, at)) ShowHelp(true);
            else if (Hit(left, at)) Turn(-1);
            else if (Hit(right, at)) Turn(1);
            else return Tap(at / top);
            return true;
        }

        /// <summary>Tapping a puck flies there. Tapping the one under the duck plays it.</summary>
        bool Tap(Vector2 at)
        {
            if (duck.Flying) return false;
            int best = -1;
            float near = 0.26f;
            for (int i = 0; i < pucks.Count; i++)
            {
                if (pucks[i].World != pucks[current].World) continue;
                // The duck stands above its own puck, so a tap on either counts.
                Vector3 seen = view.WorldToViewportPoint(pucks[i].Seat + Vector3.up * (i == current ? 0.6f : 0f));
                float d = (new Vector2((seen.x * 2f - 1f) * view.aspect, seen.y * 2f - 1f) - at).magnitude;
                if (d >= near) continue;
                near = d;
                best = i;
            }
            if (best < 0) return false;
            if (best == current)
            {
                Play();
                return true;
            }
            Vector3 way = pucks[best].Ground - pucks[current].Ground;
            duck.Face(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            GoTo(best);
            return true;
        }

        static bool Hit(Transform button, Vector2 at)
        {
            Vector3 middle = button.localPosition;
            return button.gameObject.activeSelf && (at - new Vector2(middle.x, middle.y)).magnitude < button.localScale.x * 0.65f;
        }

        void Turn(int direction)
        {
            if (duck.Flying) return;
            int next = NextDoor(direction);
            if (next < 0) return;
            duck.Face(direction * 90f);
            GoTo(next);
        }

        void Update()
        {
            // A long hitch should not teleport the duck.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            Shader.SetGlobalFloat("_DDMTime", time);
            AutoPlay.Tick(this, view);

            leftPush = Mathf.MoveTowards(leftPush, 0f, dt * 3f);
            rightPush = Mathf.MoveTowards(rightPush, 0f, dt * 3f);
            if (loading == null)
            {
                bool used = Click();
                if (DuckInput.Help()) ShowHelp(!helpOpen);
                else if (helpOpen && DuckInput.Choose()) ShowHelp(false);
                else if (!helpOpen && !used) Steer(dt);
            }
            else
            {
                loadIn -= dt;
                if (loadIn <= 0f)
                {
                    string scene = loading;
                    loading = null;
                    if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
                    else Say("Coming soon!");
                }
            }

            foreach (Puck puck in pucks) puck.Tick(time, dt);
            foreach (World world in worlds) world.Tick(time, dt);
            duck.Tick(time, dt, view.transform.eulerAngles.y);

            pageLeft = Mathf.MoveTowards(pageLeft, 0f, dt * 1.4f);
            Look.Fade(page, pageLeft * pageLeft);

            messageLeft -= dt;
            message.gameObject.SetActive(messageLeft > 0f);
            MoveCamera(dt);
        }

        void Steer(float dt)
        {
            Vector2 direction = DuckInput.Direction();
            if (direction.magnitude < 0.4f)
            {
                heldFor = 0f;
                moved = false;
                lastDirection = Vector2.zero;
            }
            else
            {
                float heading = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
                duck.Face(heading);

                if (Vector2.Angle(direction, lastDirection) > 30f || lastDirection == Vector2.zero)
                {
                    lastDirection = direction;
                    heldFor = 0f;
                    moved = false;
                }
                // The short wait lets two arrow keys land together as a diagonal.
                heldFor += dt;
                if (!moved && !duck.Flying && heldFor > 0.07f)
                {
                    moved = true;
                    int next = FindPuck(direction);
                    if (next >= 0) GoTo(next);
                }
            }

            if (DuckInput.Choose() && !duck.Flying)
            {
                Play();
                return;
            }

            if (DuckInput.FinishForTesting() && !duck.Flying && !pucks[current].Locked)
            {
                // Stands in for winning the level until the levels exist.
                LevelProgress.Finish(pucks[current].World + 1, pucks[current].Number + 1);
                bool opensOne = current + 1 < pucks.Count && pucks[current + 1].Locked;
                UpdateLocks();
                ShowLabel();
                Say(opensOne ? "Puck unlocked!" : "Finished!");
            }
        }

        /// <summary>Starts the level the duck is standing on, if it is open.</summary>
        void Play()
        {
            Puck puck = pucks[current];
            if (puck.Locked)
            {
                puck.Rattle();
                Say("Locked!");
                return;
            }
            duck.Hop();
            loading = setups[puck.World].sceneName + "_" + (puck.Number + 1);
            loadIn = 1.1f;
        }

        void GoTo(int next)
        {
            if (pucks[next].World < pucks[current].World) leftPush = 1f;
            if (pucks[next].World > pucks[current].World) rightPush = 1f;
            current = next;
            LevelProgress.LastPuck = next;
            duck.FlyTo(pucks[next]);
            ShowLabel();
            messageLeft = 0f;
        }

        /// <summary>The best puck in the pressed direction, or -1. Tries this world first, then the one next door.</summary>
        int FindPuck(Vector2 direction)
        {
            Puck here = pucks[current];
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < pucks.Count; i++)
            {
                if (i == current || pucks[i].World != here.World) continue;
                Vector3 offset = pucks[i].Ground - here.Ground;
                float angle = Vector2.Angle(direction, new Vector2(offset.x, offset.z));
                float score = angle + offset.magnitude * 2f;
                if (angle > 58f || score >= bestScore) continue;
                best = i;
                bestScore = score;
            }
            if (best >= 0) return best;

            return Mathf.Abs(direction.x) < 0.5f ? -1 : NextDoor(direction.x > 0f ? 1 : -1);
        }

        // ---------------------------------------------------------------- For demo mode

        internal int Current { get { return current; } }
        internal bool Flying { get { return duck.Flying; } }

        /// <summary>Which way to press first to get to a puck in the fewest hops. False if no presses lead there.</summary>
        internal bool WayTo(int goal, out Vector2 press)
        {
            press = Vector2.zero;
            int start = current;
            var first = new Dictionary<int, Vector2>();
            var toTry = new Queue<int>();
            toTry.Enqueue(start);
            while (toTry.Count > 0 && !first.ContainsKey(goal))
            {
                // FindPuck answers for the puck the duck is on, so pretend for a moment.
                int from = toTry.Dequeue();
                current = from;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var way = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                    int next = FindPuck(way);
                    if (next < 0 || next == start || first.ContainsKey(next)) continue;
                    first[next] = from == start ? way : first[from];
                    toTry.Enqueue(next);
                }
            }
            current = start;
            return first.TryGetValue(goal, out press);
        }

        /// <summary>Going right lands on the first puck of the next world, going left on the last of the one before. -1 at the ends.</summary>
        int NextDoor(int direction)
        {
            int neighbour = pucks[current].World + direction, best = -1;
            for (int i = 0; i < pucks.Count; i++)
            {
                if (pucks[i].World != neighbour) continue;
                best = i;
                if (direction > 0) break;
            }
            return best;
        }
    }
}
