using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Teleports the player between an exterior doorway and an interior room,
    /// snapping the camera and showing the destination location banner.
    /// Supports both [E] interaction (via WorldInteractable) and optional walk-in trigger.
    /// </summary>
    [RequireComponent(typeof(WorldInteractable))]
    public class PortalDoor : MonoBehaviour
    {
        [SerializeField] private Transform destinationPoint;
        [SerializeField] private string destinationLocationName = "Willowbrook Village";
        [SerializeField] private string destinationSubtitle = "";
        [SerializeField] private bool triggerOnEnter = true;

        private WorldInteractable interactable;
        private static float lastTeleportTime = -10f;

        private void Awake()
        {
            interactable = GetComponent<WorldInteractable>();
            if (interactable != null)
            {
                if (interactable.onInteract == null)
                    interactable.onInteract = new UnityEngine.Events.UnityEvent();
                interactable.onInteract.AddListener(TeleportPlayer);
            }
        }

        private void OnDestroy()
        {
            if (interactable != null && interactable.onInteract != null)
                interactable.onInteract.RemoveListener(TeleportPlayer);
        }

        public void Configure(Transform dest, string locationName, string subtitle = "", bool autoTrigger = true)
        {
            destinationPoint = dest;
            destinationLocationName = locationName;
            destinationSubtitle = subtitle;
            triggerOnEnter = autoTrigger;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!triggerOnEnter) return;
            if (!other.CompareTag("Player")) return;
            if (WorldInteractable.IsAnyModalOpenOrJustClosed()) return;
            if (Time.unscaledTime - lastTeleportTime < 0.6f) return;

            TeleportPlayer();
        }

        public void TeleportPlayer()
        {
            if (destinationPoint == null) return;
            if (Time.unscaledTime - lastTeleportTime < 0.3f) return;

            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return;

            lastTeleportTime = Time.unscaledTime;
            AudioManager.Play(SFXType.DoorPortal, 0.8f, 0.04f);
            playerObj.transform.position = destinationPoint.position;

            var rb = playerObj.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;

            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 camPos = destinationPoint.position;
                camPos.z = cam.transform.position.z;
                cam.transform.position = camPos;
            }

            if (LocationBannerUI.Instance != null && !string.IsNullOrEmpty(destinationLocationName))
                LocationBannerUI.Instance.ShowLocation(destinationLocationName, destinationSubtitle);
        }
    }
}
