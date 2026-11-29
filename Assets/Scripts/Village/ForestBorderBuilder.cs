using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmingSystem.Village
{
    /// <summary>
    /// Surrounds Willowbrook Village with a multi-row 16-bit forest border,
    /// extended grass backdrop (to prevent camera void at map edges), and
    /// solid invisible world boundary colliders.
    /// </summary>
    public static class ForestBorderBuilder
    {
        private static bool hookRegistered;

        // Playable village interior bounds (inside the inner tree line)
        private const float MinPlayX = -15.0f;
        private const float MaxPlayX = 17.0f;
        private const float MinPlayY = -8.8f;
        private const float MaxPlayY = 10.8f;

        // Existing VillageSceneSetup ground meadow bounds
        private const int ExistingMinX = -16;
        private const int ExistingMaxX = 18;
        private const int ExistingMinY = -10;
        private const int ExistingMaxY = 12;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterHook()
        {
            if (hookRegistered) return;
            hookRegistered = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu") return;
            BuildIfNeeded();
        }

        public static void BuildIfNeeded()
        {
            if (GameObject.Find("WorldForestBorder") != null) return;

            Sprite grass = Resources.Load<Sprite>("Village/grass_meadow");
            Sprite treeRound = Resources.Load<Sprite>("Village/tree_round");
            Sprite treePine = Resources.Load<Sprite>("Village/tree_pine");
            Sprite bush = Resources.Load<Sprite>("Village/bush_round");

            if (treeRound == null && treePine == null) return;

            GameObject root = new GameObject("WorldForestBorder");

            // 0. Pure Black Void Backdrop around PlayerHouseInterior (centered at y = 40)
            CreateInteriorVoid(root.transform);

            // 1. Extended Grass Backdrop so camera never sees grey void at the edges
            if (grass != null)
            {
                GameObject grassRoot = new GameObject("OuterGrass");
                grassRoot.transform.SetParent(root.transform, false);
                for (int x = ExistingMinX - 8; x <= ExistingMaxX + 8; x++)
                {
                    for (int y = ExistingMinY - 6; y <= ExistingMaxY + 6; y++)
                    {
                        if (x >= ExistingMinX && x <= ExistingMaxX && y >= ExistingMinY && y <= ExistingMaxY)
                            continue;

                        GameObject tile = new GameObject("OuterGrassTile");
                        tile.transform.SetParent(grassRoot.transform, false);
                        tile.transform.position = new Vector3(x, y, 0f);
                        var sr = tile.AddComponent<SpriteRenderer>();
                        sr.sprite = grass;
                        sr.sortingOrder = -10000;
                    }
                }
            }

            // 2. Solid World Boundary Colliders along the inner edge of the forest
            CreateWall(root.transform, "WorldBorder_North", new Vector2((MinPlayX + MaxPlayX) * 0.5f, MaxPlayY + 0.75f), new Vector2(MaxPlayX - MinPlayX + 4f, 1.5f));
            CreateWall(root.transform, "WorldBorder_South", new Vector2((MinPlayX + MaxPlayX) * 0.5f, MinPlayY - 0.75f), new Vector2(MaxPlayX - MinPlayX + 4f, 1.5f));
            CreateWall(root.transform, "WorldBorder_West",  new Vector2(MinPlayX - 0.75f, (MinPlayY + MaxPlayY) * 0.5f), new Vector2(1.5f, MaxPlayY - MinPlayY + 4f));
            CreateWall(root.transform, "WorldBorder_East",  new Vector2(MaxPlayX + 0.75f, (MinPlayY + MaxPlayY) * 0.5f), new Vector2(1.5f, MaxPlayY - MinPlayY + 4f));

            // 3. Dense 3-Row Staggered Forest Ring surrounding the village
            GameObject treesRoot = new GameObject("ForestTrees");
            treesRoot.transform.SetParent(root.transform, false);

            var rng = new System.Random(20261130);

            for (float y = MinPlayY - 5.4f; y <= MaxPlayY + 5.6f; y += 1.65f)
            {
                for (float x = MinPlayX - 6.0f; x <= MaxPlayX + 6.0f; x += 1.75f)
                {
                    // Skip inside the playable village area
                    if (x > MinPlayX - 0.3f && x < MaxPlayX + 0.3f && y > MinPlayY - 0.3f && y < MaxPlayY + 0.3f)
                        continue;

                    float jx = (float)(rng.NextDouble() * 0.65 - 0.325);
                    float jy = (float)(rng.NextDouble() * 0.55 - 0.275);
                    Vector3 pos = new Vector3(x + jx, y + jy, 0f);

                    // Pick tree_round or tree_pine (fallback if treePine not yet imported)
                    Sprite chosenTree = (treePine != null && rng.NextDouble() < 0.52) ? treePine : treeRound;
                    if (chosenTree == null) chosenTree = treePine ?? treeRound;

                    CreateForestObject(treesRoot.transform, "ForestTree", chosenTree, pos);

                    // Scatter bushes along the inner forest edge for natural transition
                    bool nearInnerEdge =
                        (x >= MinPlayX - 2.2f && x <= MaxPlayX + 2.2f) &&
                        (y >= MinPlayY - 2.2f && y <= MaxPlayY + 2.2f);
                    if (bush != null && nearInnerEdge && rng.NextDouble() < 0.38)
                    {
                        Vector3 bushPos = pos + new Vector3(
                            (float)(rng.NextDouble() * 0.9 - 0.45),
                            (float)(rng.NextDouble() * 0.6 - 0.3),
                            0f);
                        CreateForestObject(treesRoot.transform, "ForestBush", bush, bushPos);
                    }
                }
            }
        }

        private static void CreateInteriorVoid(Transform parent)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.black);
            tex.Apply();
            Sprite blackSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            GameObject voidObj = new GameObject("InteriorVoidBackdrop");
            voidObj.transform.SetParent(parent, false);
            voidObj.transform.position = new Vector3(0f, 40f, 0f);
            voidObj.transform.localScale = new Vector3(60f, 40f, 1f);
            var sr = voidObj.AddComponent<SpriteRenderer>();
            sr.sprite = blackSprite;
            sr.sortingOrder = -20000;
        }

        private static void CreateWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            var col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;
        }

        private static void CreateForestObject(Transform parent, string name, Sprite sprite, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            // Static Y-order sorting so north trees appear behind player and south trees in front
            var yOrder = go.AddComponent<TopDownYOrder>();
            yOrder.UpdateSorting();
        }
    }
}
