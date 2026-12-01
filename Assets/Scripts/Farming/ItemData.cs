using UnityEngine;

namespace FarmingSystem
{
    public enum ItemType
    {
        Tool,
        Seed,
        Crop,
        Consumable,
        Special,    // Used for unique items like the Pocket Watch
        Fertilizer  // Chapter 3: Upgrades plot soil quality
    }

    /// <summary>
    /// Quality tier of a harvested crop. Higher quality increases sell price.
    /// </summary>
    public enum CropQuality
    {
        Normal = 0,
        Silver = 1,
        Gold = 2
    }

    /// <summary>
    /// Nutrient quality of a GardenPlot's soil. Determines harvested crop quality and growth bonus.
    /// </summary>
    public enum SoilQuality
    {
        Standard = 0,
        Rich = 1,
        Pristine = 2
    }

    public enum ToolType
    {
        None,
        Hoe,
        WateringCan,
        Scythe,
        Axe,
        Shovel
    }

    /// <summary>
    /// Special item sub-type for items that trigger unique world interactions.
    /// </summary>
    public enum SpecialItemType
    {
        None,
        PocketWatch     // Rewinds time to the previous day
    }

    public enum RarityTier
    {
        Common,
        Rare,
        Legendary,
        Mythical
    }

    [CreateAssetMenu(fileName = "NewItem", menuName = "Farming/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Item Identity")]
        public string id = "item_id";
        public string displayName = "Item Name";
        [TextArea(2, 4)]
        public string description = "Item description.";

        [Header("Classification")]
        public ItemType itemType = ItemType.Tool;
        public ToolType toolType = ToolType.None;

        [Header("Rarity & Value")]
        public RarityTier rarity = RarityTier.Common;
        public int sellPrice = 10;
        public int buyPrice = 20;

        [Header("Special Item")]
        [Tooltip("Only relevant when itemType is Special.")]
        public SpecialItemType specialItemType = SpecialItemType.None;

        [Header("Inventory & Visuals")]
        public Sprite icon;
        public int maxStack = 99;

        [Header("Farming Properties (Only for Seeds)")]
        [Tooltip("The crop this seed produces when planted on tilled soil.")]
        public CropData cropData;

        [Header("Fertilizer Properties (Chapter 3)")]
        [Tooltip("Soil quality tier applied when this fertilizer is used on a tilled plot.")]
        public SoilQuality fertilizerQuality = SoilQuality.Rich;

        public bool IsTool        => itemType == ItemType.Tool;
        public bool IsShovel      => IsTool && toolType == ToolType.Shovel;
        public bool IsSeed        => itemType == ItemType.Seed && cropData != null;
        public bool IsCrop        => itemType == ItemType.Crop;
        public bool IsSpecial     => itemType == ItemType.Special;
        public bool IsFertilizer  => itemType == ItemType.Fertilizer;
        public bool IsPocketWatch => IsSpecial && specialItemType == SpecialItemType.PocketWatch;
        public bool IsSellableToVendor => itemType == ItemType.Crop && sellPrice > 0;

        // ── Chapter 3: Quality & Soil Helpers ────────────────────────────────────

        public static float GetQualityPriceMultiplier(CropQuality quality)
        {
            switch (quality)
            {
                case CropQuality.Silver: return 1.35f;
                case CropQuality.Gold:   return 1.85f;
                default:                 return 1.0f;
            }
        }

        public int GetSellPrice(CropQuality quality)
        {
            if (sellPrice <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(sellPrice * GetQualityPriceMultiplier(quality)));
        }

        public static string GetQualityLabel(CropQuality quality)
        {
            switch (quality)
            {
                case CropQuality.Silver: return "Silver";
                case CropQuality.Gold:   return "Gold";
                default:                 return "Normal";
            }
        }

        public static string GetQualityBadgePrefix(CropQuality quality)
        {
            switch (quality)
            {
                case CropQuality.Silver: return "★ ";
                case CropQuality.Gold:   return "★★ ";
                default:                 return string.Empty;
            }
        }

        public static Color GetQualityColor(CropQuality quality)
        {
            switch (quality)
            {
                case CropQuality.Silver: return new Color(0.75f, 0.85f, 0.96f);
                case CropQuality.Gold:   return new Color(1.00f, 0.82f, 0.20f);
                default:                 return Color.white;
            }
        }

        public static string GetQualityHexForLightBg(CropQuality quality)
        {
            switch (quality)
            {
                case CropQuality.Silver: return "#3A6EA5";
                case CropQuality.Gold:   return "#B87500";
                default:                 return "#4A3A2C";
            }
        }

        public static CropQuality RollHarvestQuality(SoilQuality soil)
        {
            switch (soil)
            {
                case SoilQuality.Pristine:
                    return CropQuality.Gold;
                case SoilQuality.Rich:
                    return CropQuality.Silver;
                default:
                    return CropQuality.Normal;
            }
        }

        public static float GetSoilGrowthMultiplier(SoilQuality soil)
        {
            switch (soil)
            {
                case SoilQuality.Rich:     return 1.15f;
                case SoilQuality.Pristine: return 1.30f;
                default:                   return 1.0f;
            }
        }

        public static string GetSoilQualityLabel(SoilQuality soil)
        {
            switch (soil)
            {
                case SoilQuality.Rich:     return "Rich (★ Silver Crops, +15% Growth)";
                case SoilQuality.Pristine: return "Pristine (★★ Gold Crops, +30% Growth)";
                default:                   return "Standard";
            }
        }

        public Color GetRarityColor() => GetRarityColor(rarity);

        public static Color GetRarityColor(RarityTier tier)
        {
            switch (tier)
            {
                case RarityTier.Common:
                    return new Color(0.82f, 0.85f, 0.88f); // Crisp clean silver-white
                case RarityTier.Rare:
                    return new Color(0.28f, 0.65f, 1.0f);  // Azure cyan-blue
                case RarityTier.Legendary:
                    return new Color(1.0f, 0.76f, 0.12f);  // Radiant golden amber
                case RarityTier.Mythical:
                    return new Color(0.94f, 0.38f, 1.0f);  // Luminous cosmic magenta
                default:
                    return Color.white;
            }
        }

        public static string GetRarityHex(RarityTier tier)
        {
            switch (tier)
            {
                case RarityTier.Common:    return "#D2D8DF";
                case RarityTier.Rare:      return "#47A7FF";
                case RarityTier.Legendary: return "#FFC21F";
                case RarityTier.Mythical:  return "#F060FF";
                default:                   return "#FFFFFF";
            }
        }

        /// <summary>
        /// High-contrast rarity hex colors for light parchment backgrounds (e.g., ItemDetailCard).
        /// </summary>
        public static string GetRarityHexForLightBg(RarityTier tier)
        {
            switch (tier)
            {
                case RarityTier.Common:    return "#3D2B1F";
                case RarityTier.Rare:      return "#1558B0";
                case RarityTier.Legendary: return "#B86B00";
                case RarityTier.Mythical:  return "#8E1FA3";
                default:                   return "#2B1C12";
            }
        }
    }
}
