#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Generates cohesive, 9-sliceable Cartoonish / Stylized 2D UI sprites
    /// into Assets/Resources/UI/ so both Editor scene setup and runtime UI
    /// builders share the exact same hand-crafted rounded wood & parchment aesthetic.
    /// </summary>
    public static class UIThemeGenerator
    {
        public const string OUTPUT_DIR = "Assets/Resources/UI";

        [MenuItem("Last Harvest/Generate Stylized 2D UI Sprites")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(OUTPUT_DIR))
            {
                Directory.CreateDirectory(OUTPUT_DIR);
            }

            // 1. Main Wooden Window Frame (dark walnut with warm bevel & espresso outline)
            SaveNineSliceSprite(
                "ui_panel_wood",
                BuildRoundedBox(
                    size: 96,
                    radius: 18f,
                    outlineThickness: 3.5f,
                    bevelThickness: 3.0f,
                    fillTop: new Color(0.29f, 0.19f, 0.12f, 1f),
                    fillBottom: new Color(0.21f, 0.13f, 0.08f, 1f),
                    outlineCol: UITheme.DarkEspresso,
                    highlightCol: new Color(0.56f, 0.38f, 0.23f, 0.85f),
                    shadowCol: new Color(0.12f, 0.07f, 0.04f, 0.90f),
                    subtleGrain: true
                ),
                border: new Vector4(24, 24, 24, 24)
            );

            // 2. Soft Cream Parchment Card (warm cream with tan stitched-look border)
            SaveNineSliceSprite(
                "ui_panel_parchment",
                BuildRoundedBox(
                    size: 96,
                    radius: 16f,
                    outlineThickness: 3.0f,
                    bevelThickness: 2.5f,
                    fillTop: new Color(0.98f, 0.94f, 0.86f, 1f),
                    fillBottom: new Color(0.91f, 0.84f, 0.71f, 1f),
                    outlineCol: new Color(0.45f, 0.30f, 0.18f, 1f),
                    highlightCol: new Color(1.00f, 0.99f, 0.95f, 0.90f),
                    shadowCol: new Color(0.75f, 0.63f, 0.47f, 0.85f),
                    subtleGrain: false
                ),
                border: new Vector4(22, 22, 22, 22)
            );

            // 3. Recessed Bark/Soil Inset Panel (for item grids, stats boxes, lists)
            SaveNineSliceSprite(
                "ui_panel_inset",
                BuildRoundedBox(
                    size: 80,
                    radius: 14f,
                    outlineThickness: 2.5f,
                    bevelThickness: 2.5f,
                    fillTop: new Color(0.14f, 0.09f, 0.06f, 0.96f),
                    fillBottom: new Color(0.18f, 0.12f, 0.08f, 0.96f),
                    outlineCol: new Color(0.10f, 0.06f, 0.04f, 1f),
                    highlightCol: new Color(0.10f, 0.06f, 0.04f, 0.70f), // inverted top shadow for recessed feel
                    shadowCol: new Color(0.35f, 0.23f, 0.15f, 0.65f),    // bottom rim catch-light
                    subtleGrain: false
                ),
                border: new Vector4(18, 18, 18, 18)
            );

            // 4. Wood Header Banner
            SaveNineSliceSprite(
                "ui_header_wood",
                BuildRoundedBox(
                    size: 80,
                    radius: 14f,
                    outlineThickness: 3.0f,
                    bevelThickness: 2.5f,
                    fillTop: new Color(0.42f, 0.27f, 0.16f, 1f),
                    fillBottom: new Color(0.31f, 0.19f, 0.11f, 1f),
                    outlineCol: UITheme.DarkEspresso,
                    highlightCol: new Color(0.68f, 0.46f, 0.27f, 0.80f),
                    shadowCol: new Color(0.18f, 0.10f, 0.06f, 0.90f),
                    subtleGrain: true
                ),
                border: new Vector4(18, 18, 18, 18)
            );

            // 5. Danger / Foreclosure Header Banner
            SaveNineSliceSprite(
                "ui_header_danger",
                BuildRoundedBox(
                    size: 80,
                    radius: 14f,
                    outlineThickness: 3.0f,
                    bevelThickness: 2.5f,
                    fillTop: new Color(0.58f, 0.20f, 0.17f, 1f),
                    fillBottom: new Color(0.40f, 0.13f, 0.11f, 1f),
                    outlineCol: UITheme.DarkEspresso,
                    highlightCol: new Color(0.80f, 0.38f, 0.32f, 0.75f),
                    shadowCol: new Color(0.24f, 0.07f, 0.06f, 0.90f),
                    subtleGrain: false
                ),
                border: new Vector4(18, 18, 18, 18)
            );

            // 6. Chunky Stylized 2D Buttons (tinted white-base or pre-colored for crispness)
            // White-tintable chunky button so Button ColorBlock / Image.color works cleanly on any button!
            SaveNineSliceSprite(
                "ui_button_chunky",
                BuildChunkyButton(
                    size: 80,
                    radius: 15f,
                    outlineThickness: 3.0f,
                    bottomLip: 5.5f
                ),
                border: new Vector4(20, 20, 20, 22)
            );

            // 7. Pill / Capsule Badge & Progress Bar Track / Fill
            SaveNineSliceSprite(
                "ui_pill",
                BuildRoundedBox(
                    size: 64,
                    radius: 26f,
                    outlineThickness: 2.5f,
                    bevelThickness: 2.0f,
                    fillTop: Color.white,
                    fillBottom: new Color(0.88f, 0.88f, 0.88f, 1f),
                    outlineCol: UITheme.DarkEspresso,
                    highlightCol: new Color(1f, 1f, 1f, 0.75f),
                    shadowCol: new Color(0.55f, 0.55f, 0.55f, 0.65f),
                    subtleGrain: false
                ),
                border: new Vector4(28, 28, 28, 28)
            );

            SaveNineSliceSprite(
                "ui_bar_fill",
                BuildRoundedBox(
                    size: 48,
                    radius: 18f,
                    outlineThickness: 0f,
                    bevelThickness: 2.0f,
                    fillTop: Color.white,
                    fillBottom: new Color(0.84f, 0.84f, 0.84f, 1f),
                    outlineCol: Color.clear,
                    highlightCol: new Color(1f, 1f, 1f, 0.55f),
                    shadowCol: new Color(0.65f, 0.65f, 0.65f, 0.45f),
                    subtleGrain: false
                ),
                border: new Vector4(18, 18, 18, 18)
            );

            // 8. Inventory Slot Frame & Selected Highlight
            SaveNineSliceSprite(
                "ui_slot_frame",
                BuildRoundedBox(
                    size: 72,
                    radius: 14f,
                    outlineThickness: 3.0f,
                    bevelThickness: 3.0f,
                    fillTop: new Color(0.30f, 0.20f, 0.13f, 0.96f),
                    fillBottom: new Color(0.38f, 0.26f, 0.17f, 0.96f),
                    outlineCol: UITheme.DarkEspresso,
                    highlightCol: new Color(0.18f, 0.11f, 0.07f, 0.80f),
                    shadowCol: new Color(0.55f, 0.39f, 0.25f, 0.75f),
                    subtleGrain: false
                ),
                border: new Vector4(18, 18, 18, 18)
            );

            SaveNineSliceSprite(
                "ui_slot_selected",
                BuildSelectionRing(
                    size: 80,
                    radius: 16f,
                    ringThickness: 5.5f,
                    innerColor: UITheme.HarvestGoldLight,
                    outerOutline: UITheme.DarkEspresso
                ),
                border: new Vector4(22, 22, 22, 22)
            );

            // 9. Tooltip Card
            SaveNineSliceSprite(
                "ui_tooltip_card",
                BuildRoundedBox(
                    size: 80,
                    radius: 14f,
                    outlineThickness: 3.0f,
                    bevelThickness: 2.0f,
                    fillTop: new Color(0.22f, 0.14f, 0.09f, 0.98f),
                    fillBottom: new Color(0.16f, 0.10f, 0.07f, 0.98f),
                    outlineCol: UITheme.HarvestGold,
                    highlightCol: new Color(0.42f, 0.28f, 0.18f, 0.70f),
                    shadowCol: new Color(0.10f, 0.06f, 0.04f, 0.90f),
                    subtleGrain: false
                ),
                border: new Vector4(18, 18, 18, 18)
            );

            // 10. Slider Knob & Toggle
            SaveSimpleSprite("ui_slider_knob", BuildCircleKnob(48, UITheme.HarvestGoldLight, UITheme.HarvestAmber, UITheme.DarkEspresso));
            SaveSimpleSprite("ui_toggle_check", BuildLeafCheckmark(48));

            // 11. Hand-crafted Leaf Sprout Corner Accent
            SaveSimpleSprite("ui_leaf_accent", BuildLeafAccent(64));

            AssetDatabase.Refresh();
            Debug.Log("<color=green>[UIThemeGenerator] Generated all stylized 2D UI sprites in Assets/Resources/UI/</color>");
        }

        // ─────────────────────────────────────────────────────────────────────
        //  Procedural SDF Sprite Builders
        // ─────────────────────────────────────────────────────────────────────

        private static float RoundedBoxSDF(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - radius;
        }

        private static Texture2D BuildRoundedBox(
            int size, float radius, float outlineThickness, float bevelThickness,
            Color fillTop, Color fillBottom, Color outlineCol, Color highlightCol, Color shadowCol,
            bool subtleGrain)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float pad = 1.5f;
            Vector2 halfSize = new Vector2(half - pad, half - pad);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = RoundedBoxSDF(p, halfSize, radius);

                    if (d > 1.0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(1.0f - d);
                    Color col = Color.Lerp(fillBottom, fillTop, v);

                    if (subtleGrain)
                    {
                        float grain = Mathf.Sin(y * 0.45f + Mathf.Sin(x * 0.15f) * 1.5f) * 0.022f;
                        col.r = Mathf.Clamp01(col.r + grain);
                        col.g = Mathf.Clamp01(col.g + grain * 0.8f);
                        col.b = Mathf.Clamp01(col.b + grain * 0.6f);
                    }

                    // Inner bevel (top highlight, bottom shadow)
                    if (d > -(outlineThickness + bevelThickness) && d <= -outlineThickness)
                    {
                        Color bevelCol = v >= 0.5f ? highlightCol : shadowCol;
                        col = Color.Lerp(col, bevelCol, bevelCol.a);
                    }

                    // Outer dark outline
                    if (outlineThickness > 0f && d > -outlineThickness)
                    {
                        float outBlend = Mathf.Clamp01((d + outlineThickness) * 1.4f);
                        col = Color.Lerp(col, outlineCol, outBlend);
                    }

                    col.a *= alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildChunkyButton(int size, float radius, float outlineThickness, float bottomLip)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float pad = 1.5f;
            Vector2 halfSize = new Vector2(half - pad, half - pad);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = RoundedBoxSDF(p, halfSize, radius);

                    if (d > 1.0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(1.0f - d);
                    // Subtle vertical gradient (brighter top, richer bottom)
                    Color col = Color.Lerp(new Color(0.86f, 0.86f, 0.86f, 1f), Color.white, v);

                    // 3D chunky bottom lip
                    if (y < outlineThickness + bottomLip)
                    {
                        col = Color.Lerp(col, new Color(0.62f, 0.62f, 0.62f, 1f), 0.75f);
                    }
                    // Top glossy rim
                    else if (d > -(outlineThickness + 2.5f) && d <= -outlineThickness && v > 0.55f)
                    {
                        col = Color.Lerp(col, Color.white, 0.65f);
                    }

                    // Dark outline (tinted slightly dark so Image.color still tints nicely, or crisp dark rim)
                    if (d > -outlineThickness)
                    {
                        float outBlend = Mathf.Clamp01((d + outlineThickness) * 1.4f);
                        col = Color.Lerp(col, new Color(0.32f, 0.25f, 0.20f, 1f), outBlend);
                    }

                    col.a *= alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSelectionRing(int size, float radius, float ringThickness, Color innerColor, Color outerOutline)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float pad = 1.5f;
            Vector2 halfSize = new Vector2(half - pad, half - pad);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = RoundedBoxSDF(p, halfSize, radius);

                    if (d > 1.0f || d < -(ringThickness + 2.5f))
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float outerA = Mathf.Clamp01(1.0f - d);
                    float innerA = Mathf.Clamp01(d + ringThickness + 2.0f);
                    float alpha = Mathf.Min(outerA, innerA);

                    Color col = innerColor;
                    if (d > -1.8f || d < -ringThickness)
                    {
                        col = Color.Lerp(innerColor, outerOutline, 0.75f);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCircleKnob(int size, Color topCol, Color botCol, Color outlineCol)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 2.0f;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - r;
                    if (dist > 1.0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float alpha = Mathf.Clamp01(1.0f - dist);
                    Color col = Color.Lerp(botCol, topCol, v);
                    if (dist > -3.0f)
                    {
                        col = Color.Lerp(col, outlineCol, Mathf.Clamp01((dist + 3.0f) * 0.9f));
                    }
                    col.a *= alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildLeafCheckmark(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.clear);

            // Draw a crisp rounded checkmark
            Vector2 a = new Vector2(size * 0.22f, size * 0.48f);
            Vector2 b = new Vector2(size * 0.43f, size * 0.26f);
            Vector2 c = new Vector2(size * 0.78f, size * 0.72f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = DistToSegment(p, a, b);
                    float d2 = DistToSegment(p, b, c);
                    float d = Mathf.Min(d1, d2) - size * 0.085f;
                    if (d < 1.0f)
                    {
                        float alpha = Mathf.Clamp01(1.0f - d);
                        Color col = UITheme.ParchmentCream;
                        col.a = alpha;
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildLeafAccent(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Normalized [-1, 1] rotated 45 deg for diagonal sprout leaf
                    float nx = (x + 0.5f - half) / (half * 0.82f);
                    float ny = (y + 0.5f - half) / (half * 0.82f);
                    float rx = (nx + ny) * 0.707f;
                    float ry = (ny - nx) * 0.707f;

                    // Almond/leaf shape: (rx)^2 + (ry * 1.75)^2 <= 1
                    float d = Mathf.Sqrt(rx * rx + (ry * 1.75f) * (ry * 1.75f)) - 0.88f;
                    if (d > 0.08f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01((0.08f - d) * 12f);
                    Color col = ry > 0f ? UITheme.ForestGreenBright : UITheme.ForestGreen;
                    // Central vein
                    if (Mathf.Abs(ry) < 0.06f && rx > -0.6f && rx < 0.65f)
                        col = Color.Lerp(col, UITheme.ParchmentCream, 0.35f);
                    // Outline
                    if (d > -0.08f)
                        col = Color.Lerp(col, UITheme.DarkEspresso, Mathf.Clamp01((d + 0.08f) * 10f));

                    col.a *= alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  Asset Saving & 9-Slice Importer Configuration
        // ─────────────────────────────────────────────────────────────────────

        private static void SaveNineSliceSprite(string name, Texture2D tex, Vector4 border)
        {
            string path = $"{OUTPUT_DIR}/{name}.png";
            if (File.Exists(path))
            {
                Object.DestroyImmediate(tex);
                return;
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static void SaveSimpleSprite(string name, Texture2D tex)
        {
            SaveNineSliceSprite(name, tex, Vector4.zero);
        }
    }
}
#endif
