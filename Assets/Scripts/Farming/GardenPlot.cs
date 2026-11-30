using System.Collections;
using UnityEngine;

namespace FarmingSystem
{
    public enum PlotSoilState
    {
        Untilled,
        TilledDry,
        TilledWatered
    }

    /// <summary>
    /// Represents a single tile/plot of farmland.
    /// Handles tilling, watering, planting, real-time/day-cycle growth, and harvesting.
    /// </summary>
    public class GardenPlot : MonoBehaviour
    {
        [Header("Plot Status")]
        [SerializeField] private PlotSoilState soilState = PlotSoilState.Untilled;
        [SerializeField] private CropData currentCrop;
        [SerializeField] private int currentGrowthStage = 0;
        [SerializeField] private bool isRipe = false;
        [SerializeField] private float stageTimer = 0f;
        [SerializeField] private int harvestCount = 0;

        [Header("Growth Settings")]
        [Tooltip("If true, watered crops grow automatically in real-time over seconds. Can also be advanced via Day Cycle.")]
        [SerializeField] private bool enableRealtimeGrowth = true;

        [Header("Moisture & Soil Decay Settings")]
        [Tooltip("Seconds watered soil stays moist before drying out and needing water again.")]
        [SerializeField] private float moistureDurationSeconds = 18f;
        [Tooltip("Seconds dry tilled soil can sit unwatered before hardening back to Untilled (needs Hoe again).")]
        [SerializeField] private float dryRevertToUntilledSeconds = 35f;

        private float moistureTimer = 0f;
        private float dryTimer = 0f;

        [Header("Visual Renderers")]
        [SerializeField] private SpriteRenderer soilRenderer;
        [SerializeField] private SpriteRenderer cropRenderer;
        [SerializeField] private SpriteRenderer highlightRenderer;

        [Header("Soil Sprites")]
        [SerializeField] private Sprite untilledSprite;
        [SerializeField] private Sprite tilledDrySprite;
        [SerializeField] private Sprite tilledWateredSprite;

        // Public properties
        public PlotSoilState SoilState          => soilState;
        public CropData      CurrentCrop        => currentCrop;
        public int           CurrentGrowthStage => currentGrowthStage;
        public bool          IsRipe             => isRipe;
        public bool          HasCrop            => currentCrop != null;
        public bool          IsWatered          => soilState == PlotSoilState.TilledWatered;
        public bool          IsTilled           => soilState != PlotSoilState.Untilled;
        public int           HarvestCount       => harvestCount;

        private void Awake()
        {
            EnsureComponents();
        }

        private void Start()
        {
            UpdateVisuals();
            SetHighlight(false);
        }

        private void Update()
        {
            if (TimeManager.Instance != null && TimeManager.Instance.IsTimePaused)
                return;

            if (soilState == PlotSoilState.TilledWatered)
            {
                if (enableRealtimeGrowth && HasCrop && !isRipe)
                {
                    UpdateRealtimeGrowth();
                }

                moistureTimer += Time.deltaTime;
                if (moistureTimer >= moistureDurationSeconds)
                {
                    moistureTimer = 0f;
                    dryTimer = 0f;
                    soilState = PlotSoilState.TilledDry;
                    UpdateVisuals();
                }
            }
            else if (soilState == PlotSoilState.TilledDry)
            {
                dryTimer += Time.deltaTime;
                if (dryTimer >= dryRevertToUntilledSeconds)
                {
                    dryTimer = 0f;
                    moistureTimer = 0f;
                    soilState = PlotSoilState.Untilled;
                    UpdateVisuals();
                }
            }
        }

        private void EnsureComponents()
        {
            if (soilRenderer == null)
            {
                Transform soilTrans = transform.Find("SoilVisual");
                if (soilTrans != null)
                    soilRenderer = soilTrans.GetComponent<SpriteRenderer>();
                else
                {
                    GameObject soilObj = new GameObject("SoilVisual");
                    soilObj.transform.SetParent(transform, false);
                    soilRenderer = soilObj.AddComponent<SpriteRenderer>();
                }
            }

            // Ensure soil is behind characters and crops
            soilRenderer.sortingOrder = -500;

            if (cropRenderer == null)
            {
                Transform cropTrans = transform.Find("CropVisual");
                if (cropTrans != null)
                    cropRenderer = cropTrans.GetComponent<SpriteRenderer>();
                else
                {
                    GameObject cropObj = new GameObject("CropVisual");
                    cropObj.transform.SetParent(transform, false);
                    cropObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                    cropRenderer = cropObj.AddComponent<SpriteRenderer>();
                }
            }

            // Crop sorting based on Y for proper depth
            cropRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100) + 10;

            if (highlightRenderer == null)
            {
                Transform hlTrans = transform.Find("HighlightVisual");
                if (hlTrans != null)
                    highlightRenderer = hlTrans.GetComponent<SpriteRenderer>();
                else
                {
                    GameObject hlObj = new GameObject("HighlightVisual");
                    hlObj.transform.SetParent(transform, false);
                    highlightRenderer = hlObj.AddComponent<SpriteRenderer>();
                }
            }
            highlightRenderer.sortingOrder = -490;
        }

        public void ConfigureSprites(Sprite untilled, Sprite tilledDry, Sprite tilledWatered)
        {
            EnsureComponents();
            untilledSprite     = untilled;
            tilledDrySprite    = tilledDry;
            tilledWateredSprite = tilledWatered;
            UpdateVisuals();
        }

        public void ConfigureHighlightSprite(Sprite highlight)
        {
            EnsureComponents();
            if (highlightRenderer != null)
                highlightRenderer.sprite = highlight;
        }

        public void SetHighlight(bool active)
        {
            EnsureComponents();
            if (highlightRenderer != null)
                highlightRenderer.enabled = active;
        }

        public void UpdateVisuals()
        {
            EnsureComponents();

            // 1. Soil Sprite
            if (soilRenderer != null)
            {
                switch (soilState)
                {
                    case PlotSoilState.Untilled:
                        soilRenderer.sprite = untilledSprite;
                        soilRenderer.color  = Color.white;
                        break;
                    case PlotSoilState.TilledDry:
                        soilRenderer.sprite = tilledDrySprite != null ? tilledDrySprite : untilledSprite;
                        soilRenderer.color  = Color.white;
                        break;
                    case PlotSoilState.TilledWatered:
                        soilRenderer.sprite = tilledWateredSprite != null ? tilledWateredSprite : tilledDrySprite;
                        soilRenderer.color  = Color.white;
                        break;
                }
            }

            // 2. Crop Sprite
            if (cropRenderer != null)
            {
                if (currentCrop != null)
                {
                    cropRenderer.enabled = true;
                    cropRenderer.sprite  = currentCrop.GetSpriteForStage(currentGrowthStage);
                }
                else
                {
                    cropRenderer.enabled = false;
                    cropRenderer.sprite  = null;
                }
            }
        }

        private void UpdateRealtimeGrowth()
        {
            stageTimer += Time.deltaTime;
            float duration = currentCrop.realtimeSecondsPerStage;

            if (stageTimer >= duration)
            {
                stageTimer = 0f;
                AdvanceGrowthStage();
            }
        }

        public void AdvanceGrowthStage()
        {
            if (currentCrop == null || isRipe) return;

            currentGrowthStage++;
            if (currentGrowthStage >= currentCrop.MaxStage)
            {
                currentGrowthStage = currentCrop.MaxStage;
                isRipe = true;
            }

            UpdateVisuals();
            if (Application.isPlaying && cropRenderer != null)
                StartCoroutine(AnimateBounce(cropRenderer.transform, 1.15f, 0.15f));
        }

        public void AdvanceDay()
        {
            // Harvest Moon mechanic: watered soil advances growth by 1 stage, then dries out
            if (soilState == PlotSoilState.TilledWatered)
            {
                if (HasCrop && !isRipe)
                    AdvanceGrowthStage();
                // Soil dries out the next morning
                soilState = PlotSoilState.TilledDry;
            }

            stageTimer = 0f;
            UpdateVisuals();
        }

        /// <summary>
        /// Restores this plot to a previously captured snapshot state.
        /// Called by GardenManager.RewindDay() when the Pocket Watch is used.
        /// </summary>
        public void RestoreFromSnapshot(PlotSoilState newSoilState, CropData newCrop,
                                        int newGrowthStage, bool newIsRipe, float newStageTimer, int newHarvestCount = 0)
        {
            soilState          = newSoilState;
            currentCrop        = newCrop;
            currentGrowthStage = newGrowthStage;
            isRipe             = newIsRipe;
            stageTimer         = newStageTimer;
            harvestCount       = newHarvestCount;
            moistureTimer      = 0f;
            dryTimer           = 0f;
            UpdateVisuals();
        }

        public bool Till()
        {
            if (soilState != PlotSoilState.Untilled) return false;

            soilState = PlotSoilState.TilledDry;
            moistureTimer = 0f;
            dryTimer = 0f;
            UpdateVisuals();
            AudioManager.Play(SFXType.HoeTill, 0.9f, 0.08f);
            if (Application.isPlaying && soilRenderer != null)
                StartCoroutine(AnimateBounce(soilRenderer.transform, 1.1f, 0.12f));
            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyPlotTilled(this);
            return true;
        }

        public bool Water()
        {
            if (soilState == PlotSoilState.Untilled)    return false;
            if (soilState == PlotSoilState.TilledWatered) return false;

            soilState = PlotSoilState.TilledWatered;
            moistureTimer = 0f;
            dryTimer = 0f;
            UpdateVisuals();
            AudioManager.Play(SFXType.WaterSplash, 0.85f, 0.06f);
            if (Application.isPlaying && soilRenderer != null)
                StartCoroutine(AnimateBounce(soilRenderer.transform, 1.08f, 0.12f));
            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyPlotWatered(this);
            return true;
        }

        public bool Plant(ItemData seedItem)
        {
            if (soilState == PlotSoilState.Untilled) return false;
            if (HasCrop)                             return false;
            if (seedItem == null || seedItem.cropData == null) return false;

            currentCrop        = seedItem.cropData;
            currentGrowthStage = 0;
            isRipe             = false;
            stageTimer         = 0f;
            harvestCount       = 0;

            UpdateVisuals();
            AudioManager.Play(SFXType.PlantSeed, 0.85f, 0.08f);
            if (Application.isPlaying && cropRenderer != null)
                StartCoroutine(AnimateBounce(cropRenderer.transform, 1.25f, 0.2f));
            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifySeedPlanted(this, currentCrop);
            return true;
        }

        public void SetHarvestCount(int count)
        {
            harvestCount = Mathf.Max(0, count);
        }

        public bool Harvest(PlayerInventory inventory, out ItemData harvestedItem, out int yieldAmount)
        {
            harvestedItem = null;
            yieldAmount   = 0;

            if (!HasCrop || !isRipe) return false;

            harvestedItem = currentCrop.harvestItem;
            yieldAmount   = Random.Range(currentCrop.minHarvestYield, currentCrop.maxHarvestYield + 1);

            if (inventory != null && harvestedItem != null)
                inventory.AddItem(harvestedItem, yieldAmount);

            CropData harvestedCrop = currentCrop;
            harvestCount++;

            // Regrow or clear when exhausted
            bool canRegrow = currentCrop.regrows && (currentCrop.maxHarvestCycles <= 0 || harvestCount < currentCrop.maxHarvestCycles);
            if (canRegrow)
            {
                currentGrowthStage = currentCrop.regrowStage;
                isRipe             = false;
                stageTimer         = 0f;
            }
            else
            {
                currentCrop        = null;
                currentGrowthStage = 0;
                isRipe             = false;
                stageTimer         = 0f;
                harvestCount       = 0;
            }

            UpdateVisuals();
            AudioManager.Play(SFXType.HarvestPop, 0.9f, 0.06f);
            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyCropHarvested(harvestedCrop, yieldAmount);
            return true;
        }

        /// <summary>
        /// Unified interaction handler based on active inventory item.
        /// </summary>
        public bool Interact(PlayerInventory inventory, out string feedbackMessage)
        {
            feedbackMessage = string.Empty;

            // 1. If ripe, harvest first regardless of tool held!
            if (HasCrop && isRipe)
            {
                string cropName = currentCrop.cropName;
                if (Harvest(inventory, out ItemData harvestedItem, out int count))
                {
                    feedbackMessage = $"Harvested {count}x {cropName}!";
                    return true;
                }
            }

            // Get currently held item
            ItemData heldItem = inventory != null ? inventory.GetSelectedItem() : null;

            // 2. Hoe interaction
            if (heldItem != null && heldItem.IsTool && heldItem.toolType == ToolType.Hoe)
            {
                if (soilState == PlotSoilState.Untilled)
                {
                    Till();
                    feedbackMessage = HasCrop ? "Re-tilled hardened soil! Water it soon." : "Tilled the soil!";
                    return true;
                }
                else
                {
                    feedbackMessage = "Plot is already tilled.";
                    return false;
                }
            }

            // 3. Watering Can interaction
            if (heldItem != null && heldItem.IsTool && heldItem.toolType == ToolType.WateringCan)
            {
                if (soilState == PlotSoilState.Untilled)
                {
                    feedbackMessage = "Must till soil with Hoe first!";
                    return false;
                }
                else if (soilState == PlotSoilState.TilledWatered)
                {
                    feedbackMessage = "Plot is already watered.";
                    return false;
                }
                else
                {
                    if (inventory != null && !inventory.TryConsumeWater())
                    {
                        feedbackMessage = "Watering Can is empty (0%)! Refill it at the Village Water Well.";
                        AudioManager.Play(SFXType.UIError, 0.75f);
                        return false;
                    }
                    Water();
                    int pct = inventory != null ? inventory.WateringCanPercentInt : 100;
                    feedbackMessage = $"Watered the soil! (Watering Can: {pct}%)";
                    return true;
                }
            }

            // 4. Shovel interaction: Remove planted seeds / crops
            if (heldItem != null && heldItem.IsTool && heldItem.toolType == ToolType.Shovel)
            {
                if (HasCrop)
                {
                    string cropName = currentCrop.cropName;
                    currentCrop = null;
                    currentGrowthStage = 0;
                    isRipe = false;
                    stageTimer = 0f;
                    harvestCount = 0;
                    UpdateVisuals();
                    AudioManager.Play(SFXType.ShovelDig, 0.9f, 0.06f);
                    if (Application.isPlaying && soilRenderer != null)
                        StartCoroutine(AnimateBounce(soilRenderer.transform, 1.15f, 0.15f));
                    feedbackMessage = $"Dug up and removed {cropName} with Shovel.";
                    return true;
                }
                else
                {
                    feedbackMessage = "No seeds or crops to remove here.";
                    return false;
                }
            }

            // 5. Seed Pack interaction
            if (heldItem != null && heldItem.IsSeed)
            {
                if (soilState == PlotSoilState.Untilled)
                {
                    feedbackMessage = "Must till soil before planting seeds!";
                    return false;
                }
                else if (HasCrop)
                {
                    feedbackMessage = "A crop is already planted here.";
                    return false;
                }
                else
                {
                    string cropName = heldItem.cropData.cropName;
                    if (Plant(heldItem))
                    {
                        inventory.ConsumeSelectedItem(1);
                        feedbackMessage = $"Planted {cropName} seeds!";
                        return true;
                    }
                }
            }

            // 5. Context feedback for inspect / other
            if (HasCrop)
            {
                string waterStatus = IsWatered ? "Watered (Growing)" : "Needs Water!";
                feedbackMessage = $"{currentCrop.cropName} (Stage {currentGrowthStage + 1}/{currentCrop.MaxStage + 1}) - {waterStatus}";
                return false;
            }

            if (soilState == PlotSoilState.Untilled)
                feedbackMessage = "Use the Hoe [1] to till this soil.";
            else if (soilState == PlotSoilState.TilledDry)
                feedbackMessage = "Plant seeds [3] or water with Watering Can [2].";
            else
                feedbackMessage = "Soil is watered! Plant seeds [3].";

            return false;
        }

        private IEnumerator AnimateBounce(Transform target, float maxScale, float duration)
        {
            if (target == null) yield break;
            Vector3 originalScale = Vector3.one;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t     = elapsed / duration;
                float scale = Mathf.Lerp(maxScale, 1.0f, t);
                target.localScale = originalScale * scale;
                yield return null;
            }

            target.localScale = originalScale;
        }
    }
}
