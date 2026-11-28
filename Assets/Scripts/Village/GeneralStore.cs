using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// General Store building/counter interactable. Opens GeneralStoreUI.
    /// </summary>
    [RequireComponent(typeof(WorldInteractable))]
    public class GeneralStore : MonoBehaviour
    {
        private WorldInteractable interactable;

        private void Awake()
        {
            interactable = GetComponent<WorldInteractable>();
            if (interactable != null)
                interactable.onInteract.AddListener(OpenStore);
        }

        private void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(OpenStore);
        }

        public void OpenStore()
        {
            if (GeneralStoreUI.Instance != null)
                GeneralStoreUI.Instance.OpenStore();
        }
    }
}
