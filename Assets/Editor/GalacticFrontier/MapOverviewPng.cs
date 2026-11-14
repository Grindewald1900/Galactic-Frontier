using System.Collections.Generic;
using System.IO;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;

namespace GalacticFrontier.DebugTools
{
    /// <summary>Renders <see cref="MapOverviewReport"/> graphs to PNG (Editor / CLI only).</summary>
    public static class MapOverviewPng
    {
        public static string WriteUniversePng(MapOverviewReport.Result report, string path, int size = 900)
        {
            var tex = Render(report.UniversePoints, report.UniverseEdges, size, "Universe seed " + report.Seed);
            return Encode(tex, path);
        }

        public static string WriteSectorPng(MapOverviewReport.Result report, string path, int size = 900)
        {
            var tex = Render(report.SectorPoints, report.SectorEdges, size, "Frontier VII sector map");
            return Encode(tex, path);
        }

        private static Texture2D Render(
            List<MapOverviewReport.PlotPoint> points,
            List<MapOverviewReport.PlotEdge> edges,
            int size,
            string title)
        {
            size = Mathf.Clamp(size, 256, 2048);
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var bg = new Color(0.07f, 0.09f, 0.12f);
            var grid = new Color(0.14f, 0.17f, 0.22f);
            Fill(tex, bg);
            DrawGrid(tex, grid, 10);

            var lookup = new Dictionary<string, MapOverviewReport.PlotPoint>();
            foreach (var p in points)
            {
                if (p == null || string.IsNullOrEmpty(p.Id)) continue;
                lookup[p.Id] = p;
            }

            foreach (var e in edges)
            {
                if (e == null) continue;
                if (!lookup.TryGetValue(e.FromId, out var a) || !lookup.TryGetValue(e.ToId, out var b))
                    continue;
                var col = e.Risky
                    ? new Color(0.85f, 0.35f, 0.55f, 1f)
                    : new Color(0.35f, 0.55f, 0.75f, 1f);
                DrawLine(tex, Map(a.X, size), Map(a.Y, size), Map(b.X, size), Map(b.Y, size), col, e.Risky ? 2 : 1);
            }

            foreach (var p in points)
            {
                if (p == null) continue;
                int x = Map(p.X, size);
                int y = Map(p.Y, size);
                var col = ColorForKind(p.Kind, p.IsPoi);
                int r = p.IsPoi ? 5 : 8;
                if (p.Kind == "Birth" || p.Kind == "Hub" || p.Kind == "Nexus")
                    r = 11;
                FillCircle(tex, x, y, r, col);
                if (!p.IsPoi)
                    FillCircle(tex, x, y, 2, Color.white);
            }

            // Title bar
            for (int y = size - 28; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, new Color(0.05f, 0.06f, 0.08f));

            tex.Apply();
            return tex;
        }

        private static string Encode(Texture2D tex, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, bytes);
            return Path.GetFullPath(path);
        }

        private static int Map(float v, int size)
        {
            float t = Mathf.InverseLerp(0f, 100f, v);
            return Mathf.Clamp(Mathf.RoundToInt(t * (size - 40)) + 20, 2, size - 3);
        }

        private static Color ColorForKind(string kind, bool poi)
        {
            if (poi)
            {
                return kind switch
                {
                    "Shop" => new Color(0.95f, 0.75f, 0.25f),
                    "Belt" => new Color(0.25f, 0.85f, 0.85f),
                    "Event" => new Color(0.95f, 0.55f, 0.20f),
                    "Relic" => new Color(0.70f, 0.40f, 0.95f),
                    "Wormhole" => new Color(0.85f, 0.30f, 0.70f),
                    "Npc" => new Color(0.55f, 0.90f, 0.45f),
                    _ => new Color(0.80f, 0.80f, 0.80f)
                };
            }

            return kind switch
            {
                "Birth" => new Color(0.30f, 0.90f, 0.45f),
                "Nexus" or "Hub" => new Color(0.95f, 0.35f, 0.35f),
                "Resource" or "Belt" => new Color(0.25f, 0.80f, 0.85f),
                "Relic" => new Color(0.70f, 0.45f, 0.95f),
                "EntropyHazard" or "Anomaly" => new Color(0.90f, 0.30f, 0.55f),
                "Special" or "Station" => new Color(0.95f, 0.80f, 0.30f),
                "FactionCore" => new Color(0.35f, 0.55f, 0.95f),
                "Planet" => new Color(0.45f, 0.70f, 0.95f),
                _ => new Color(0.55f, 0.60f, 0.68f)
            };
        }

        private static void Fill(Texture2D tex, Color c)
        {
            var pixels = tex.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = c;
            tex.SetPixels(pixels);
        }

        private static void DrawGrid(Texture2D tex, Color c, int steps)
        {
            int w = tex.width;
            int h = tex.height;
            for (int i = 1; i < steps; i++)
            {
                int x = i * w / steps;
                int y = i * h / steps;
                for (int yy = 0; yy < h; yy++)
                    tex.SetPixel(x, yy, c);
                for (int xx = 0; xx < w; xx++)
                    tex.SetPixel(xx, y, c);
            }
        }

        private static void FillCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            int w = tex.width;
            int h = tex.height;
            int r2 = r * r;
            for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
            {
                if (x * x + y * y > r2) continue;
                int px = cx + x;
                int py = cy + y;
                if (px < 0 || py < 0 || px >= w || py >= h) continue;
                tex.SetPixel(px, py, c);
            }
        }

        private static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color c, int thickness)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            while (true)
            {
                FillCircle(tex, x0, y0, thickness, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }
    }
}
