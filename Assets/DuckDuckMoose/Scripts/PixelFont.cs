using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Chunky 5 by 7 block letters, used for the world titles and on-screen text.</summary>
    public static class PixelFont
    {
        static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            { 'A', "01110 10001 10001 11111 10001 10001 10001" }, { 'B', "11110 10001 10001 11110 10001 10001 11110" },
            { 'C', "01111 11000 10000 10000 10000 11000 01111" }, { 'D', "11110 10011 10001 10001 10001 10011 11110" },
            { 'E', "11111 10000 10000 11110 10000 10000 11111" }, { 'F', "11111 10000 10000 11110 10000 10000 10000" },
            { 'G', "01111 10000 10000 10011 10001 10001 01111" }, { 'H', "10001 10001 10001 11111 10001 10001 10001" },
            { 'I', "111 010 010 010 010 010 111" }, { 'J', "00111 00010 00010 00010 00010 10010 01100" },
            { 'K', "10001 10010 10100 11000 10100 10010 10001" }, { 'L', "10000 10000 10000 10000 10000 10000 11111" },
            { 'M', "10001 11011 11111 10101 10001 10001 10001" }, { 'N', "10001 11001 11101 10111 10011 10001 10001" },
            { 'O', "01110 11011 10001 10001 10001 11011 01110" }, { 'P', "11110 10001 10001 11110 10000 10000 10000" },
            { 'Q', "01110 10001 10001 10001 10101 10010 01101" }, { 'R', "11110 10001 10001 11110 10100 10010 10001" },
            { 'S', "01111 10000 10000 01110 00001 00001 11110" }, { 'T', "11111 00100 00100 00100 00100 00100 00100" },
            { 'U', "10001 10001 10001 10001 10001 10001 01110" }, { 'V', "10001 10001 10001 10001 01010 01010 00100" },
            { 'W', "10001 10001 10001 10101 11111 11011 10001" }, { 'X', "10001 01010 00100 00100 00100 01010 10001" },
            { 'Y', "10001 10001 01010 01110 00100 00100 00100" }, { 'Z', "11111 00001 00010 00100 01000 10000 11111" },
            { '0', "01110 10001 10011 10101 11001 10001 01110" }, { '1', "010 110 010 010 010 010 111" },
            { '2', "01110 10001 00001 00110 01000 10000 11111" }, { '3', "11110 00001 00001 01110 00001 00001 11110" },
            { '4', "00010 00110 01010 10010 11111 00010 00010" }, { '5', "11111 10000 11110 00001 00001 10001 01110" },
            { '6', "00110 01000 10000 11110 10001 10001 01110" }, { '7', "11111 00001 00010 00100 01000 01000 01000" },
            { '8', "01110 10001 10001 01110 10001 10001 01110" }, { '9', "01110 10001 10001 01111 00001 00010 01100" },
            { '-', "000 000 000 111 000 000 000" }, { ':', "0 1 0 0 0 1 0" }, { '!', "1 1 1 1 1 0 1" },
            { '.', "0 0 0 0 0 0 1" }, { ',', "00 00 00 00 00 01 10" }, { '\'', "1 1 0 0 0 0 0" }, { '"', "101 101 000 000 000 000 000" },
            { '?', "01110 10001 00001 00110 00100 00000 00100" }, { '/', "00001 00010 00010 00100 01000 01000 10000" }, { ' ', "000 000 000 000 000 000 000" },
        };

        /// <summary>Width of a line in pixels, with one empty pixel between letters.</summary>
        public static int Width(string text)
        {
            int width = -1;
            foreach (char c in text) width += Rows(c)[0].Length + 1;
            return width;
        }

        public static string[] Rows(char c)
        {
            string glyph;
            if (!Glyphs.TryGetValue(char.ToUpperInvariant(c), out glyph)) glyph = Glyphs[' '];
            return glyph.Split(' ');
        }

        /// <summary>Adds one letter centred on the kit's current place.</summary>
        public static void Letter(MeshKit kit, char c, float pixel, float depth, Color top, Color bottom)
        {
            string[] rows = Rows(c);
            int width = rows[0].Length;
            for (int y = 0; y < 7; y++)
            {
                Color color = Color.Lerp(top, bottom, y / 6f);
                for (int x = 0; x < width; x++)
                {
                    if (rows[y][x] != '1') continue;
                    float l = (x - width / 2f) * pixel, r = l + pixel;
                    float b = (2.5f - y) * pixel, t = b + pixel;
                    float n = -depth / 2f, f = depth / 2f;
                    kit.Quad(new Vector3(l, b, n), new Vector3(r, b, n), new Vector3(r, t, n), new Vector3(l, t, n), Vector3.back, color);
                    if (depth <= 0f) continue;
                    Color side = Look.Tone(color, 0.72f);
                    if (Empty(rows, x - 1, y)) kit.Quad(new Vector3(l, b, n), new Vector3(l, t, n), new Vector3(l, t, f), new Vector3(l, b, f), Vector3.left, side);
                    if (Empty(rows, x + 1, y)) kit.Quad(new Vector3(r, b, n), new Vector3(r, t, n), new Vector3(r, t, f), new Vector3(r, b, f), Vector3.right, side);
                    if (Empty(rows, x, y - 1)) kit.Quad(new Vector3(l, t, n), new Vector3(r, t, n), new Vector3(r, t, f), new Vector3(l, t, f), Vector3.up, side);
                    if (Empty(rows, x, y + 1)) kit.Quad(new Vector3(l, b, n), new Vector3(r, b, n), new Vector3(r, b, f), new Vector3(l, b, f), Vector3.down, side);
                }
            }
        }

        static bool Empty(string[] rows, int x, int y)
        {
            return y < 0 || y > 6 || x < 0 || x >= rows[0].Length || rows[y][x] != '1';
        }

        /// <summary>A flat line of text starting at the left, with a dark edge all round so it reads on bright clouds.</summary>
        public static Mesh Line(string text, float pixel, Color color)
        {
            var kit = new MeshKit { Glow = 1f };
            Color ink = Look.Hex(0x1B1F3B);
            Vector3[] edges = { new Vector3(-0.5f, 0.5f, 0.4f), new Vector3(0.5f, 0.5f, 0.4f), new Vector3(-0.5f, -0.5f, 0.4f), new Vector3(0.8f, -0.8f, 0.4f) };
            for (int pass = 0; pass <= edges.Length; pass++)
            {
                float x = 0f;
                foreach (char c in text)
                {
                    int width = Rows(c)[0].Length;
                    Vector3 at = new Vector3((x + width / 2f) * pixel, 0f, 0f);
                    bool edge = pass < edges.Length;
                    kit.Place(edge ? at + edges[pass] * pixel : at);
                    Letter(kit, c, pixel, 0f, edge ? ink : color, edge ? ink : color);
                    x += width + 1;
                }
            }
            return kit.Build(text);
        }
    }
}
