using System;
using UnityEngine;

namespace FarmingSystem
{
    [Serializable]
    public class InventorySlot
    {
        [SerializeField] private ItemData item;
        [SerializeField] private int quantity;
        [SerializeField] private CropQuality quality = CropQuality.Normal;

        public ItemData Item => item;
        public int Quantity => quantity;
        public CropQuality Quality => quality;
        public bool IsEmpty => item == null || quantity <= 0;

        public int GetEffectiveSellPrice()
        {
            if (item == null) return 0;
            return item.IsCrop ? item.GetSellPrice(quality) : item.sellPrice;
        }

        public InventorySlot()
        {
            item = null;
            quantity = 0;
            quality = CropQuality.Normal;
        }

        public InventorySlot(ItemData item, int quantity, CropQuality quality = CropQuality.Normal)
        {
            this.item = item;
            this.quantity = Mathf.Max(0, quantity);
            this.quality = (item != null && item.IsCrop) ? quality : CropQuality.Normal;
            if (this.quantity == 0)
            {
                this.item = null;
                this.quality = CropQuality.Normal;
            }
        }

        public void Set(ItemData newItem, int newQuantity, CropQuality newQuality = CropQuality.Normal)
        {
            item = newItem;
            quantity = Mathf.Max(0, newQuantity);
            quality = (newItem != null && newItem.IsCrop) ? newQuality : CropQuality.Normal;
            if (quantity == 0)
            {
                item = null;
                quality = CropQuality.Normal;
            }
        }

        public bool CanAdd(ItemData incomingItem, int amount, CropQuality incomingQuality = CropQuality.Normal)
        {
            if (incomingItem == null || amount <= 0) return false;
            if (IsEmpty) return true;
            CropQuality effectiveIncomingQuality = incomingItem.IsCrop ? incomingQuality : CropQuality.Normal;
            if (item != incomingItem || quality != effectiveIncomingQuality) return false;
            return quantity + amount <= item.maxStack;
        }

        public int Add(int amount)
        {
            if (item == null || amount <= 0) return amount;
            int space = item.maxStack - quantity;
            int toAdd = Mathf.Min(space, amount);
            quantity += toAdd;
            return amount - toAdd; // Return leftover that couldn't fit
        }

        public int Remove(int amount)
        {
            if (IsEmpty || amount <= 0) return 0;
            int removed = Mathf.Min(quantity, amount);
            quantity -= removed;
            if (quantity <= 0)
            {
                Clear();
            }
            return removed;
        }

        public void Clear()
        {
            item = null;
            quantity = 0;
            quality = CropQuality.Normal;
        }
    }
}
