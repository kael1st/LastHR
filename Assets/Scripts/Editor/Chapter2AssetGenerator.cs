#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Generates stylized 2D weather icons and NPC quest indicator sprites
    /// into Assets/Resources/UI/ for Chapter 2: Changing Skies.
    /// </summary>
    public static class Chapter2AssetGenerator
    {
        public const string OUTPUT_DIR = "Assets/Resources/UI";
        private static readonly Color Ink = new Color(0.17f, 0.11f, 0.07f, 1f);

        [MenuItem("Last Harvest/Generate Chapter 2 Assets")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(OUTPUT_DIR))
                Directory.CreateDirectory(OUTPUT_DIR);

            GenerateWeatherSunny("weather_sunny");
            GenerateWeatherRain("weather_rain");
            GenerateWeatherStorm("weather_storm");
            GenerateWeatherGoldenBreeze("weather_goldenbreeze");
            GenerateWeatherMistyFog("weather_mistyfog");
            GenerateQuestBadge("quest_exclamation", isCheckmark: false);
            GenerateQuestBadge("quest_checkmark", isCheckmark: true);

            AssetDatabase.Refresh();
            Debug.Log("[Chapter2AssetGenerator] Generated all Chapter 2 weather and quest sprites in Assets/Resources/UI/");
        }

        private static Texture2D CreateTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        private static void SaveSprite(Texture2D tex, string name, int ppu = 32)
        {
            tex.Apply();
            string path = $"{OUTPUT_DIR}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
        }

        private static void FillCircle(Texture2D tex, float cx, float cy, float r, Color col)
        {
            int w = tex.width, h = tex.height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= r)
                        tex.SetPixel(x, y, col);
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(tex.height - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(tex.width - 1, x1); x++)
                    tex.SetPixel(x, y, col);
        }

        private static void DrawBackgroundCircle(Texture2D tex, Color top, Color bot)
        {
            int s = tex.width;
            for (int y = 0; y < s; y++)
            {
                float ny = y / (float)(s - 1);
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(s * 0.5f, s * 0.5f));
                    if (d <= s * 0.48f && d >= s * 0.44f)
                        tex.SetPixel(x, y, Ink);
                    else if (d < s * 0.44f)
                        tex.SetPixel(x, y, Color.Lerp(bot, top, ny));
                }
            }
        }

        private static void DrawCloud(Texture2D tex, float cx, float cy, Color fill, Color shade)
        {
            FillCircle(tex, cx - 5, cy - 1, 4.5f, Ink);
            FillCircle(tex, cx + 5, cy - 1, 4.5f, Ink);
            FillCircle(tex, cx, cy + 2, 5.5f, Ink);
            FillRect(tex, (int)(cx - 5), (int)(cy - 5), (int)(cx + 5), (int)(cy + 1), Ink);

            FillCircle(tex, cx - 5, cy - 1, 3.5f, shade);
            FillCircle(tex, cx + 5, cy - 1, 3.5f, shade);
            FillCircle(tex, cx, cy + 2, 4.5f, fill);
            FillRect(tex, (int)(cx - 5), (int)(cy - 4), (int)(cx + 5), (int)(cy + 1), fill);
        }

        private static void GenerateWeatherSunny(string name)
        {
            var tex = CreateTex(32, 32);
            DrawBackgroundCircle(tex, new Color(0.28f, 0.65f, 0.95f), new Color(0.55f, 0.85f, 0.98f));
            FillCircle(tex, 16, 16, 7.2f, Ink);
            FillCircle(tex, 16, 16, 6.0f, new Color(1.0f, 0.85f, 0.22f));
            FillCircle(tex, 15, 17, 4.2f, new Color(1.0f, 0.95f, 0.52f));
            SaveSprite(tex, name);
        }

        private static void GenerateWeatherRain(string name)
        {
            var tex = CreateTex(32, 32);
            DrawBackgroundCircle(tex, new Color(0.24f, 0.36f, 0.52f), new Color(0.38f, 0.52f, 0.68f));
            DrawCloud(tex, 16, 19, new Color(0.86f, 0.91f, 0.96f), new Color(0.70f, 0.78f, 0.86f));

            Color drop = new Color(0.45f, 0.82f, 1.0f);
            for (int i = 0; i < 3; i++)
            {
                int rx = 10 + i * 6;
                FillRect(tex, rx, 7, rx + 1, 11, drop);
                FillRect(tex, rx - 1, 5, rx, 6, drop);
            }
            SaveSprite(tex, name);
        }

        private static void GenerateWeatherStorm(string name)
        {
            var tex = CreateTex(32, 32);
            DrawBackgroundCircle(tex, new Color(0.14f, 0.18f, 0.30f), new Color(0.24f, 0.29f, 0.42f));
            DrawCloud(tex, 16, 20, new Color(0.45f, 0.50f, 0.60f), new Color(0.32f, 0.36f, 0.46f));

            // Lightning bolt
            Color bolt = new Color(1.0f, 0.90f, 0.25f);
            FillRect(tex, 16, 12, 18, 15, bolt);
            FillRect(tex, 14, 10, 17, 12, bolt);
            FillRect(tex, 15, 6, 17, 10, bolt);

            // Rain streaks
            Color drop = new Color(0.50f, 0.76f, 0.95f);
            FillRect(tex, 9, 7, 10, 11, drop);
            FillRect(tex, 21, 7, 22, 11, drop);
            SaveSprite(tex, name);
        }

        private static void GenerateWeatherGoldenBreeze(string name)
        {
            var tex = CreateTex(32, 32);
            DrawBackgroundCircle(tex, new Color(0.95f, 0.68f, 0.24f), new Color(0.98f, 0.85f, 0.48f));
            FillCircle(tex, 12, 20, 4.5f, new Color(1.0f, 0.96f, 0.65f));

            // Golden wind swirls
            Color wind = new Color(1.0f, 0.98f, 0.86f);
            FillRect(tex, 7, 13, 23, 14, wind);
            FillRect(tex, 10, 9, 25, 10, wind);
            FillRect(tex, 22, 15, 24, 16, wind);
            SaveSprite(tex, name);
        }

        private static void GenerateWeatherMistyFog(string name)
        {
            var tex = CreateTex(32, 32);
            DrawBackgroundCircle(tex, new Color(0.58f, 0.68f, 0.74f), new Color(0.76f, 0.84f, 0.88f));
            Color mistA = new Color(0.92f, 0.96f, 0.98f);
            Color mistB = new Color(0.82f, 0.90f, 0.94f);
            FillRect(tex, 6, 19, 25, 21, mistA);
            FillRect(tex, 8, 14, 24, 16, mistB);
            FillRect(tex, 6, 9, 22, 11, mistA);
            SaveSprite(tex, name);
        }

        private static void GenerateQuestBadge(string name, bool isCheckmark)
        {
            var tex = CreateTex(32, 32);
            Color bgCol = isCheckmark
                ? new Color(0.28f, 0.72f, 0.36f)
                : new Color(0.95f, 0.75f, 0.20f);

            FillCircle(tex, 16, 16, 13.5f, Ink);
            FillCircle(tex, 16, 16, 11.5f, bgCol);

            Color fg = new Color(1f, 0.98f, 0.92f);
            if (!isCheckmark)
            {
                // Exclamation mark '!'
                FillRect(tex, 14, 13, 17, 23, Ink);
                FillRect(tex, 15, 14, 16, 22, fg);
                FillRect(tex, 14, 8, 17, 11, Ink);
                FillRect(tex, 15, 9, 16, 10, fg);
            }
            else
            {
                // Checkmark '✓'
                FillRect(tex, 10, 13, 13, 16, fg);
                FillRect(tex, 13, 10, 16, 13, fg);
                FillRect(tex, 16, 13, 19, 17, fg);
                FillRect(tex, 19, 17, 22, 21, fg);
            }

            SaveSprite(tex, name);
        }
    }
}
#endif
