using System;
using UnityEngine;

namespace FarmingSystem
{
    public enum Chapter1Stage
    {
        Stage1_ExploreVillage = 0,
        Stage2_AcquireFirstSeeds = 1,
        Stage3_PrepareFarmland = 2,
        Stage4_GrowAndHarvest = 3,
        Stage5_FirstTrading = 4,
        Stage6_DailyQuotaIntro = 5,
        Completed_DailyLoop = 6
    }

    /// <summary>
    /// Orchestrates Chapter 1: FIRST HARVEST progression across 6 stages:
    /// 1. Explore the Village -> 2. Acquire First Seeds -> 3. Prepare Farmland ->
    /// 4. Grow and Harvest -> 5. First Trading Experience -> 6. Introduction to Daily Quota.
    /// Synchronizes with GameStateSnapshot for consistent Time Rewind behavior.
    /// </summary>
    public class Chapter1ProgressionManager : MonoBehaviour
    {
        public static Chapter1ProgressionManager Instance { get; private set; }

        [Header("Current Progression (Read Only)")]
        [SerializeField] private Chapter1Stage currentStage = Chapter1Stage.Stage1_ExploreVillage;

        [Header("Milestone Flags")]
        [SerializeField] private bool hasExploredVillage = false;
        [SerializeField] private bool hasBoughtSeeds = false;
        [SerializeField] private bool hasPreparedPlot = false;
        [SerializeField] private bool hasHarvestedCrop = false;
        [SerializeField] private bool hasSoldCrop = false;
        [SerializeField] private bool hasActivatedQuota = false;

        // Sub-step tracking for contextual Stage 3 guidance
        private bool hasTilledAnyPlot = false;
        private bool hasPlantedAnySeed = false;
        private bool hasWateredAnyPlot = false;

        public Chapter1Stage CurrentStage => currentStage;
        public bool HasExploredVillage => hasExploredVillage;
        public bool HasBoughtSeeds => hasBoughtSeeds;
        public bool HasPreparedPlot => hasPreparedPlot;
        public bool HasHarvestedCrop => hasHarvestedCrop;
        public bool HasSoldCrop => hasSoldCrop;
        public bool HasActivatedQuota => hasActivatedQuota;

        public bool HasTilledAnyPlot => hasTilledAnyPlot;
        public bool HasPlantedAnySeed => hasPlantedAnySeed;
        public bool HasWateredAnyPlot => hasWateredAnyPlot;

        public event Action<Chapter1Stage> OnStageChanged;
        public event Action OnShowQuotaIntroEvent;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            // Ensure QuotaManager starts in peaceful tutorial mode if not yet activated
            if (!hasActivatedQuota && QuotaManager.Instance != null && QuotaManager.Instance.IsQuotaActive)
            {
                QuotaManager.Instance.DeactivateQuotaForTutorial();
            }

            OnStageChanged?.Invoke(currentStage);
        }

        // ─────────────────── Stage & Milestone Triggers ───────────────────

        public void NotifyLocationVisited(string locationName)
        {
            if (currentStage != Chapter1Stage.Stage1_ExploreVillage) return;

            if (!string.IsNullOrEmpty(locationName) &&
                (locationName.Contains("Village") || locationName.Contains("Store") || locationName.Contains("Square")))
            {
                // Visiting the village square or store counts toward exploration,
                // and talking to Bram/Clara or opening the store completes Stage 1.
                OnStageChanged?.Invoke(currentStage);
            }
        }

        public void NotifyNPCTalked(NPCProfileData profile)
        {
            if (profile == null) return;

            if (currentStage == Chapter1Stage.Stage1_ExploreVillage)
            {
                hasExploredVillage = true;
                AdvanceToStage(Chapter1Stage.Stage2_AcquireFirstSeeds,
                    "Stage 1 Complete! Visit Clara's General Store (east of the square) to buy your first seeds.");
            }
        }

        public void NotifyNoticeBoardOpened()
        {
            if (currentStage == Chapter1Stage.Stage1_ExploreVillage)
            {
                hasExploredVillage = true;
                AdvanceToStage(Chapter1Stage.Stage2_AcquireFirstSeeds,
                    "Stage 1 Complete! Visit Clara's General Store to purchase your first seeds.");
            }
        }

        public void NotifyGeneralStoreOpened()
        {
            if (currentStage == Chapter1Stage.Stage1_ExploreVillage)
            {
                hasExploredVillage = true;
                AdvanceToStage(Chapter1Stage.Stage2_AcquireFirstSeeds, null);
            }
        }

        public void NotifySeedsPurchased(ItemData seedItem, int quantity)
        {
            if (seedItem == null || !seedItem.IsSeed || quantity <= 0) return;

            hasExploredVillage = true;
            if (!hasBoughtSeeds)
            {
                hasBoughtSeeds = true;
                if (currentStage < Chapter1Stage.Stage3_PrepareFarmland)
                {
                    AdvanceToStage(Chapter1Stage.Stage3_PrepareFarmland,
                        "Seeds acquired! Head to your farmland west of the square: Till with Hoe [1], Plant seeds, and Water [2].");
                }
            }
        }

        public void NotifyPlotTilled(GardenPlot plot)
        {
            if (!hasTilledAnyPlot)
            {
                hasTilledAnyPlot = true;
                OnStageChanged?.Invoke(currentStage);
            }
        }

        public void NotifySeedPlanted(GardenPlot plot, CropData crop)
        {
            if (!hasPlantedAnySeed)
            {
                hasPlantedAnySeed = true;
                OnStageChanged?.Invoke(currentStage);
            }
        }

        public void NotifyPlotWatered(GardenPlot plot)
        {
            if (!hasWateredAnyPlot)
            {
                hasWateredAnyPlot = true;
            }

            if (plot != null && plot.HasCrop && !hasPreparedPlot)
            {
                hasPreparedPlot = true;
                if (currentStage <= Chapter1Stage.Stage3_PrepareFarmland)
                {
                    AdvanceToStage(Chapter1Stage.Stage4_GrowAndHarvest,
                        "Great! Keep your crop watered. Watch it grow through its stages, then click to harvest when ripe!");
                }
            }
            else
            {
                OnStageChanged?.Invoke(currentStage);
            }
        }

        public void NotifyCropHarvested(CropData crop, int yield)
        {
            if (yield <= 0) return;

            if (!hasHarvestedCrop)
            {
                hasHarvestedCrop = true;
                hasPreparedPlot = true;
                if (currentStage <= Chapter1Stage.Stage4_GrowAndHarvest)
                {
                    AdvanceToStage(Chapter1Stage.Stage5_FirstTrading,
                        "First harvest! Bring your crops to Clara's market stall in the Village Square to sell them for Coins.");
                }
            }
        }

        public void NotifyCropSold(ItemData item, int quantity, long totalPayout)
        {
            if (totalPayout <= 0) return;

            if (!hasSoldCrop)
            {
                hasSoldCrop = true;
                hasHarvestedCrop = true;
                if (currentStage <= Chapter1Stage.Stage5_FirstTrading)
                {
                    AdvanceToStage(Chapter1Stage.Stage6_DailyQuotaIntro, null);
                    OnShowQuotaIntroEvent?.Invoke();
                }
            }
        }

        /// <summary>
        /// Completes Stage 6 and activates the Daily Quota survival loop.
        /// </summary>
        public void CompleteStage6AndActivateQuota()
        {
            if (hasActivatedQuota) return;

            hasActivatedQuota = true;
            currentStage = Chapter1Stage.Completed_DailyLoop;

            if (QuotaManager.Instance != null)
            {
                int day = GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1;
                QuotaManager.Instance.ActivateDailyQuota(day);
            }

            OnStageChanged?.Invoke(currentStage);
        }

        private void AdvanceToStage(Chapter1Stage nextStage, string toastMessage)
        {
            if (nextStage <= currentStage) return;
            currentStage = nextStage;
            OnStageChanged?.Invoke(currentStage);

            if (!string.IsNullOrEmpty(toastMessage) && InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(toastMessage, true);
            }
        }

        // ─────────────────── Time Rewind Integration ───────────────────

        public void CaptureSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;

            snap.chapter1Stage = (int)currentStage;
            snap.hasExploredVillage = hasExploredVillage;
            snap.hasBoughtSeeds = hasBoughtSeeds;
            snap.hasPreparedPlot = hasPreparedPlot;
            snap.hasHarvestedCrop = hasHarvestedCrop;
            snap.hasSoldCrop = hasSoldCrop;
            snap.hasActivatedQuota = hasActivatedQuota;
        }

        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;

            currentStage = (Chapter1Stage)Mathf.Clamp(
                snap.chapter1Stage,
                (int)Chapter1Stage.Stage1_ExploreVillage,
                (int)Chapter1Stage.Completed_DailyLoop
            );
            hasExploredVillage = snap.hasExploredVillage;
            hasBoughtSeeds = snap.hasBoughtSeeds;
            hasPreparedPlot = snap.hasPreparedPlot;
            hasHarvestedCrop = snap.hasHarvestedCrop;
            hasSoldCrop = snap.hasSoldCrop;
            hasActivatedQuota = snap.hasActivatedQuota;

            // Keep Stage 3 sub-flags coherent with restored stage
            if (hasPreparedPlot)
            {
                hasTilledAnyPlot = true;
                hasPlantedAnySeed = true;
                hasWateredAnyPlot = true;
            }

            OnStageChanged?.Invoke(currentStage);
        }
    }
}
