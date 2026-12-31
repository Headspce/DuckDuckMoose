using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DuckDuckMoose
{
    /// <summary>
    /// The beginning of the game, before the level select screen. Put this on an empty object and press Play.
    /// The player is the child: hide while Gramps counts, get found, go up to bed and pick a book to read.
    /// </summary>
    public class HouseLevel : MonoBehaviour
    {
        [Tooltip("Start with the house already open and Gramps about to count.")]
        public bool skipOpening;
        [Tooltip("Seconds for each number that Gramps counts.")]
        public float secondsPerCount = 1.7f;
        [Tooltip("The scene that opens after the book.")]
        public string nextScene = "LevelSelect";

        StoryHouse house;
        HousePerson child, gramps;
        HomemadeBook book;
        StoryText text;
        Transform marker, laugh;
        Material laughMaterial;

        // The story runs as steps that can wait for each other. The child can be steered while "free" is on.
        readonly Stack<IEnumerator> scene = new Stack<IEnumerator>();
        PlayerControls controls;
        bool free, giggled, atShelf;
        HidingSpot near, hidden;
        float time, slip, laughLeft, curtain, front;
        bool leaving;

        Camera view;
        Material sky, curtainMaterial;
        Vector3 aim, away, wantAim, wantAway;
        float pan = 3f;

        static readonly string[] Numbers = { "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "TEN" };
        static readonly Vector3 GrampsStart = new Vector3(-6.3f, 0f, -0.35f);
        static readonly Vector3 WholeHouse = new Vector3(2.9f, 4.75f, 0f), WholeAway = new Vector3(0f, 3f, -31f);

        void Awake()
        {
            Look.Tune();
            house = new StoryHouse(transform);
            gramps = HousePerson.Gramps(house, transform);
            gramps.Place(GrampsStart, 90f);
            child = HousePerson.Child(house, transform);
            child.Place(GrampsStart + new Vector3(1.3f, 0f, -0.1f), 270f);

            var arrow = new MeshKit { Glow = 1f };
            string[] shape = { "yyyyyyy", ".yyyyy.", "..yyy..", "...y..." };
            arrow.Voxels(new Vector3Int(0, 0, 0), new Vector3Int(6, 3, 0), 0.06f, new Vector3(3f, 0f, 0f), (x, y, z) => shape[3 - y][x] == 'y' ? Look.Hex(0xFFD84D) : Color.clear);
            marker = arrow.Spawn("Marker", transform, house.Warm.Solid(true), house.Warm.Ink());
            laughMaterial = house.Warm.Glass(true);
            laugh = PixelLine("HEE HEE", Look.Hex(0xFFF1B8)).Spawn("Giggle", transform, laughMaterial);
            laugh.gameObject.SetActive(false);

            CreateCamera();
            text = new StoryText(view.transform);
            book = new HomemadeBook(transform, view.transform);

            if (skipOpening) front = 1f;
            else scene.Push(TheOpening());
            if (skipOpening) scene.Push(HideAndSeek());
            Show(WholeHouse, WholeAway + (skipOpening ? Vector3.zero : new Vector3(0f, 0f, -5f)), 100f);
            house.OpenFront(front);
            MoveCamera(10f);
        }

        static MeshKit PixelLine(string words, Color color)
        {
            var kit = new MeshKit { Glow = 1f };
            const float letter = 0.045f;
            float x = -PixelFont.Width(words) * letter / 2f;
            foreach (char c in words)
            {
                int width = PixelFont.Rows(c)[0].Length;
                kit.Place(new Vector3(x + width / 2f * letter, 0f, 0f));
                PixelFont.Letter(kit, c, letter, 0f, color, color);
                x += (width + 1) * letter;
            }
            return kit;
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
            view.fieldOfView = 30f;
            view.nearClipPlane = 0.5f;
            view.farClipPlane = 140f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Look.Hex(0x7A6A92);

            sky = new Material(Resources.Load<Shader>("DDM_Sky"));
            sky.SetVector("_Top", Look.Hex(0x1B2348));
            sky.SetVector("_Bottom", Look.Hex(0x8C6E90));
            sky.SetFloat("_Stars", 0.9f);
            Page(Color.white).Spawn("Sky", view.transform, sky).localPosition = new Vector3(0f, 0f, 125f);

            curtainMaterial = new Look().Glass(true, 0f, 0f, 0f);
            curtainMaterial.renderQueue = 3500;
            Transform sheet = Page(Look.Hex(0xFBF6E8)).Spawn("Page", view.transform, curtainMaterial);
            sheet.localPosition = new Vector3(0f, 0f, 0.8f);
            sheet.localScale = new Vector3(6f, 3f, 1f);
        }

        static MeshKit Page(Color color)
        {
            var kit = new MeshKit { Glow = 1f };
            kit.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), Vector3.back, color);
            return kit;
        }

        // ---------------------------------------------------------------- Story

        IEnumerator Wait(float seconds)
        {
            for (; seconds > 0f; seconds -= Time.deltaTime) yield return null;
        }

        /// <summary>Someone speaks and the story waits. The main button moves on early.</summary>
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

        IEnumerator Arrive(HousePerson who, float limit = 40f)
        {
            for (; limit > 0f && who.Travelling; limit -= Time.deltaTime) yield return null;
        }

        IEnumerator TheOpening()
        {
            curtain = 1f;
            for (; curtain > 0f; curtain -= Time.deltaTime * 0.9f) yield return null;
            curtain = 0f;
            yield return Wait(1.5f);
            Show(WholeHouse, WholeAway, 0.8f);
            for (; front < 1f; front += Time.deltaTime / 3f) yield return null;
            front = 1f;
            yield return Wait(1.1f);
            yield return HideAndSeek();
        }

        IEnumerator HideAndSeek()
        {
            front = 1f;
            Show(new Vector3(-4.7f, 0.95f, 0f), new Vector3(0f, 1.6f, -10.5f), 1.6f);
            yield return Wait(1.3f);
            yield return Say(Speaker.Child, "ONE MORE GAME! YOU COUNT, I HIDE!");
            gramps.Face(child.Position);
            yield return Say(Speaker.Gramps, "ONE MORE. THEN IT'S BEDTIME.");
            yield return Say(Speaker.Child, "NO PEEKING!");
            gramps.Figure.Face(0f);
            gramps.ForcedRow = HousePerson.CountRow;
            yield return Say(Speaker.Gramps, "I WOULD NEVER.");

            // The child is the player's now.
            free = true;
            text.Banner("HIDE!", 1.6f);
            yield return Wait(1.2f);
            for (int i = 0; i < Numbers.Length; i++)
            {
                text.Banner(Numbers[i] + "...", secondsPerCount + 0.2f);
                // Once the child is tucked away there is no reason to make the player wait.
                for (float t = 0f; t < secondsPerCount; t += Time.deltaTime * (hidden != null ? 3f : 1f)) yield return null;
            }
            // He can count as slowly as it takes.
            string[] slower = { "TEN AND A HALF...", "TEN AND THREE QUARTERS...", "LOST COUNT. TEN AGAIN...", "MY EYES ARE STILL CLOSED..." };
            for (int i = 0; hidden == null; i++)
            {
                text.Banner(slower[i % slower.Length], 3.2f);
                for (float t = 0f; t < 3f && hidden == null; t += Time.deltaTime) yield return null;
            }
            free = false;
            gramps.ForcedRow = null;
            gramps.Figure.Face(180f);
            Show(WholeHouse, WholeAway, 1.8f);
            yield return Say(Speaker.Gramps, "READY OR NOT, HERE I COME!");

            foreach (int decoy in hidden.Decoys)
            {
                if (giggled) break;
                yield return LookIn(house.Spots[decoy], false);
            }
            if (giggled)
            {
                gramps.Stop();
                gramps.Face(hidden.Hide);
                gramps.ForcedRow = null;
                yield return Say(Speaker.Gramps, "NOW WHERE DID THAT GIGGLE COME FROM?");
            }
            yield return LookIn(hidden, true);
            yield return UpToBed();
        }

        /// <summary>Gramps walks to a hiding spot and has a look. The child can still giggle.</summary>
        IEnumerator LookIn(HidingSpot spot, bool found)
        {
            gramps.Hurry = 1.55f;
            gramps.Travel(spot.Stand);
            while (gramps.Travelling)
            {
                if (giggled && !found) yield break;
                yield return null;
            }
            gramps.Face(spot.Hide);
            gramps.ForcedRow = HousePerson.PeerRow;
            if (!found)
            {
                yield return Wait(0.5f);
                yield return Say(Speaker.Gramps, spot.Wrong);
                gramps.ForcedRow = null;
                yield break;
            }
            Vector3 between = (spot.Stand + spot.Hide) * 0.5f;
            Show(between + Vector3.up * 0.85f, new Vector3(0f, 1.6f, -10f), 2f);
            yield return Wait(1.5f);
            yield return Say(Speaker.Gramps, "FOUND YOU.");
        }

        IEnumerator UpToBed()
        {
            // Out they come.
            Vector3 from = child.Position, to = hidden.Stand + new Vector3(hidden.Stand.x > 4.8f || hidden.Stand.x < -5.5f ? (hidden.Stand.x > 0f ? -0.9f : 0.9f) : 0.9f, 0f, -0.3f);
            child.ForcedRow = null;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 2.2f)
            {
                child.Position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
                yield return null;
            }
            child.Tuck = 1f;
            child.Place(to, 270f);
            child.Puppet = false;
            hidden = null;
            gramps.Hurry = 1f;
            gramps.ForcedRow = null;
            child.Face(gramps.Position);
            gramps.Face(child.Position);
            yield return Say(Speaker.Child, "HOW DO YOU ALWAYS FIND ME?");
            yield return Say(Speaker.Gramps, "I NEVER STOP LOOKING. UP TO BED, NOW. YOU PICK THE BOOK.");

            // The player leads the way and Gramps keeps up as well as he can.
            free = true;
            text.Banner("UP TO THE ATTIC", 2.4f);
            float again = 0f, grumble = 0f;
            bool winded = false;
            Vector3 heading = gramps.Position;
            while (!atShelf)
            {
                again -= Time.deltaTime;
                if (Vector3.Distance(gramps.Position, child.Position) < 1.7f && gramps.Level == child.Level) gramps.Stop();
                else if (!gramps.Travelling || (again <= 0f && Vector3.Distance(heading, Landing(child.Position)) > 1f))
                {
                    again = 0.4f;
                    heading = Landing(child.Position);
                    gramps.Travel(heading);
                }
                gramps.Hurry = Vector3.Distance(gramps.Position, child.Position) > 5f ? 1.35f : 1f;
                if (!winded && gramps.Position.y > StoryHouse.Storey * 0.6f && child.Position.y > gramps.Position.y + 0.8f)
                {
                    winded = true;
                    grumble = 3.4f;
                    text.Talk(Speaker.Gramps, "GO ON AHEAD. MY KNEES ARE COMING, TOO.");
                }
                if (grumble > 0f)
                {
                    grumble -= Time.deltaTime;
                    if (grumble <= 0f) text.Hush();
                }
                yield return null;
            }
            text.Hush();
            free = false;
            gramps.Hurry = 1.35f;
            yield return PickTheBook();
        }

        /// <summary>Where to follow someone to. For someone on the stairs that is the floor they are nearest.</summary>
        static Vector3 Landing(Vector3 p)
        {
            if (p.z < StoryHouse.StairFront || p.x < StoryHouse.StairLow || p.x > StoryHouse.StairHigh) return p;
            bool upper = p.x > (StoryHouse.StairLow + StoryHouse.StairHigh) * 0.5f;
            return new Vector3(upper ? StoryHouse.StairHigh + 0.55f : StoryHouse.StairLow - 0.42f, StoryHouse.LevelOf(p.y) * StoryHouse.Storey, StoryHouse.Aisle);
        }

        IEnumerator PickTheBook()
        {
            child.Travel(StoryHouse.Shelf);
            Show(new Vector3(3.5f, StoryHouse.Storey * 2f + 0.95f, 0f), new Vector3(0f, 1.3f, -10f), 1.8f);
            gramps.Travel(StoryHouse.Shelf + new Vector3(-1.3f, 0f, -0.9f));
            yield return Arrive(child);
            child.Figure.Face(0f);
            child.ForcedRow = HousePerson.ReachRow;
            yield return Wait(0.7f);
            house.TakeBook();
            yield return Arrive(gramps, 14f);
            child.ForcedRow = null;
            child.Figure.Face(180f);
            gramps.Face(child.Position);
            yield return Wait(0.2f);
            for (; book.Raised < 1f; book.Raised += Time.deltaTime * 1.3f) yield return null;
            book.Raised = 1f;
            yield return Wait(0.6f);
            yield return Say(Speaker.Child, "THIS ONE'S HELD TOGETHER WITH TAPE.");
            yield return Say(Speaker.Gramps, "SO IT IS. SOMEBODY MADE THAT ONE BY HAND.");
            yield return Say(Speaker.Child, "CAN WE READ IT?");
            for (; book.Raised > 0f; book.Raised -= Time.deltaTime * 1.7f) yield return null;
            book.Raised = 0f;

            yield return IntoBed();
        }

        IEnumerator IntoBed()
        {
            Show(new Vector3(4.2f, StoryHouse.Storey * 2f + 0.75f, 0f), new Vector3(0f, 1.2f, -8.6f), 1.6f);
            child.Travel(new Vector3(StoryHouse.ChildSeat.x, StoryHouse.Storey * 2f, 0.4f));
            gramps.Travel(new Vector3(StoryHouse.GrampsSeat.x, StoryHouse.Storey * 2f, 0.15f));
            yield return Arrive(child, 6f);
            yield return Arrive(gramps, 6f);
            child.Puppet = gramps.Puppet = true;
            Vector3 a = child.Position, b = gramps.Position;
            child.Figure.Face(180f);
            gramps.Figure.Face(180f);
            child.ForcedRow = gramps.ForcedRow = HousePerson.SitRow;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 2.4f)
            {
                child.Position = Vector3.Lerp(a, StoryHouse.ChildSeat, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f;
                gramps.Position = Vector3.Lerp(b, StoryHouse.GrampsSeat, t);
                yield return null;
            }
            child.Position = StoryHouse.ChildSeat;
            gramps.Position = StoryHouse.GrampsSeat;
            child.Figure.Face(135f);
            gramps.Figure.Face(225f);
            yield return Wait(0.7f);
            yield return Say(Speaker.Gramps, "COMFY? ALL RIGHT. LET'S SEE WHAT WE'VE GOT.");

            for (; book.Raised < 1f; book.Raised += Time.deltaTime * 1.3f) yield return null;
            book.Raised = 1f;
            yield return Wait(0.3f);
            for (; book.Open < 1f; book.Open += Time.deltaTime / 1.5f) yield return null;
            book.Open = 1f;
            for (; book.Popped < 1f; book.Popped += Time.deltaTime / 0.9f) yield return null;
            book.Popped = 1f;
            yield return Wait(0.5f);
            yield return Say(Speaker.Gramps, "\"ONCE, THERE WAS A LITTLE DUCK WHO WAS SUPPOSED TO BE FLYING SOUTH...\"");
            yield return Leave(true);
        }

        /// <summary>Falls into the page, or just turns it when the player skips ahead.</summary>
        IEnumerator Leave(bool dive)
        {
            leaving = true;
            free = false;
            text.Hush();
            for (float t = 0f; t < 1f; t += Time.deltaTime / (dive ? 1.7f : 0.6f))
            {
                if (dive) book.Dive = t;
                curtain = dive ? Mathf.Clamp01((t - 0.45f) / 0.5f) : t;
                yield return null;
            }
            curtain = 1f;
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            while (true) yield return null;
        }

        // ---------------------------------------------------------------- Play

        void Update()
        {
            // A long hitch should not throw anyone through a wall.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            Shader.SetGlobalFloat("_DDMTime", time);
            AutoPlay.Tick(this, view);
            controls = PlayerControls.Read();
            child.Controls = gramps.Controls = new PlayerControls();

            if (controls.Leave && !leaving)
            {
                scene.Clear();
                scene.Push(Leave(false));
            }
            RunScene();
            near = null;
            if (free) Play(dt);
            else if (hidden != null) Hiding(dt);
            else text.Hint(front < 1f ? "ESCAPE: SKIP" : "");

            gramps.Tick(time, dt, 0f);
            child.Tick(time, dt, 0f);
            house.OpenFront(front);
            house.Tick(time);

            laughLeft -= dt;
            laugh.gameObject.SetActive(laughLeft > 0f);
            if (laughLeft > 0f)
            {
                laugh.localPosition = child.Position + new Vector3(0.25f, 1.55f + (1.2f - laughLeft) * 0.4f, -0.4f);
                laugh.localRotation = Quaternion.Euler(0f, 0f, 8f + Mathf.Sin(time * 14f) * 5f);
                Look.Fade(laughMaterial, Mathf.Clamp01(laughLeft * 2.5f));
            }
            bool point = near != null && hidden == null;
            marker.gameObject.SetActive(point || (free && hidden != null));
            Vector3 over = point ? near.Hide + Vector3.up * (near.Name == "THE COATS" || near.Name == "THE WARDROBE" ? 2.6f : 1.75f) : child.Position + Vector3.up * 1.6f;
            marker.localPosition = over + new Vector3(0f, Mathf.Sin(time * 4f) * 0.08f, -0.5f);

            MoveCamera(dt);
            book.Tick(time, dt, view.transform);
            text.Tick(time, dt, view.fieldOfView, Mathf.Max(view.aspect, 0.3f));
        }

        void RunScene()
        {
            if (scene.Count == 0) return;
            IEnumerator top = scene.Peek();
            if (top.MoveNext())
            {
                var inner = top.Current as IEnumerator;
                if (inner != null) scene.Push(inner);
            }
            else if (scene.Count > 0 && scene.Peek() == top) scene.Pop();
        }

        bool Seeking { get { return gramps.ForcedRow == HousePerson.CountRow; } }

        /// <summary>The child is being steered, either to hide or to go upstairs.</summary>
        void Play(float dt)
        {
            Vector3 p = child.Position;
            if (hidden != null)
            {
                Hiding(dt);
                // There is still time for a better idea.
                if (controls.Act && slip >= 1f)
                {
                    child.Tuck = 1f;
                    child.Place(hidden.Stand, 180f);
                    child.ForcedRow = null;
                    child.Puppet = false;
                    hidden = null;
                }
                else text.Hint("SPACE: COME OUT AGAIN");
                Show(WholeHouse, WholeAway, 1.8f);
                return;
            }

            child.Controls.Direction = controls.Direction;
            // Closer when walking on one floor, with a bit of the floors above and below.
            Show(new Vector3(Mathf.Clamp(p.x * 0.85f, -5.2f, 10.5f), p.y + 1.05f, 0f), new Vector3(0f, 2.1f, -15f), 3f);

            if (Seeking)
            {
                float best = 1.15f;
                foreach (HidingSpot spot in house.Spots)
                {
                    float far = Vector3.Distance(p, spot.Stand);
                    if (far >= best || child.Level != StoryHouse.LevelOf(spot.Stand.y)) continue;
                    best = far;
                    near = spot;
                }
                text.Hint(near == null ? "ARROWS: RUN AND FIND A PLACE TO HIDE" : "SPACE: HIDE IN " + near.Name);
                if (near != null && near.Name == "THE CAR") text.Hint("SPACE: HIDE BEHIND THE CAR");
                if (near != null && near.Name == "THE TABLE") text.Hint("SPACE: HIDE UNDER THE TABLE");
                if (near == null || !controls.Act) return;
                hidden = near;
                near = null;
                slip = 0f;
                child.Stop();
                child.Puppet = true;
                child.ForcedRow = HousePerson.CrouchRow;
                child.Figure.Face(180f);
                return;
            }

            bool close = child.Level == 2 && Vector3.Distance(p, StoryHouse.Shelf) < 1.6f;
            text.Hint(close ? "SPACE: PICK A BOOK" : child.Level == 2 ? "GO TO THE BOOKSHELF" : "ARROWS: UP THE STAIRS TO THE ATTIC");
            if (close && controls.Act) atShelf = true;
        }

        void Hiding(float dt)
        {
            slip = Mathf.MoveTowards(slip, 1f, dt * 3f);
            child.Tuck = hidden.Name == "THE TABLE" ? Mathf.Lerp(1f, 0.8f, slip) : 1f;
            if (child.Puppet && child.ForcedRow == HousePerson.CrouchRow)
                child.Position = Vector3.Lerp(hidden.Stand, hidden.Hide, slip) + Vector3.up * Mathf.Sin(slip * Mathf.PI) * 0.45f;
            if (free) return;
            // Quiet is hard. Giggling brings him straight over.
            text.Hint(giggled ? "" : "SPACE: GIGGLE");
            if (giggled || !controls.Act || text.Talking) return;
            giggled = true;
            laughLeft = 1.2f;
        }

        // ---------------------------------------------------------------- Camera

        void Show(Vector3 at, Vector3 from, float speed)
        {
            wantAim = at;
            wantAway = from;
            pan = speed;
        }

        void MoveCamera(float dt)
        {
            float follow = 1f - Mathf.Exp(-pan * dt);
            aim = Vector3.Lerp(aim, wantAim, follow);
            away = Vector3.Lerp(away, wantAway, follow);
            float aspect = Mathf.Max(view.aspect, 0.3f);
            Vector3 offset = away * Mathf.Max(1f, 1.6f / aspect);
            view.transform.position = aim + offset;
            view.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
            float height = 2f * 125f * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
            view.transform.Find("Sky").localScale = new Vector3(height * aspect, height, 1f);
            Look.Fade(curtainMaterial, curtain * curtain * (3f - 2f * curtain));
        }
    }
}
