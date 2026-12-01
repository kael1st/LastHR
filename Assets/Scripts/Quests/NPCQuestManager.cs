using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    public enum NPCQuestType
    {
        DeliverCrop,
        PlantSeeds
    }

    public enum NPCQuestStatus
    {
        Inactive,
        Active,
        ReadyToTurnIn,
        Completed
    }

    [Serializable]
    public class NPCQuestEntry
    {
        public string questId;
        public string title;
        public string npcName;
        public NPCQuestType questType;
        public string targetKeyword; // Matches ItemData.displayName / name / CropData.cropName
        public int requiredCount = 3;
        public int currentProgress = 0;
        public int rewardCoins = 50;
        public string rewardItemKeyword;
        public int rewardItemCount = 2;
        public NPCQuestStatus status = NPCQuestStatus.Inactive;

        [TextArea(2, 4)] public List<string> activeDialogue = new List<string>();
        [TextArea(2, 4)] public List<string> readyDialogue = new List<string>();
        [TextArea(2, 4)] public List<string> completedDialogue = new List<string>();

        public string GetProgressLabel()
        {
            if (status == NPCQuestStatus.Completed)
                return "Completed";

            int prog = Mathf.Min(currentProgress, requiredCount);
            if (questType == NPCQuestType.DeliverCrop)
                return $"Deliver {prog}/{requiredCount} {targetKeyword}";
            return $"Plant {prog}/{requiredCount} {targetKeyword}";
        }
    }

    /// <summary>
    /// Manages Chapter 2 NPC Quests (delivering crops to villagers and planting seeds for them).
    /// Synchronizes with PlayerInventory, GardenPlot, DialogueUI, and GameStateSnapshot.
    /// </summary>
    public class NPCQuestManager : MonoBehaviour
    {
        public static NPCQuestManager Instance { get; private set; }

        [SerializeField] private List<NPCQuestEntry> quests = new List<NPCQuestEntry>();

        public IReadOnlyList<NPCQuestEntry> Quests => quests;

        public event Action OnQuestsUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeDefaultChapter2Quests();
        }

        private void Start()
        {
            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.OnInventoryChanged += HandleInventoryChanged;
            }
        }

        private void OnDestroy()
        {
            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.OnInventoryChanged -= HandleInventoryChanged;
            }

            if (Instance == this)
                Instance = null;
        }

        private void InitializeDefaultChapter2Quests()
        {
            if (quests.Count > 0) return;

            quests.Add(new NPCQuestEntry
            {
                questId = "ch2_bram_turnips",
                title = "Rain-Ready Turnips",
                npcName = "Old Farmer Bram",
                questType = NPCQuestType.DeliverCrop,
                targetKeyword = "Turnip",
                requiredCount = 3,
                rewardCoins = 45,
                rewardItemKeyword = "CarrotSeeds",
                rewardItemCount = 3,
                status = NPCQuestStatus.Inactive,
                activeDialogue = new List<string>
                {
                    "Aha, the Chapter 2 rains have arrived! Turnips love this wet weather and grow much faster.",
                    "Could you bring me 3 harvested Turnips so I can check their quality? I'll pay you 45 G and share some Carrot Seeds!"
                },
                readyDialogue = new List<string>
                {
                    "Splendid! Those 3 Turnips look plump and rain-fresh!",
                    "Here's your 45 G and 3 Carrot Seeds—remember, Carrots are hardy and unaffected by rain!"
                },
                completedDialogue = new List<string>
                {
                    "Thank you again for those Turnips! Keep an eye on the sky each morning."
                }
            });

            quests.Add(new NPCQuestEntry
            {
                questId = "ch2_martha_carrots",
                title = "Hearty Village Stew",
                npcName = "Baker Martha",
                questType = NPCQuestType.DeliverCrop,
                targetKeyword = "Carrot",
                requiredCount = 3,
                rewardCoins = 55,
                rewardItemKeyword = "StrawberrySeeds",
                rewardItemCount = 2,
                status = NPCQuestStatus.Inactive,
                activeDialogue = new List<string>
                {
                    "With the weather turning damp, everyone in Willowbrook is craving a warm stew!",
                    "If you can deliver 3 Carrots to me, I'll reward you with 55 G and 2 Strawberry Seeds!"
                },
                readyDialogue = new List<string>
                {
                    "Oh, wonderful! These 3 Carrots are crisp and earthy—perfect for the village pot!",
                    "Please take 55 G and these 2 Strawberry Seeds. Just be careful—Strawberries are delicate during Storms!"
                },
                completedDialogue = new List<string>
                {
                    "The stew is simmering away thanks to your Carrots!"
                }
            });

            quests.Add(new NPCQuestEntry
            {
                questId = "ch2_pip_plant_blueberry",
                title = "Botanical Weather Study",
                npcName = "Herbalist Pip",
                questType = NPCQuestType.PlantSeeds,
                targetKeyword = "Blueberry",
                requiredCount = 3,
                rewardCoins = 70,
                rewardItemKeyword = "GoldenMelonSeeds",
                rewardItemCount = 2,
                status = NPCQuestStatus.Inactive,
                activeDialogue = new List<string>
                {
                    "I'm studying how different crops react to Willowbrook's changing skies!",
                    "Could you plant 3 Blueberry Seeds in your farmland? Once you've planted them, come report back to me!"
                },
                readyDialogue = new List<string>
                {
                    "You planted all 3 Blueberry plots! Blueberries flourish in both Rain and Misty Fog.",
                    "Here is 70 G and 2 rare Golden Melon Seeds for your trouble. You've earned the village's trust!"
                },
                completedDialogue = new List<string>
                {
                    "My weather journal is coming along wonderfully thanks to your planting!"
                }
            });
        }

        public void ActivateChapter2Quests()
        {
            InitializeDefaultChapter2Quests();
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].status == NPCQuestStatus.Inactive)
                    quests[i].status = NPCQuestStatus.Active;
            }
            RefreshDeliveryQuestProgress();
            OnQuestsUpdated?.Invoke();
        }

        public void NotifySeedPlanted(CropData crop)
        {
            if (crop == null) return;
            bool changed = false;

            for (int i = 0; i < quests.Count; i++)
            {
                var q = quests[i];
                if (q.questType != NPCQuestType.PlantSeeds) continue;
                if (q.status != NPCQuestStatus.Active && q.status != NPCQuestStatus.ReadyToTurnIn) continue;

                if (MatchesKeyword(crop.cropName, q.targetKeyword) || MatchesKeyword(crop.name, q.targetKeyword))
                {
                    q.currentProgress = Mathf.Min(q.requiredCount, q.currentProgress + 1);
                    if (q.currentProgress >= q.requiredCount)
                    {
                        q.status = NPCQuestStatus.ReadyToTurnIn;
                        if (InventoryUI.Instance != null)
                        {
                            InventoryUI.Instance.ShowNotification(
                                $"Quest Ready: Return to {q.npcName} to complete '{q.title}'!", true);
                        }
                    }
                    changed = true;
                }
            }

            if (changed) OnQuestsUpdated?.Invoke();
        }

        private void HandleInventoryChanged()
        {
            if (RefreshDeliveryQuestProgress())
                OnQuestsUpdated?.Invoke();
        }

        public bool RefreshDeliveryQuestProgress()
        {
            bool changed = false;
            var inv = PlayerInventory.Instance;
            if (inv == null) return false;

            for (int i = 0; i < quests.Count; i++)
            {
                var q = quests[i];
                if (q.questType != NPCQuestType.DeliverCrop) continue;
                if (q.status != NPCQuestStatus.Active && q.status != NPCQuestStatus.ReadyToTurnIn) continue;

                ItemData item = FindItemByKeyword(q.targetKeyword, ItemType.Crop);
                int count = item != null ? inv.CountItem(item) : 0;
                int clamped = Mathf.Min(q.requiredCount, count);
                NPCQuestStatus nextStatus = count >= q.requiredCount ? NPCQuestStatus.ReadyToTurnIn : NPCQuestStatus.Active;

                if (q.currentProgress != clamped || q.status != nextStatus)
                {
                    q.currentProgress = clamped;
                    q.status = nextStatus;
                    changed = true;
                }
            }

            return changed;
        }

        public NPCQuestEntry GetQuestForNPC(string npcName)
        {
            if (string.IsNullOrEmpty(npcName)) return null;
            for (int i = 0; i < quests.Count; i++)
            {
                if (string.Equals(quests[i].npcName, npcName, StringComparison.OrdinalIgnoreCase))
                    return quests[i];
            }
            return null;
        }

        public bool TryCompleteQuest(string questId)
        {
            var q = quests.Find(x => x.questId == questId);
            if (q == null || q.status == NPCQuestStatus.Inactive || q.status == NPCQuestStatus.Completed)
                return false;

            if (q.questType == NPCQuestType.DeliverCrop)
            {
                RefreshDeliveryQuestProgress();
                if (q.status != NPCQuestStatus.ReadyToTurnIn) return false;

                ItemData targetItem = FindItemByKeyword(q.targetKeyword, ItemType.Crop);
                if (targetItem == null || PlayerInventory.Instance == null) return false;
                if (!PlayerInventory.Instance.RemoveItem(targetItem, q.requiredCount)) return false;
            }
            else if (q.questType == NPCQuestType.PlantSeeds)
            {
                if (q.currentProgress < q.requiredCount) return false;
            }

            q.status = NPCQuestStatus.Completed;
            q.currentProgress = q.requiredCount;

            if (q.rewardCoins > 0 && CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.AddCoins(q.rewardCoins);
            }

            if (!string.IsNullOrEmpty(q.rewardItemKeyword) && q.rewardItemCount > 0 && PlayerInventory.Instance != null)
            {
                ItemData rewardItem = FindItemByKeyword(q.rewardItemKeyword, ItemType.Seed);
                if (rewardItem != null)
                    PlayerInventory.Instance.AddItem(rewardItem, q.rewardItemCount);
            }

            AudioManager.Play(SFXType.QuotaMet, 0.85f);
            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    $"Quest Complete: {q.title}! (+{q.rewardCoins} G)", true);
            }

            OnQuestsUpdated?.Invoke();
            return true;
        }

        public int GetCompletedQuestCount()
        {
            int count = 0;
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].status == NPCQuestStatus.Completed) count++;
            }
            return count;
        }

        public int GetTotalQuestCount() => quests.Count;

        public bool AreAllChapter2QuestsCompleted()
        {
            if (quests.Count == 0) return false;
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].status != NPCQuestStatus.Completed)
                    return false;
            }
            return true;
        }

        // ─────────────────── Snapshot Integration ───────────────────

        public void CaptureSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            snap.questSnapshots.Clear();
            for (int i = 0; i < quests.Count; i++)
            {
                snap.questSnapshots.Add(new GameStateSnapshot.QuestSnapshot
                {
                    questId = quests[i].questId,
                    status = (int)quests[i].status,
                    progress = quests[i].currentProgress
                });
            }
        }

        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            InitializeDefaultChapter2Quests();

            if (snap.questSnapshots != null && snap.questSnapshots.Count > 0)
            {
                for (int i = 0; i < snap.questSnapshots.Count; i++)
                {
                    var qs = snap.questSnapshots[i];
                    var q = quests.Find(x => x.questId == qs.questId);
                    if (q != null)
                    {
                        q.status = (NPCQuestStatus)Mathf.Clamp(qs.status, 0, 3);
                        q.currentProgress = qs.progress;
                    }
                }
            }

            RefreshDeliveryQuestProgress();
            OnQuestsUpdated?.Invoke();
        }

        // ─────────────────── Helpers ───────────────────

        private static bool MatchesKeyword(string value, string keyword)
        {
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(keyword)) return false;
            return value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static ItemData FindItemByKeyword(string keyword, ItemType preferredType)
        {
            var allItems = Resources.FindObjectsOfTypeAll<ItemData>();
            ItemData fallback = null;

            for (int i = 0; i < allItems.Length; i++)
            {
                var item = allItems[i];
                if (item == null) continue;

                bool nameMatch = MatchesKeyword(item.name, keyword) ||
                                 MatchesKeyword(item.displayName, keyword) ||
                                 MatchesKeyword(item.id, keyword);
                if (!nameMatch) continue;

                if (item.itemType == preferredType)
                    return item;

                if (fallback == null)
                    fallback = item;
            }

            return fallback;
        }
    }
}
