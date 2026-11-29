using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    public enum DialogueCategory
    {
        GeneralConversation,
        GameplayInformation,
        VillageLore,
        Rumors,
        Hints
    }

    [Serializable]
    public class NPCDialogueEntry
    {
        public DialogueCategory category = DialogueCategory.GeneralConversation;
        [TextArea(2, 5)]
        public List<string> lines = new List<string>();
    }

    /// <summary>
    /// Modular ScriptableObject holding an NPC's identity, occupation, personality,
    /// and categorized dialogue variations.
    /// </summary>
    [CreateAssetMenu(fileName = "NewNPCProfile", menuName = "Last Harvest/NPC Profile")]
    public class NPCProfileData : ScriptableObject
    {
        [Header("Identity")]
        public string npcName = "Villager";
        public string occupation = "Resident";
        [TextArea(1, 3)]
        public string personality = "Friendly and hardworking.";
        public Color accentColor = new Color(0.32f, 0.58f, 0.36f, 1f);

        [Header("First Greeting")]
        [TextArea(2, 4)]
        public List<string> firstMeetingLines = new List<string>();

        [Header("Categorized Dialogue Variations")]
        public List<NPCDialogueEntry> dialogueEntries = new List<NPCDialogueEntry>();

        [Header("Shop Integration (Optional)")]
        public bool opensGeneralStore = false;
        public bool opensMerchantShop = false;
        public string shopButtonLabel = "Browse General Store";

        public static string GetCategoryLabel(DialogueCategory cat)
        {
            switch (cat)
            {
                case DialogueCategory.GeneralConversation: return "Conversation";
                case DialogueCategory.GameplayInformation: return "Farming & Town";
                case DialogueCategory.VillageLore:         return "Village Lore";
                case DialogueCategory.Rumors:              return "Rumor";
                case DialogueCategory.Hints:               return "Hint";
                default:                                   return "Chat";
            }
        }
    }
}
