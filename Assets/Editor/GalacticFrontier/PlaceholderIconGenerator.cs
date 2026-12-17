using System;
using System.Collections.Generic;
using System.IO;
using Assets.Resources.Scripts.Economy.Domain;
using UnityEditor;
using UnityEngine;

namespace GalacticFrontier.Editor
{
    /// <summary>Procedurally paints 64×64 placeholder item icons into Art + Resources.</summary>
    public static class PlaceholderIconGenerator
    {
        const int Size = 64;

        static readonly Dictionary<string, Color32> Palette = new Dictionary<string, Color32>
        {
            ["res_scrap"] = C(0x8A, 0x90, 0x98),
            ["res_iron"] = C(0xC4, 0xA4, 0x6C),
            ["res_crystal"] = C(0x5E, 0xC8, 0xE8),
            ["res_organic"] = C(0x6B, 0xC4, 0x6A),
            ["res_energy"] = C(0xF0, 0xD0, 0x4A),
            ["res_biofiber"] = C(0x4C, 0xB8, 0x9A),
            ["res_nav_shard"] = C(0x7A, 0x5C, 0xE8),
            ["res_alloy"] = C(0xA8, 0xB0, 0xC0),
            ["res_parts"] = C(0xB0, 0x88, 0x58),
            ["res_ingot"] = C(0xD8, 0xC0, 0x70),
            ["res_core"] = C(0x70, 0x90, 0xF0),
            ["res_mesh"] = C(0x78, 0xC8, 0xA0),
            ["res_frame"] = C(0x90, 0x98, 0xA8),
            ["res_coil"] = C(0xE0, 0x80, 0x40),
            ["res_thread"] = C(0xC0, 0x80, 0xD0),
            ["res_repair"] = C(0xE0, 0x70, 0x60),
            ["res_ration"] = C(0xD0, 0xA0, 0x50),
            ["res_ticket"] = C(0xF0, 0xC0, 0x40),
            ["res_credits"] = C(0xF2, 0xC8, 0x4A),
            ["eq_pulse_rifle"] = C(0x5A, 0xB0, 0xE0),
            ["eq_plasma_blade"] = C(0xE0, 0x60, 0xC0),
            ["eq_composite_armor"] = C(0x70, 0x88, 0xA0),
            ["eq_shield_vest"] = C(0x50, 0xC0, 0xE0),
            ["eq_scope"] = C(0x90, 0xB0, 0x40),
            ["eq_gather_drill"] = C(0xC0, 0x90, 0x40),
            ["eq_energy_pack"] = C(0xE0, 0xD0, 0x40),
            ["eq_synth_cloak"] = C(0x80, 0x60, 0xC0),
            ["fac_armor"] = C(0x88, 0x98, 0xA8),
            ["fac_reactor"] = C(0xE0, 0x90, 0x40),
            ["fac_cargo"] = C(0x70, 0xA0, 0x80),
            ["fac_synth"] = C(0x70, 0xC0, 0xB0),
            ["item_generic"] = C(0x70, 0x78, 0x88),
            ["enemy_guard"] = C(0x60, 0x78, 0xA0),
            ["enemy_hunter"] = C(0xC0, 0x60, 0x50),
            ["enemy_raider"] = C(0xC0, 0x90, 0x30),
            ["enemy_support"] = C(0x70, 0xA0, 0xC0),
            ["enemy_boss"] = C(0x90, 0x40, 0xA0),
        };

        [MenuItem("Galactic Frontier/UI/Generate Item Placeholder Icons")]
        public static void GenerateMenu()
        {
            var n = GenerateAll();
            Debug.Log("[PlaceholderIconGenerator] Wrote " + n + " icons.");
        }

        [MenuItem("Galactic Frontier/UI/Generate Starfield Placeholder")]
        public static void GenerateStarfieldMenu()
        {
            EnsureDirs();
            WriteStarfield();
            AssetDatabase.Refresh();
            Debug.Log("[PlaceholderIconGenerator] Wrote ui_starfield.png");
        }

        public static int GenerateAll()
        {
            EnsureDirs();
            WriteStarfield();
            var keys = new HashSet<string>(Palette.Keys);
            foreach (var kv in ItemCatalog.All)
            {
                if (kv.Value == null) continue;
                keys.Add(PlaceholderIconRules.CanonicalResourceKey(kv.Value.icon));
            }

            int written = 0;
            foreach (var key in keys)
            {
                if (string.IsNullOrEmpty(key) || key == "item_generic" && File.Exists(ArtPath(key)))
                {
                    // Still regenerate all for consistency.
                }

                var color = Palette.TryGetValue(key, out var c) ? c : HashColor(key);
                WriteIcon(key, color, GlyphFor(key));
                written++;
            }

            // Enemy card faces also live under Cards/Characters for ImageUtil.characterImagePath.
            foreach (var enemyKey in new[]
                     {
                         "enemy_guard", "enemy_hunter", "enemy_raider", "enemy_support", "enemy_boss"
                     })
            {
                var color = Palette[enemyKey];
                WriteEnemyPortrait(enemyKey, color, GlyphFor(enemyKey));
                written++;
            }

            AssetDatabase.Refresh();
            return written;
        }

        static void EnsureDirs()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Art", "Placeholder"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources", "Images", "Placeholder"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources", "Images", "Cards", "Characters"));
        }

        static void WriteEnemyPortrait(string key, Color32 fill, char glyph)
        {
            WriteIcon(key, fill, glyph);
            var src = ArtPath(key);
            var dest = Path.Combine(Application.dataPath, "Resources", "Images", "Cards", "Characters", key + ".png");
            File.Copy(src, dest, overwrite: true);
        }

        static string ArtPath(string key) =>
            Path.Combine(Application.dataPath, "Art", "Placeholder", key + ".png");

        static string ResPath(string key) =>
            Path.Combine(Application.dataPath, "Resources", "Images", "Placeholder", key + ".png");

        /// <summary>1920×1080 procedural night sky for main-menu / chrome placeholders.</summary>
        public static void WriteStarfield()
        {
            const int w = 1920;
            const int h = 1080;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            var deep = new Color32(0x07, 0x09, 0x1A, 255);
            var mid = new Color32(0x0D, 0x12, 0x28, 255);
            var nebula = new Color32(0x18, 0x28, 0x48, 255);
            var gold = new Color32(0xE8, 0xA8, 0x32, 220);
            var cyan = new Color32(0x38, 0xBD, 0xF8, 200);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (float)(h - 1);
                byte r = (byte)Mathf.Lerp(deep.r, mid.r, v * 0.65f);
                byte g = (byte)Mathf.Lerp(deep.g, mid.g, v * 0.65f);
                byte b = (byte)Mathf.Lerp(deep.b, mid.b, v * 0.65f);
                // Soft nebula bands
                float n = 0.5f + 0.5f * Mathf.Sin(x * 0.004f + y * 0.0025f) * Mathf.Sin(y * 0.006f);
                if (n > 0.72f)
                {
                    float t = (n - 0.72f) / 0.28f;
                    r = (byte)Mathf.Lerp(r, nebula.r, t * 0.45f);
                    g = (byte)Mathf.Lerp(g, nebula.g, t * 0.45f);
                    b = (byte)Mathf.Lerp(b, nebula.b, t * 0.45f);
                }
                pixels[y * w + x] = new Color32(r, g, b, 255);
            }

            var rng = new System.Random(42);
            for (int i = 0; i < 1400; i++)
            {
                int x = rng.Next(0, w);
                int y = rng.Next(0, h);
                int radius = rng.NextDouble() < 0.08 ? 2 : 1;
                var col = rng.NextDouble() < 0.12 ? gold : (rng.NextDouble() < 0.18 ? cyan : new Color32(230, 236, 245, 255));
                for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int px = x + dx;
                    int py = y + dy;
                    if (px < 0 || py < 0 || px >= w || py >= h) continue;
                    if (dx * dx + dy * dy > radius * radius) continue;
                    pixels[py * w + px] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var bytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(ArtPath("ui_starfield"), bytes);
            File.WriteAllBytes(ResPath("ui_starfield"), bytes);
        }

        static void WriteIcon(string key, Color32 fill, char glyph)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var clear = new Color32(0, 0, 0, 0);
            var outline = new Color32(245, 245, 245, 255);
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clear;

            // Rounded square plate
            int margin = 6;
            int radius = 8;
            for (int y = margin; y < Size - margin; y++)
            for (int x = margin; x < Size - margin; x++)
            {
                if (!InRoundedRect(x, y, margin, margin, Size - margin - 1, Size - margin - 1, radius))
                    continue;
                bool edge = !InRoundedRect(x, y, margin + 2, margin + 2, Size - margin - 3, Size - margin - 3, radius - 2);
                pixels[y * Size + x] = edge ? outline : fill;
            }

            // Simple glyph: filled circle / diamond / bar by hash
            DrawGlyph(pixels, glyph, outline);

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var bytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(ArtPath(key), bytes);
            File.WriteAllBytes(ResPath(key), bytes);
        }

        static void DrawGlyph(Color32[] pixels, char glyph, Color32 color)
        {
            int cx = Size / 2;
            int cy = Size / 2;
            switch (glyph)
            {
                case 'D': // diamond
                    for (int y = 18; y < 46; y++)
                    for (int x = 18; x < 46; x++)
                    {
                        int dx = Math.Abs(x - cx);
                        int dy = Math.Abs(y - cy);
                        if (dx + dy <= 12)
                            pixels[y * Size + x] = color;
                    }
                    break;
                case 'B': // bar
                    for (int y = 26; y < 38; y++)
                    for (int x = 16; x < 48; x++)
                        pixels[y * Size + x] = color;
                    break;
                case 'X': // cross
                    for (int i = 18; i < 46; i++)
                    {
                        pixels[i * Size + cx] = color;
                        pixels[cy * Size + i] = color;
                        if (i + 1 < Size)
                        {
                            pixels[i * Size + (cx + 1)] = color;
                            pixels[(cy + 1) * Size + i] = color;
                        }
                    }
                    break;
                case 'T': // triangle-ish
                    for (int y = 18; y < 46; y++)
                    {
                        int half = (y - 18) / 2;
                        for (int x = cx - half; x <= cx + half; x++)
                            if (x >= 0 && x < Size)
                                pixels[y * Size + x] = color;
                    }
                    break;
                default: // circle
                    for (int y = 18; y < 46; y++)
                    for (int x = 18; x < 46; x++)
                    {
                        int dx = x - cx;
                        int dy = y - cy;
                        if (dx * dx + dy * dy <= 100)
                            pixels[y * Size + x] = color;
                    }
                    break;
            }
        }

        static char GlyphFor(string key)
        {
            if (key.StartsWith("eq_")) return 'X';
            if (key.StartsWith("fac_")) return 'T';
            if (key.Contains("ingot") || key.Contains("alloy") || key.Contains("frame")) return 'B';
            if (key.Contains("crystal") || key.Contains("core") || key.Contains("energy")) return 'D';
            int h = key.GetHashCode();
            return (h & 3) switch { 0 => 'O', 1 => 'D', 2 => 'B', _ => 'X' };
        }

        static bool InRoundedRect(int x, int y, int x0, int y0, int x1, int y1, int r)
        {
            if (x < x0 || x > x1 || y < y0 || y > y1) return false;
            int cx = x < x0 + r ? x0 + r : x > x1 - r ? x1 - r : x;
            int cy = y < y0 + r ? y0 + r : y > y1 - r ? y1 - r : y;
            if (x >= x0 + r && x <= x1 - r) return true;
            if (y >= y0 + r && y <= y1 - r) return true;
            int dx = x - cx;
            int dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }

        static Color32 HashColor(string key)
        {
            unchecked
            {
                int h = key.GetHashCode();
                byte r = (byte)(80 + (h & 0x7F));
                byte g = (byte)(80 + ((h >> 7) & 0x7F));
                byte b = (byte)(80 + ((h >> 14) & 0x7F));
                return new Color32(r, g, b, 255);
            }
        }

        static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    }
}
