using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// A lightweight snapshot of the game state captured at the start of each day.
    /// Stores inventory contents and all garden plot states so the Pocket Watch can restore them.
    /// </summary>
    [Serializable]
    public class GameStateSnapshot
    {
        // ────────── Inventory ──────────
        [Serializable]
        public class SlotSnapshot
        {
            /// <summary>ItemData.id of the item in this slot, or empty if the slot is empty.</summary>
            public string itemId;
            public int quantity;
            public CropQuality quality = CropQuality.Normal;
        }

        public List<SlotSnapshot> inventorySlots = new List<SlotSnapshot>();

        // ────────── Garden Plots ──────────
        [Serializable]
        public class PlotSnapshot
        {
            /// <summary>Full scene hierarchy path used to identify the plot after restore.</summary>
            public string plotPath;
            public PlotSoilState soilState;
            public SoilQuality soilQuality = SoilQuality.Standard;
            /// <summary>Name of the CropData ScriptableObject, or empty if no crop is planted.</summary>
            public string cropDataName;
            public int growthStage;
            public bool isRipe;
            public float stageTimer;
            public int harvestCount;
        }

        public List<PlotSnapshot> plotSnapshots = new List<PlotSnapshot>();

        // ────────── Calendar & Currency ──────────
        public int day;
        public string season;
        public long coins;
        public float wateringCanPercent = 100f;

        // ────────── Quota & Deadline System ──────────
        public bool quotaActive = false;
        public int quotaIndex = 1;
        public long quotaProgress = 0;
        public long quotaTarget = 75;
        public int quotaDeadlineDay = 1;
        public bool quotaFulfilled = false;
        public long totalGoldContributed = 0;

        // ────────── Chapter 1 Tutorial Progression ──────────
        public int chapter1Stage = 0;
        public bool hasExploredVillage = false;
        public bool hasBoughtSeeds = false;
        public bool hasPreparedPlot = false;
        public bool hasHarvestedCrop = false;
        public bool hasSoldCrop = false;
        public bool hasActivatedQuota = false;

        // ────────── Chapter 2: Weather, Progression & NPC Quests ──────────
        public bool weatherSystemActive = false;
        public int weatherType = 0;
        public bool chapter2Active = false;
        public bool chapter2Completed = false;
        public bool hasShownChapter2Intro = false;

        [Serializable]
        public class QuestSnapshot
        {
            public string questId;
            public int status;
            public int progress;
        }

        public List<QuestSnapshot> questSnapshots = new List<QuestSnapshot>();

        // ────────── Chapter 3: Fertilizer & Night Raiders ──────────
        public bool chapter3Active = false;
        public bool hasShownChapter3Intro = false;
    }
}
