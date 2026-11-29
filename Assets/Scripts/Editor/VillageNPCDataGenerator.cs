#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Generates modular NPCProfileData ScriptableObjects for Willowbrook Village.
    /// </summary>
    public static class VillageNPCDataGenerator
    {
        public const string NPCS_DIR = "Assets/ScriptableObjects/NPCs";

        [MenuItem("Last Harvest/Generate Village NPC Profiles")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(NPCS_DIR))
                Directory.CreateDirectory(NPCS_DIR);

            CreateBram();
            CreateClara();
            CreateRowan();
            CreateGideon();
            CreateMartha();
            CreatePip();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green>[VillageNPCDataGenerator] Generated 6 NPCProfileData assets in Assets/ScriptableObjects/NPCs/</color>");
        }

        private static NPCProfileData LoadOrCreate(string fileName)
        {
            string path = $"{NPCS_DIR}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<NPCProfileData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<NPCProfileData>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void CreateBram()
        {
            var npc = LoadOrCreate("NPC_Bram");
            npc.npcName = "Old Farmer Bram";
            npc.occupation = "Retired Village Farmer";
            npc.personality = "Warm, weathered, and endlessly patient with newcomers.";
            npc.accentColor = new Color(0.32f, 0.58f, 0.36f, 1f);
            npc.opensGeneralStore = false;

            npc.firstMeetingLines = new List<string>
            {
                "Well now, you must be the newcomer moving into the old homestead! Welcome to Willowbrook.",
                "Your soil's been sitting untouched for seasons, so it'll take some elbow grease before anything sprouts.",
                "If you need seeds to get started, head east into the Village Square and visit Clara's General Store. She'll set you right."
            };

            npc.dialogueEntries = new List<NPCDialogueEntry>
            {
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GameplayInformation,
                    lines = new List<string>
                    {
                        "Working the land is simple once you get the rhythm: use your Hoe to till the dry earth, sow your seeds, and water them every single day.",
                        "Crops won't grow overnight if you forget to water them! And when evening rolls around after 7:00 PM, head back to your cottage bed to rest."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GeneralConversation,
                    lines = new List<string>
                    {
                        "My knees tell me when rain's coming better than any almanac. Today feels crisp and good for root crops.",
                        "Used to tend twenty plots myself before my back gave out. Seeing smoke from your cottage chimney again warms my heart."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.VillageLore,
                    lines = new List<string>
                    {
                        "Willowbrook used to be a bustling crossroads before the Agricultural Syndicate started demanding steep tribute quotas from every borderland farm."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Hints,
                    lines = new List<string>
                    {
                        "Turnips grow fast and steady — perfect for your first harvest. Once you've got extra coin, talk to The Merchant in the square for rarer seeds!"
                    }
                }
            };
            EditorUtility.SetDirty(npc);
        }

        private static void CreateClara()
        {
            var npc = LoadOrCreate("NPC_Clara");
            npc.npcName = "Shopkeeper Clara";
            npc.occupation = "General Store Owner";
            npc.personality = "Cheerful, organized, and always ready with a fair price.";
            npc.accentColor = new Color(0.24f, 0.45f, 0.28f, 1f);
            npc.opensGeneralStore = false;
            npc.opensMerchantShop = true;
            npc.shopButtonLabel = "Open Merchant Shop";

            npc.firstMeetingLines = new List<string>
            {
                "Oh, hello! You're the new farmer from the west cottage, aren't you? I'm Clara!",
                "I run the General Store and handle the village market—I stock rotating seeds every 2 minutes and buy all your harvested crops for gold!",
                "Whenever you're ready to buy seeds or sell your harvest, just talk to me or step up to my shop counter for starter seeds!"
            };

            npc.dialogueEntries = new List<NPCDialogueEntry>
            {
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GameplayInformation,
                    lines = new List<string>
                    {
                        "I rotate fresh and rare seed stock every 2 minutes, and I'll buy any harvested crops you bring me for gold! You can also grab steady starter seeds at my counter."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GeneralConversation,
                    lines = new List<string>
                    {
                        "I've been sorting seed packets since dawn. Nothing beats the smell of fresh soil and cedar shelves."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.VillageLore,
                    lines = new List<string>
                    {
                        "My grandmother built this store with timber from Gideon's grandfather. Half the village still owes their first harvest to these shelves."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Hints,
                    lines = new List<string>
                    {
                        "Check the Notice Board in the Village Square if you ever lose track of your Syndicate Quota deadline!"
                    }
                }
            };
            EditorUtility.SetDirty(npc);
        }

        private static void CreateRowan()
        {
            var npc = LoadOrCreate("NPC_Rowan");
            npc.npcName = "Wanderer Rowan";
            npc.occupation = "Drifter & Lorekeeper";
            npc.personality = "Cryptic, observant, and fond of old borderland secrets.";
            npc.accentColor = new Color(0.45f, 0.31f, 0.56f, 1f);
            npc.opensGeneralStore = false;

            npc.firstMeetingLines = new List<string>
            {
                "Another soul bound to the borderland soil... I saw you arrive. That brass Pocket Watch you carry is no ordinary timepiece.",
                "Stay sharp, farmer. Willowbrook looks peaceful, yet the Syndicate's clock never stops ticking."
            };

            npc.dialogueEntries = new List<NPCDialogueEntry>
            {
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Rumors,
                    lines = new List<string>
                    {
                        "They say The Merchant in the square trades more than common turnips. Every two minutes his crate rotates — and once in a blue moon, he carries Heavenly Seeds."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Hints,
                    lines = new List<string>
                    {
                        "If a day goes terribly wrong — crops withered or a deadline missed — select your Pocket Watch on the hotbar and press [E]. Time remembers."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.VillageLore,
                    lines = new List<string>
                    {
                        "Long before the Syndicate drew borders on maps, Willowbrook's well was a meeting stone for traveling seed-keepers."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GeneralConversation,
                    lines = new List<string>
                    {
                        "I don't stay in one town for long, yet something about this valley keeps me lingering by the well."
                    }
                }
            };
            EditorUtility.SetDirty(npc);
        }

        private static void CreateGideon()
        {
            var npc = LoadOrCreate("NPC_Gideon");
            npc.npcName = "Carpenter Gideon";
            npc.occupation = "Village Carpenter";
            npc.personality = "Gruff on the outside, proud of honest woodwork.";
            npc.accentColor = new Color(0.68f, 0.38f, 0.22f, 1f);
            npc.opensGeneralStore = false;

            npc.firstMeetingLines = new List<string>
            {
                "Hey there. Name's Gideon. I patched up the roof on your cottage and mended the fence around your field last week.",
                "It's plain and sturdy — a good place to rest your head and stash spare supplies in your chest."
            };

            npc.dialogueEntries = new List<NPCDialogueEntry>
            {
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GeneralConversation,
                    lines = new List<string>
                    {
                        "Good oak takes patience. Same goes for a farm — don't rush it, just keep your tools sharp."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GameplayInformation,
                    lines = new List<string>
                    {
                        "Your cottage has a sturdy Storage Chest inside if your bag gets crowded, and a warm bed when night falls."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.VillageLore,
                    lines = new List<string>
                    {
                        "Every fence post and shop sign in Willowbrook came out of this workshop. When the village thrives, the timber shines."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Rumors,
                    lines = new List<string>
                    {
                        "Heard the Syndicate inspector grumbling about raising quotas next season. Best build up a healthy reserve of gold early!"
                    }
                }
            };
            EditorUtility.SetDirty(npc);
        }

        private static void CreateMartha()
        {
            var npc = LoadOrCreate("NPC_Martha");
            npc.npcName = "Baker Martha";
            npc.occupation = "Village Baker";
            npc.personality = "Jolly, gossipy, and always smells like warm bread.";
            npc.accentColor = new Color(0.84f, 0.58f, 0.26f, 1f);
            npc.opensGeneralStore = false;

            npc.firstMeetingLines = new List<string>
            {
                "Oh, a fresh face in Willowbrook! I'm Martha. Once your farm is booming, I'll be cheering you on from the square!"
            };

            npc.dialogueEntries = new List<NPCDialogueEntry>
            {
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GeneralConversation,
                    lines = new List<string>
                    {
                        "Nothing brings neighbors together like fresh harvest soup and crusty rye loaves."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Rumors,
                    lines = new List<string>
                    {
                        "Did you see The Merchant's stall in the square? He never takes off that cloak, and he pays top gold for Starfruit and Golden Melons!"
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.VillageLore,
                    lines = new List<string>
                    {
                        "Every autumn, we used to hang harvest gold ribbons on the Notice Board. Maybe if your farm prospers, we'll bring that tradition back."
                    }
                }
            };
            EditorUtility.SetDirty(npc);
        }

        private static void CreatePip()
        {
            var npc = LoadOrCreate("NPC_Pip");
            npc.npcName = "Herbalist Pip";
            npc.occupation = "Village Botanist";
            npc.personality = "Curious, gentle, and fascinated by rare plants.";
            npc.accentColor = new Color(0.38f, 0.58f, 0.44f, 1f);
            npc.opensGeneralStore = false;

            npc.firstMeetingLines = new List<string>
            {
                "Hi! I'm Pip. I study the wildflowers around Willowbrook. Your soil has a wonderful earthy scent — it's ready for planting!"
            };

            npc.dialogueEntries = new List<NPCDialogueEntry>
            {
                new NPCDialogueEntry
                {
                    category = DialogueCategory.GameplayInformation,
                    lines = new List<string>
                    {
                        "Strawberries and Blueberries are a bit pricier than Turnips, but they're worth every coin when The Merchant buys your harvest!"
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Hints,
                    lines = new List<string>
                    {
                        "If you ever plant something in the wrong spot, your Shovel can dig it right up."
                    }
                },
                new NPCDialogueEntry
                {
                    category = DialogueCategory.Rumors,
                    lines = new List<string>
                    {
                        "I once saw a glowing Heavenly Fruit sprout in an old ledger illustration. I wonder if anyone in Willowbrook will ever grow one..."
                    }
                }
            };
            EditorUtility.SetDirty(npc);
        }
    }
}
#endif
