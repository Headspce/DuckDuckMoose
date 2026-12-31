using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Hand-sketched block letters with scribbled sides. The letters are a picture, SketchLetters.bytes,
    /// and SketchLayout.txt says where each one sits in it. Four marks stand for other drawings:
    /// &lt; and &gt; are the arrows, @ is the round question button and # is the padlock.
    /// </summary>
    public static class SketchFont
    {
        struct Letter
        {
            public Rect Cut;
            public Vector2 Size;
            public float Left, Down, Advance;
        }

        const float Space = 0.36f, Gap = 0.045f;

        static readonly Dictionary<char, Letter> letters = new Dictionary<char, Letter>();
        static Texture2D sheet;

        static void Load()
        {
            if (letters.Count > 0) return;
            string[] lines = Resources.Load<TextAsset>("SketchLayout").text.Split('\n');
            float[] sheetSize = Numbers(lines[0].Split(' '), 0);
            float wide = sheetSize[0], high = sheetSize[1], em = sheetSize[2];
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length < 3) continue;
                float[] n = Numbers(lines[i].Split(' '), 1);
                letters[lines[i][0]] = new Letter
                {
                    Cut = new Rect(n[0] / wide, n[1] / high, n[2] / wide, n[3] / high),
                    Size = new Vector2(n[2] / em, n[3] / em),
                    Left = n[4],
                    Advance = n[5],
                    Down = n[6]
                };
            }
        }

        static float[] Numbers(string[] words, int from)
        {
            var numbers = new float[words.Length - from];
            for (int i = from; i < words.Length; i++) numbers[i - from] = float.Parse(words[i], CultureInfo.InvariantCulture);
            return numbers;
        }

        public static Material Skin()
        {
            if (sheet == null) sheet = Look.Picture("SketchLetters", TextureWrapMode.Clamp);
            var skin = new Material(Resources.Load<Shader>("DDM_Sketch"));
            skin.SetTexture("_Letters", sheet);
            skin.SetVector("_Look", new Vector4(1f, 0f, 0.86f, 1f));
            skin.renderQueue = 3300;
            return skin;
        }

        /// <summary>How wide some words are when the letters are 1 unit tall.</summary>
        public static float Width(string words)
        {
            Load();
            float width = 0f;
            foreach (char c in words) width += Step(c);
            return width;
        }

        static float Step(char c)
        {
            Letter letter;
            return letters.TryGetValue(c, out letter) ? letter.Advance + Gap : Space;
        }

        /// <summary>One line of words, centred, standing on height 0.</summary>
        public static Mesh Line(string words, float size, Color paper)
        {
            var kit = new PictureKit();
            float pen = Width(words) / 2f;
            // From right to left, so each letter lies over the scribbled side of the next.
            for (int i = words.Length - 1; i >= 0; i--)
            {
                pen -= Step(words[i]);
                Letter letter;
                if (!letters.TryGetValue(words[i], out letter)) continue;
                kit.Flat(new Rect((pen + letter.Left) * size, -letter.Down * size, letter.Size.x * size, letter.Size.y * size), letter.Cut, paper);
            }
            return kit.Build(words);
        }

        /// <summary>One drawing on its own, centred on the origin and 1 unit wide.</summary>
        public static Mesh Mark(char mark, Color paper)
        {
            Load();
            Letter letter = letters[mark];
            float tall = letter.Size.y / letter.Size.x;
            var kit = new PictureKit();
            kit.Flat(new Rect(-0.5f, -tall / 2f, 1f, tall), letter.Cut, paper);
            return kit.Build("Mark");
        }
    }
}
