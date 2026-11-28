using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Personal storage chest inside the Player's House.
    /// Holds 18 InventorySlots and opens StorageUI on interaction.
    /// </summary>
    [RequireComponent(typeof(WorldInteractable))]
    public class StorageChest : MonoBehaviour
    {
        public static StorageChest Instance { get; private set; }

        [SerializeField] private int chestCapacity = 18;
        [SerializeField] private InventorySlot[] chestSlots;

        private WorldInteractable interactable;

        public InventorySlot[] ChestSlots => chestSlots;
        public int ChestCapacity => chestCapacity;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureSlots();

            interactable = GetComponent<WorldInteractable>();
            if (interactable != null)
                interactable.onInteract.AddListener(OpenChest);
        }

        private void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(OpenChest);
            if (Instance == this) Instance = null;
        }

        public void EnsureSlots()
        {
            if (chestSlots == null || chestSlots.Length != chestCapacity)
            {
                chestSlots = new InventorySlot[chestCapacity];
                for (int i = 0; i < chestCapacity; i++)
                    chestSlots[i] = new InventorySlot();
            }
        }

        public void OpenChest()
        {
            if (StorageUI.Instance != null)
                StorageUI.Instance.OpenStorage(this);
        }
    }
}
