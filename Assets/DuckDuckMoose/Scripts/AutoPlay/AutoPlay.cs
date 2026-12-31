using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DuckDuckMoose
{
    /// <summary>
    /// Demo mode: the game plays itself through the same controls a player has. It walks, hops, glides, swaps,
    /// collects everything, turns the camera where that is allowed, finishes each level and goes on to the next.
    /// Turn it on or off with P, by clicking the sign at the bottom left, with "Duck Duck Moose > Auto Play" in
    /// Unity's menu bar, or by starting a build with -autoplay. It keeps its own progress, so real saves stay as they are.
    /// </summary>
    public static class AutoPlay
    {
        /// <summary>Set this to true to have every run start in demo mode, whatever the switch says.</summary>
        public static readonly bool AlwaysStartOn = false;
        /// <summary>Set this to false before releasing the game, to leave demo mode out.</summary>
        public static readonly bool Available = true;

        const string Setting = "DDM.AutoPlay";
        const float LongestScene = 1200f;
        const int Tries = 3;

        /// <summary>What the player would be pressing right now.</summary>
        internal static PlayerControls Pressed;
        internal static bool Choose;
        /// <summary>What it is busy with, for the sign and the log.</summary>
        internal static string Doing = "";
        /// <summary>The level select screen shows every world once, and the open cove comes after all twelve levels.</summary>
        internal static bool Toured, OpenDone;

        static bool known, on;
        static MonoBehaviour level;
        static IEnumerator<int> hands;
        static float inScene, sinceStart;
        static readonly Dictionary<string, int> stuck = new Dictionary<string, int>();
        static readonly HashSet<int> finished = new HashSet<int>();
        static AutoPlaySign sign;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin()
        {
            known = on = Toured = OpenDone = false;
            level = null;
            hands = null;
            sign = null;
            sinceStart = 0f;
            stuck.Clear();
            finished.Clear();
            LastPuck = 0;
        }

        public static bool On
        {
            get
            {
                if (!known)
                {
                    known = true;
                    on = Available && (AlwaysStartOn || PlayerPrefs.GetInt(Setting, 0) == 1 || Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplay") >= 0);
                }
                return on;
            }
            set
            {
                if (value == On || !Available) return;
                on = value;
                PlayerPrefs.SetInt(Setting, value ? 1 : 0);
                PlayerPrefs.Save();
                Debug.Log("[AutoPlay] " + (value ? "on" : "off"));
                if (level == null) return;
                // The routes begin where a level begins, so a level that is under way starts over.
                // The level select screen starts over both ways, to show the right locks.
                if (value ? hands == null && inScene > 0.5f : level is LevelSelectScreen) Again();
                hands = null;
            }
        }

        /// <summary>Every scene calls this at the top of its Update, before it reads the controls.</summary>
        public static void Tick(MonoBehaviour scene, Camera view)
        {
            if (!Available) return;
            float dt = Mathf.Min(Time.deltaTime, 0.25f);
            if (scene != level)
            {
                level = scene;
                hands = null;
                inScene = 0f;
                sign = new AutoPlaySign(view);
            }
            if (DuckInput.AutoPlay() || sign.Clicked()) On = !On;
            Pressed = new PlayerControls();
            Choose = false;
            inScene += dt;
            sinceStart += dt;
            if (On)
            {
                // It keeps playing while another window is in front, such as whatever takes the screenshots.
                Application.runInBackground = true;
                Play();
            }
            sign.Tick(On, inScene, Doing);
        }

        /// <summary>Puts what demo mode is pressing in place of the keys. Escape still works.</summary>
        public static void Take(ref PlayerControls c)
        {
            if (!On) return;
            bool leave = c.Leave;
            c = Pressed;
            c.Leave |= leave;
        }

        static void Play()
        {
            string trouble = inScene > LongestScene ? "took too long" : null;
            if (trouble == null)
            {
                try
                {
                    if (hands == null)
                    {
                        AutoPlayer player = AutoPlayer.For(level);
                        if (player == null) return;
                        Log("playing " + level.GetType().Name);
                        hands = player.Route().GetEnumerator();
                    }
                    if (hands.MoveNext()) return;
                    trouble = "finished, but nothing came next";
                }
                catch (Exception e)
                {
                    trouble = e is AutoPlayer.Stuck ? e.Message : e.ToString();
                }
            }

            string name = level.GetType().Name;
            int times;
            stuck.TryGetValue(name, out times);
            stuck[name] = ++times;
            Debug.LogWarning("[AutoPlay] " + Clock() + " STUCK in " + name + " (try " + times + " of " + Tries + "): " + trouble);
            hands = null;
            Pressed = new PlayerControls();
            if (times < Tries)
            {
                Again();
                return;
            }
            // Something here has changed too much for the route. Count it as done and carry on with the rest.
            stuck[name] = 0;
            var player2 = AutoPlayer.For(level);
            if (player2 != null) player2.GiveUp();
            Load("LevelSelect");
        }

        static void Again() { Load(SceneManager.GetActiveScene().name); }

        internal static void Load(string scene)
        {
            inScene = 0f;
            hands = null;
            if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            else Debug.LogWarning("[AutoPlay] " + scene + " is not in the build's scene list");
        }

        static string Clock() { return ((int)sinceStart / 60) + ":" + ((int)sinceStart % 60).ToString("00"); }

        internal static void Log(string words) { Debug.Log("[AutoPlay] " + Clock() + " " + words); }

        // ---------------------------------------------------------------- Its own progress, forgotten when the game closes

        static readonly int[] LevelsIn = { 3, 2, 2, 3, 2 };
        internal const int Levels = 12;

        internal static int LastPuck;

        /// <summary>A level's place in the journey, counted from 0.</summary>
        internal static int Place(int world, int number)
        {
            int place = number - 1;
            for (int w = 0; w < world - 1 && w < LevelsIn.Length; w++) place += LevelsIn[w];
            return place;
        }

        internal static bool IsFinished(int place) { return finished.Contains(place); }

        internal static void Finish(int place)
        {
            finished.Add(place);
            Log("finished level " + (place + 1) + " of " + Levels);
        }

        /// <summary>Starting straight into a level counts everything before it as done, so the journey goes on from there.</summary>
        internal static void Arrive(int place)
        {
            for (int i = 0; i < place; i++) finished.Add(i);
            LastPuck = place;
        }

        /// <summary>The first level still to do, or -1.</summary>
        internal static int NextLevel()
        {
            for (int i = 0; i < Levels; i++) if (!finished.Contains(i)) return i;
            return -1;
        }

        internal static void StartOver()
        {
            finished.Clear();
            LastPuck = 0;
            Toured = OpenDone = false;
        }
    }

    /// <summary>The line at the bottom left: whether demo mode is on, for how long, and what it is doing.</summary>
    class AutoPlaySign
    {
        const float Distance = 2.8f, Left = 0.02f, Up = 0.115f, Pixel = 0.0024f;
        /// <summary>The letters are built this big and scaled down, because MeshKit drops very small faces.</summary>
        const float Built = 0.05f;
        readonly Camera view;
        readonly MeshFilter shape;
        string written = "";
        float wide;

        public AutoPlaySign(Camera camera)
        {
            view = camera;
            var go = new GameObject("Auto play sign");
            go.transform.SetParent(camera.transform, false);
            Material skin = new Look().Glass(true);
            skin.renderQueue = 3400;
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            shape = go.AddComponent<MeshFilter>();
        }

        /// <summary>Whether the mouse or a finger has just pressed the sign.</summary>
        public bool Clicked()
        {
            Vector2 at;
            if (!shape.gameObject.activeSelf || !DuckInput.Click(out at)) return false;
            float x = at.x / Screen.height - Left, y = at.y / Screen.height - Up;
            return x > -0.01f && x < wide + 0.01f && Mathf.Abs(y) < Pixel * 13f;
        }

        public void Tick(bool on, float seconds, string doing)
        {
            // Players of a finished build only see it while it is on.
            bool show = on || Application.isEditor || Debug.isDebugBuild;
            shape.gameObject.SetActive(show);
            if (!show) return;
            string words = !on ? "P: AUTO PLAY" : "P: AUTO PLAY ON  " + ((int)seconds / 60) + ":" + ((int)seconds % 60).ToString("00") + "\n" + doing;
            // The level select screen and the levels have different lenses, so it is laid out in screen heights.
            float tall = 2f * Distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            shape.transform.localPosition = new Vector3((Left - view.aspect * 0.5f) * tall, (Up - 0.5f) * tall, Distance);
            shape.transform.localScale = new Vector3(tall * Pixel / Built, tall * Pixel / Built, 1f);
            if (words == written) return;
            written = words;
            if (shape.sharedMesh != null) UnityEngine.Object.Destroy(shape.sharedMesh);
            shape.sharedMesh = Write(words, on);
        }

        Mesh Write(string words, bool on)
        {
            var kit = new MeshKit { Glow = 1f };
            string[] lines = words.Split('\n');
            int most = 0;
            foreach (string line in lines) most = Mathf.Max(most, PixelFont.Width(line));
            wide = most * Pixel;
            float edge = Built * 3f, right = most * Built, high = Built * (lines.Length * 5f + 1.5f);
            kit.Quad(new Vector3(-edge, -high, 0.002f), new Vector3(-edge, high, 0.002f), new Vector3(right + edge, high, 0.002f), new Vector3(right + edge, -high, 0.002f), Vector3.back, Look.Hex(on ? 0xB3121B : 0x1B1F3B, on ? 0.9f : 0.55f));
            for (int i = 0; i < lines.Length; i++)
            {
                float x = 0f, y = ((lines.Length - 1) * 0.5f - i) * 10f * Built;
                foreach (char c in lines[i])
                {
                    int width = PixelFont.Rows(c)[0].Length;
                    kit.Place(new Vector3(x + width * 0.5f * Built, y, 0f));
                    PixelFont.Letter(kit, c, Built, 0f, Color.white, Color.white);
                    x += (width + 1) * Built;
                }
            }
            return kit.Build("Auto play sign");
        }
    }
}
