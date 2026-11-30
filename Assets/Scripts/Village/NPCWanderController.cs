using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Gives village NPCs natural idle/wandering behavior using a Kinematic Rigidbody2D
    /// (so the player cannot push them around) and 4-directional 4-frame walk animations
    /// (Down, Up, Left, Right) matching PlayerVisuals2D.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class NPCWanderController : MonoBehaviour
    {
        [Header("Wander Settings")]
        [SerializeField] private float wanderRadius = 1.6f;
        [SerializeField] private float walkSpeed = 1.35f;
        [SerializeField] private float walkFPS = 6f;
        [SerializeField] private float minIdleSeconds = 2.0f;
        [SerializeField] private float maxIdleSeconds = 4.8f;
        [SerializeField] private float minWalkSeconds = 1.0f;
        [SerializeField] private float maxWalkSeconds = 2.4f;

        private Vector3 homePosition;
        private Vector3 targetPosition;
        private Vector2 currentMoveDir;
        private NPCDirection currentDirection = NPCDirection.Down;
        private NPCDirection lastAnimDir = NPCDirection.Down;
        private float stateTimer = 0f;
        private float stuckTimer = 0f;
        private Vector3 lastCheckedPos;
        private bool isWalking = false;
        private float animTimer = 0f;

        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private NPCInteractable npcInteractable;
        private NPCSpriteSet spriteSet;
        private ContactFilter2D moveFilter;
        private readonly List<RaycastHit2D> castHits = new List<RaycastHit2D>(4);

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ConfigureRigidbody();

            spriteRenderer = GetComponent<SpriteRenderer>();
            npcInteractable = GetComponent<NPCInteractable>();

            moveFilter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = false
            };
        }

        private void ConfigureRigidbody()
        {
            if (rb == null) return;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Start()
        {
            if (homePosition == Vector3.zero && transform.position != Vector3.zero)
                homePosition = transform.position;

            // Match the player's world scale so NPCs are the exact same character size
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                Vector3 pScale = playerObj.transform.localScale;
                if (pScale.x > 0.1f && pScale.y > 0.1f)
                    transform.localScale = new Vector3(pScale.x, pScale.y, transform.localScale.z);
            }

            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = false;

            string key = npcInteractable != null && npcInteractable.Profile != null
                ? npcInteractable.Profile.npcName
                : gameObject.name;
            spriteSet = NPCDirectionalSprites.GetOrCreateForNPC(key);

            if (spriteRenderer != null)
                spriteRenderer.flipX = false;

            lastCheckedPos = transform.position;
            EnterIdleState();
        }

        public void SetHomePosition(Vector3 newHome, float radius = 1.6f)
        {
            homePosition = newHome;
            wanderRadius = radius;
            transform.position = newHome;
            if (rb != null) rb.position = newHome;
            lastCheckedPos = newHome;
            EnterIdleState();
        }

        private void Update()
        {
            if (TimeManager.Instance != null && TimeManager.Instance.IsTimePaused)
                return;

            // Pause and face player if they are nearby or talking
            if ((DialogueUI.Instance != null && DialogueUI.Instance.IsOpen) ||
                (npcInteractable != null && npcInteractable.IsPlayerInRange))
            {
                if (isWalking) EnterIdleState();
                FacePlayerIfNearby();
                UpdateDirectionalSprite();
                return;
            }

            stateTimer -= Time.deltaTime;

            if (isWalking)
            {
                Vector2 toTarget = (Vector2)(targetPosition - transform.position);
                if (stateTimer <= 0f || toTarget.magnitude < 0.12f)
                {
                    EnterIdleState();
                    return;
                }

                currentMoveDir = toTarget.normalized;
                currentDirection = VectorToDirection(currentMoveDir);

                if (currentDirection != lastAnimDir)
                {
                    animTimer = 0f;
                    lastAnimDir = currentDirection;
                }

                animTimer += Time.deltaTime;
                UpdateDirectionalSprite();

                // Stuck check
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= 0.45f)
                {
                    if (Vector2.Distance(transform.position, lastCheckedPos) < 0.08f)
                        EnterIdleState();
                    lastCheckedPos = transform.position;
                    stuckTimer = 0f;
                }
            }
            else
            {
                UpdateDirectionalSprite();

                if (stateTimer <= 0f)
                {
                    TryStartWalking();
                }
            }
        }

        private void FixedUpdate()
        {
            if (rb == null || !isWalking) return;
            if (TimeManager.Instance != null && TimeManager.Instance.IsTimePaused) return;
            if (currentMoveDir.sqrMagnitude < 0.001f) return;

            float dist = walkSpeed * Time.fixedDeltaTime;
            castHits.Clear();
            int hitCount = rb.Cast(currentMoveDir, moveFilter, castHits, dist + 0.04f);

            bool blocked = false;
            for (int i = 0; i < hitCount; i++)
            {
                if (castHits[i].collider != null && !castHits[i].collider.isTrigger && castHits[i].collider.gameObject != gameObject)
                {
                    blocked = true;
                    break;
                }
            }

            if (blocked)
            {
                EnterIdleState();
                return;
            }

            rb.MovePosition(rb.position + currentMoveDir * dist);
        }

        private void UpdateDirectionalSprite()
        {
            if (spriteRenderer == null || spriteSet == null) return;

            if (isWalking)
            {
                int frame = Mathf.FloorToInt(animTimer * walkFPS) % 4;
                Sprite s = spriteSet.GetWalk(currentDirection, frame);
                if (s != null) spriteRenderer.sprite = s;
            }
            else
            {
                Sprite s = spriteSet.GetIdle(currentDirection);
                if (s != null) spriteRenderer.sprite = s;
            }
        }

        private static NPCDirection VectorToDirection(Vector2 v)
        {
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y))
                return v.x >= 0f ? NPCDirection.Right : NPCDirection.Left;
            return v.y >= 0f ? NPCDirection.Up : NPCDirection.Down;
        }

        private void EnterIdleState()
        {
            isWalking = false;
            currentMoveDir = Vector2.zero;
            animTimer = 0f;
            stuckTimer = 0f;
            stateTimer = Random.Range(minIdleSeconds, maxIdleSeconds);
            UpdateDirectionalSprite();
        }

        private void TryStartWalking()
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * wanderRadius;
                Vector3 candidate = homePosition + new Vector3(offset.x, offset.y, 0f);
                if (Vector2.Distance(transform.position, candidate) < 0.4f) continue;

                targetPosition = candidate;
                currentMoveDir = ((Vector2)(targetPosition - transform.position)).normalized;
                currentDirection = VectorToDirection(currentMoveDir);
                lastAnimDir = currentDirection;
                isWalking = true;
                animTimer = 0f;
                stuckTimer = 0f;
                lastCheckedPos = transform.position;
                stateTimer = Random.Range(minWalkSeconds, maxWalkSeconds);
                return;
            }

            EnterIdleState();
        }

        private void FacePlayerIfNearby()
        {
            if (npcInteractable == null || npcInteractable.PlayerTransform == null) return;
            Vector2 toPlayer = (Vector2)(npcInteractable.PlayerTransform.position - transform.position);
            if (toPlayer.sqrMagnitude > 0.001f)
                currentDirection = VectorToDirection(toPlayer.normalized);
        }
    }
}
