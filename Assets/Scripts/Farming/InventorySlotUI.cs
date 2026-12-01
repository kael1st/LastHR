using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// UI element for an inventory slot (used for both Hotbar and Main Storage).
    /// Fully supports:
    /// - Icon display, stack counts, and hotkey labels (1-9).
    /// - Active hotbar selection highlight.
    /// - Rarity tier styling (color-coded frame/indicator for Common, Rare, Legendary, Mythical).
    /// - Full Minecraft-style drag-and-drop and slot swapping via Unity EventSystem.
    /// - Hover tooltips for item details and selling value.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Slot Identity")]
        [SerializeField] private int slotIndex;
        [SerializeField] private bool isHotbarSlot = true;

        [Header("UI Components")]
        [SerializeField] private Image frameImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image highlightImage;
        [SerializeField] private Image rarityIndicator;
        [SerializeField] private Text quantityText;
        [SerializeField] private Text hotkeyText;
        [SerializeField] private Button button;

        private Action<int> onClickCallback;
        private ItemData currentItem;
        private int currentQuantity;
        private CropQuality currentQuality = CropQuality.Normal;
        private Image qualityBadgeImage;
        private bool isCurrentlySelected;

        private static Sprite cachedSilverStar;
        private static Sprite cachedGoldStar;

        public int SlotIndex => slotIndex;
        public bool IsHotbarSlot => isHotbarSlot;
        public ItemData CurrentItem => currentItem;
        public int CurrentQuantity => currentQuantity;
        public CropQuality CurrentQuality => currentQuality;

        public void Initialize(int index, bool hotbar, Action<int> onClick)
        {
            slotIndex = index;
            isHotbarSlot = hotbar;
            onClickCallback = onClick;

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(HandleButtonClick);
            }

            if (hotkeyText != null)
            {
                if (isHotbarSlot && slotIndex < 9)
                {
                    hotkeyText.text = (slotIndex + 1).ToString();
                    hotkeyText.enabled = true;
                }
                else
                {
                    hotkeyText.text = string.Empty;
                    hotkeyText.enabled = false;
                }
            }
        }

        private void HandleButtonClick()
        {
            onClickCallback?.Invoke(slotIndex);
        }

        public void SetData(InventorySlot slot, bool isSelected)
        {
            isCurrentlySelected = isSelected;

            // Highlight frame (for hotbar active slot)
            if (highlightImage != null)
            {
                highlightImage.enabled = isSelected;
            }

            // Empty slot check
            if (slot == null || slot.IsEmpty || slot.Item == null)
            {
                currentItem = null;
                currentQuantity = 0;
                currentQuality = CropQuality.Normal;

                if (qualityBadgeImage != null)
                    qualityBadgeImage.enabled = false;

                if (iconImage != null)
                {
                    iconImage.enabled = false;
                    iconImage.sprite = null;
                    iconImage.color = Color.white;
                }

                if (quantityText != null)
                {
                    quantityText.text = string.Empty;
                }

                if (rarityIndicator != null)
                {
                    rarityIndicator.enabled = false;
                }
                return;
            }

            // Populated slot
            currentItem = slot.Item;
            currentQuantity = slot.Quantity;
            currentQuality = currentItem.IsCrop ? slot.Quality : CropQuality.Normal;

            UpdateQualityBadge();

            if (iconImage != null)
            {
                iconImage.enabled = true;
                iconImage.sprite = currentItem.icon;
                iconImage.color = Color.white;
            }

            if (quantityText != null)
            {
                if (currentItem.IsTool && currentItem.toolType == ToolType.WateringCan)
                {
                    int pct = PlayerInventory.Instance != null ? PlayerInventory.Instance.WateringCanPercentInt : 100;
                    quantityText.text = $"{pct}%";
                    quantityText.color = pct <= 20 ? new Color(1f, 0.42f, 0.35f, 1f) : new Color(0.55f, 0.88f, 1f, 1f);
                    quantityText.enabled = true;
                }
                else if (currentQuantity > 1 || currentItem.maxStack > 1)
                {
                    quantityText.text = currentQuantity.ToString();
                    quantityText.color = Color.white;
                    quantityText.enabled = true;
                }
                else
                {
                    quantityText.text = string.Empty;
                    quantityText.color = Color.white;
                    quantityText.enabled = false;
                }
            }

            // Rarity indicator
            if (rarityIndicator != null)
            {
                rarityIndicator.enabled = true;
                rarityIndicator.color = currentItem.GetRarityColor();
            }
        }

        public void SetGhostVisualDimmed(bool dimmed)
        {
            if (iconImage != null && currentItem != null)
            {
                iconImage.color = dimmed ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Drag and Drop
        // ─────────────────────────────────────────────────────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (currentItem == null || currentQuantity <= 0) return;

            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.StartItemDrag(this, slotIndex, currentItem, currentQuantity);
                SetGhostVisualDimmed(true);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsDragging)
            {
                InventoryUI.Instance.UpdateItemDrag(eventData.position);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            SetGhostVisualDimmed(false);

            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.EndItemDrag();
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsDragging)
            {
                InventoryUI.Instance.DropItemOnSlot(this, slotIndex);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                // If dragging is handled, OnDrop takes care of it.
                // If inventory UI is handling click-to-pick / click-to-place:
                if (InventoryUI.Instance != null && InventoryUI.Instance.IsClickTransferActive)
                {
                    InventoryUI.Instance.HandleSlotClickTransfer(slotIndex);
                    return;
                }

                onClickCallback?.Invoke(slotIndex);
            }
            else if (eventData.button == PointerEventData.InputButton.Right)
            {
                // Right click: Split stack or use
                if (InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen)
                {
                    InventoryUI.Instance.HandleSlotRightClick(slotIndex);
                }
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (highlightImage != null && !isCurrentlySelected)
            {
                highlightImage.enabled = true;
                highlightImage.color = new Color(1f, 1f, 1f, 0.45f);
            }

            if (currentItem != null && InventoryUI.Instance != null && !InventoryUI.Instance.IsDragging)
            {
                InventoryUI.Instance.ShowTooltip(currentItem, currentQuantity, transform.position, currentQuality);
            }
        }

        private void UpdateQualityBadge()
        {
            if (currentQuality == CropQuality.Normal)
            {
                if (qualityBadgeImage != null) qualityBadgeImage.enabled = false;
                return;
            }

            if (qualityBadgeImage == null)
            {
                Transform existing = transform.Find("QualityBadge");
                if (existing != null)
                {
                    qualityBadgeImage = existing.GetComponent<Image>();
                }
                else
                {
                    GameObject badgeObj = new GameObject("QualityBadge");
                    badgeObj.transform.SetParent(transform, false);
                    qualityBadgeImage = badgeObj.AddComponent<Image>();
                    qualityBadgeImage.raycastTarget = false;
                    RectTransform rt = badgeObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(3f, 3f);
                    rt.sizeDelta = new Vector2(14f, 14f);
                }
            }

            if (cachedSilverStar == null) cachedSilverStar = Resources.Load<Sprite>("UI/quality_silver");
            if (cachedGoldStar == null) cachedGoldStar = Resources.Load<Sprite>("UI/quality_gold");

            Sprite star = currentQuality == CropQuality.Gold ? cachedGoldStar : cachedSilverStar;
            if (qualityBadgeImage != null)
            {
                qualityBadgeImage.sprite = star;
                qualityBadgeImage.color = star != null ? Color.white : ItemData.GetQualityColor(currentQuality);
                qualityBadgeImage.enabled = true;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (highlightImage != null && !isCurrentlySelected)
            {
                highlightImage.enabled = false;
                highlightImage.color = Color.white;
            }

            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.HideTooltip();
            }
        }
    }
}
