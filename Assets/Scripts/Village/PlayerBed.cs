using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Cozy bed inside the Player's House. Allows resting to advance to the next day
    /// once evening (7:00 PM) has arrived.
    /// </summary>
    [RequireComponent(typeof(WorldInteractable))]
    public class PlayerBed : MonoBehaviour
    {
        private WorldInteractable interactable;

        private void Awake()
        {
            interactable = GetComponent<WorldInteractable>();
            if (interactable != null)
                interactable.onInteract.AddListener(TryRest);
        }

        private void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(TryRest);
        }

        public void TryRest()
        {
            if (TimeManager.Instance != null && !TimeManager.Instance.IsNextDayUnlocked)
            {
                string timeStr = TimeManager.Instance.GetFormattedTime();
                if (InventoryUI.Instance != null)
                {
                    InventoryUI.Instance.ShowNotification(
                        $"It's {timeStr}. You can sleep after 7:00 PM to start the next day.", false);
                }
                return;
            }

            if (GardenManager.Instance != null)
            {
                GardenManager.Instance.AdvanceDayWithSleepTransition();
            }
        }
    }
}
