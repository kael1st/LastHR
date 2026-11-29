using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Cartoonish 2D UI for the Player's House Storage Chest.
    /// Click any item in Player Inventory to store it, or click any item in the Chest to withdraw it.
    /// </summary>
    public class StorageUI : MonoBehaviour
    {
        public static StorageUI Instance { get; private set; }

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;
        [SerializeField] private Transform chestGridContainer;
        [SerializeField] private Transform playerGridContainer;
        [SerializeField] private Text feedbackText;

        private bool isOpen = false;
        private int closedFrame = -1;
        private StorageChest activeChest;
        private Font cachedFont;
        private Sprite slotFrameSprite;

        public bool IsOpen => isOpen;
        public int ClosedFrame => closedFrame;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (closeButton != null)
                closeButton.onClick.AddListener(CloseStorage);
            if (modalRoot != null)
                modalRoot.SetActive(false);

            cachedFont = UITheme.GetDefaultFont();
            slotFrameSprite = UITheme.LoadRuntimeSprite("ui_slot_frame");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (isOpen && Input.GetKeyDown(KeyCode.Escape))
                CloseStorage();
        }

        public void OpenStorage(StorageChest chest)
        {
            if (chest == null) return;
            activeChest = chest;
            activeChest.EnsureSlots();
            isOpen = true;
            if (modalRoot != null) modalRoot.SetActive(true);
            if (feedbackText != null) feedbackText.text = "Click an item to transfer between your bag and chest.";
            RefreshGrids();
            AudioManager.Play(SFXType.UIOpen, 0.85f);
        }

        public void CloseStorage()
        {
            if (!isOpen) return;
            isOpen = false;
            closedFrame = Time.frameCount;
            if (modalRoot != null) modalRoot.SetActive(false);
            AudioManager.Play(SFXType.UIClose, 0.85f);
        }

        private void RefreshGrids()
        {
            if (activeChest == null || PlayerInventory.Instance == null) return;

            PopulateGrid(chestGridContainer, activeChest.ChestSlots, isChest: true);
            PopulateGrid(playerGridContainer, PlayerInventory.Instance.Slots, isChest: false);
        }

        private void PopulateGrid(Transform container, InventorySlot[] slots, bool isChest)
        {
            if (container == null || slots == null) return;

            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);

            for (int i = 0; i < slots.Length; i++)
            {
                int idx = i;
                var slot = slots[i];

                GameObject go = new GameObject($"Slot_{i}");
                go.transform.SetParent(container, false);
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(56f, 56f);

                var bg = go.AddComponent<Image>();
                UITheme.ApplySlicedSprite(bg, slotFrameSprite, Color.white);

                var btn = go.AddComponent<Button>();
                btn.targetGraphic = bg;
                UITheme.ConfigureButtonTransitions(btn, Color.white);

                if (slot != null && !slot.IsEmpty && slot.Item != null)
                {
                    GameObject iconObj = new GameObject("Icon");
                    iconObj.transform.SetParent(go.transform, false);
                    var iconRt = iconObj.AddComponent<RectTransform>();
                    iconRt.anchorMin = new Vector2(0.15f, 0.15f);
                    iconRt.anchorMax = new Vector2(0.85f, 0.85f);
                    iconRt.offsetMin = iconRt.offsetMax = Vector2.zero;
                    var iconImg = iconObj.AddComponent<Image>();
                    iconImg.sprite = slot.Item.icon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;

                    if (slot.Quantity > 1)
                    {
                        GameObject qtyObj = new GameObject("Qty");
                        qtyObj.transform.SetParent(go.transform, false);
                        var qRt = qtyObj.AddComponent<RectTransform>();
                        qRt.anchorMin = Vector2.zero; qRt.anchorMax = Vector2.one;
                        qRt.offsetMin = new Vector2(2f, 2f); qRt.offsetMax = new Vector2(-4f, -2f);
                        var qTxt = qtyObj.AddComponent<Text>();
                        qTxt.font = cachedFont;
                        qTxt.fontSize = 13;
                        qTxt.fontStyle = FontStyle.Bold;
                        qTxt.alignment = TextAnchor.LowerRight;
                        qTxt.color = UITheme.ParchmentCream;
                        qTxt.text = slot.Quantity.ToString();
                        qTxt.raycastTarget = false;
                        UITheme.AddTextOutline(qtyObj, 1f, 0.9f);
                    }

                    btn.onClick.AddListener(() => OnSlotClicked(idx, isChest));
                }
            }
        }

        private void OnSlotClicked(int slotIndex, bool fromChest)
        {
            var inv = PlayerInventory.Instance;
            if (inv == null || activeChest == null) return;

            if (fromChest)
            {
                var slot = activeChest.ChestSlots[slotIndex];
                if (slot.IsEmpty) return;
                var item = slot.Item;
                int qty = slot.Quantity;
                if (inv.AddItem(item, qty))
                {
                    slot.Clear();
                    if (feedbackText != null) feedbackText.text = $"Withdrew {qty}x {item.displayName}.";
                }
                else if (feedbackText != null)
                {
                    feedbackText.text = "Your bag is full!";
                }
            }
            else
            {
                var slot = inv.Slots[slotIndex];
                if (slot.IsEmpty) return;
                var item = slot.Item;
                if (item.IsTool || item.IsPocketWatch)
                {
                    if (feedbackText != null) feedbackText.text = "Keep your essential tools with you!";
                    return;
                }
                int qty = slot.Quantity;
                if (TryAddToChest(item, qty))
                {
                    inv.RemoveItem(item, qty);
                    if (feedbackText != null) feedbackText.text = $"Stored {qty}x {item.displayName} in chest.";
                }
                else if (feedbackText != null)
                {
                    feedbackText.text = "Storage chest is full!";
                }
            }

            RefreshGrids();
        }

        private bool TryAddToChest(ItemData item, int amount)
        {
            var slots = activeChest.ChestSlots;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].Item == item && slots[i].Quantity < item.maxStack)
                {
                    int add = Mathf.Min(amount, item.maxStack - slots[i].Quantity);
                    slots[i].Add(add);
                    amount -= add;
                    if (amount <= 0) return true;
                }
            }
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty)
                {
                    int add = Mathf.Min(amount, item.maxStack);
                    slots[i].Set(item, add);
                    amount -= add;
                    if (amount <= 0) return true;
                }
            }
            return amount <= 0;
        }
    }
}
