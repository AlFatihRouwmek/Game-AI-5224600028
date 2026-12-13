using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Enemy : MonoBehaviour
{
    [Header("Patrol Settings")]
    [Tooltip("Movement speed while patrolling.")]
    [SerializeField] private float moveSpeed = 2.2f;
    [Tooltip("Current movement direction: 1 for Right, -1 for Left.")]
    [SerializeField] private float direction = -1f;
    [Tooltip("Whether the enemy should turn around before walking off ledges.")]
    [SerializeField] private bool avoidLedges = true;
    [Tooltip("Optional patrol bounds (min X and max X). If minX < maxX, enemy stays within this horizontal zone.")]
    [SerializeField] private float minPatrolX = 0f;
    [SerializeField] private float maxPatrolX = 0f;
    [Tooltip("Distance ahead to check for walls.")]
    [SerializeField] private float checkDistance = 0.25f;
    [Tooltip("Layers considered solid ground and obstacles.")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Combat & Stomp")]
    [Tooltip("Upward bounce velocity given to the player when stomping this enemy.")]
    [SerializeField] private float stompBounceForce = 13f;

    private Rigidbody2D rb;
    private Collider2D col;
    private EnemyAnimation anim;
    private bool isDead = false;
    private float turnCooldownTimer = 0f;
    private float spawnX = 0f;

    public bool IsDead => isDead;
    public float Direction => direction;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<EnemyAnimation>();

        rb.freezeRotation = true;
        // Ensure Rigidbody2D NEVER goes to sleep and freezes in place
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Apply zero-friction physics material so enemy never catches on tilemap seams
        if (col != null && col.sharedMaterial == null)
        {
            PhysicsMaterial2D frictionless = new PhysicsMaterial2D("EnemyFrictionless")
            {
                friction = 0f,
                bounciness = 0f
            };
            col.sharedMaterial = frictionless;
        }

        if (groundLayer.value == 0)
        {
            groundLayer = ~0;
        }
    }

    private void Start()
    {
        rb.WakeUp();
        spawnX = transform.position.x;

        // If patrol bounds are set, make sure spawn position is actually inside them.
        // If misplaced by scene placement, auto-adjust bounds relative to spawnX.
        if (minPatrolX < maxPatrolX)
        {
            if (spawnX < minPatrolX - 0.5f || spawnX > maxPatrolX + 0.5f)
            {
                float halfRange = Mathf.Max((maxPatrolX - minPatrolX) * 0.5f, 2f);
                minPatrolX = spawnX - halfRange;
                maxPatrolX = spawnX + halfRange;
            }
        }

        if (anim != null)
        {
            anim.SetFacing(direction);
        }
    }

    private void FixedUpdate()
    {
        if (isDead)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        Patrol();
    }

    private void Patrol()
    {
        if (turnCooldownTimer > 0f)
        {
            turnCooldownTimer -= Time.fixedDeltaTime;
        }

        // 1. Zone bounds check (only turn if cooldown elapsed)
        if (minPatrolX < maxPatrolX && turnCooldownTimer <= 0f)
        {
            if (transform.position.x <= minPatrolX && direction < 0f)
            {
                FlipDirection();
                return;
            }
            if (transform.position.x >= maxPatrolX && direction > 0f)
            {
                FlipDirection();
                return;
            }
        }

        // 2. Wall check in front (cast ray starting outside collider edge)
        float forwardX = col.bounds.center.x + (direction * (col.bounds.extents.x + 0.05f));
        Vector2 wallOrigin = new Vector2(forwardX, col.bounds.center.y);
        RaycastHit2D wallHit = Physics2D.Raycast(wallOrigin, Vector2.right * direction, checkDistance, groundLayer);
        if (wallHit.collider != null && wallHit.collider != col && !wallHit.collider.isTrigger && !wallHit.collider.CompareTag("Player"))
        {
            if (turnCooldownTimer <= 0f)
            {
                FlipDirection();
                return;
            }
        }

        // 3. Ledge check (cast ray downwards ahead of front foot)
        if (avoidLedges)
        {
            float ledgeX = col.bounds.center.x + (direction * (col.bounds.extents.x + 0.12f));
            Vector2 ledgeOrigin = new Vector2(ledgeX, col.bounds.min.y + 0.05f);
            RaycastHit2D groundHit = Physics2D.Raycast(ledgeOrigin, Vector2.down, 0.45f, groundLayer);
            if (groundHit.collider == null || groundHit.collider == col || groundHit.collider.isTrigger)
            {
                if (turnCooldownTimer <= 0f)
                {
                    FlipDirection();
                    return;
                }
            }
        }

        // Apply movement velocity
        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
        if (anim != null)
        {
            anim.SetFacing(direction);
        }
    }

    public void FlipDirection()
    {
        direction *= -1f;
        turnCooldownTimer = 0.25f;
        if (anim != null)
        {
            anim.SetFacing(direction);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollisionWithPlayer(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleCollisionWithPlayer(collision);
    }

    private void HandleCollisionWithPlayer(Collision2D collision)
    {
        if (isDead) return;

        PlayerMovement player = collision.gameObject.GetComponent<PlayerMovement>();
        if (player == null)
        {
            player = collision.gameObject.GetComponentInParent<PlayerMovement>();
        }

        if (player != null)
        {
            if (player.IsDead) return;

            Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
            PlayerAnimation playerAnim = player.GetComponent<PlayerAnimation>();

            // 1. Check if player is attacking with sword
            if (playerAnim != null && playerAnim.IsAttacking)
            {
                Die();
                return;
            }

            // 2. Mario Stomp check:
            // Player's feet are above enemy's midpoint, and player is descending or landing
            float playerFeetY = collision.collider.bounds.min.y;
            float enemyMidY = col.bounds.center.y;
            bool isDescending = playerRb != null && playerRb.linearVelocity.y <= 1.0f;

            if (playerFeetY >= enemyMidY && isDescending)
            {
                // Stomp successful! Bounce player high!
                if (playerRb != null)
                {
                    playerRb.linearVelocity = new Vector2(playerRb.linearVelocity.x, stompBounceForce);
                }
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayStomp();
                }
                Die();
            }
            else
            {
                // Player hit by enemy! Enemy attacks, and player takes knockback/hit feedback!
                if (anim != null)
                {
                    anim.PlayAttack();
                }
                player.TakeHit(transform.position);
            }
        }
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyDie();
        }

        col.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;

        if (anim != null)
        {
            anim.PlayDie();
        }

        Destroy(gameObject, 0.7f);
    }
}
