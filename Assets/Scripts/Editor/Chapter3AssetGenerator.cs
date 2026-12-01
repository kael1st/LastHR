#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Generates stylized pixel-art sprites and ScriptableObject items for Chapter 3:
    /// - Fertilizer bags (Basic & Deluxe)
    /// - Soil quality nutrient overlays (Rich & Pristine)
    /// - Crop quality star badges (Silver & Gold)
    /// - Raccoon Raider animation frames (Idle, Walk 0..3, Steal 0..1, Flee 0..1, Alert, Loot)
    /// - ScriptableObjects: BasicFertilizer.asset & DeluxeFertilizer.asset
    /// </summary>
    [InitializeOnLoad]
    public static class Chapter3AssetGenerator
    {
        public const string CH3_DIR = "Assets/Resources/Chapter3";
        public const string UI_DIR = "Assets/Resources/UI";
        public const string ITEMS_DIR = "Assets/ScriptableObjects/Items";

        private static readonly Color Ink = new Color(0.15f, 0.10f, 0.08f, 1f);

        static Chapter3AssetGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists($"{CH3_DIR}/raccoon_walk_0.png") ||
                    !File.Exists($"{CH3_DIR}/fertilizer_deluxe.png") ||
                    !File.Exists($"{UI_DIR}/quality_gold.png") ||
                    !File.Exists($"{ITEMS_DIR}/BasicFertilizer.asset"))
                {
                    GenerateAll();
                }
            };
        }

        [MenuItem("Last Harvest/Generate Chapter 3 Assets")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(CH3_DIR)) Directory.CreateDirectory(CH3_DIR);
            if (!Directory.Exists(UI_DIR)) Directory.CreateDirectory(UI_DIR);
            if (!Directory.Exists(ITEMS_DIR)) Directory.CreateDirectory(ITEMS_DIR);

            // 1. Fertilizer Icons
            GenerateFertilizerBag(CH3_DIR, "fertilizer_basic", isDeluxe: false);
            GenerateFertilizerBag(CH3_DIR, "fertilizer_deluxe", isDeluxe: true);

            // 2. Soil Quality Overlays
            GenerateSoilOverlay(CH3_DIR, "soil_overlay_rich", isPristine: false);
            GenerateSoilOverlay(CH3_DIR, "soil_overlay_pristine", isPristine: true);

            // 3. Crop Quality Star Badges (UI)
            GenerateQualityStar(UI_DIR, "quality_silver", isGold: false);
            GenerateQualityStar(UI_DIR, "quality_gold", isGold: true);

            // 4. Raccoon Animation Sprites
            GenerateRaccoonIdle(CH3_DIR, "raccoon_idle_0", frame: 0);
            GenerateRaccoonIdle(CH3_DIR, "raccoon_idle_1", frame: 1);
            GenerateRaccoonWalk(CH3_DIR, "raccoon_walk_0", frame: 0);
            GenerateRaccoonWalk(CH3_DIR, "raccoon_walk_1", frame: 1);
            GenerateRaccoonWalk(CH3_DIR, "raccoon_walk_2", frame: 2);
            GenerateRaccoonWalk(CH3_DIR, "raccoon_walk_3", frame: 3);
            GenerateRaccoonSteal(CH3_DIR, "raccoon_steal_0", frame: 0);
            GenerateRaccoonSteal(CH3_DIR, "raccoon_steal_1", frame: 1);
            GenerateRaccoonFlee(CH3_DIR, "raccoon_flee_0", frame: 0);
            GenerateRaccoonFlee(CH3_DIR, "raccoon_flee_1", frame: 1);
            GenerateAlertBubble(CH3_DIR, "raccoon_alert");
            GenerateLootIcon(CH3_DIR, "raccoon_loot");

            AssetDatabase.Refresh();

            // 5. Create/Update Fertilizer ScriptableObjects
            CreateFertilizerAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green>[Chapter3AssetGenerator] Generated all Chapter 3 sprites and Fertilizer assets!</color>");
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Texture Helpers
        // ─────────────────────────────────────────────────────────────────────────

        private static Texture2D CreateTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            return tex;
        }

        private static void SaveSprite(Texture2D tex, string dir, string name, int ppu = 32)
        {
            tex.Apply();
            string path = $"{dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static void SetPx(Texture2D tex, int x, int y, Color col)
        {
            if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                tex.SetPixel(x, y, col);
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    SetPx(tex, x, y, col);
        }

        private static void FillCircle(Texture2D tex, float cx, float cy, float r, Color col)
        {
            int minX = Mathf.FloorToInt(cx - r);
            int maxX = Mathf.CeilToInt(cx + r);
            int minY = Mathf.FloorToInt(cy - r);
            int maxY = Mathf.CeilToInt(cy + r);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= r)
                        SetPx(tex, x, y, col);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  1. Fertilizer Bags (32x32)
        // ─────────────────────────────────────────────────────────────────────────

        private static void GenerateFertilizerBag(string dir, string name, bool isDeluxe)
        {
            var tex = CreateTex(32, 32);
            Color bagOuter = isDeluxe ? new Color(0.28f, 0.22f, 0.44f) : new Color(0.64f, 0.48f, 0.30f);
            Color bagInner = isDeluxe ? new Color(0.40f, 0.32f, 0.62f) : new Color(0.76f, 0.60f, 0.40f);
            Color trim     = isDeluxe ? new Color(1.00f, 0.80f, 0.18f) : new Color(0.32f, 0.68f, 0.25f);
            Color emblem   = isDeluxe ? new Color(1.00f, 0.90f, 0.35f) : new Color(0.45f, 0.88f, 0.32f);

            // Outline & sack body
            FillRect(tex, 7, 3, 24, 21, Ink);
            FillRect(tex, 9, 21, 22, 26, Ink);
            FillRect(tex, 8, 4, 23, 20, bagOuter);
            FillRect(tex, 9, 5, 22, 19, bagInner);

            // Tied top
            FillRect(tex, 10, 22, 21, 25, bagInner);
            FillRect(tex, 10, 21, 21, 22, trim); // Ribbon/rope

            // Gold/Green border band
            FillRect(tex, 8, 6, 23, 7, trim);

            // Center emblem (leaf or star)
            if (isDeluxe)
            {
                // Golden star emblem
                FillCircle(tex, 16, 13, 3.2f, Ink);
                FillCircle(tex, 16, 13, 2.3f, emblem);
                SetPx(tex, 16, 17, emblem);
                SetPx(tex, 16, 9, emblem);
                SetPx(tex, 12, 13, emblem);
                SetPx(tex, 20, 13, emblem);
                // Sparkles
                SetPx(tex, 6, 25, emblem);
                SetPx(tex, 25, 24, emblem);
                SetPx(tex, 26, 10, emblem);
            }
            else
            {
                // Green leaf emblem
                FillCircle(tex, 16, 13, 3.0f, Ink);
                FillCircle(tex, 16, 13, 2.2f, trim);
                SetPx(tex, 15, 14, emblem);
                SetPx(tex, 16, 14, emblem);
                SetPx(tex, 17, 15, emblem);
                SetPx(tex, 14, 11, Ink);
            }

            SaveSprite(tex, dir, name, 32);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  2. Soil Quality Overlays (32x32)
        // ─────────────────────────────────────────────────────────────────────────

        private static void GenerateSoilOverlay(string dir, string name, bool isPristine)
        {
            var tex = CreateTex(32, 32);
            Color c1 = isPristine ? new Color(1.00f, 0.85f, 0.25f, 0.90f) : new Color(0.45f, 0.85f, 0.35f, 0.85f);
            Color c2 = isPristine ? new Color(1.00f, 0.96f, 0.65f, 0.95f) : new Color(0.68f, 0.95f, 0.50f, 0.80f);

            int[,] pts = new int[,]
            {
                {5, 6}, {11, 4}, {22, 7}, {27, 5},
                {7, 14}, {15, 11}, {24, 15}, {19, 20},
                {6, 24}, {13, 26}, {26, 25}, {10, 19}
            };

            for (int i = 0; i < pts.GetLength(0); i++)
            {
                int x = pts[i, 0];
                int y = pts[i, 1];
                Color col = (i % 2 == 0) ? c1 : c2;
                SetPx(tex, x, y, col);
                SetPx(tex, x + 1, y, col);
                if (isPristine && i % 3 == 0)
                {
                    SetPx(tex, x, y + 1, c2);
                    SetPx(tex, x, y - 1, c2);
                }
            }

            SaveSprite(tex, dir, name, 32);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  3. Quality Star Badges (16x16)
        // ─────────────────────────────────────────────────────────────────────────

        private static void GenerateQualityStar(string dir, string name, bool isGold)
        {
            var tex = CreateTex(16, 16);
            Color fill = isGold ? new Color(1.00f, 0.82f, 0.14f) : new Color(0.76f, 0.86f, 0.96f);
            Color hi   = isGold ? new Color(1.00f, 0.97f, 0.65f) : new Color(0.95f, 0.98f, 1.00f);

            // Simple crisp 5-point pixel star
            int[] rows = new int[]
            {
                0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,
                0,0,1,1,0,0,0,0,0,0,0,0,1,1,0,0,
                0,0,1,2,1,0,0,0,0,0,0,1,2,1,0,0,
                0,0,0,1,2,1,1,1,1,1,1,2,1,0,0,0,
                0,0,0,1,2,2,2,2,2,2,2,2,1,0,0,0,
                0,0,0,0,1,2,2,2,2,2,2,1,0,0,0,0,
                0,0,0,0,1,2,2,3,3,2,2,1,0,0,0,0,
                0,1,1,1,1,2,3,3,3,3,2,1,1,1,1,0,
                0,0,1,2,2,2,2,3,3,2,2,2,2,1,0,0,
                0,0,0,0,1,1,2,2,2,2,1,1,0,0,0,0,
                0,0,0,0,0,1,2,3,3,2,1,0,0,0,0,0,
                0,0,0,0,0,0,1,2,2,1,0,0,0,0,0,0,
                0,0,0,0,0,0,1,3,3,1,0,0,0,0,0,0,
                0,0,0,0,0,0,0,1,1,0,0,0,0,0,0,0,
                0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,
                0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0
            };

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int v = rows[y * 16 + x];
                    if (v == 1) SetPx(tex, x, y, Ink);
                    else if (v == 2) SetPx(tex, x, y, fill);
                    else if (v == 3) SetPx(tex, x, y, hi);
                }
            }

            SaveSprite(tex, dir, name, 16);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  4. Raccoon Pixel Art & Animation Frames (32x32)
        // ─────────────────────────────────────────────────────────────────────────

        private static void DrawRaccoonBase(
            Texture2D tex,
            int bodyOffsetY,
            int headOffsetX,
            int headOffsetY,
            int tailOffsetY,
            int legOffsetA,
            int legOffsetB,
            bool leanForward,
            bool wideEyes,
            bool carryingBag)
        {
            Color furDark  = new Color(0.32f, 0.34f, 0.38f);
            Color furMid   = new Color(0.54f, 0.56f, 0.60f);
            Color furLight = new Color(0.84f, 0.85f, 0.88f);
            Color mask     = new Color(0.14f, 0.14f, 0.18f);
            Color eyeCol   = wideEyes ? new Color(1f, 0.96f, 0.45f) : new Color(0.95f, 0.95f, 0.95f);

            // Soft ground shadow
            FillCircle(tex, 16, 4, 6.5f, new Color(0f, 0f, 0f, 0.25f));

            // Striped tail (left side)
            int tx = leanForward ? 4 : 5;
            int ty = 10 + tailOffsetY;
            FillCircle(tex, tx + 2, ty + 1, 3.8f, Ink);
            FillCircle(tex, tx - 1, ty + 3, 3.2f, Ink);
            FillCircle(tex, tx + 2, ty + 1, 2.8f, furMid);
            FillCircle(tex, tx - 1, ty + 3, 2.2f, furDark);
            FillRect(tex, tx, ty + 1, tx + 2, ty + 2, mask);
            FillRect(tex, tx - 2, ty + 3, tx, ty + 4, furLight);

            // Legs
            int ly = 5;
            FillRect(tex, 10, ly + legOffsetA, 13, ly + 4 + legOffsetA, Ink);
            FillRect(tex, 11, ly + legOffsetA, 12, ly + 3 + legOffsetA, furDark);
            FillRect(tex, 19, ly + legOffsetB, 22, ly + 4 + legOffsetB, Ink);
            FillRect(tex, 20, ly + legOffsetB, 21, ly + 3 + legOffsetB, furDark);

            // Plump body
            int bx = leanForward ? 16 : 15;
            int by = 11 + bodyOffsetY;
            FillCircle(tex, bx, by, 6.6f, Ink);
            FillCircle(tex, bx, by, 5.5f, furMid);
            FillCircle(tex, bx + 1, by - 1, 3.6f, furLight); // Belly

            // Head
            int hx = (leanForward ? 20 : 17) + headOffsetX;
            int hy = (leanForward ? 15 : 18) + headOffsetY + bodyOffsetY;
            FillCircle(tex, hx, hy, 5.8f, Ink);
            // Ears
            FillRect(tex, hx - 5, hy + 3, hx - 2, hy + 6, Ink);
            FillRect(tex, hx + 2, hy + 3, hx + 5, hy + 6, Ink);
            SetPx(tex, hx - 3, hy + 4, furLight);
            SetPx(tex, hx + 3, hy + 4, furLight);

            FillCircle(tex, hx, hy, 4.8f, furMid);
            // Bandit mask
            FillRect(tex, hx - 4, hy - 1, hx + 4, hy + 2, mask);
            // Snout
            FillCircle(tex, hx + 1, hy - 2, 2.2f, furLight);
            SetPx(tex, hx + 2, hy - 2, Ink); // Nose
            // Eyes
            SetPx(tex, hx - 2, hy + 1, eyeCol);
            SetPx(tex, hx + 2, hy + 1, eyeCol);
            if (wideEyes)
            {
                SetPx(tex, hx - 2, hy + 2, eyeCol);
                SetPx(tex, hx + 2, hy + 2, eyeCol);
            }

            // Optional stolen loot bag over shoulder
            if (carryingBag)
            {
                FillCircle(tex, 12, 16 + bodyOffsetY, 3.6f, Ink);
                FillCircle(tex, 12, 16 + bodyOffsetY, 2.7f, new Color(0.82f, 0.64f, 0.36f));
                SetPx(tex, 12, 19 + bodyOffsetY, new Color(0.35f, 0.80f, 0.30f)); // Leaf poking out
            }
        }

        private static void GenerateRaccoonIdle(string dir, string name, int frame)
        {
            var tex = CreateTex(32, 32);
            DrawRaccoonBase(tex,
                bodyOffsetY: frame == 1 ? 1 : 0,
                headOffsetX: 0,
                headOffsetY: 0,
                tailOffsetY: frame == 1 ? 1 : 0,
                legOffsetA: 0,
                legOffsetB: 0,
                leanForward: false,
                wideEyes: false,
                carryingBag: false);
            SaveSprite(tex, dir, name, 32);
        }

        private static void GenerateRaccoonWalk(string dir, string name, int frame)
        {
            var tex = CreateTex(32, 32);
            int legA = (frame == 0) ? 2 : (frame == 2 ? -1 : 0);
            int legB = (frame == 2) ? 2 : (frame == 0 ? -1 : 0);
            int bob  = (frame % 2 == 1) ? 1 : 0;
            DrawRaccoonBase(tex,
                bodyOffsetY: bob,
                headOffsetX: 1,
                headOffsetY: 0,
                tailOffsetY: (frame % 2 == 0) ? 1 : -1,
                legOffsetA: legA,
                legOffsetB: legB,
                leanForward: false,
                wideEyes: false,
                carryingBag: false);
            SaveSprite(tex, dir, name, 32);
        }

        private static void GenerateRaccoonSteal(string dir, string name, int frame)
        {
            var tex = CreateTex(32, 32);
            DrawRaccoonBase(tex,
                bodyOffsetY: frame == 0 ? 0 : -1,
                headOffsetX: frame == 1 ? 1 : 0,
                headOffsetY: frame == 1 ? -1 : 0,
                tailOffsetY: frame == 0 ? 2 : 0,
                legOffsetA: 0,
                legOffsetB: frame == 1 ? 1 : 0,
                leanForward: true,
                wideEyes: false,
                carryingBag: false);
            SaveSprite(tex, dir, name, 32);
        }

        private static void GenerateRaccoonFlee(string dir, string name, int frame)
        {
            var tex = CreateTex(32, 32);
            DrawRaccoonBase(tex,
                bodyOffsetY: frame == 0 ? 1 : 2,
                headOffsetX: 0,
                headOffsetY: 1,
                tailOffsetY: frame == 0 ? 2 : 0,
                legOffsetA: frame == 0 ? 2 : -1,
                legOffsetB: frame == 1 ? 2 : -1,
                leanForward: false,
                wideEyes: true,
                carryingBag: true);
            SaveSprite(tex, dir, name, 32);
        }

        private static void GenerateAlertBubble(string dir, string name)
        {
            var tex = CreateTex(16, 16);
            FillCircle(tex, 8, 8, 6.5f, Ink);
            FillCircle(tex, 8, 8, 5.4f, new Color(0.95f, 0.24f, 0.20f));
            FillRect(tex, 7, 7, 8, 12, Color.white);
            FillRect(tex, 7, 4, 8, 5, Color.white);
            SaveSprite(tex, dir, name, 16);
        }

        private static void GenerateLootIcon(string dir, string name)
        {
            var tex = CreateTex(16, 16);
            FillCircle(tex, 8, 7, 5.2f, Ink);
            FillCircle(tex, 8, 7, 4.1f, new Color(0.84f, 0.64f, 0.36f));
            FillRect(tex, 6, 11, 9, 13, new Color(0.32f, 0.78f, 0.28f));
            SaveSprite(tex, dir, name, 16);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  5. Fertilizer ScriptableObjects
        // ─────────────────────────────────────────────────────────────────────────

        private static void CreateFertilizerAssets()
        {
            CreateOrUpdateFertilizer(
                assetPath: $"{ITEMS_DIR}/BasicFertilizer.asset",
                id: "fertilizer_basic",
                displayName: "Basic Fertilizer",
                description: "Enriches tilled soil to Rich quality. Harvested crops become ★ Silver Quality (+35% sell value) and grow 15% faster!",
                rarity: RarityTier.Common,
                buyPrice: 15,
                sellPrice: 7,
                soilQuality: SoilQuality.Rich,
                iconPath: $"{CH3_DIR}/fertilizer_basic.png"
            );

            CreateOrUpdateFertilizer(
                assetPath: $"{ITEMS_DIR}/DeluxeFertilizer.asset",
                id: "fertilizer_deluxe",
                displayName: "Deluxe Fertilizer",
                description: "Premium golden compost! Upgrades tilled soil to Pristine quality. Harvested crops become ★★ Gold Quality (+85% sell value) and grow 30% faster!",
                rarity: RarityTier.Rare,
                buyPrice: 35,
                sellPrice: 17,
                soilQuality: SoilQuality.Pristine,
                iconPath: $"{CH3_DIR}/fertilizer_deluxe.png"
            );
        }

        private static void CreateOrUpdateFertilizer(
            string assetPath,
            string id,
            string displayName,
            string description,
            RarityTier rarity,
            int buyPrice,
            int sellPrice,
            SoilQuality soilQuality,
            string iconPath)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, assetPath);
            }

            item.id = id;
            item.displayName = displayName;
            item.description = description;
            item.itemType = ItemType.Fertilizer;
            item.toolType = ToolType.None;
            item.rarity = rarity;
            item.buyPrice = buyPrice;
            item.sellPrice = sellPrice;
            item.maxStack = 99;
            item.fertilizerQuality = soilQuality;
            item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);

            EditorUtility.SetDirty(item);
        }
    }
}
#endif
