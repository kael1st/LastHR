using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Floating world-space quest indicator (! or ★) above an NPC's head
    /// when they have an active or turn-in-ready Chapter 2 quest.
    /// </summary>
    public class NPCQuestIndicator : MonoBehaviour
    {
        private NPCProfileData profile;
        private GameObject markerObj;
        private SpriteRenderer bgRenderer;
        private TextMesh textMesh;
        private NPCQuestStatus lastStatus = NPCQuestStatus.Inactive;
        private float baseY = 1.05f;

        public void Initialize(NPCProfileData npcProfile)
        {
            profile = npcProfile;
            BuildMarker();
            RefreshMarker();
        }

        private void Start()
        {
            if (NPCQuestManager.Instance != null)
                NPCQuestManager.Instance.OnQuestsUpdated += RefreshMarker;
            RefreshMarker();
        }

        private void OnDestroy()
        {
            if (NPCQuestManager.Instance != null)
                NPCQuestManager.Instance.OnQuestsUpdated -= RefreshMarker;
        }

        private void Update()
        {
            if (markerObj != null && markerObj.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 3.5f) * 0.06f;
                markerObj.transform.localPosition = new Vector3(0f, baseY + bob, 0f);
            }
        }

        private void BuildMarker()
        {
            if (markerObj != null) return;

            markerObj = new GameObject("QuestMarker");
            markerObj.transform.SetParent(transform, false);
            markerObj.transform.localPosition = new Vector3(0f, baseY, 0f);

            // Optional sprite icon if generated
            Sprite badgeSprite = Resources.Load<Sprite>("UI/quest_exclamation");
            if (badgeSprite != null)
            {
                bgRenderer = markerObj.AddComponent<SpriteRenderer>();
                bgRenderer.sprite = badgeSprite;
                bgRenderer.sortingOrder = 500;
                markerObj.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            }
            else
            {
                textMesh = markerObj.AddComponent<TextMesh>();
                textMesh.fontSize = 36;
                textMesh.characterSize = 0.09f;
                textMesh.anchor = TextAnchor.MiddleCenter;
                textMesh.alignment = TextAlignment.Center;
                textMesh.fontStyle = FontStyle.Bold;
                var mr = markerObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 500;
            }

            markerObj.SetActive(false);
        }

        public void RefreshMarker()
        {
            if (markerObj == null) BuildMarker();
            if (profile == null || NPCQuestManager.Instance == null)
            {
                if (markerObj != null) markerObj.SetActive(false);
                return;
            }

            var quest = NPCQuestManager.Instance.GetQuestForNPC(profile.npcName);
            if (quest == null || quest.status == NPCQuestStatus.Inactive || quest.status == NPCQuestStatus.Completed)
            {
                markerObj.SetActive(false);
                lastStatus = NPCQuestStatus.Inactive;
                return;
            }

            markerObj.SetActive(true);
            if (quest.status != lastStatus)
            {
                lastStatus = quest.status;
                if (bgRenderer != null)
                {
                    string spriteName = quest.status == NPCQuestStatus.ReadyToTurnIn
                        ? "UI/quest_checkmark"
                        : "UI/quest_exclamation";
                    Sprite sp = Resources.Load<Sprite>(spriteName);
                    if (sp != null) bgRenderer.sprite = sp;
                    bgRenderer.color = quest.status == NPCQuestStatus.ReadyToTurnIn
                        ? new Color(0.45f, 1f, 0.55f, 1f)
                        : new Color(1f, 0.88f, 0.28f, 1f);
                }
                else if (textMesh != null)
                {
                    textMesh.text = quest.status == NPCQuestStatus.ReadyToTurnIn ? "★" : "!";
                    textMesh.color = quest.status == NPCQuestStatus.ReadyToTurnIn
                        ? new Color(0.35f, 0.95f, 0.45f, 1f)
                        : new Color(1f, 0.84f, 0.22f, 1f);
                }
            }
        }
    }
}
