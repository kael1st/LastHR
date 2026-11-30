#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Builds the Willowbrook Village world, Player's House & Interior, empty Farmland,
    /// NPCs, General Store, Notice Board, and Cartoonish 2D UI modals in SampleScene.
    /// </summary>
    public static class VillageSceneSetup
    {
        private const string ROOT_NAME = "VillageWorld";
        private const string INTERIOR_ROOT_NAME = "PlayerHouseInterior";

        [MenuItem("Last Harvest/Setup Village World & NPCs")]
        public static void SetupVillageInActiveScene()
        {
            VillageSpriteGenerator.GenerateAll();
            VillageNPCDataGenerator.GenerateAll();
            UIThemeGenerator.GenerateAll();

            // Clean up previous village roots
            DestroyIfExists(ROOT_NAME);
            DestroyIfExists(INTERIOR_ROOT_NAME);
            DestroyIfExists("WorldForestBorder");

            GameObject worldRoot = new GameObject(ROOT_NAME);
            GameObject interiorRoot = new GameObject(INTERIOR_ROOT_NAME);
            interiorRoot.transform.position = new Vector3(0f, 40f, 0f);

            Font font = UITheme.GetDefaultFont();

            BuildGroundAndPaths(worldRoot.transform);
            var exteriorSpawn = BuildExteriorBuildingsAndProps(worldRoot.transform, font);
            var interiorSpawn = BuildPlayerHouseInterior(interiorRoot.transform, exteriorSpawn, font);

            // Wire exterior door -> interior spawn
            Transform extDoor = worldRoot.transform.Find("PlayerHouseDoor");
            if (extDoor != null && interiorSpawn != null)
            {
                var portal = extDoor.GetComponent<PortalDoor>();
                if (portal != null)
                {
                    SerializedObject pSo = new SerializedObject(portal);
                    pSo.FindProperty("destinationPoint").objectReferenceValue = interiorSpawn;
                    pSo.FindProperty("destinationLocationName").stringValue = "Your Cottage";
                    pSo.FindProperty("destinationSubtitle").stringValue = "Rest in bed after 7:00 PM or store items in your chest";
                    pSo.ApplyModifiedProperties();
                }
            }

            RepositionStreetVendor();
            SetupNPCs(worldRoot.transform, font);
            FarmingSystem.Village.ForestBorderBuilder.BuildIfNeeded();
            SetupLocationZones(worldRoot.transform);
            SetupVillageUI(font);

            // Spawn player inside their cozy cottage
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                player.transform.position = new Vector3(0f, 39.4f, 0f);
            }

            // Ensure CameraFollow2D has bounds disabled so interior & exterior both work smoothly
            if (Camera.main != null)
            {
                var camFollow = Camera.main.GetComponent<CameraFollow2D>();
                if (camFollow != null)
                {
                    SerializedObject camSo = new SerializedObject(camFollow);
                    var boundsProp = camSo.FindProperty("useBounds");
                    if (boundsProp != null) boundsProp.boolValue = false;
                    camSo.ApplyModifiedProperties();
                }
                if (player != null)
                {
                    Camera.main.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

            Debug.Log("<color=green>[VillageSceneSetup] Willowbrook Village, Player House Interior, NPCs, General Store, and Notice Board built successfully!</color>");
        }

        private static void DestroyIfExists(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null) Object.DestroyImmediate(existing);
        }

        private static Sprite LoadVillageSprite(string name) => Resources.Load<Sprite>($"Village/{name}");

        private static void BuildGroundAndPaths(Transform parent)
        {
            GameObject groundRoot = new GameObject("Ground");
            groundRoot.transform.SetParent(parent, false);

            Sprite grass = LoadVillageSprite("grass_meadow");
            Sprite dirt = LoadVillageSprite("dirt_path");
            Sprite plaza = LoadVillageSprite("stone_plaza");

            // Meadow backdrop (-16..18, -10..12)
            for (int x = -16; x <= 18; x++)
            {
                for (int y = -10; y <= 12; y++)
                {
                    CreateTile(groundRoot.transform, "Grass", grass, new Vector3(x, y, 0f), -10000);
                }
            }

            // Dirt paths connecting Player House (-9,2) -> Farmland Gate (-6,0) -> Square (2,0) -> Store (10,2) & Carpenter (10,-5)
            for (int x = -9; x <= 10; x++)
            {
                CreateTile(groundRoot.transform, "Path", dirt, new Vector3(x, 0f, 0f), -9990);
                CreateTile(groundRoot.transform, "Path", dirt, new Vector3(x, 1f, 0f), -9990);
            }
            // Path up to Player's House door (-9, 2)
            CreateTile(groundRoot.transform, "Path", dirt, new Vector3(-9f, 2f, 0f), -9990);
            // Path into Farmland gate (-6, -1..-2)
            CreateTile(groundRoot.transform, "Path", dirt, new Vector3(-5f, -1f, 0f), -9990);
            CreateTile(groundRoot.transform, "Path", dirt, new Vector3(-5f, -2f, 0f), -9990);
            // Path north to cottages
            for (int y = 2; y <= 5; y++)
                CreateTile(groundRoot.transform, "Path", dirt, new Vector3(2f, y, 0f), -9990);
            for (int x = -2; x <= 5; x++)
                CreateTile(groundRoot.transform, "Path", dirt, new Vector3(x, 5f, 0f), -9990);
            // Path east to General Store & Carpenter
            for (int y = -5; y <= 3; y++)
                CreateTile(groundRoot.transform, "Path", dirt, new Vector3(10f, y, 0f), -9990);

            // Village Square stone plaza (x: -1..5, y: -2..3)
            for (int x = -1; x <= 5; x++)
            {
                for (int y = -2; y <= 3; y++)
                {
                    CreateTile(groundRoot.transform, "Plaza", plaza, new Vector3(x, y, 0f), -9985);
                }
            }
        }

        private static Transform BuildExteriorBuildingsAndProps(Transform parent, Font font)
        {
            // 1. Player's House at (-9, 4.2)
            CreateBuilding(parent, "PlayerHouse", "house_player", new Vector3(-9f, 4.2f, 0f), new Vector2(3.35f, 1.60f), new Vector2(0f, -0.89f));

            // Exterior Spawn Point (porch)
            GameObject extSpawnObj = new GameObject("PlayerHousePorchSpawn");
            extSpawnObj.transform.SetParent(parent, false);
            extSpawnObj.transform.position = new Vector3(-9f, 1.8f, 0f);

            // Exterior Door Portal
            GameObject doorObj = CreateWorldInteractable(parent, "PlayerHouseDoor", null,
                new Vector3(-9f, 2.75f, 0f), new Vector2(1.1f, 1.0f), "Enter Cottage", font, isTrigger: true);
            doorObj.AddComponent<PortalDoor>();

            // 2. Farmland Fences around (-9, -3) [plots span roughly x: -11.3..-6.7, y: -4.15..-1.85]
            Sprite fenceH = LoadVillageSprite("fence_h");
            Sprite fenceV = LoadVillageSprite("fence_v");
            for (float fx = -12f; fx <= -6f; fx += 1f)
            {
                if (fx > -6.5f && fx < -5.5f) continue; // Gate opening
                CreateProp(parent, "Fence", fenceH, new Vector3(fx, -0.8f, 0f), true, new Vector2(0.94f, 0.30f), 0, Vector2.zero);
                CreateProp(parent, "Fence", fenceH, new Vector3(fx, -5.2f, 0f), true, new Vector2(0.94f, 0.30f), 0, Vector2.zero);
            }
            for (float fy = -4.5f; fy <= -1.5f; fy += 1f)
            {
                CreateProp(parent, "Fence", fenceV, new Vector3(-12.4f, fy, 0f), true, new Vector2(0.28f, 0.96f), 0, Vector2.zero);
                if (fy < -2.6f || fy > -1.4f) // East gate opening
                    CreateProp(parent, "Fence", fenceV, new Vector3(-5.6f, fy, 0f), true, new Vector2(0.28f, 0.96f), 0, Vector2.zero);
            }

            // 3. General Store at (10, 4.8)
            CreateBuilding(parent, "GeneralStoreBuilding", "building_general_store", new Vector3(10f, 4.8f, 0f), new Vector2(3.50f, 1.60f), new Vector2(0f, -0.89f));
            GameObject storeCounter = CreateWorldInteractable(parent, "GeneralStoreCounter", null,
                new Vector3(10f, 2.9f, 0f), new Vector2(1.6f, 1.0f), "General Store", font, isTrigger: true);
            storeCounter.AddComponent<GeneralStore>();

            // 4. Carpenter's Workshop at (10, -5.2)
            CreateBuilding(parent, "CarpenterWorkshop", "building_carpenter", new Vector3(10f, -5.2f, 0f), new Vector2(3.06f, 1.60f), new Vector2(0f, -0.89f));
            CreateProp(parent, "Crate", LoadVillageSprite("crate_barrel"), new Vector3(7.6f, -5.8f, 0f), true, new Vector2(0.82f, 0.54f), 0, new Vector2(0f, -0.20f));
            CreateProp(parent, "Crate", LoadVillageSprite("crate_barrel"), new Vector3(12.3f, -5.8f, 0f), true, new Vector2(0.82f, 0.54f), 0, new Vector2(0f, -0.20f));

            // 5. Additional Villager Cottages
            CreateBuilding(parent, "VillagerCottage_NorthWest", "house_villager_sage", new Vector3(-2f, 7.6f, 0f), new Vector2(2.70f, 1.60f), new Vector2(0f, -0.89f));
            CreateBuilding(parent, "VillagerCottage_NorthEast", "house_villager_gold", new Vector3(5.2f, 7.6f, 0f), new Vector2(3.48f, 1.60f), new Vector2(0f, -0.89f));

            // 6. Village Square Landmarks: Well, Notice Board, Benches, Lanterns
            CreateProp(parent, "VillageWell", LoadVillageSprite("village_well"), new Vector3(2f, 0.8f, 0f), true, new Vector2(1.24f, 0.85f), 0, new Vector2(0f, -0.29f));
            Transform wellTrans = parent.Find("VillageWell");
            if (wellTrans != null && wellTrans.GetComponent<WaterWell>() == null)
                wellTrans.gameObject.AddComponent<WaterWell>();

            GameObject boardObj = CreateWorldInteractable(parent, "NoticeBoard", LoadVillageSprite("notice_board"),
                new Vector3(-0.3f, 2.2f, 0f), new Vector2(1.24f, 0.75f), "Notice Board", font, isTrigger: false);
            var boardCol = boardObj.GetComponent<BoxCollider2D>();
            if (boardCol != null) boardCol.offset = new Vector2(0f, -0.34f);
            boardObj.AddComponent<NoticeBoard>();

            CreateProp(parent, "Bench_West", LoadVillageSprite("bench"), new Vector3(-0.2f, -0.8f, 0f), true, new Vector2(1.16f, 0.52f), 0, new Vector2(0f, -0.21f));
            CreateProp(parent, "Bench_East", LoadVillageSprite("bench"), new Vector3(4.2f, -0.8f, 0f), true, new Vector2(1.16f, 0.52f), 0, new Vector2(0f, -0.21f));
            CreateProp(parent, "Lantern_SW", LoadVillageSprite("lantern"), new Vector3(-1.2f, 2.5f, 0f), true, new Vector2(0.34f, 0.38f), 0, new Vector2(0f, -0.40f));
            CreateProp(parent, "Lantern_SE", LoadVillageSprite("lantern"), new Vector3(5.2f, 2.5f, 0f), true, new Vector2(0.34f, 0.38f), 0, new Vector2(0f, -0.40f));
            CreateProp(parent, "Sign_Farm", LoadVillageSprite("signpost"), new Vector3(-5.2f, -0.5f, 0f), true, new Vector2(0.38f, 0.36f), 0, new Vector2(0f, -0.29f));
            CreateProp(parent, "Sign_Store", LoadVillageSprite("signpost"), new Vector3(7.6f, 2.2f, 0f), true, new Vector2(0.38f, 0.36f), 0, new Vector2(0f, -0.29f));

            // 7. Trees, Bushes, Flowers around the village perimeter
            Sprite tree = LoadVillageSprite("tree_round");
            Sprite bush = LoadVillageSprite("bush_round");
            Sprite flower = LoadVillageSprite("flower_patch");

            Vector3[] treePositions = {
                new Vector3(-14f, 6f, 0f), new Vector3(-14f, -1f, 0f), new Vector3(-14f, -7f, 0f),
                new Vector3(-6f, 8f, 0f), new Vector3(1.5f, 9.5f, 0f), new Vector3(9.5f, 9f, 0f),
                new Vector3(14.5f, 6f, 0f), new Vector3(14.5f, -1f, 0f), new Vector3(14.5f, -7f, 0f),
                new Vector3(-2f, -7.5f, 0f), new Vector3(5f, -7.5f, 0f)
            };
            foreach (var tp in treePositions)
                CreateProp(parent, "Tree", tree, tp, true, new Vector2(0.70f, 0.54f), 0, new Vector2(0f, -0.82f));

            Vector3[] bushPositions = {
                new Vector3(-11.5f, 3.5f, 0f), new Vector3(-6.5f, 3.5f, 0f),
                new Vector3(6.8f, 4.5f, 0f), new Vector3(13f, 4.5f, 0f),
                new Vector3(1.5f, -4.5f, 0f), new Vector3(6.2f, -2.5f, 0f)
            };
            foreach (var bp in bushPositions)
                CreateProp(parent, "Bush", bush, bp, true, new Vector2(0.78f, 0.50f), 0, new Vector2(0f, -0.22f));

            Vector3[] flowerPositions = {
                new Vector3(-11f, 2.2f, 0f), new Vector3(-7f, 2.2f, 0f),
                new Vector3(7.6f, -1.3f, 0f), new Vector3(7.2f, -2.0f, 0f),
                new Vector3(-3.5f, 6.2f, 0f), new Vector3(3.5f, 6.2f, 0f)
            };
            foreach (var fp in flowerPositions)
                CreateProp(parent, "Flowers", flower, fp, false, Vector2.zero, fixedOrder: -50);

            return extSpawnObj.transform;
        }

        private static Transform BuildPlayerHouseInterior(Transform parent, Transform exteriorSpawn, Font font)
        {
            Sprite woodFloor = LoadVillageSprite("wood_floor");
            Sprite wall = LoadVillageSprite("interior_wall");
            Sprite rug = LoadVillageSprite("hearth_rug");
            Sprite bed = LoadVillageSprite("bed_cozy");
            Sprite chest = LoadVillageSprite("storage_chest");
            Sprite exitMat = LoadVillageSprite("exit_door_arch");
            Sprite fireplace = LoadVillageSprite("fireplace_hearth");
            Sprite table = LoadVillageSprite("wood_table");
            Sprite bookshelf = LoadVillageSprite("bookshelf_cozy");
            Sprite plant = LoadVillageSprite("potted_plant");
            Sprite window = LoadVillageSprite("interior_window");

            // 8x6 wooden floor centered at (0, 40) -> x: -3.5..3.5, y: 37.5..42.5
            for (int x = -3; x <= 3; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    CreateTile(parent, "Floor", woodFloor, new Vector3(x, 40f + y, 0f), -9990);
                }
            }

            // Perimeter walls with colliders
            for (int x = -4; x <= 4; x++)
            {
                CreateWall(parent, wall, new Vector3(x, 3f, 0f));
                if (x != 0) CreateWall(parent, wall, new Vector3(x, -3f, 0f));
            }
            for (int y = -2; y <= 2; y++)
            {
                CreateWall(parent, wall, new Vector3(-4f, y, 0f));
                CreateWall(parent, wall, new Vector3(4f, y, 0f));
            }

            // North Wall Windows & Fireplace
            CreateProp(parent, "Window_Left", window, new Vector3(-2f, 43.0f, 0f), false, Vector2.zero, -9970);
            CreateProp(parent, "Window_Right", window, new Vector3(2f, 43.0f, 0f), false, Vector2.zero, -9970);
            CreateProp(parent, "Fireplace", fireplace, new Vector3(0f, 42.3f, 0f), true, new Vector2(1.2f, 0.8f));

            // Cozy Rug in center
            CreateProp(parent, "HearthRug", rug, new Vector3(0f, 40.0f, 0f), false, Vector2.zero, -9950);

            // Bookshelf & Potted Plants
            CreateProp(parent, "Bookshelf", bookshelf, new Vector3(-3.0f, 42.0f, 0f), true, new Vector2(0.9f, 0.7f));
            CreateProp(parent, "Plant_NE", plant, new Vector3(3.1f, 42.1f, 0f), true, new Vector2(0.5f, 0.5f));
            CreateProp(parent, "Plant_SW", plant, new Vector3(-3.1f, 38.0f, 0f), true, new Vector2(0.5f, 0.5f));
            CreateProp(parent, "Plant_SE", plant, new Vector3(3.1f, 38.0f, 0f), true, new Vector2(0.5f, 0.5f));

            // Wooden Table with Teapot
            CreateProp(parent, "DiningTable", table, new Vector3(2.2f, 39.8f, 0f), true, new Vector2(1.0f, 0.7f));

            // Cozy Bed (left side)
            GameObject bedObj = CreateWorldInteractable(parent, "PlayerBed", bed,
                new Vector3(-2.3f, 40.2f, 0f), new Vector2(1.1f, 1.5f), "Sleep (Next Day)", font, isTrigger: false);
            bedObj.AddComponent<PlayerBed>();

            // Storage Chest (right-top corner)
            GameObject chestObj = CreateWorldInteractable(parent, "StorageChest", chest,
                new Vector3(1.8f, 41.6f, 0f), new Vector2(0.9f, 0.8f), "Storage Chest", font, isTrigger: false);
            chestObj.AddComponent<StorageChest>();

            // Interior Spawn Point (on center rug, away from exit mat)
            GameObject intSpawn = new GameObject("InteriorSpawn");
            intSpawn.transform.SetParent(parent, false);
            intSpawn.transform.localPosition = new Vector3(0f, -0.8f, 0f);

            // Exit Door Mat (walk onto mat OR press [E] to exit to village!)
            GameObject exitDoor = CreateWorldInteractable(parent, "ExitDoor", exitMat,
                new Vector3(0f, 37.35f, 0f), new Vector2(1.2f, 0.9f), "Exit to Village (Walk or [E])", font, isTrigger: true);
            var portal = exitDoor.AddComponent<PortalDoor>();
            portal.Configure(exteriorSpawn, "Willowbrook Village", "Your Homestead & Village", autoTrigger: true);

            return intSpawn.transform;
        }

        private static void RepositionStreetVendor()
        {
            GameObject vendor = GameObject.Find("TheMerchant");
            if (vendor != null)
            {
                vendor.transform.position = new Vector3(4.2f, 1.8f, 0f);
                if (vendor.GetComponent<TopDownYOrder>() == null)
                    vendor.AddComponent<TopDownYOrder>();
            }
        }

        private static void SetupNPCs(Transform parent, Font font)
        {
            CreateNPC(parent, "NPC_Bram", "NPC_Bram", "npc_old_farmer", new Vector3(-4.5f, 0.9f, 0f), font);
            CreateNPC(parent, "NPC_Clara", "NPC_Clara", "npc_shopkeeper", new Vector3(8.5f, 2.7f, 0f), font);
            CreateNPC(parent, "NPC_Rowan", "NPC_Rowan", "npc_wanderer", new Vector3(1.1f, -1.4f, 0f), font);
            CreateNPC(parent, "NPC_Gideon", "NPC_Gideon", "npc_carpenter", new Vector3(8.5f, -6.2f, 0f), font);
            CreateNPC(parent, "NPC_Martha", "NPC_Martha", "npc_baker", new Vector3(-1.4f, 5.4f, 0f), font);
            CreateNPC(parent, "NPC_Pip", "NPC_Pip", "npc_herbalist", new Vector3(6.2f, -1.2f, 0f), font);
        }

        private static void CreateNPC(Transform parent, string goName, string profileName, string spriteName, Vector3 pos, Font font)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadVillageSprite(spriteName);
            sr.sortingOrder = 5;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.62f, 0.56f);
            col.offset = new Vector2(0f, -0.30f);
            col.isTrigger = false;

            go.AddComponent<TopDownYOrder>();

            var profile = AssetDatabase.LoadAssetAtPath<NPCProfileData>($"{VillageNPCDataGenerator.NPCS_DIR}/{profileName}.asset");
            var promptObj = CreatePromptObject(go.transform, profile != null ? $"[E] {profile.npcName}" : "[E] Talk", new Vector3(0f, 0.95f, 0f), font);

            var npc = go.AddComponent<NPCInteractable>();
            SerializedObject so = new SerializedObject(npc);
            so.FindProperty("profile").objectReferenceValue = profile;
            so.FindProperty("interactDistance").floatValue = 2.1f;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
            so.FindProperty("promptTextMesh").objectReferenceValue = promptObj.GetComponent<TextMesh>();
            so.ApplyModifiedProperties();
        }

        private static void SetupLocationZones(Transform parent)
        {
            CreateZone(parent, "Zone_Farmland", new Vector3(-9f, -3f, 0f), new Vector2(6.5f, 4.5f), "Your Farmland", "Till, plant, and water crops here");
            CreateZone(parent, "Zone_Square", new Vector3(2f, 0.5f, 0f), new Vector2(7f, 6f), "Willowbrook Square", "Village Notice Board & Gathering Square");
            CreateZone(parent, "Zone_Store", new Vector3(10f, 3.2f, 0f), new Vector2(5f, 4f), "Clara's General Store", "Starter seeds & farming supplies");
            CreateZone(parent, "Zone_Carpenter", new Vector3(10f, -5.5f, 0f), new Vector2(5f, 4f), "Carpenter's Yard", "Gideon's Timber Workshop");
        }

        private static void CreateZone(Transform parent, string name, Vector3 pos, Vector2 size, string title, string sub)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true;
            var zone = go.AddComponent<LocationZone>();
            zone.Configure(title, sub);
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private static void CreateTile(Transform parent, string name, Sprite sprite, Vector3 pos, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
        }

        private static void CreateWall(Transform parent, Sprite sprite, Vector3 localPos)
        {
            GameObject go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -9980;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
        }

        private static void CreateBuilding(Transform parent, string name, string spriteName, Vector3 pos, Vector2 colliderSize, Vector2? colliderOffset = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadVillageSprite(spriteName);
            go.AddComponent<TopDownYOrder>();

            var col = go.AddComponent<BoxCollider2D>();
            col.size = colliderSize;
            col.offset = colliderOffset ?? new Vector2(0f, -0.89f);
        }

        private static void CreateProp(Transform parent, string name, Sprite sprite, Vector3 pos, bool hasCollider, Vector2 colSize, int fixedOrder = 0, Vector2? colOffset = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (fixedOrder != 0)
                sr.sortingOrder = fixedOrder;
            else
                go.AddComponent<TopDownYOrder>();

            if (hasCollider)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = colOffset ?? new Vector2(0f, -0.2f);
            }
        }

        private static GameObject CreateWorldInteractable(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, string label, Font font, bool isTrigger)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            SpriteRenderer sr = null;
            if (sprite != null)
            {
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                go.AddComponent<TopDownYOrder>();
            }

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = isTrigger;

            GameObject promptObj = CreatePromptObject(go.transform, $"[E] {label}", new Vector3(0f, 0.9f, 0f), font);

            var wi = go.AddComponent<WorldInteractable>();
            SerializedObject so = new SerializedObject(wi);
            so.FindProperty("promptLabel").stringValue = label;
            so.FindProperty("interactDistance").floatValue = 2.0f;
            so.FindProperty("interactionPrompt").objectReferenceValue = promptObj;
            so.FindProperty("promptTextMesh").objectReferenceValue = promptObj.GetComponent<TextMesh>();
            so.FindProperty("highlightTarget").objectReferenceValue = sr;
            so.ApplyModifiedProperties();

            return go;
        }

        private static GameObject CreatePromptObject(Transform parent, string text, Vector3 localPos, Font font)
        {
            GameObject promptObj = new GameObject("InteractionPrompt");
            promptObj.transform.SetParent(parent, false);
            promptObj.transform.localPosition = localPos;
            TextMesh tm = promptObj.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 24;
            tm.characterSize = 0.05f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.95f, 0.65f, 1f);
            var mr = promptObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 2500;
            promptObj.SetActive(false);
            return promptObj;
        }

        // ── Cartoonish 2D UI Modals ───────────────────────────────────────────
        private static void SetupVillageUI(Font font)
        {
            GameObject canvasObj = GameObject.Find("FarmingCanvas");
            if (canvasObj == null) return;

            string[] oldPanels = { "LocationBanner", "DialogueModalPanel", "GeneralStoreModalPanel", "NoticeBoardModalPanel", "StorageModalPanel" };
            foreach (var p in oldPanels)
            {
                Transform t = canvasObj.transform.Find(p);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            Sprite spWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spParchment = UITheme.LoadRuntimeSprite("ui_panel_parchment");
            Sprite spInset = UITheme.LoadRuntimeSprite("ui_panel_inset");
            Sprite spHeader = UITheme.LoadRuntimeSprite("ui_header_wood");
            Sprite spBtn = UITheme.LoadRuntimeSprite("ui_button_chunky");
            Sprite spPill = UITheme.LoadRuntimeSprite("ui_pill");

            BuildLocationBannerUI(canvasObj.transform, font, spWood);
            BuildDialogueUI(canvasObj.transform, font, spWood, spParchment, spHeader, spBtn, spPill);
            BuildGeneralStoreUI(canvasObj.transform, font, spWood, spInset, spHeader, spBtn);
            BuildNoticeBoardUI(canvasObj.transform, font, spWood, spParchment, spHeader, spBtn);
            BuildStorageUI(canvasObj.transform, font, spWood, spInset, spHeader, spBtn);
        }

        private static void BuildLocationBannerUI(Transform canvas, Font font, Sprite spWood)
        {
            GameObject go = new GameObject("LocationBanner");
            go.transform.SetParent(canvas, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -18f);
            rt.sizeDelta = new Vector2(400f, 64f);

            var cg = go.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            var bg = go.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bg, spWood, Color.white);

            var title = CreateText(go.transform, "Title", font, 20, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.UpperCenter, new Vector2(0, -8), new Vector2(360, 28));
            UITheme.AddTextShadow(title.gameObject, 1.5f, -1.5f, 0.8f);
            var sub = CreateText(go.transform, "Subtitle", font, 13, FontStyle.Italic, UITheme.ParchmentCream, TextAnchor.LowerCenter, new Vector2(0, 8), new Vector2(360, 22));

            var comp = canvas.GetComponent<LocationBannerUI>() ?? canvas.gameObject.AddComponent<LocationBannerUI>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("locationTitleText").objectReferenceValue = title;
            so.FindProperty("locationSubtitleText").objectReferenceValue = sub;
            so.ApplyModifiedProperties();
        }

        private static void BuildDialogueUI(Transform canvas, Font font, Sprite spWood, Sprite spParchment, Sprite spHeader, Sprite spBtn, Sprite spPill)
        {
            GameObject root = CreateScrimModal(canvas, "DialogueModalPanel");
            GameObject card = CreateCard(root.transform, "DialogueCard", spWood, new Vector2(780f, 270f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f));

            // Header bar
            GameObject hdr = CreateImage(card.transform, "Header", spHeader, Color.white, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -54f), new Vector2(-16f, -12f));
            var nameTxt = CreateText(hdr.transform, "NpcName", font, 22, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 16);
            UITheme.AddTextShadow(nameTxt.gameObject, 1.5f, -1.5f, 0.85f);
            var occTxt = CreateText(hdr.transform, "Occupation", font, 14, FontStyle.Italic, UITheme.ParchmentBeige, TextAnchor.MiddleRight, Vector2.zero, Vector2.zero, stretch: true, padR: 130);

            // Category Pill
            GameObject pill = CreateImage(hdr.transform, "CategoryPill", spPill, UITheme.WoodMedium, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-118f, -14f), new Vector2(-12f, 14f));
            var catTxt = CreateText(pill.transform, "CategoryText", font, 11, FontStyle.Bold, UITheme.ParchmentCream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, stretch: true);

            // Parchment body
            GameObject body = CreateImage(card.transform, "ParchmentBody", spParchment, Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(18f, 64f), new Vector2(-18f, -62f));
            var bodyTxt = CreateText(body.transform, "DialogueBody", font, 18, FontStyle.Normal, UITheme.DarkEspresso, TextAnchor.UpperLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 18, padR: 18, padT: 14, padB: 14);

            // Footer buttons
            var pageTxt = CreateText(card.transform, "PageText", font, 14, FontStyle.Bold, UITheme.ParchmentBeige, TextAnchor.MiddleLeft, new Vector2(24f, 14f), new Vector2(100f, 36f), anchorMin: Vector2.zero, anchorMax: Vector2.zero);
            var actionBtn = CreateButton(card.transform, "ActionButton", "Open General Store", spBtn, UITheme.ForestGreen, font, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(210f, 40f), out var actionBtnTxt);
            var nextBtn = CreateButton(card.transform, "NextButton", "NEXT [E]", spBtn, UITheme.HarvestAmber, font, new Vector2(1f, 0f), new Vector2(-160f, 34f), new Vector2(130f, 40f), out var nextBtnTxt);
            var closeBtn = CreateButton(card.transform, "CloseButton", "CLOSE", spBtn, UITheme.DangerRed, font, new Vector2(1f, 0f), new Vector2(-58f, 34f), new Vector2(96f, 40f), out _);

            var comp = canvas.GetComponent<DialogueUI>() ?? canvas.gameObject.AddComponent<DialogueUI>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("modalRoot").objectReferenceValue = root;
            so.FindProperty("npcNameText").objectReferenceValue = nameTxt;
            so.FindProperty("occupationText").objectReferenceValue = occTxt;
            so.FindProperty("categoryBadgeText").objectReferenceValue = catTxt;
            so.FindProperty("categoryBadgeBg").objectReferenceValue = pill.GetComponent<Image>();
            so.FindProperty("dialogueBodyText").objectReferenceValue = bodyTxt;
            so.FindProperty("pageIndicatorText").objectReferenceValue = pageTxt;
            so.FindProperty("nextButton").objectReferenceValue = nextBtn;
            so.FindProperty("nextButtonText").objectReferenceValue = nextBtnTxt;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("actionButton").objectReferenceValue = actionBtn;
            so.FindProperty("actionButtonText").objectReferenceValue = actionBtnTxt;
            so.ApplyModifiedProperties();
        }

        private static void BuildGeneralStoreUI(Transform canvas, Font font, Sprite spWood, Sprite spInset, Sprite spHeader, Sprite spBtn)
        {
            GameObject root = CreateScrimModal(canvas, "GeneralStoreModalPanel");
            GameObject card = CreateCard(root.transform, "StoreCard", spWood, new Vector2(680f, 480f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);

            GameObject hdr = CreateImage(card.transform, "Header", spHeader, Color.white, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -62f), new Vector2(-16f, -14f));
            var title = CreateText(hdr.transform, "Title", font, 22, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 16);
            title.text = "CLARA'S GENERAL STORE";
            UITheme.AddTextShadow(title.gameObject, 1.5f, -1.5f, 0.85f);

            var coinsTxt = CreateText(hdr.transform, "Coins", font, 18, FontStyle.Bold, UITheme.HarvestGold, TextAnchor.MiddleRight, Vector2.zero, Vector2.zero, stretch: true, padR: 60);
            var closeBtn = CreateButton(hdr.transform, "CloseBtn", "X", spBtn, UITheme.DangerRed, font, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(36f, 36f), out _);

            GameObject listBg = CreateImage(card.transform, "ItemsInset", spInset, Color.white, Vector2.zero, Vector2.one, new Vector2(18f, 58f), new Vector2(-18f, -72f));
            var vlg = listBg.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(12, 12, 12, 12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var feedbackTxt = CreateText(card.transform, "Feedback", font, 15, FontStyle.Italic, UITheme.ParchmentCream, TextAnchor.MiddleCenter, new Vector2(0f, 26f), new Vector2(640f, 32f), anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f));

            var comp = canvas.GetComponent<GeneralStoreUI>() ?? canvas.gameObject.AddComponent<GeneralStoreUI>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("modalRoot").objectReferenceValue = root;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("coinsText").objectReferenceValue = coinsTxt;
            so.FindProperty("itemsContainer").objectReferenceValue = listBg.transform;
            so.FindProperty("feedbackText").objectReferenceValue = feedbackTxt;
            so.ApplyModifiedProperties();
        }

        private static void BuildNoticeBoardUI(Transform canvas, Font font, Sprite spWood, Sprite spParchment, Sprite spHeader, Sprite spBtn)
        {
            GameObject root = CreateScrimModal(canvas, "NoticeBoardModalPanel");
            GameObject card = CreateCard(root.transform, "BoardCard", spWood, new Vector2(700f, 500f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);

            GameObject hdr = CreateImage(card.transform, "Header", spHeader, Color.white, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -60f), new Vector2(-16f, -14f));
            var hdrTxt = CreateText(hdr.transform, "HeaderDay", font, 18, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 16);
            UITheme.AddTextShadow(hdrTxt.gameObject, 1.5f, -1.5f, 0.85f);
            var closeBtn = CreateButton(hdr.transform, "CloseBtn", "X", spBtn, UITheme.DangerRed, font, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(36f, 36f), out _);

            GameObject quotaCard = CreateImage(card.transform, "QuotaCard", spParchment, Color.white, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -158f), new Vector2(-20f, -72f));
            var quotaTxt = CreateText(quotaCard.transform, "QuotaText", font, 15, FontStyle.Normal, UITheme.DarkEspresso, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 16, padR: 16);

            GameObject notesCard = CreateImage(card.transform, "NotesCard", spParchment, Color.white, Vector2.zero, Vector2.one, new Vector2(20f, 22f), new Vector2(-20f, -170f));
            var notesTxt = CreateText(notesCard.transform, "NotesText", font, 15, FontStyle.Normal, UITheme.DarkEspresso, TextAnchor.UpperLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 18, padR: 18, padT: 16, padB: 16);

            var comp = canvas.GetComponent<NoticeBoardUI>() ?? canvas.gameObject.AddComponent<NoticeBoardUI>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("modalRoot").objectReferenceValue = root;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("headerDayText").objectReferenceValue = hdrTxt;
            so.FindProperty("quotaNoticeText").objectReferenceValue = quotaTxt;
            so.FindProperty("villageNoticesText").objectReferenceValue = notesTxt;
            so.ApplyModifiedProperties();
        }

        private static void BuildStorageUI(Transform canvas, Font font, Sprite spWood, Sprite spInset, Sprite spHeader, Sprite spBtn)
        {
            GameObject root = CreateScrimModal(canvas, "StorageModalPanel");
            GameObject card = CreateCard(root.transform, "StorageCard", spWood, new Vector2(660f, 560f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);

            GameObject hdr = CreateImage(card.transform, "Header", spHeader, Color.white, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -58f), new Vector2(-16f, -14f));
            var title = CreateText(hdr.transform, "Title", font, 20, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, stretch: true, padL: 16);
            title.text = "COTTAGE STORAGE CHEST";
            UITheme.AddTextShadow(title.gameObject, 1.5f, -1.5f, 0.85f);
            var closeBtn = CreateButton(hdr.transform, "CloseBtn", "X", spBtn, UITheme.DangerRed, font, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(36f, 36f), out _);

            var chestLbl = CreateText(card.transform, "ChestLbl", font, 14, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.MiddleLeft, new Vector2(24f, -90f), new Vector2(-24f, -66f), stretch: true);
            var chestLblRT = chestLbl.GetComponent<RectTransform>();
            chestLblRT.anchorMin = new Vector2(0f, 1f); chestLblRT.anchorMax = new Vector2(1f, 1f);
            chestLblRT.pivot = new Vector2(0.5f, 1f);
            chestLblRT.offsetMin = new Vector2(24f, -90f); chestLblRT.offsetMax = new Vector2(-24f, -66f);
            chestLbl.text = "STORAGE CHEST (18 Slots)";
            GameObject chestGrid = CreateGridContainer(card.transform, "ChestGrid", spInset, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -230f), new Vector2(-20f, -94f), 9);

            var bagLbl = CreateText(card.transform, "BagLbl", font, 14, FontStyle.Bold, UITheme.HarvestGoldLight, TextAnchor.MiddleLeft, new Vector2(24f, -262f), new Vector2(-24f, -238f), stretch: true);
            var bagLblRT = bagLbl.GetComponent<RectTransform>();
            bagLblRT.anchorMin = new Vector2(0f, 1f); bagLblRT.anchorMax = new Vector2(1f, 1f);
            bagLblRT.pivot = new Vector2(0.5f, 1f);
            bagLblRT.offsetMin = new Vector2(24f, -262f); bagLblRT.offsetMax = new Vector2(-24f, -238f);
            bagLbl.text = "YOUR BAG (Click item to store)";
            GameObject bagGrid = CreateGridContainer(card.transform, "BagGrid", spInset, Vector2.zero, Vector2.one, new Vector2(20f, 44f), new Vector2(-20f, -266f), 9);

            var feedback = CreateText(card.transform, "Feedback", font, 14, FontStyle.Italic, UITheme.ParchmentCream, TextAnchor.MiddleCenter, new Vector2(0f, 22f), new Vector2(600f, 26f), anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f));

            var comp = canvas.GetComponent<StorageUI>() ?? canvas.gameObject.AddComponent<StorageUI>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("modalRoot").objectReferenceValue = root;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("chestGridContainer").objectReferenceValue = chestGrid.transform;
            so.FindProperty("playerGridContainer").objectReferenceValue = bagGrid.transform;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.ApplyModifiedProperties();
        }

        // ── UI Builder Primitives ─────────────────────────────────────────────
        private static GameObject CreateScrimModal(Transform canvas, string name)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(canvas, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = root.AddComponent<Image>();
            img.color = UITheme.ScrimBackdrop;
            return root;
        }

        private static GameObject CreateCard(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 aMin, Vector2 aMax, Vector2 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.pivot = new Vector2(0.5f, aMin.y == 0f ? 0f : 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, sprite, Color.white);
            return go;
        }

        private static GameObject CreateImage(Transform parent, string name, Sprite sprite, Color tint, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            var img = go.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, sprite, tint);
            return go;
        }

        private static GameObject CreateGridContainer(Transform parent, string name, Sprite bgSprite, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax, int cols)
        {
            GameObject go = CreateImage(parent, name, bgSprite, Color.white, aMin, aMax, offMin, offMax);
            var glg = go.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(56f, 56f);
            glg.spacing = new Vector2(8f, 8f);
            glg.padding = new RectOffset(14, 14, 10, 10);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = cols;
            return go;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, FontStyle style, Color col, TextAnchor align,
            Vector2 pos, Vector2 sizeDelta, bool stretch = false, int padL = 0, int padR = 0, int padT = 0, int padB = 0,
            Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            if (stretch)
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(padL, padB);
                rt.offsetMax = new Vector2(-padR, -padT);
            }
            else
            {
                rt.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
                rt.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = sizeDelta;
            }
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = col;
            txt.alignment = align;
            txt.supportRichText = true;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Sprite sprite, Color tint, Font font,
            Vector2 anchor, Vector2 pos, Vector2 size, out Text btnText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, sprite, tint);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            UITheme.ConfigureButtonTransitions(btn, tint);

            btnText = CreateText(go.transform, "Text", font, 14, FontStyle.Bold, UITheme.ParchmentCream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, stretch: true);
            btnText.text = label;
            UITheme.AddTextShadow(btnText.gameObject, 1f, -1f, 0.7f);
            return btn;
        }
    }
}
#endif
