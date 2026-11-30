using UnityEngine;

namespace FarmingSystem
{
    public enum BuildingInteriorTheme
    {
        GeneralStore,
        CarpenterBlacksmith,
        Bakery,
        Herbalist
    }

    /// <summary>
    /// Builds unique, themed interiors for all village buildings (General Store, Carpenter's Workshop,
    /// Martha's Bakery Cottage, and Pip's Herbalist Cottage), wires exterior/interior PortalDoors,
    /// and places those NPCs inside their homes where they wander naturally.
    /// </summary>
    public static class VillageInteriorBuilder
    {
        public static void EnsureAllBuildingInteriors()
        {
            GameObject villageWorld = GameObject.Find("VillageWorld");
            Transform worldParent = villageWorld != null ? villageWorld.transform : null;

            // 1. Clara's General Store Interior at (25, 40)
            if (GameObject.Find("GeneralStoreInterior") == null)
            {
                GameObject oldCounter = GameObject.Find("GeneralStoreCounter");
                if (oldCounter != null) Object.Destroy(oldCounter);

                var extSpawn = CreatePoint("GeneralStoreExteriorSpawn", worldParent, new Vector3(10f, 1.9f, 0f));
                var intSpawn = BuildInteriorRoom(
                    rootName: "GeneralStoreInterior",
                    center: new Vector3(25f, 40f, 0f),
                    exteriorSpawn: extSpawn,
                    exitLocationName: "Willowbrook Village",
                    exitSubtitle: "Village Square & Market",
                    theme: BuildingInteriorTheme.GeneralStore
                );

                CreateExteriorDoor(
                    name: "GeneralStoreDoor",
                    parent: worldParent,
                    doorPos: new Vector3(10f, 3.25f, 0f),
                    label: "Enter General Store",
                    destination: intSpawn,
                    destName: "Clara's General Store",
                    destSub: "Talk to Clara or browse starter seeds at her counter"
                );

                MoveNPCInside("NPC_Clara", new Vector3(26.3f, 40.8f, 0f), 1.2f);
            }

            // 2. Gideon's Carpenter & Smithy Workshop Interior at (50, 40)
            if (GameObject.Find("CarpenterWorkshopInterior") == null)
            {
                var extSpawn = CreatePoint("CarpenterExteriorSpawn", worldParent, new Vector3(10f, -7.8f, 0f));
                var intSpawn = BuildInteriorRoom(
                    rootName: "CarpenterWorkshopInterior",
                    center: new Vector3(50f, 40f, 0f),
                    exteriorSpawn: extSpawn,
                    exitLocationName: "Willowbrook Village",
                    exitSubtitle: "East Road",
                    theme: BuildingInteriorTheme.CarpenterBlacksmith
                );

                CreateExteriorDoor(
                    name: "CarpenterWorkshopDoor",
                    parent: worldParent,
                    doorPos: new Vector3(10f, -6.75f, 0f),
                    label: "Enter Carpenter's Workshop",
                    destination: intSpawn,
                    destName: "Gideon's Workshop",
                    destSub: "Anvil, timber workbench, and village craftsmanship"
                );

                MoveNPCInside("NPC_Gideon", new Vector3(48.8f, 40.4f, 0f), 1.3f);
            }

            // 3. Martha's Bakery Cottage Interior at (75, 40)
            if (GameObject.Find("MarthaCottageInterior") == null)
            {
                var extSpawn = CreatePoint("MarthaExteriorSpawn", worldParent, new Vector3(-2f, 5.1f, 0f));
                var intSpawn = BuildInteriorRoom(
                    rootName: "MarthaCottageInterior",
                    center: new Vector3(75f, 40f, 0f),
                    exteriorSpawn: extSpawn,
                    exitLocationName: "Willowbrook Village",
                    exitSubtitle: "North Lane",
                    theme: BuildingInteriorTheme.Bakery
                );

                CreateExteriorDoor(
                    name: "MarthaCottageDoor",
                    parent: worldParent,
                    doorPos: new Vector3(-2f, 6.05f, 0f),
                    label: "Enter Martha's Bakery",
                    destination: intSpawn,
                    destName: "Martha's Bakery Cottage",
                    destSub: "Brick oven, warm hearth, and fresh bread"
                );

                MoveNPCInside("NPC_Martha", new Vector3(76.2f, 40.4f, 0f), 1.3f);
            }

            // 4. Pip's Herbalist Cottage Interior at (100, 40)
            if (GameObject.Find("PipCottageInterior") == null)
            {
                var extSpawn = CreatePoint("PipExteriorSpawn", worldParent, new Vector3(5.2f, 5.1f, 0f));
                var intSpawn = BuildInteriorRoom(
                    rootName: "PipCottageInterior",
                    center: new Vector3(100f, 40f, 0f),
                    exteriorSpawn: extSpawn,
                    exitLocationName: "Willowbrook Village",
                    exitSubtitle: "North Lane",
                    theme: BuildingInteriorTheme.Herbalist
                );

                CreateExteriorDoor(
                    name: "PipCottageDoor",
                    parent: worldParent,
                    doorPos: new Vector3(5.2f, 6.05f, 0f),
                    label: "Enter Pip's Cottage",
                    destination: intSpawn,
                    destName: "Pip's Herbalist Cottage",
                    destSub: "Herbalist cauldron, drying racks, and botanicals"
                );

                MoveNPCInside("NPC_Pip", new Vector3(98.8f, 40.4f, 0f), 1.3f);
            }
        }

        private static Transform BuildInteriorRoom(
            string rootName, Vector3 center, Transform exteriorSpawn,
            string exitLocationName, string exitSubtitle,
            BuildingInteriorTheme theme)
        {
            GameObject root = new GameObject(rootName);
            root.transform.position = center;

            Sprite woodFloor = LoadSprite("wood_floor");
            Sprite wall      = LoadSprite("interior_wall");
            Sprite rug       = LoadSprite("hearth_rug");
            Sprite exitMat   = LoadSprite("exit_door_arch");
            Sprite fireplace = LoadSprite("fireplace_hearth");
            Sprite table     = LoadSprite("wood_table");
            Sprite bookshelf = LoadSprite("bookshelf_cozy");
            Sprite plant     = LoadSprite("potted_plant");
            Sprite window    = LoadSprite("interior_window");
            Sprite crate     = LoadSprite("crate_barrel");

            // 7x5 walkable floor
            for (int x = -3; x <= 3; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    CreateSpriteObj(root.transform, "Floor", woodFloor, center + new Vector3(x, y, 0f), -9990, false);
                }
            }

            // Perimeter walls
            for (int x = -4; x <= 4; x++)
            {
                CreateWall(root.transform, wall, center + new Vector3(x, 3f, 0f));
                if (x != 0) CreateWall(root.transform, wall, center + new Vector3(x, -3f, 0f));
            }
            for (int y = -2; y <= 2; y++)
            {
                CreateWall(root.transform, wall, center + new Vector3(-4f, y, 0f));
                CreateWall(root.transform, wall, center + new Vector3(4f, y, 0f));
            }

            // Windows
            CreateSpriteObj(root.transform, "Window_Left", window, center + new Vector3(-2f, 3.0f, 0f), -9970, false);
            CreateSpriteObj(root.transform, "Window_Right", window, center + new Vector3(2f, 3.0f, 0f), -9970, false);

            // Unique themed furniture & custom props per building
            switch (theme)
            {
                case BuildingInteriorTheme.GeneralStore:
                    CreateSpriteObj(root.transform, "HearthRug", rug, center, -9950, false);
                    CreateProp(root.transform, "StoreShelf_NW", CreateStoreShelfSprite(), center + new Vector3(-2.6f, 2.1f, 0f), new Vector2(1.0f, 0.7f));
                    CreateProp(root.transform, "StoreShelf_N", CreateStoreShelfSprite(), center + new Vector3(-1.1f, 2.1f, 0f), new Vector2(1.0f, 0.7f));
                    CreateProp(root.transform, "SupplyBarrel_SW", crate, center + new Vector3(-3.0f, -1.8f, 0f), new Vector2(0.8f, 0.55f));
                    CreateProp(root.transform, "SupplyBarrel_NE", crate, center + new Vector3(3.0f, 2.0f, 0f), new Vector2(0.8f, 0.55f));
                    GameObject counterObj = CreateInteractable(root.transform, "GeneralStoreCounter_Indoor", table,
                        center + new Vector3(1.8f, 1.3f, 0f), new Vector2(1.2f, 0.8f), "Browse Starter Seeds", isTrigger: false);
                    counterObj.AddComponent<GeneralStore>();
                    break;

                case BuildingInteriorTheme.CarpenterBlacksmith:
                    CreateProp(root.transform, "ForgeHearth", fireplace, center + new Vector3(0f, 2.3f, 0f), new Vector2(1.2f, 0.8f));
                    CreateProp(root.transform, "Anvil", CreateAnvilSprite(), center + new Vector3(2.2f, 1.4f, 0f), new Vector2(0.85f, 0.65f));
                    CreateProp(root.transform, "Workbench", CreateWorkbenchSprite(), center + new Vector3(-2.4f, 1.9f, 0f), new Vector2(1.1f, 0.7f));
                    CreateProp(root.transform, "TimberCrate_SW", crate, center + new Vector3(-3.0f, -1.8f, 0f), new Vector2(0.8f, 0.55f));
                    CreateProp(root.transform, "TimberCrate_SE", crate, center + new Vector3(3.0f, -1.8f, 0f), new Vector2(0.8f, 0.55f));
                    break;

                case BuildingInteriorTheme.Bakery:
                    CreateSpriteObj(root.transform, "HearthRug", rug, center, -9950, false);
                    CreateProp(root.transform, "BakerOven", CreateBakerOvenSprite(), center + new Vector3(0f, 2.25f, 0f), new Vector2(1.2f, 0.8f));
                    CreateProp(root.transform, "BreadCounter", CreateBreadCounterSprite(), center + new Vector3(2.2f, 0.5f, 0f), new Vector2(1.1f, 0.7f));
                    CreateProp(root.transform, "RecipeShelf", bookshelf, center + new Vector3(-2.9f, 2.0f, 0f), new Vector2(0.9f, 0.7f));
                    CreateProp(root.transform, "FlourSackCrate", crate, center + new Vector3(-3.0f, -1.8f, 0f), new Vector2(0.8f, 0.55f));
                    CreateProp(root.transform, "Plant_SE", plant, center + new Vector3(3.1f, -2.0f, 0f), new Vector2(0.5f, 0.5f));
                    break;

                case BuildingInteriorTheme.Herbalist:
                    CreateSpriteObj(root.transform, "HearthRug", rug, center, -9950, false);
                    CreateProp(root.transform, "HerbalCauldron", CreateHerbalCauldronSprite(), center + new Vector3(0f, 1.9f, 0f), new Vector2(0.9f, 0.7f));
                    CreateProp(root.transform, "HerbRack", bookshelf, center + new Vector3(-2.9f, 2.0f, 0f), new Vector2(0.9f, 0.7f));
                    CreateProp(root.transform, "ApothecaryTable", table, center + new Vector3(2.2f, 0.3f, 0f), new Vector2(1.0f, 0.7f));
                    CreateProp(root.transform, "Plant_NE", plant, center + new Vector3(3.1f, 2.1f, 0f), new Vector2(0.5f, 0.5f));
                    CreateProp(root.transform, "Plant_SW", plant, center + new Vector3(-3.1f, -2.0f, 0f), new Vector2(0.5f, 0.5f));
                    CreateProp(root.transform, "Plant_SE", plant, center + new Vector3(3.1f, -2.0f, 0f), new Vector2(0.5f, 0.5f));
                    break;
            }

            Transform intSpawn = CreatePoint("InteriorSpawn", root.transform, center + new Vector3(0f, -0.9f, 0f));

            GameObject exitDoor = CreateInteractable(root.transform, "ExitDoor", exitMat,
                center + new Vector3(0f, -2.65f, 0f), new Vector2(1.2f, 0.9f), "Exit to Village (Walk or [E])", isTrigger: true);
            var portal = exitDoor.AddComponent<PortalDoor>();
            portal.Configure(exteriorSpawn, exitLocationName, exitSubtitle, autoTrigger: true);

            return intSpawn;
        }

        private static void CreateExteriorDoor(
            string name, Transform parent, Vector3 doorPos, string label,
            Transform destination, string destName, string destSub)
        {
            GameObject doorObj = CreateInteractable(parent, name, null, doorPos, new Vector2(1.1f, 1.0f), label, isTrigger: true);
            var portal = doorObj.AddComponent<PortalDoor>();
            portal.Configure(destination, destName, destSub, autoTrigger: false);
        }

        private static void MoveNPCInside(string npcName, Vector3 indoorPos, float wanderRadius)
        {
            GameObject npc = GameObject.Find(npcName);
            if (npc == null) return;

            var wander = npc.GetComponent<NPCWanderController>();
            if (wander == null) wander = npc.AddComponent<NPCWanderController>();
            wander.SetHomePosition(indoorPos, wanderRadius);
        }

        // ─────────────────── Procedural 32x32 Theme Prop Sprites ───────────────────

        private static Sprite CreateAnvilSprite()
        {
            Texture2D tex = NewPixelTex(32, 32);
            Color ironDark = new Color(0.22f, 0.24f, 0.28f);
            Color ironMid  = new Color(0.42f, 0.45f, 0.50f);
            Color ironHi   = new Color(0.68f, 0.72f, 0.78f);
            Color wood     = new Color(0.45f, 0.28f, 0.16f);

            // Wooden stump base
            FillRect(tex, 8, 2, 16, 8, wood);
            // Anvil body & horn
            FillRect(tex, 10, 10, 12, 6, ironDark);
            FillRect(tex, 6, 16, 20, 6, ironMid);
            FillRect(tex, 4, 18, 5, 3, ironMid);
            FillRect(tex, 7, 20, 18, 2, ironHi);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateWorkbenchSprite()
        {
            Texture2D tex = NewPixelTex(32, 32);
            Color woodDark = new Color(0.35f, 0.22f, 0.12f);
            Color woodTop  = new Color(0.62f, 0.42f, 0.24f);
            Color steel    = new Color(0.75f, 0.78f, 0.82f);

            FillRect(tex, 3, 4, 4, 14, woodDark);
            FillRect(tex, 25, 4, 4, 14, woodDark);
            FillRect(tex, 2, 16, 28, 7, woodTop);
            // Saw & hammer on top
            FillRect(tex, 6, 23, 10, 2, steel);
            FillRect(tex, 20, 23, 5, 3, steel);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateBakerOvenSprite()
        {
            Texture2D tex = NewPixelTex(32, 32);
            Color brick    = new Color(0.66f, 0.34f, 0.24f);
            Color brickDk  = new Color(0.46f, 0.22f, 0.16f);
            Color fireGlow = new Color(1.0f, 0.62f, 0.18f);
            Color fireCore = new Color(1.0f, 0.90f, 0.45f);

            FillRect(tex, 4, 2, 24, 26, brick);
            FillRect(tex, 4, 24, 24, 4, brickDk);
            FillRect(tex, 12, 28, 8, 4, brickDk); // Chimney
            // Oven arch
            FillRect(tex, 10, 4, 12, 11, brickDk);
            FillRect(tex, 12, 5, 8, 8, fireGlow);
            FillRect(tex, 14, 6, 4, 4, fireCore);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateBreadCounterSprite()
        {
            Texture2D tex = NewPixelTex(32, 32);
            Color wood     = new Color(0.58f, 0.38f, 0.22f);
            Color woodDk   = new Color(0.38f, 0.24f, 0.14f);
            Color crust    = new Color(0.88f, 0.60f, 0.26f);
            Color crustHi  = new Color(0.98f, 0.80f, 0.44f);

            FillRect(tex, 2, 4, 28, 14, woodDk);
            FillRect(tex, 2, 16, 28, 5, wood);
            // Golden bread loaves
            FillRect(tex, 5, 21, 7, 4, crust);
            FillRect(tex, 6, 23, 5, 2, crustHi);
            FillRect(tex, 14, 21, 6, 4, crust);
            FillRect(tex, 15, 23, 4, 2, crustHi);
            FillRect(tex, 22, 21, 6, 4, crust);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateHerbalCauldronSprite()
        {
            Texture2D tex = NewPixelTex(32, 32);
            Color iron     = new Color(0.20f, 0.22f, 0.26f);
            Color ironRim  = new Color(0.36f, 0.40f, 0.46f);
            Color brew     = new Color(0.32f, 0.82f, 0.45f);
            Color brewHi   = new Color(0.65f, 0.96f, 0.72f);

            FillRect(tex, 7, 4, 18, 14, iron);
            FillRect(tex, 6, 17, 20, 4, ironRim);
            FillRect(tex, 9, 19, 14, 3, brew);
            FillRect(tex, 12, 23, 3, 3, brewHi);
            FillRect(tex, 17, 25, 2, 2, brewHi);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateStoreShelfSprite()
        {
            Texture2D tex = NewPixelTex(32, 32);
            Color woodDk   = new Color(0.36f, 0.22f, 0.12f);
            Color wood     = new Color(0.56f, 0.36f, 0.20f);
            Color jarRed   = new Color(0.88f, 0.30f, 0.26f);
            Color jarGrn   = new Color(0.32f, 0.72f, 0.34f);
            Color jarGold  = new Color(0.94f, 0.76f, 0.26f);

            FillRect(tex, 3, 2, 26, 26, woodDk);
            FillRect(tex, 5, 4, 22, 6, wood);
            FillRect(tex, 5, 13, 22, 6, wood);
            FillRect(tex, 5, 21, 22, 5, wood);
            // Seed jars & goods
            FillRect(tex, 7, 15, 4, 5, jarRed);
            FillRect(tex, 13, 15, 4, 5, jarGrn);
            FillRect(tex, 20, 15, 5, 5, jarGold);
            FillRect(tex, 8, 22, 5, 4, jarGold);
            FillRect(tex, 16, 22, 5, 4, jarRed);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Texture2D NewPixelTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;
            tex.SetPixels(cols);
            return tex;
        }

        private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            for (int py = y; py < y + h && py < tex.height; py++)
            {
                for (int px = x; px < x + w && px < tex.width; px++)
                {
                    if (px >= 0 && py >= 0) tex.SetPixel(px, py, c);
                }
            }
        }

        // ─────────────────── Scene Object Helpers ───────────────────

        private static Transform CreatePoint(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static Sprite LoadSprite(string name) => Resources.Load<Sprite>($"Village/{name}");

        private static void CreateSpriteObj(Transform parent, string name, Sprite sp, Vector3 pos, int order, bool addYOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            if (addYOrder) go.AddComponent<TopDownYOrder>();
        }

        private static void CreateWall(Transform parent, Sprite wall, Vector3 pos)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = wall;
            sr.sortingOrder = -9980;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
        }

        private static void CreateProp(Transform parent, string name, Sprite sp, Vector3 pos, Vector2 colliderSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            go.AddComponent<TopDownYOrder>();
            var col = go.AddComponent<BoxCollider2D>();
            col.size = colliderSize;
        }

        private static GameObject CreateInteractable(Transform parent, string name, Sprite sp, Vector3 pos, Vector2 size, string label, bool isTrigger)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;

            SpriteRenderer sr = null;
            if (sp != null)
            {
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                if (isTrigger) sr.sortingOrder = -9940;
                else go.AddComponent<TopDownYOrder>();
            }

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = isTrigger;

            var promptGO = new GameObject("PromptLabel");
            promptGO.transform.SetParent(go.transform, false);
            promptGO.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var tm = promptGO.AddComponent<TextMesh>();
            tm.text = $"[E] {label}";
            tm.fontSize = 44;
            tm.characterSize = 0.025f;
            tm.alignment = TextAlignment.Left;
            tm.anchor = TextAnchor.MiddleLeft;
            var mr = promptGO.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 5002;
            InteractionPromptBubble.AttachOrUpgrade(promptGO, PromptStyle.Auto, label);
            promptGO.SetActive(false);

            var wi = go.AddComponent<WorldInteractable>();
            wi.PromptLabel = label;
            wi.ConfigurePrompt(promptGO, tm, sr);

            return go;
        }
    }
}
