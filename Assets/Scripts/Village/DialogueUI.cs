using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Cartoonish 2D Dialogue UI panel styled with UITheme.
    /// Displays NPC name, occupation, dialogue category badge, text lines,
    /// and optional action button (e.g. opening the General Store).
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Text npcNameText;
        [SerializeField] private Text occupationText;
        [SerializeField] private Text categoryBadgeText;
        [SerializeField] private Image categoryBadgeBg;
        [SerializeField] private Text dialogueBodyText;
        [SerializeField] private Text pageIndicatorText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextButtonText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button actionButton;
        [SerializeField] private Text actionButtonText;

        private bool isOpen = false;
        private int closedFrame = -1;
        private readonly List<string> currentLines = new List<string>();
        private int currentLineIndex = 0;
        private Action onActionClicked;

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

            if (nextButton != null)
                nextButton.onClick.AddListener(AdvanceDialogue);
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseDialogue);
            if (actionButton != null)
                actionButton.onClick.AddListener(HandleActionButton);

            if (modalRoot != null)
                modalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!isOpen) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseDialogue();
                return;
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                AdvanceDialogue();
            }
        }

        public void OpenDialogue(NPCProfileData profile, DialogueCategory category, List<string> lines, Action actionCallback = null, string customActionLabel = null)
        {
            if (profile == null || lines == null || lines.Count == 0) return;

            currentLines.Clear();
            currentLines.AddRange(lines);
            currentLineIndex = 0;
            onActionClicked = actionCallback;

            if (npcNameText != null)
                npcNameText.text = profile.npcName;
            if (occupationText != null)
                occupationText.text = profile.occupation;
            if (categoryBadgeText != null)
                categoryBadgeText.text = !string.IsNullOrEmpty(customActionLabel)
                    ? "VILLAGE QUEST"
                    : NPCProfileData.GetCategoryLabel(category).ToUpperInvariant();
            if (categoryBadgeBg != null)
                categoryBadgeBg.color = !string.IsNullOrEmpty(customActionLabel)
                    ? new Color(0.84f, 0.54f, 0.18f, 1f)
                    : GetCategoryColor(category);

            if (actionButton != null)
            {
                bool hasCustomAction = !string.IsNullOrEmpty(customActionLabel) && actionCallback != null;
                bool showAction = hasCustomAction || ((profile.opensGeneralStore || profile.opensMerchantShop) && actionCallback != null);
                actionButton.gameObject.SetActive(showAction);
                if (showAction && actionButtonText != null)
                    actionButtonText.text = hasCustomAction ? customActionLabel : profile.shopButtonLabel;
            }

            if (modalRoot != null)
                modalRoot.SetActive(true);

            isOpen = true;
            RefreshLine();
            AudioManager.Play(SFXType.UIOpen, 0.8f);
            AudioManager.Play(SFXType.DialogueTalk, 0.7f, 0.08f);
        }

        public void AdvanceDialogue()
        {
            if (!isOpen) return;

            if (currentLineIndex < currentLines.Count - 1)
            {
                currentLineIndex++;
                RefreshLine();
                AudioManager.Play(SFXType.DialogueTalk, 0.7f, 0.08f);
            }
            else
            {
                CloseDialogue();
            }
        }

        public void CloseDialogue()
        {
            if (!isOpen) return;
            isOpen = false;
            closedFrame = Time.frameCount;
            if (modalRoot != null)
                modalRoot.SetActive(false);
            AudioManager.Play(SFXType.UIClose, 0.8f);
        }

        private void HandleActionButton()
        {
            var cb = onActionClicked;
            CloseDialogue();
            cb?.Invoke();
        }

        private void RefreshLine()
        {
            if (dialogueBodyText != null && currentLineIndex < currentLines.Count)
                dialogueBodyText.text = currentLines[currentLineIndex];

            bool isLast = currentLineIndex >= currentLines.Count - 1;
            if (nextButtonText != null)
                nextButtonText.text = isLast ? "DONE [E]" : "NEXT [E]";

            if (pageIndicatorText != null)
                pageIndicatorText.text = $"{currentLineIndex + 1} / {currentLines.Count}";
        }

        private static Color GetCategoryColor(DialogueCategory category)
        {
            switch (category)
            {
                case DialogueCategory.GameplayInformation: return UITheme.ForestGreen;
                case DialogueCategory.VillageLore:         return UITheme.WoodWarm;
                case DialogueCategory.Rumors:              return new Color(0.45f, 0.31f, 0.56f, 1f);
                case DialogueCategory.Hints:               return UITheme.HarvestAmber;
                default:                                   return UITheme.WoodMedium;
            }
        }
    }
}
