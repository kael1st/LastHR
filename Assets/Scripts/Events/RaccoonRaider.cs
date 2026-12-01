using System;
using UnityEngine;

namespace FarmingSystem
{
    public enum RaccoonState
    {
        Approaching,
        Stealing,
        FleeingWithLoot,
        ScaredOff
    }

    /// <summary>
    /// Animated Raccoon Raider NPC that sneaks into the garden (especially at night),
    /// digs up and steals a seed, growing plant, or ripe crop from a GardenPlot,
    /// and scurries back to the forest. Can be scared off by the player approaching or clicking it.
    /// </summary>
    public class RaccoonRaider : MonoBehaviour
    {
        [Header("Movement & Timing")]
        [SerializeField] private float walkSpeed = 2.3f;
        [SerializeField] private float fleeSpeed = 4.6f;
        [SerializeField] private float stealDuration = 3.0f;
        [SerializeField] private float scareRadius = 1.65f;

        private RaccoonState state = RaccoonState.Approaching;
        private GardenPlot targetPlot;
        private Vector3 escapePosition;
        private Transform playerTransform;

        private SpriteRenderer bodyRenderer;
        private SpriteRenderer indicatorRenderer;
        private BoxCollider2D clickCollider;

        private Sprite[] idleFrames;
        private Sprite[] walkFrames;
        private Sprite[] stealFrames;
        private Sprite[] fleeFrames;
        private Sprite alertSprite;
        private Sprite lootSprite;

        private float animTimer = 0f;
        private float stealTimer = 0f;
        private float fleeTimer = 0f;
        private bool hasStolenLoot = false;
        private string stolenCropName = string.Empty;

        public RaccoonState State => state;
        public GardenPlot TargetPlot => targetPlot;
        public bool HasStolenLoot => hasStolenLoot;

        public event Action<RaccoonRaider, bool> OnRaidFinished; // (raider, didSteal)

        public void Initialize(GardenPlot target, Vector3 spawnPos, Vector3 escapePos)
        {
            targetPlot = target;
            escapePosition = escapePos;
            transform.position = spawnPos;
            state = RaccoonState.Approaching;

            EnsureVisuals();
            LoadSprites();
            UpdateAnimation(0f);
        }

        private void Awake()
        {
            EnsureVisuals();
            LoadSprites();
        }

        private void Start()
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;
        }

        private void EnsureVisuals()
        {
            if (bodyRenderer == null)
            {
                Transform bodyTrans = transform.Find("RaccoonBody");
                if (bodyTrans != null)
                    bodyRenderer = bodyTrans.GetComponent<SpriteRenderer>();
                else
                {
                    GameObject bodyObj = new GameObject("RaccoonBody");
                    bodyObj.transform.SetParent(transform, false);
                    bodyRenderer = bodyObj.AddComponent<SpriteRenderer>();
                }
            }

            if (indicatorRenderer == null)
            {
                Transform indTrans = transform.Find("RaccoonIndicator");
                if (indTrans != null)
                    indicatorRenderer = indTrans.GetComponent<SpriteRenderer>();
                else
                {
                    GameObject indObj = new GameObject("RaccoonIndicator");
                    indObj.transform.SetParent(transform, false);
                    indObj.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                    indicatorRenderer = indObj.AddComponent<SpriteRenderer>();
                }
                indicatorRenderer.enabled = false;
            }

            if (clickCollider == null)
            {
                clickCollider = GetComponent<BoxCollider2D>();
                if (clickCollider == null)
                {
                    clickCollider = gameObject.AddComponent<BoxCollider2D>();
                    clickCollider.isTrigger = true;
                    clickCollider.size = new Vector2(0.9f, 0.9f);
                }
            }
        }

        private void LoadSprites()
        {
            idleFrames = new Sprite[]
            {
                Resources.Load<Sprite>("Chapter3/raccoon_idle_0"),
                Resources.Load<Sprite>("Chapter3/raccoon_idle_1")
            };
            walkFrames = new Sprite[]
            {
                Resources.Load<Sprite>("Chapter3/raccoon_walk_0"),
                Resources.Load<Sprite>("Chapter3/raccoon_walk_1"),
                Resources.Load<Sprite>("Chapter3/raccoon_walk_2"),
                Resources.Load<Sprite>("Chapter3/raccoon_walk_3")
            };
            stealFrames = new Sprite[]
            {
                Resources.Load<Sprite>("Chapter3/raccoon_steal_0"),
                Resources.Load<Sprite>("Chapter3/raccoon_steal_1")
            };
            fleeFrames = new Sprite[]
            {
                Resources.Load<Sprite>("Chapter3/raccoon_flee_0"),
                Resources.Load<Sprite>("Chapter3/raccoon_flee_1")
            };
            alertSprite = Resources.Load<Sprite>("Chapter3/raccoon_alert");
            lootSprite  = Resources.Load<Sprite>("Chapter3/raccoon_loot");
        }

        private void Update()
        {
            if (TimeManager.Instance != null && TimeManager.Instance.IsTimePaused)
                return;

            float dt = Time.deltaTime;

            // Check player proximity scare while Approaching or Stealing
            if (state == RaccoonState.Approaching || state == RaccoonState.Stealing)
            {
                if (CheckPlayerScare())
                {
                    ScareAway();
                    return;
                }
            }

            switch (state)
            {
                case RaccoonState.Approaching:
                    UpdateApproaching(dt);
                    break;
                case RaccoonState.Stealing:
                    UpdateStealing(dt);
                    break;
                case RaccoonState.FleeingWithLoot:
                case RaccoonState.ScaredOff:
                    UpdateFleeing(dt);
                    break;
            }

            UpdateAnimation(dt);
            UpdateSortingOrder();
        }

        private void OnMouseDown()
        {
            if (state == RaccoonState.Approaching || state == RaccoonState.Stealing)
            {
                ScareAway();
            }
        }

        private bool CheckPlayerScare()
        {
            if (playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
            if (playerTransform == null) return false;

            // Don't scare if player is inside cottage (y > 25)
            if (playerTransform.position.y > 25f) return false;

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            return dist <= scareRadius;
        }

        public void ScareAway()
        {
            if (state == RaccoonState.FleeingWithLoot || state == RaccoonState.ScaredOff)
                return;

            state = RaccoonState.ScaredOff;
            fleeTimer = 0f;
            hasStolenLoot = false;

            if (indicatorRenderer != null)
            {
                indicatorRenderer.sprite = alertSprite;
                indicatorRenderer.enabled = alertSprite != null;
            }

            AudioManager.Play(SFXType.HarvestPop, 0.9f, 0.15f);
            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification("You scared the raccoon away! Your crops are safe.", true);
            }
        }

        private void UpdateApproaching(float dt)
        {
            if (targetPlot == null || !targetPlot.HasCrop)
            {
                // Target was harvested or cleared before arrival
                state = RaccoonState.ScaredOff;
                fleeTimer = 0f;
                return;
            }

            Vector3 targetPos = targetPlot.transform.position + new Vector3(-0.22f, 0.08f, 0f);
            Vector3 diff = targetPos - transform.position;
            float dist = diff.magnitude;

            if (dist <= 0.08f)
            {
                transform.position = targetPos;
                state = RaccoonState.Stealing;
                stealTimer = 0f;

                if (indicatorRenderer != null && alertSprite != null)
                {
                    indicatorRenderer.sprite = alertSprite;
                    indicatorRenderer.enabled = true;
                }
                return;
            }

            Vector3 dir = diff / dist;
            transform.position += dir * (walkSpeed * dt);
            if (bodyRenderer != null && Mathf.Abs(dir.x) > 0.02f)
                bodyRenderer.flipX = dir.x < 0f;
        }

        private void UpdateStealing(float dt)
        {
            if (targetPlot == null || !targetPlot.HasCrop)
            {
                state = RaccoonState.ScaredOff;
                fleeTimer = 0f;
                return;
            }

            stealTimer += dt;
            if (stealTimer >= stealDuration)
            {
                CompleteTheft();
            }
        }

        public void CompleteTheft()
        {
            if (targetPlot != null && targetPlot.HasCrop)
            {
                CropData stolen = targetPlot.StealCrop();
                if (stolen != null)
                {
                    hasStolenLoot = true;
                    stolenCropName = stolen.cropName;

                    if (indicatorRenderer != null && lootSprite != null)
                    {
                        indicatorRenderer.sprite = lootSprite;
                        indicatorRenderer.enabled = true;
                    }

                    AudioManager.Play(SFXType.ShovelDig, 0.85f, 0.12f);
                    if (InventoryUI.Instance != null)
                    {
                        InventoryUI.Instance.ShowNotification(
                            $"A sneaky raccoon stole your {stolenCropName} from the garden!", false);
                    }
                }
            }

            state = RaccoonState.FleeingWithLoot;
            fleeTimer = 0f;
        }

        private void UpdateFleeing(float dt)
        {
            fleeTimer += dt;
            Vector3 diff = escapePosition - transform.position;
            float dist = diff.magnitude;

            if (dist <= 0.15f || fleeTimer >= 6f)
            {
                OnRaidFinished?.Invoke(this, hasStolenLoot);
                Destroy(gameObject);
                return;
            }

            Vector3 dir = diff / dist;
            transform.position += dir * (fleeSpeed * dt);
            if (bodyRenderer != null && Mathf.Abs(dir.x) > 0.02f)
                bodyRenderer.flipX = dir.x < 0f;
        }

        private void UpdateAnimation(float dt)
        {
            if (bodyRenderer == null) return;
            animTimer += dt;

            switch (state)
            {
                case RaccoonState.Approaching:
                {
                    SetFrame(walkFrames, 8f);
                    float hop = Mathf.Abs(Mathf.Sin(animTimer * 10f)) * 0.08f;
                    bodyRenderer.transform.localPosition = new Vector3(0f, hop, 0f);
                    bodyRenderer.transform.localScale = Vector3.one;
                    break;
                }
                case RaccoonState.Stealing:
                {
                    SetFrame(stealFrames, 6f);
                    float squash = 1f + Mathf.Sin(animTimer * 16f) * 0.09f;
                    bodyRenderer.transform.localPosition = Vector3.zero;
                    bodyRenderer.transform.localScale = new Vector3(squash, 2f - squash, 1f);
                    if (indicatorRenderer != null)
                    {
                        float pulse = 1f + Mathf.Sin(animTimer * 12f) * 0.15f;
                        indicatorRenderer.transform.localScale = Vector3.one * pulse;
                    }
                    break;
                }
                case RaccoonState.FleeingWithLoot:
                case RaccoonState.ScaredOff:
                {
                    SetFrame(fleeFrames, 12f);
                    float hop = Mathf.Abs(Mathf.Sin(animTimer * 16f)) * 0.12f;
                    bodyRenderer.transform.localPosition = new Vector3(0f, hop, 0f);
                    bodyRenderer.transform.localScale = Vector3.one;
                    break;
                }
                default:
                {
                    SetFrame(idleFrames, 3f);
                    bodyRenderer.transform.localPosition = Vector3.zero;
                    bodyRenderer.transform.localScale = Vector3.one;
                    break;
                }
            }
        }

        private void SetFrame(Sprite[] frames, float fps)
        {
            if (frames == null || frames.Length == 0 || bodyRenderer == null) return;
            int idx = Mathf.FloorToInt(animTimer * fps) % frames.Length;
            if (frames[idx] != null)
                bodyRenderer.sprite = frames[idx];
        }

        private void UpdateSortingOrder()
        {
            int order = Mathf.RoundToInt(-transform.position.y * 100f) + 15;
            if (bodyRenderer != null) bodyRenderer.sortingOrder = order;
            if (indicatorRenderer != null) indicatorRenderer.sortingOrder = order + 2;
        }
    }
}
