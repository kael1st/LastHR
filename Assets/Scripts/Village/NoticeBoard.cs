using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Village Square Notice Board. Opens NoticeBoardUI on interaction.
    /// </summary>
    [RequireComponent(typeof(WorldInteractable))]
    public class NoticeBoard : MonoBehaviour
    {
        private WorldInteractable interactable;

        private void Awake()
        {
            interactable = GetComponent<WorldInteractable>();
            if (interactable != null)
                interactable.onInteract.AddListener(OpenBoard);
        }

        private void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(OpenBoard);
        }

        public void OpenBoard()
        {
            if (NoticeBoardUI.Instance != null)
                NoticeBoardUI.Instance.OpenBoard();
        }
    }
}
