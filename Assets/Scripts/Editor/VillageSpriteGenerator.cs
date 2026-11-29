#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Generates cohesive, cartoonish 2D stylized sprites for Willowbrook Village
    /// into Assets/Resources/Village/ using warm earthy tones, muted greens,
    /// harvest gold, rounded shapes, and crisp dark-espresso outlines.
    /// </summary>
    public static class VillageSpriteGenerator
    {
        public const string OUTPUT_DIR = "Assets/Resources/Village";
        private static readonly Color Ink = new Color(0.17f, 0.11f, 0.07f, 1f); // DarkEspresso

        [MenuItem("Last Harvest/Generate Village 2D Sprites")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(OUTPUT_DIR))
                Directory.CreateDirectory(OUTPUT_DIR);

            // Ground & Paths (64 PPU -> 64px = 1 world unit)
            GenerateGrassTile("grass_meadow", new Color(0.37f, 0.54f, 0.31f, 1f), new Color(0.32f, 0.48f, 0.27f, 1f));
            GenerateDirtPath("dirt_path", new Color(0.70f, 0.54f, 0.36f, 1f), new Color(0.58f, 0.43f, 0.28f, 1f));
            GenerateStonePlaza("stone_plaza", new Color(0.68f, 0.64f, 0.56f, 1f), new Color(0.54f, 0.50f, 0.43f, 1f));
            GenerateWoodFloor("wood_floor", new Color(0.56f, 0.38f, 0.22f, 1f), new Color(0.45f, 0.29f, 0.16f, 1f));
            GenerateInteriorWall("interior_wall", new Color(0.34f, 0.22f, 0.14f, 1f), new Color(0.86f, 0.78f, 0.64f, 1f));

            // Buildings (256x224 -> 4.0 x 3.5 world units)
            GenerateHouse("house_player",
                roofTop: new Color(0.76f, 0.34f, 0.24f, 1f),
                roofBot: new Color(0.60f, 0.24f, 0.17f, 1f),
                wallTop: new Color(0.94f, 0.88f, 0.76f, 1f),
                wallBot: new Color(0.84f, 0.76f, 0.63f, 1f),
                trimCol: new Color(0.44f, 0.28f, 0.17f, 1f),
                hasAwning: false, hasChimney: true, awningColA: Color.clear, awningColB: Color.clear);

            GenerateHouse("building_general_store",
                roofTop: new Color(0.24f, 0.46f, 0.30f, 1f),
                roofBot: new Color(0.18f, 0.35f, 0.23f, 1f),
                wallTop: new Color(0.95f, 0.89f, 0.75f, 1f),
                wallBot: new Color(0.85f, 0.77f, 0.62f, 1f),
                trimCol: new Color(0.46f, 0.30f, 0.18f, 1f),
                hasAwning: true, hasChimney: false,
                awningColA: new Color(0.26f, 0.52f, 0.32f, 1f),
                awningColB: new Color(0.96f, 0.92f, 0.82f, 1f));

            GenerateHouse("building_carpenter",
                roofTop: new Color(0.55f, 0.36f, 0.21f, 1f),
                roofBot: new Color(0.42f, 0.26f, 0.15f, 1f),
                wallTop: new Color(0.74f, 0.56f, 0.36f, 1f),
                wallBot: new Color(0.62f, 0.45f, 0.28f, 1f),
                trimCol: new Color(0.34f, 0.21f, 0.12f, 1f),
                hasAwning: false, hasChimney: true, awningColA: Color.clear, awningColB: Color.clear);

            GenerateHouse("house_villager_sage",
                roofTop: new Color(0.34f, 0.48f, 0.38f, 1f),
                roofBot: new Color(0.25f, 0.37f, 0.29f, 1f),
                wallTop: new Color(0.92f, 0.87f, 0.76f, 1f),
                wallBot: new Color(0.82f, 0.75f, 0.62f, 1f),
                trimCol: new Color(0.45f, 0.31f, 0.20f, 1f),
                hasAwning: false, hasChimney: true, awningColA: Color.clear, awningColB: Color.clear);

            GenerateHouse("house_villager_gold",
                roofTop: new Color(0.82f, 0.58f, 0.22f, 1f),
                roofBot: new Color(0.66f, 0.44f, 0.16f, 1f),
                wallTop: new Color(0.95f, 0.90f, 0.80f, 1f),
                wallBot: new Color(0.85f, 0.78f, 0.66f, 1f),
                trimCol: new Color(0.46f, 0.30f, 0.18f, 1f),
                hasAwning: false, hasChimney: false, awningColA: Color.clear, awningColB: Color.clear);

            // Props & Environment
            GenerateTree("tree_round");
            GenerateBush("bush_round");
            GenerateFlowerPatch("flower_patch");
            GenerateFenceH("fence_h");
            GenerateFenceV("fence_v");
            GenerateWell("village_well");
            GenerateNoticeBoard("notice_board");
            GenerateSignpost("signpost");
            GenerateBench("bench");
            GenerateLantern("lantern");
            GenerateCrateBarrel("crate_barrel");

            // Interior Furniture & Decorations
            GenerateBed("bed_cozy");
            GenerateChest("storage_chest");
            GenerateRug("hearth_rug");
            GenerateDoorMat("door_mat");
            GenerateFireplace("fireplace_hearth");
            GenerateWoodTable("wood_table");
            GenerateBookshelf("bookshelf_cozy");
            GeneratePottedPlant("potted_plant");
            GenerateInteriorWindow("interior_window");
            GenerateExitDoorArch("exit_door_arch");

            // NPCs (64x80 -> 1.0 x 1.25 world units)
            GenerateNPC("npc_old_farmer",
                hatCol: new Color(0.86f, 0.73f, 0.40f, 1f),
                shirtCol: new Color(0.32f, 0.48f, 0.64f, 1f),
                skinCol: new Color(0.92f, 0.76f, 0.64f, 1f),
                hairCol: new Color(0.82f, 0.80f, 0.76f, 1f),
                hasHat: true, hasHood: false, hasApron: false);

            GenerateNPC("npc_shopkeeper",
                hatCol: Color.clear,
                shirtCol: new Color(0.28f, 0.54f, 0.34f, 1f),
                skinCol: new Color(0.95f, 0.80f, 0.69f, 1f),
                hairCol: new Color(0.42f, 0.25f, 0.15f, 1f),
                hasHat: false, hasHood: false, hasApron: true);

            GenerateNPC("npc_wanderer",
                hatCol: new Color(0.28f, 0.24f, 0.38f, 1f),
                shirtCol: new Color(0.34f, 0.29f, 0.44f, 1f),
                skinCol: new Color(0.88f, 0.74f, 0.63f, 1f),
                hairCol: new Color(0.22f, 0.18f, 0.22f, 1f),
                hasHat: false, hasHood: true, hasApron: false);

            GenerateNPC("npc_carpenter",
                hatCol: new Color(0.68f, 0.30f, 0.22f, 1f),
                shirtCol: new Color(0.72f, 0.32f, 0.22f, 1f),
                skinCol: new Color(0.89f, 0.71f, 0.57f, 1f),
                hairCol: new Color(0.28f, 0.17f, 0.10f, 1f),
                hasHat: true, hasHood: false, hasApron: true);

            GenerateNPC("npc_baker",
                hatCol: new Color(0.96f, 0.93f, 0.86f, 1f),
                shirtCol: new Color(0.84f, 0.58f, 0.26f, 1f),
                skinCol: new Color(0.94f, 0.79f, 0.68f, 1f),
                hairCol: new Color(0.55f, 0.35f, 0.20f, 1f),
                hasHat: true, hasHood: false, hasApron: true);

            GenerateNPC("npc_herbalist",
                hatCol: Color.clear,
                shirtCol: new Color(0.38f, 0.58f, 0.44f, 1f),
                skinCol: new Color(0.93f, 0.78f, 0.67f, 1f),
                hairCol: new Color(0.76f, 0.42f, 0.22f, 1f),
                hasHat: false, hasHood: false, hasApron: false);

            AssetDatabase.Refresh();
            Debug.Log("<color=green>[VillageSpriteGenerator] Generated all cartoonish 2D village & NPC sprites in Assets/Resources/Village/</color>");
        }

        private static void SaveSprite(Texture2D tex, string name, float ppu = 64f, FilterMode filter = FilterMode.Point)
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
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = filter;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D CreateTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color c)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || c.a <= 0.001f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = c.a + dst.a * (1f - c.a);
            if (outA <= 0.001f) return;
            Color res = (c * c.a + dst * dst.a * (1f - c.a)) / outA;
            res.a = outA;
            tex.SetPixel(x, y, res);
        }

        private static void DrawCircle(Texture2D tex, float cx, float cy, float r, Color fill, float outline = 2.2f)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r - outline - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r + outline + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r - outline - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r + outline + 2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - r;
                    if (d <= 0.7f)
                    {
                        float alpha = Mathf.Clamp01(0.7f - d);
                        Color c = (d > -outline) ? Ink : fill;
                        c.a *= alpha;
                        BlendPixel(tex, x, y, c);
                    }
                }
            }
        }

        private static float RoundedBoxSDF(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
        }

        private static void DrawRoundedRect(Texture2D tex, float cx, float cy, float w, float h, float radius, Color fillTop, Color fillBot, float outline = 2.4f)
        {
            Vector2 half = new Vector2(w * 0.5f, h * 0.5f);
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - half.x - 3));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + half.x + 3));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - half.y - 3));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + half.y + 3));

            for (int y = minY; y <= maxY; y++)
            {
                float t = Mathf.Clamp01((y - (cy - half.y)) / Mathf.Max(1f, h));
                Color grad = Color.Lerp(fillBot, fillTop, t);
                for (int x = minX; x <= maxX; x++)
                {
                    float d = RoundedBoxSDF(new Vector2(x - cx, y - cy), half, radius);
                    if (d <= 0.75f)
                    {
                        float alpha = Mathf.Clamp01(0.75f - d);
                        Color c = (outline > 0f && d > -outline) ? Ink : grad;
                        c.a *= alpha;
                        BlendPixel(tex, x, y, c);
                    }
                }
            }
        }

        // ── Ground Tiles ──────────────────────────────────────────────────────
        private static void GenerateGrassTile(string name, Color baseCol, Color tuftCol)
        {
            var tex = CreateTex(64, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.14f, y * 0.14f);
                    tex.SetPixel(x, y, Color.Lerp(baseCol, tuftCol, n * 0.45f));
                }
            // Subtle grass blades
            int[] bx = { 12, 34, 50, 22, 44 };
            int[] by = { 14, 28, 12, 48, 52 };
            for (int i = 0; i < bx.Length; i++)
            {
                tex.SetPixel(bx[i], by[i], tuftCol);
                tex.SetPixel(bx[i], by[i] + 1, tuftCol);
                tex.SetPixel(bx[i] + 1, by[i] + 2, tuftCol);
            }
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateDirtPath(string name, Color baseCol, Color edgeCol)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 32, 58, 58, 12f, baseCol, baseCol * 0.94f, 0f);
            // Soft pebbles
            DrawCircle(tex, 18, 22, 3.2f, edgeCol, 0f);
            DrawCircle(tex, 44, 42, 2.8f, edgeCol, 0f);
            DrawCircle(tex, 38, 16, 2.0f, edgeCol * 1.1f, 0f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateStonePlaza(string name, Color stoneA, Color stoneB)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 32, 62, 62, 6f, stoneB * 0.85f, stoneB * 0.80f, 0f);
            DrawRoundedRect(tex, 17, 17, 26, 26, 5f, stoneA, stoneB, 1.4f);
            DrawRoundedRect(tex, 47, 17, 26, 26, 5f, stoneA * 0.96f, stoneB, 1.4f);
            DrawRoundedRect(tex, 17, 47, 26, 26, 5f, stoneA * 0.96f, stoneB, 1.4f);
            DrawRoundedRect(tex, 47, 47, 26, 26, 5f, stoneA, stoneB, 1.4f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateWoodFloor(string name, Color plankA, Color plankB)
        {
            var tex = CreateTex(64, 64);
            for (int y = 0; y < 64; y++)
            {
                bool seam = (y % 16 == 0);
                Color c = seam ? Ink * 0.9f : ((y / 16) % 2 == 0 ? plankA : plankB);
                for (int x = 0; x < 64; x++)
                {
                    if ((x == 32 && (y / 16) % 2 == 0) || (x == 16 && (y / 16) % 2 == 1))
                        tex.SetPixel(x, y, Ink * 0.8f);
                    else
                        tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateInteriorWall(string name, Color beamCol, Color plasterCol)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 32, 64, 64, 0f, plasterCol, plasterCol * 0.92f, 0f);
            DrawRoundedRect(tex, 32, 6, 64, 12, 0f, beamCol, beamCol * 0.85f, 1.5f);
            DrawRoundedRect(tex, 32, 58, 64, 12, 0f, beamCol, beamCol * 0.85f, 1.5f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        // ── Buildings ─────────────────────────────────────────────────────────
        private static void GenerateHouse(string name, Color roofTop, Color roofBot, Color wallTop, Color wallBot, Color trimCol,
            bool hasAwning, bool hasChimney, Color awningColA, Color awningColB)
        {
            var tex = CreateTex(256, 224);

            // Ground shadow
            DrawRoundedRect(tex, 128, 20, 214, 24, 10f, new Color(0, 0, 0, 0.25f), new Color(0, 0, 0, 0.25f), 0f);

            // Chimney
            if (hasChimney)
                DrawRoundedRect(tex, 186, 178, 28, 48, 4f, new Color(0.55f, 0.36f, 0.30f, 1f), new Color(0.42f, 0.26f, 0.22f, 1f), 2.8f);

            // Main Walls
            DrawRoundedRect(tex, 128, 72, 196, 104, 10f, wallTop, wallBot, 3.2f);
            // Wooden trim base
            DrawRoundedRect(tex, 128, 28, 196, 18, 4f, trimCol, trimCol * 0.85f, 2.5f);

            // Door
            DrawRoundedRect(tex, 128, 52, 42, 62, 8f, trimCol * 1.1f, trimCol * 0.85f, 2.8f);
            DrawCircle(tex, 141, 50, 3.5f, new Color(0.92f, 0.72f, 0.24f, 1f), 1.2f);

            // Windows
            Color winGlass = new Color(0.65f, 0.84f, 0.92f, 1f);
            DrawRoundedRect(tex, 70, 68, 34, 34, 6f, winGlass, winGlass * 0.8f, 2.5f);
            DrawRoundedRect(tex, 186, 68, 34, 34, 6f, winGlass, winGlass * 0.8f, 2.5f);

            // Awning for General Store
            if (hasAwning)
            {
                for (int i = 0; i < 6; i++)
                {
                    float ax = 58 + i * 28;
                    DrawRoundedRect(tex, ax, 96, 28, 24, 4f, i % 2 == 0 ? awningColA : awningColB, i % 2 == 0 ? awningColA * 0.85f : awningColB * 0.9f, 2f);
                }
            }

            // Pitched Roof (rounded trapezoid feel via layered rounded rects)
            DrawRoundedRect(tex, 128, 144, 224, 66, 16f, roofTop, roofBot, 3.2f);
            DrawRoundedRect(tex, 128, 174, 180, 40, 14f, roofTop * 1.06f, roofTop, 3.0f);

            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        // ── Props ─────────────────────────────────────────────────────────────
        private static void GenerateTree(string name)
        {
            var tex = CreateTex(128, 144);
            DrawRoundedRect(tex, 64, 16, 48, 14, 7f, new Color(0, 0, 0, 0.25f), new Color(0, 0, 0, 0.25f), 0f);
            DrawRoundedRect(tex, 64, 38, 24, 46, 6f, new Color(0.50f, 0.32f, 0.18f, 1f), new Color(0.36f, 0.22f, 0.12f, 1f), 2.5f);
            DrawCircle(tex, 44, 82, 26f, new Color(0.24f, 0.45f, 0.26f, 1f), 2.5f);
            DrawCircle(tex, 84, 82, 26f, new Color(0.24f, 0.45f, 0.26f, 1f), 2.5f);
            DrawCircle(tex, 64, 102, 30f, new Color(0.32f, 0.56f, 0.32f, 1f), 2.5f);
            DrawCircle(tex, 64, 82, 28f, new Color(0.29f, 0.52f, 0.30f, 1f), 0f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateBush(string name)
        {
            var tex = CreateTex(64, 64);
            DrawCircle(tex, 22, 28, 14f, new Color(0.24f, 0.46f, 0.26f, 1f), 2.2f);
            DrawCircle(tex, 42, 28, 14f, new Color(0.24f, 0.46f, 0.26f, 1f), 2.2f);
            DrawCircle(tex, 32, 36, 16f, new Color(0.32f, 0.56f, 0.33f, 1f), 2.2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateFlowerPatch(string name)
        {
            var tex = CreateTex(64, 64);
            DrawCircle(tex, 20, 22, 6f, new Color(0.95f, 0.80f, 0.28f, 1f), 1.6f);
            DrawCircle(tex, 42, 34, 6f, new Color(0.92f, 0.48f, 0.46f, 1f), 1.6f);
            DrawCircle(tex, 24, 44, 5.5f, new Color(0.96f, 0.92f, 0.78f, 1f), 1.6f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateFenceH(string name)
        {
            var tex = CreateTex(64, 64);
            Color woodA = new Color(0.62f, 0.42f, 0.24f, 1f);
            Color woodB = new Color(0.48f, 0.31f, 0.17f, 1f);
            DrawRoundedRect(tex, 32, 36, 62, 10, 3f, woodA, woodB, 2f);
            DrawRoundedRect(tex, 32, 20, 62, 10, 3f, woodA, woodB, 2f);
            DrawRoundedRect(tex, 10, 28, 12, 38, 3f, woodA, woodB, 2f);
            DrawRoundedRect(tex, 54, 28, 12, 38, 3f, woodA, woodB, 2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateFenceV(string name)
        {
            var tex = CreateTex(64, 64);
            Color woodA = new Color(0.62f, 0.42f, 0.24f, 1f);
            Color woodB = new Color(0.48f, 0.31f, 0.17f, 1f);
            DrawRoundedRect(tex, 32, 32, 14, 62, 4f, woodA, woodB, 2.2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateWell(string name)
        {
            var tex = CreateTex(96, 96);
            DrawCircle(tex, 48, 34, 26f, new Color(0.62f, 0.58f, 0.52f, 1f), 2.5f);
            DrawCircle(tex, 48, 36, 17f, new Color(0.24f, 0.48f, 0.62f, 1f), 2.0f);
            DrawRoundedRect(tex, 26, 56, 8, 34, 2f, new Color(0.52f, 0.34f, 0.20f, 1f), new Color(0.40f, 0.25f, 0.14f, 1f), 2f);
            DrawRoundedRect(tex, 70, 56, 8, 34, 2f, new Color(0.52f, 0.34f, 0.20f, 1f), new Color(0.40f, 0.25f, 0.14f, 1f), 2f);
            DrawRoundedRect(tex, 48, 76, 62, 18, 6f, new Color(0.72f, 0.34f, 0.22f, 1f), new Color(0.56f, 0.24f, 0.16f, 1f), 2.5f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateNoticeBoard(string name)
        {
            var tex = CreateTex(96, 96);
            DrawRoundedRect(tex, 24, 34, 10, 48, 3f, new Color(0.46f, 0.29f, 0.17f, 1f), new Color(0.35f, 0.22f, 0.12f, 1f), 2.2f);
            DrawRoundedRect(tex, 72, 34, 10, 48, 3f, new Color(0.46f, 0.29f, 0.17f, 1f), new Color(0.35f, 0.22f, 0.12f, 1f), 2.2f);
            DrawRoundedRect(tex, 48, 56, 66, 44, 6f, new Color(0.62f, 0.42f, 0.25f, 1f), new Color(0.48f, 0.31f, 0.18f, 1f), 2.5f);
            DrawRoundedRect(tex, 34, 58, 20, 24, 2f, new Color(0.96f, 0.92f, 0.82f, 1f), new Color(0.88f, 0.82f, 0.70f, 1f), 1.5f);
            DrawRoundedRect(tex, 60, 54, 22, 20, 2f, new Color(0.96f, 0.92f, 0.82f, 1f), new Color(0.88f, 0.82f, 0.70f, 1f), 1.5f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateSignpost(string name)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 22, 10, 32, 2f, new Color(0.46f, 0.29f, 0.17f, 1f), new Color(0.35f, 0.22f, 0.12f, 1f), 2f);
            DrawRoundedRect(tex, 32, 42, 42, 18, 4f, new Color(0.70f, 0.50f, 0.30f, 1f), new Color(0.56f, 0.38f, 0.22f, 1f), 2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateBench(string name)
        {
            var tex = CreateTex(96, 64);
            DrawRoundedRect(tex, 48, 32, 68, 22, 5f, new Color(0.64f, 0.43f, 0.25f, 1f), new Color(0.50f, 0.33f, 0.18f, 1f), 2.2f);
            DrawRoundedRect(tex, 20, 18, 10, 12, 2f, new Color(0.36f, 0.22f, 0.12f, 1f), new Color(0.28f, 0.17f, 0.09f, 1f), 1.8f);
            DrawRoundedRect(tex, 76, 18, 10, 12, 2f, new Color(0.36f, 0.22f, 0.12f, 1f), new Color(0.28f, 0.17f, 0.09f, 1f), 1.8f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateLantern(string name)
        {
            var tex = CreateTex(64, 80);
            DrawRoundedRect(tex, 32, 28, 8, 42, 2f, new Color(0.28f, 0.26f, 0.26f, 1f), new Color(0.20f, 0.18f, 0.18f, 1f), 2f);
            DrawRoundedRect(tex, 32, 56, 18, 18, 4f, new Color(0.98f, 0.82f, 0.36f, 1f), new Color(0.90f, 0.62f, 0.20f, 1f), 2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateCrateBarrel(string name)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 32, 34, 34, 6f, new Color(0.62f, 0.42f, 0.24f, 1f), new Color(0.46f, 0.30f, 0.16f, 1f), 2.2f);
            DrawRoundedRect(tex, 32, 32, 26, 6, 2f, new Color(0.38f, 0.24f, 0.12f, 1f), new Color(0.38f, 0.24f, 0.12f, 1f), 0f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        // ── Interior Furniture ────────────────────────────────────────────────
        private static void GenerateBed(string name)
        {
            var tex = CreateTex(96, 128);
            DrawRoundedRect(tex, 48, 64, 64, 96, 10f, new Color(0.52f, 0.33f, 0.18f, 1f), new Color(0.38f, 0.23f, 0.12f, 1f), 2.5f);
            DrawRoundedRect(tex, 48, 92, 50, 22, 6f, new Color(0.96f, 0.94f, 0.88f, 1f), new Color(0.88f, 0.84f, 0.76f, 1f), 2f);
            DrawRoundedRect(tex, 48, 50, 54, 56, 8f, new Color(0.30f, 0.52f, 0.34f, 1f), new Color(0.22f, 0.40f, 0.26f, 1f), 2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateChest(string name)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 30, 44, 32, 6f, new Color(0.60f, 0.38f, 0.20f, 1f), new Color(0.44f, 0.27f, 0.14f, 1f), 2.4f);
            DrawRoundedRect(tex, 32, 34, 44, 6, 2f, new Color(0.90f, 0.72f, 0.24f, 1f), new Color(0.75f, 0.56f, 0.16f, 1f), 1.2f);
            DrawCircle(tex, 32, 29, 4f, new Color(0.95f, 0.82f, 0.36f, 1f), 1.2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateRug(string name)
        {
            var tex = CreateTex(128, 96);
            DrawRoundedRect(tex, 64, 48, 112, 76, 10f, new Color(0.72f, 0.30f, 0.24f, 1f), new Color(0.58f, 0.22f, 0.18f, 1f), 2.2f);
            DrawRoundedRect(tex, 64, 48, 86, 54, 6f, new Color(0.92f, 0.74f, 0.34f, 1f), new Color(0.82f, 0.62f, 0.24f, 1f), 1.5f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateDoorMat(string name)
        {
            var tex = CreateTex(64, 48);
            DrawRoundedRect(tex, 32, 24, 52, 32, 6f, new Color(0.76f, 0.60f, 0.38f, 1f), new Color(0.62f, 0.47f, 0.28f, 1f), 2f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateFireplace(string name)
        {
            var tex = CreateTex(128, 96);
            Color stoneA = new Color(0.58f, 0.54f, 0.48f, 1f);
            Color stoneB = new Color(0.44f, 0.40f, 0.35f, 1f);
            // Chimney & hearth body
            DrawRoundedRect(tex, 64, 52, 88, 76, 8f, stoneA, stoneB, 2.5f);
            // Wood mantel
            DrawRoundedRect(tex, 64, 62, 98, 14, 4f, new Color(0.56f, 0.36f, 0.20f, 1f), new Color(0.42f, 0.26f, 0.14f, 1f), 2.2f);
            // Firebox
            DrawRoundedRect(tex, 64, 30, 50, 36, 8f, new Color(0.18f, 0.12f, 0.10f, 1f), new Color(0.12f, 0.08f, 0.06f, 1f), 2f);
            // Warm glowing flames
            DrawCircle(tex, 64, 24, 13f, new Color(0.95f, 0.48f, 0.16f, 1f), 0f);
            DrawCircle(tex, 64, 26, 8f, new Color(0.98f, 0.82f, 0.28f, 1f), 0f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateWoodTable(string name)
        {
            var tex = CreateTex(96, 80);
            Color woodA = new Color(0.64f, 0.43f, 0.24f, 1f);
            Color woodB = new Color(0.48f, 0.31f, 0.17f, 1f);
            // Legs
            DrawRoundedRect(tex, 22, 16, 10, 18, 2f, woodB, woodB * 0.8f, 1.8f);
            DrawRoundedRect(tex, 74, 16, 10, 18, 2f, woodB, woodB * 0.8f, 1.8f);
            // Tabletop
            DrawRoundedRect(tex, 48, 42, 74, 44, 8f, woodA, woodB, 2.4f);
            // Teapot & mug on table
            DrawCircle(tex, 38, 44, 8f, new Color(0.86f, 0.82f, 0.72f, 1f), 1.6f);
            DrawCircle(tex, 58, 40, 6f, new Color(0.30f, 0.54f, 0.36f, 1f), 1.5f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateBookshelf(string name)
        {
            var tex = CreateTex(96, 96);
            Color woodA = new Color(0.54f, 0.35f, 0.19f, 1f);
            Color woodB = new Color(0.38f, 0.24f, 0.12f, 1f);
            DrawRoundedRect(tex, 48, 48, 72, 78, 6f, woodA, woodB, 2.4f);
            DrawRoundedRect(tex, 48, 62, 60, 18, 2f, new Color(0.22f, 0.14f, 0.08f, 1f), new Color(0.18f, 0.11f, 0.06f, 1f), 0f);
            DrawRoundedRect(tex, 48, 34, 60, 18, 2f, new Color(0.22f, 0.14f, 0.08f, 1f), new Color(0.18f, 0.11f, 0.06f, 1f), 0f);
            // Colorful books
            Color[] bookCols = { new Color(0.76f, 0.28f, 0.24f, 1f), new Color(0.28f, 0.52f, 0.34f, 1f), new Color(0.86f, 0.68f, 0.24f, 1f), new Color(0.34f, 0.48f, 0.68f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                DrawRoundedRect(tex, 26 + i * 13, 62, 9, 14, 1f, bookCols[i], bookCols[i] * 0.85f, 1f);
                DrawRoundedRect(tex, 28 + i * 13, 34, 9, 14, 1f, bookCols[(i + 2) % 4], bookCols[(i + 2) % 4] * 0.85f, 1f);
            }
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GeneratePottedPlant(string name)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 18, 22, 18, 4f, new Color(0.74f, 0.38f, 0.24f, 1f), new Color(0.56f, 0.26f, 0.16f, 1f), 2f);
            DrawCircle(tex, 24, 34, 10f, new Color(0.26f, 0.50f, 0.28f, 1f), 1.8f);
            DrawCircle(tex, 40, 34, 10f, new Color(0.26f, 0.50f, 0.28f, 1f), 1.8f);
            DrawCircle(tex, 32, 42, 11f, new Color(0.34f, 0.60f, 0.34f, 1f), 1.8f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateInteriorWindow(string name)
        {
            var tex = CreateTex(64, 64);
            DrawRoundedRect(tex, 32, 32, 46, 40, 6f, new Color(0.46f, 0.29f, 0.17f, 1f), new Color(0.36f, 0.22f, 0.12f, 1f), 2.2f);
            DrawRoundedRect(tex, 32, 32, 34, 28, 3f, new Color(0.72f, 0.88f, 0.96f, 1f), new Color(0.58f, 0.78f, 0.90f, 1f), 1.5f);
            DrawRoundedRect(tex, 32, 32, 4, 28, 0f, new Color(0.46f, 0.29f, 0.17f, 1f), new Color(0.46f, 0.29f, 0.17f, 1f), 0f);
            DrawRoundedRect(tex, 32, 32, 34, 4, 0f, new Color(0.46f, 0.29f, 0.17f, 1f), new Color(0.46f, 0.29f, 0.17f, 1f), 0f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        private static void GenerateExitDoorArch(string name)
        {
            var tex = CreateTex(80, 64);
            // Warm doormat + wooden threshold
            DrawRoundedRect(tex, 40, 26, 62, 36, 8f, new Color(0.82f, 0.64f, 0.36f, 1f), new Color(0.68f, 0.50f, 0.24f, 1f), 2.4f);
            // Subtle downward arrow on mat indicating exit
            DrawRoundedRect(tex, 40, 28, 10, 14, 2f, new Color(0.36f, 0.22f, 0.12f, 1f), new Color(0.36f, 0.22f, 0.12f, 1f), 0f);
            DrawCircle(tex, 40, 19, 6f, new Color(0.36f, 0.22f, 0.12f, 1f), 0f);
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }

        // ── NPCs ──────────────────────────────────────────────────────────────
        private static void GenerateNPC(string name, Color hatCol, Color shirtCol, Color skinCol, Color hairCol, bool hasHat, bool hasHood, bool hasApron)
        {
            var tex = CreateTex(64, 80);
            // Shadow
            DrawRoundedRect(tex, 32, 10, 32, 10, 5f, new Color(0, 0, 0, 0.28f), new Color(0, 0, 0, 0.28f), 0f);
            // Body
            DrawRoundedRect(tex, 32, 28, 28, 28, 8f, shirtCol, shirtCol * 0.82f, 2.4f);
            if (hasApron)
                DrawRoundedRect(tex, 32, 24, 18, 20, 4f, new Color(0.95f, 0.91f, 0.82f, 1f), new Color(0.86f, 0.80f, 0.70f, 1f), 1.5f);
            // Head
            DrawCircle(tex, 32, 52, 13f, skinCol, 2.4f);
            // Eyes
            DrawCircle(tex, 27, 51, 2.0f, Ink, 0f);
            DrawCircle(tex, 37, 51, 2.0f, Ink, 0f);
            // Hair / Hat / Hood
            if (hasHood)
            {
                DrawCircle(tex, 32, 56, 14f, hatCol, 2.4f);
                DrawCircle(tex, 32, 51, 10f, skinCol, 1.8f);
                DrawCircle(tex, 28, 50, 1.8f, Ink, 0f);
                DrawCircle(tex, 36, 50, 1.8f, Ink, 0f);
            }
            else if (hasHat)
            {
                DrawRoundedRect(tex, 32, 62, 34, 8, 4f, hatCol, hatCol * 0.85f, 2.0f);
                DrawRoundedRect(tex, 32, 68, 20, 10, 5f, hatCol * 1.05f, hatCol * 0.9f, 2.0f);
            }
            else
            {
                DrawRoundedRect(tex, 32, 62, 24, 10, 5f, hairCol, hairCol * 0.85f, 2.0f);
            }
            tex.Apply();
            SaveSprite(tex, name, 64f);
        }
    }
}
#endif
