using UnityEngine;
using UnityEngine.Events;

namespace FarmingSystem
{
    /// <summary>
    /// Reusable proximity-based interactable for village objects (doors, bed, chest, notice board, store counter).
    /// </summary>
    public class WorldInteractable : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private string promptLabel = "Interact";
        [SerializeField] private float interactDistance = 1.9f;
        [SerializeField] private GameObject interactionPrompt;
        [SerializeField] private TextMesh promptTextMesh;
        [SerializeField] private SpriteRenderer highlightTarget;

        public UnityEvent onInteract = new UnityEvent();

        private Transform playerTransform;
        private bool isPlayerInRange = false;

        public string PromptLabel
        {
            get => promptLabel;
            set
            {
                promptLabel = value;
                if (promptTextMesh != null) promptTextMesh.text = $"[E] {promptLabel}";
                if (interactionPrompt != null)
                    InteractionPromptBubble.AttachOrUpgrade(interactionPrompt, PromptStyle.Auto, promptLabel);
            }
        }

        public void ConfigurePrompt(GameObject promptObj, TextMesh textMesh, SpriteRenderer highlight = null)
        {
            interactionPrompt = promptObj;
            promptTextMesh = textMesh;
            highlightTarget = highlight;
            if (promptTextMesh != null) promptTextMesh.text = $"[E] {promptLabel}";
            if (interactionPrompt != null)
            {
                InteractionPromptBubble.AttachOrUpgrade(interactionPrompt, PromptStyle.Auto, promptLabel);
                interactionPrompt.SetActive(false);
            }
        }

        private void Start()
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;

            if (promptTextMesh != null)
                promptTextMesh.text = $"[E] {promptLabel}";

            if (interactionPrompt != null)
            {
                InteractionPromptBubble.AttachOrUpgrade(interactionPrompt, PromptStyle.Auto, promptLabel);
                interactionPrompt.SetActive(false);
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                var playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null) playerTransform = playerObj.transform;
                return;
            }

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            bool inRange = dist <= interactDistance;
            if (inRange != isPlayerInRange)
            {
                isPlayerInRange = inRange;
                if (interactionPrompt != null) interactionPrompt.SetActive(inRange);
                if (highlightTarget != null)
                    highlightTarget.color = inRange ? new Color(1f, 0.96f, 0.80f, 1f) : Color.white;
            }

            if (!isPlayerInRange) return;
            if (IsAnyModalOpenOrJustClosed()) return;

            bool keyPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            bool mouseClicked = false;
            if (Input.GetMouseButtonDown(0))
            {
                if (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                {
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
                        mouseWorld.z = 0f;
                        var col = GetComponent<Collider2D>();
                        if (col != null && col.OverlapPoint(mouseWorld))
                            mouseClicked = true;
                    }
                }
            }

            if (keyPressed || mouseClicked)
            {
                onInteract?.Invoke();
            }
        }

        public static bool IsAnyModalOpenOrJustClosed()
        {
            int frame = Time.frameCount;
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen) return true;
            if (VendorUI.Instance != null && (VendorUI.Instance.IsOpen || VendorUI.Instance.ClosedFrame == frame)) return true;
            if (DialogueUI.Instance != null && (DialogueUI.Instance.IsOpen || DialogueUI.Instance.ClosedFrame == frame)) return true;
            if (GeneralStoreUI.Instance != null && (GeneralStoreUI.Instance.IsOpen || GeneralStoreUI.Instance.ClosedFrame == frame)) return true;
            if (NoticeBoardUI.Instance != null && (NoticeBoardUI.Instance.IsOpen || NoticeBoardUI.Instance.ClosedFrame == frame)) return true;
            if (StorageUI.Instance != null && (StorageUI.Instance.IsOpen || StorageUI.Instance.ClosedFrame == frame)) return true;
            if (QuotaManager.Instance != null && (QuotaManager.Instance.IsGameOver || QuotaManager.Instance.IsGameWon)) return true;
            return false;
        }
    }
}
