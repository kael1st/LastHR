using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    public enum NPCDirection { Down, Up, Left, Right }

    public class NPCSpriteSet
    {
        public Sprite idleDown, idleUp, idleLeft, idleRight;
        public Sprite[] walkDown  = new Sprite[4];
        public Sprite[] walkUp    = new Sprite[4];
        public Sprite[] walkLeft  = new Sprite[4];
        public Sprite[] walkRight = new Sprite[4];

        public Sprite GetIdle(NPCDirection dir)
        {
            switch (dir)
            {
                case NPCDirection.Up:    return idleUp;
                case NPCDirection.Left:  return idleLeft;
                case NPCDirection.Right: return idleRight;
                default:                 return idleDown;
            }
        }

        public Sprite GetWalk(NPCDirection dir, int frame)
        {
            int f = ((frame % 4) + 4) % 4;
            switch (dir)
            {
                case NPCDirection.Up:    return walkUp[f];
                case NPCDirection.Left:  return walkLeft[f];
                case NPCDirection.Right: return walkRight[f];
                default:                 return walkDown[f];
            }
        }
    }

    /// <summary>
    /// Loads each NPC's dedicated 4-directional Idle + 4-frame Walk Cycle sprites
    /// from Assets/Resources/NPCs/&lt;NpcFolder&gt;/ (matching Assets/Sprites/NPCs/&lt;NpcFolder&gt;/).
    /// </summary>
    public static class NPCDirectionalSprites
    {
        private static readonly Dictionary<string, NPCSpriteSet> cache = new Dictionary<string, NPCSpriteSet>();

        public static NPCSpriteSet GetOrCreateForNPC(string npcKey)
        {
            string folder = ResolveFolderName(npcKey);
            if (cache.TryGetValue(folder, out var existing)) return existing;

            NPCSpriteSet set = LoadSetFromResources(folder);
            cache[folder] = set;
            return set;
        }

        private static string ResolveFolderName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "Bram";
            string k = key.ToLowerInvariant();
            if (k.Contains("clara") || k.Contains("shopkeeper")) return "Clara";
            if (k.Contains("rowan") || k.Contains("wanderer"))   return "Rowan";
            if (k.Contains("gideon") || k.Contains("carpenter")) return "Gideon";
            if (k.Contains("martha") || k.Contains("baker"))     return "Martha";
            if (k.Contains("pip") || k.Contains("herbalist"))    return "Pip";
            return "Bram";
        }

        private static NPCSpriteSet LoadSetFromResources(string folder)
        {
            var set = new NPCSpriteSet
            {
                idleDown  = LoadSprite($"NPCs/{folder}/idle_down"),
                idleUp    = LoadSprite($"NPCs/{folder}/idle_up"),
                idleLeft  = LoadSprite($"NPCs/{folder}/idle_left"),
                idleRight = LoadSprite($"NPCs/{folder}/idle_right")
            };

            for (int f = 0; f < 4; f++)
            {
                set.walkDown[f]  = LoadSprite($"NPCs/{folder}/walk_down_{f}");
                set.walkUp[f]    = LoadSprite($"NPCs/{folder}/walk_up_{f}");
                set.walkLeft[f]  = LoadSprite($"NPCs/{folder}/walk_left_{f}");
                set.walkRight[f] = LoadSprite($"NPCs/{folder}/walk_right_{f}");
            }

            return set;
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null && Mathf.Approximately(sp.pixelsPerUnit, 64f))
                return sp;

            Texture2D tex = sp != null ? sp.texture : Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f);
            }
            return sp;
        }
    }
}
