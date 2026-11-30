using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Interactive Village Water Well. Allows the player to approach and press [E] / Space
    /// or click on the well to refill their Watering Can back to 100%.
    /// </summary>
    public class WaterWell : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private float interactDistance = 2.1f;

        private Transform playerTransform;
        private SpriteRenderer wellRenderer;
        private GameObject promptObj;
        private TextMesh promptText;
        private bool isPlayerInRange = false;

        private void Awake()
        {
            wellRenderer = GetComponent<SpriteRenderer>();
            EnsurePrompt();
        }

        private void Start()
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
            if (promptObj != null) promptObj.SetActive(false);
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
                if (promptObj != null) promptObj.SetActive(inRange);
                if (wellRenderer != null)
                    wellRenderer.color = inRange ? new Color(0.92f, 0.98f, 1f, 1f) : Color.white;
            }

            if (!isPlayerInRange) return;
            if (WorldInteractable.IsAnyModalOpenOrJustClosed()) return;
            if (Stage6CutsceneUI.Instance != null && Stage6CutsceneUI.Instance.IsOpen) return;

            bool keyPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            bool mouseClicked = false;
            if (Input.GetMouseButtonDown(0))
            {
                if (UnityEngine.EventSystems.EventSystem.current == null ||
                    !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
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
                RefillWateringCan();
            }
        }

        public void RefillWateringCan()
        {
            if (PlayerInventory.Instance == null) return;

            if (PlayerInventory.Instance.WateringCanPercent >= 99.9f)
            {
                AudioManager.Play(SFXType.UIClick, 0.7f);
                if (InventoryUI.Instance != null)
                    InventoryUI.Instance.ShowNotification("Your Watering Can is already full (100%).", true);
                return;
            }

            PlayerInventory.Instance.RefillWateringCan();
            AudioManager.Play(SFXType.WaterSplash, 0.9f, 0.05f);

            if (InventoryUI.Instance != null)
                InventoryUI.Instance.ShowNotification("Refilled Watering Can at the Water Well! (100%)", true);
        }

        private void EnsurePrompt()
        {
            Transform existing = transform.Find("WellPrompt");
            if (existing != null)
            {
                promptObj = existing.gameObject;
                promptText = existing.GetComponent<TextMesh>();
                InteractionPromptBubble.AttachOrUpgrade(promptObj, PromptStyle.WaterDrop, "Refill Watering Can");
                return;
            }

            promptObj = new GameObject("WellPrompt");
            promptObj.transform.SetParent(transform, false);
            promptObj.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            promptText = promptObj.AddComponent<TextMesh>();
            promptText.text = "[E] Refill Watering Can";
            promptText.fontSize = 44;
            promptText.characterSize = 0.025f;
            promptText.alignment = TextAlignment.Left;
            promptText.anchor = TextAnchor.MiddleLeft;

            InteractionPromptBubble.AttachOrUpgrade(promptObj, PromptStyle.WaterDrop, "Refill Watering Can");
            promptObj.SetActive(false);
        }
    }
}
