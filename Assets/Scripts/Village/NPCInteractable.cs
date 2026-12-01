using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Interactive village NPC component. Displays a proximity prompt, highlights on approach,
    /// and opens DialogueUI with categorized dialogue variations.
    /// </summary>
    public class NPCInteractable : MonoBehaviour
    {
        [Header("NPC Profile")]
        [SerializeField] private NPCProfileData profile;

        [Header("Interaction Settings")]
        [SerializeField] private float interactDistance = 2.1f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private GameObject interactionPrompt;
        [SerializeField] private TextMesh promptTextMesh;

        private Transform playerTransform;
        private bool isPlayerInRange = false;
        private bool hasMet = false;
        private int nextEntryIndex = 0;

        public NPCProfileData Profile => profile;
        public bool IsPlayerInRange => isPlayerInRange;
        public Transform PlayerTransform => playerTransform;

        private void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;

            if (promptTextMesh != null && profile != null)
                promptTextMesh.text = $"[E] {profile.npcName}";

            if (interactionPrompt != null)
            {
                string npcLabel = profile != null ? profile.npcName : "Talk";
                InteractionPromptBubble.AttachOrUpgrade(interactionPrompt, PromptStyle.SpeechCloud, npcLabel);
            }

            SetPromptActive(false);

            if (GetComponent<NPCWanderController>() == null)
                gameObject.AddComponent<NPCWanderController>();

            var questIndicator = GetComponent<NPCQuestIndicator>() ?? gameObject.AddComponent<NPCQuestIndicator>();
            questIndicator.Initialize(profile);
        }

        private void Update()
        {
            CheckProximity();
            HandleInput();
        }

        private void CheckProximity()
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
                SetPromptActive(inRange);
                if (spriteRenderer != null)
                    spriteRenderer.color = inRange ? new Color(1f, 0.98f, 0.85f, 1f) : Color.white;
            }
        }

        private void HandleInput()
        {
            if (!isPlayerInRange || profile == null) return;

            if (DialogueUI.Instance != null && (DialogueUI.Instance.IsOpen || DialogueUI.Instance.ClosedFrame == Time.frameCount)) return;
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen) return;
            if (VendorUI.Instance != null && VendorUI.Instance.IsOpen) return;
            if (GeneralStoreUI.Instance != null && GeneralStoreUI.Instance.IsOpen) return;
            if (NoticeBoardUI.Instance != null && NoticeBoardUI.Instance.IsOpen) return;
            if (StorageUI.Instance != null && StorageUI.Instance.IsOpen) return;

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
                Interact();
            }
        }

        public void Interact()
        {
            if (DialogueUI.Instance == null || profile == null)
            {
                Debug.LogWarning("[NPCInteractable] DialogueUI or NPCProfileData missing.");
                return;
            }

            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyNPCTalked(profile);

            // Check for active or turn-in-ready Chapter 2 NPC Quest
            if (NPCQuestManager.Instance != null)
            {
                NPCQuestManager.Instance.RefreshDeliveryQuestProgress();
                var quest = NPCQuestManager.Instance.GetQuestForNPC(profile.npcName);
                if (quest != null && quest.status == NPCQuestStatus.ReadyToTurnIn && quest.readyDialogue != null && quest.readyDialogue.Count > 0)
                {
                    string actionLabel = quest.questType == NPCQuestType.DeliverCrop
                        ? $"Deliver {quest.requiredCount} {quest.targetKeyword}"
                        : "Complete Quest";
                    DialogueUI.Instance.OpenDialogue(
                        profile,
                        DialogueCategory.GameplayInformation,
                        quest.readyDialogue,
                        () => NPCQuestManager.Instance.TryCompleteQuest(quest.questId),
                        actionLabel
                    );
                    return;
                }
                else if (quest != null && quest.status == NPCQuestStatus.Active && quest.activeDialogue != null && quest.activeDialogue.Count > 0)
                {
                    DialogueUI.Instance.OpenDialogue(
                        profile,
                        DialogueCategory.GameplayInformation,
                        quest.activeDialogue
                    );
                    return;
                }
            }

            System.Action storeAction = null;
            if (profile.opensMerchantShop)
            {
                storeAction = () =>
                {
                    if (VendorUI.Instance != null)
                        VendorUI.Instance.OpenVendor();
                };
            }
            else if (profile.opensGeneralStore)
            {
                storeAction = () =>
                {
                    if (GeneralStoreUI.Instance != null)
                        GeneralStoreUI.Instance.OpenStore();
                };
            }

            if (!hasMet && profile.firstMeetingLines != null && profile.firstMeetingLines.Count > 0)
            {
                hasMet = true;
                DialogueUI.Instance.OpenDialogue(profile, DialogueCategory.GeneralConversation, profile.firstMeetingLines, storeAction);
                return;
            }

            if (profile.dialogueEntries != null && profile.dialogueEntries.Count > 0)
            {
                var entry = profile.dialogueEntries[nextEntryIndex % profile.dialogueEntries.Count];
                nextEntryIndex++;
                DialogueUI.Instance.OpenDialogue(profile, entry.category, entry.lines, storeAction);
            }
            else
            {
                DialogueUI.Instance.OpenDialogue(profile, DialogueCategory.GeneralConversation,
                    new List<string> { $"Hello there! Lovely day in Willowbrook." }, storeAction);
            }
        }

        public void SetPromptActive(bool active)
        {
            if (interactionPrompt != null)
                interactionPrompt.SetActive(active);
        }
    }
}
