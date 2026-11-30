using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Trigger zone that displays a location name banner when the player enters.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class LocationZone : MonoBehaviour
    {
        [SerializeField] private string locationName = "Willowbrook Village";
        [SerializeField] private string subtitle = "";

        public void Configure(string locName, string sub)
        {
            locationName = locName;
            subtitle = sub;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            if (LocationBannerUI.Instance != null)
                LocationBannerUI.Instance.ShowLocation(locationName, subtitle);

            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyLocationVisited(locationName);
        }
    }
}
