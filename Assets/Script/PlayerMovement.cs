using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
#pragma warning disable CS0649
    [Header("Movement Speeds")]
    [Tooltip("Normal walking speed in units per second.")]
    [SerializeField] private float walkSpeed = 8f;
    [Tooltip("Sprint speed when holding the sprint key/button.")]
    [SerializeField] private float sprintSpeed = 12f;
    [Tooltip("How quickly player accelerates to target speed.")]
    [SerializeField] private float acceleration = 60f;
    [Tooltip("How quickly player comes to a stop when input stops.")]
    [SerializeField] private float deceleration = 70f;

    [Header("Jump Settings")]
    [Tooltip("Initial upward velocity on jump.")]
    [SerializeField] private float jumpForce = 14f;
    [Tooltip("Multiplier applied to gravity when falling down for a punchier, non-floaty feel.")]
    [SerializeField] private float fallGravityMultiplier = 1.8f;
    [Tooltip("Multiplier applied to upward velocity when jump button is released early.")]
    [SerializeField] private float jumpCutMultiplier = 0.5f;

    [Header("Jump Tolerances (Game Feel)")]
    [Tooltip("Grace period (in seconds) after leaving a ledge where jumping is still allowed.")]
    [SerializeField] private float coyoteTime = 0.15f;
    [Tooltip("Window (in seconds) to queue a jump before actually hitting the ground.")]
    [SerializeField] private float jumpBufferTime = 0.15f;

    [Header("Ground Check")]
    [Tooltip("Point from where ground detection is cast. If empty, the bottom of the player's collider is used automatically.")]
    [SerializeField] private Transform groundCheckPoint;
    [Tooltip("Radius of the ground check circle.")]
    [SerializeField] private float groundCheckRadius = 0.2f;
    [Tooltip("Layer(s) considered as ground. If left as Nothing/0, all non-player solid colliders count as ground.")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Visuals")]
    [Tooltip("Optional SpriteRenderer to flip horizontally. If empty, localScale X is flipped.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Input (Optional)")]
    [Tooltip("Optional: If assigned, actions are read from PlayerInput. Otherwise, Keyboard and Gamepad are read directly.")]
    [SerializeField] private PlayerInput playerInput;

    [Header("Pit Fall & Respawn")]
    [Tooltip("If the player falls below this Y coordinate in a pit, they respawn.")]
    [SerializeField] private float fallRespawnY = -10f;
    [Tooltip("Whether to automatically respawn at start point when falling into a pit.")]
    [SerializeField] private bool autoRespawnOnFall = true;

    [Header("Hit & Death Feedback")]
    [Tooltip("Horizontal knockback velocity when struck by an enemy.")]
    [SerializeField] private float hurtKnockbackX = 6f;
    [Tooltip("Vertical knockback velocity when struck by an enemy.")]
    [SerializeField] private float hurtKnockbackY = 7.5f;
    [Tooltip("Delay in seconds before respawning/transitioning after taking hit.")]
    [SerializeField] private float respawnDelay = 0.85f;
    [Tooltip("Scene to load upon death. Default is GameOverScene.")]
    [SerializeField] private string deathSceneName = "GameOverScene";
    [Tooltip("Whether to transition to the death scene instead of reviving immediately.")]
    [SerializeField] private bool loadDeathSceneOnDeath = true;
#pragma warning restore CS0649

    // Components
    private Rigidbody2D rb;
    private Collider2D col;
    private Vector3 spawnPosition;
    private PlayerAnimation playerAnim;
    private Coroutine hurtCoroutine;

    // Input state
    private float moveInputX;
    private bool isSprinting;
    private bool jumpPressed;
    private bool jumpHeld;

    // State & Timers
    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool isGrounded;
    private float originalGravityScale;
    private bool isFacingRight = true;
    private bool isDead = false;

    // Cached ground check filter and buffer
    private ContactFilter2D groundFilter;
    private readonly Collider2D[] groundHits = new Collider2D[8];

    // Public getters for Animator or other systems
    public bool IsGrounded => isGrounded;
    public bool IsMoving => Mathf.Abs(moveInputX) > 0.05f;
    public bool IsSprinting => isSprinting && IsMoving;
    public float VelocityX => rb != null ? rb.linearVelocity.x : 0f;
    public float VelocityY => rb != null ? rb.linearVelocity.y : 0f;
    public bool IsFacingRight => isFacingRight;
    public bool IsDead => isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        playerAnim = GetComponent<PlayerAnimation>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (playerInput == null)
        {
            playerInput = GetComponent<PlayerInput>();
        }

        originalGravityScale = rb.gravityScale;
        if (originalGravityScale <= 0f)
        {
            originalGravityScale = 3f;
            rb.gravityScale = originalGravityScale;
        }

        // Lock rotation so the player doesn't tip over
        rb.freezeRotation = true;

        // Configure ContactFilter2D for clean ground checks
        groundFilter = new ContactFilter2D();
        groundFilter.useTriggers = false;
        groundFilter.useLayerMask = true;
        groundFilter.SetLayerMask(groundLayer.value == 0 ? ~0 : groundLayer);

        spawnPosition = transform.position;
    }

    private void Update()
    {
        if (isDead)
        {
            moveInputX = 0f;
            jumpPressed = false;
            jumpHeld = false;
            return;
        }

        ReadInput();

        // Jump buffer countdown
        if (jumpPressed)
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.deltaTime;
        }

        // Coyote timer countdown
        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        // Execute Jump if buffered and within coyote time
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            ExecuteJump();
        }

        // Variable jump height: cut jump short if released while ascending
        if (!jumpHeld && rb.linearVelocity.y > 0.01f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            coyoteTimer = 0f;
        }

        // Visual orientation
        HandleFacingDirection();

        // Check if player fell into a pit
        if (autoRespawnOnFall && transform.position.y < fallRespawnY)
        {
            isDead = true;
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.TriggerShake(0.3f, 0.4f);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPlayerDie();
            }

            if (loadDeathSceneOnDeath && !string.IsNullOrEmpty(deathSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(deathSceneName);
            }
            else
            {
                Respawn();
            }
        }
    }

    /// <summary>
    /// Called when the player gets struck by an enemy.
    /// Triggers knockback, screen shake, hurt animation, damage blink, and death transition.
    /// </summary>
    public void TakeHit(Vector2 hitSourcePosition)
    {
        if (isDead) return;
        isDead = true;

        // 1. Calculate knockback impulse away from enemy
        float diffX = transform.position.x - hitSourcePosition.x;
        float knockbackDir = Mathf.Sign(diffX);
        if (Mathf.Abs(diffX) < 0.05f)
        {
            knockbackDir = isFacingRight ? -1f : 1f;
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(knockbackDir * hurtKnockbackX, hurtKnockbackY);
        }

        // 2. Audio feedback
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerHurt();
        }

        // 3. Camera shake
        if (CameraFollow.Instance != null)
        {
            CameraFollow.Instance.TriggerShake(0.3f, 0.45f);
        }

        // 4. Play hurt animation
        if (playerAnim != null)
        {
            playerAnim.PlayHurt();
        }

        // 5. Start visual feedback and delayed transition to death scene
        if (hurtCoroutine != null)
        {
            StopCoroutine(hurtCoroutine);
        }
        hurtCoroutine = StartCoroutine(HurtFeedbackRoutine());
    }

    private System.Collections.IEnumerator HurtFeedbackRoutine()
    {
        float elapsed = 0f;
        bool isRed = true;

        while (elapsed < respawnDelay)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = isRed ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white;
                isRed = !isRed;
            }
            yield return new WaitForSeconds(0.08f);
            elapsed += 0.08f;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerDie();
        }

        if (loadDeathSceneOnDeath && !string.IsNullOrEmpty(deathSceneName))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(deathSceneName);
        }
        else
        {
            Respawn();
        }
    }

    public void Respawn()
    {
        if (hurtCoroutine != null)
        {
            StopCoroutine(hurtCoroutine);
            hurtCoroutine = null;
        }

        isDead = false;
        transform.position = spawnPosition;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
        if (playerAnim != null)
        {
            playerAnim.ResetAnimation();
        }
    }

    private void FixedUpdate()
    {
        CheckGrounded();
        ApplyMovement();
        ApplyBetterFallGravity();
    }

    private void ReadInput()
    {
        float x = 0f;
        bool sprint = false;
        bool jumpDown = false;
        bool jumpCurrent = false;

        // Read from PlayerInput if present and configured
        if (playerInput != null && playerInput.actions != null)
        {
            var moveAct = playerInput.actions.FindAction("Move");
            if (moveAct != null)
            {
                x = moveAct.ReadValue<Vector2>().x;
            }

            var sprintAct = playerInput.actions.FindAction("Sprint");
            if (sprintAct != null)
            {
                sprint = sprintAct.IsPressed();
            }

            var jumpAct = playerInput.actions.FindAction("Jump");
            if (jumpAct != null)
            {
                jumpDown = jumpAct.WasPressedThisFrame();
                jumpCurrent = jumpAct.IsPressed();
            }
        }
        else
        {
            // Direct Keyboard Input (works immediately with zero setup)
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;

                if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
                {
                    sprint = true;
                }

                if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
                {
                    jumpDown = true;
                }

                if (Keyboard.current.spaceKey.isPressed || Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                {
                    jumpCurrent = true;
                }
            }

            // Direct Gamepad Input
            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                Vector2 dpad = Gamepad.current.dpad.ReadValue();

                if (Mathf.Abs(stick.x) > 0.15f) x = stick.x;
                else if (Mathf.Abs(dpad.x) > 0.15f) x = Mathf.Sign(dpad.x);

                if (Gamepad.current.buttonWest.isPressed || Gamepad.current.leftShoulder.isPressed || Gamepad.current.leftStickButton.isPressed)
                {
                    sprint = true;
                }

                if (Gamepad.current.buttonSouth.wasPressedThisFrame)
                {
                    jumpDown = true;
                }

                if (Gamepad.current.buttonSouth.isPressed)
                {
                    jumpCurrent = true;
                }
            }
        }

        moveInputX = Mathf.Clamp(x, -1f, 1f);
        isSprinting = sprint;
        jumpPressed = jumpDown;
        jumpHeld = jumpCurrent;
    }

    private void CheckGrounded()
    {
        Vector2 checkPosition = GetGroundCheckPosition();
        int count = Physics2D.OverlapCircle(checkPosition, groundCheckRadius, groundFilter, groundHits);
        isGrounded = false;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = groundHits[i];
            if (hit != null && hit.transform != transform && !hit.transform.IsChildOf(transform))
            {
                isGrounded = true;
                break;
            }
        }
    }

    private Vector2 GetGroundCheckPosition()
    {
        if (groundCheckPoint != null)
        {
            return groundCheckPoint.position;
        }

        if (col != null)
        {
            return new Vector2(col.bounds.center.x, col.bounds.min.y);
        }

        return transform.position;
    }

    private void ApplyMovement()
    {
        float targetSpeed = (isSprinting ? sprintSpeed : walkSpeed) * moveInputX;
        float accelRate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;

        float newVelX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, accelRate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newVelX, rb.linearVelocity.y);
    }

    private void ExecuteJump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayJump();
        }
    }

    private void ApplyBetterFallGravity()
    {
        if (rb.linearVelocity.y < -0.1f)
        {
            // Falling downwards: heavier gravity
            rb.gravityScale = originalGravityScale * fallGravityMultiplier;
        }
        else
        {
            // Ascending or stationary: normal gravity
            rb.gravityScale = originalGravityScale;
        }
    }

    private void HandleFacingDirection()
    {
        if (moveInputX > 0.05f && !isFacingRight)
        {
            Flip();
        }
        else if (moveInputX < -0.05f && isFacingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = !isFacingRight;
        }
        else
        {
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Vector2 checkPos = Application.isPlaying ? GetGroundCheckPosition() :
            (groundCheckPoint != null ? (Vector2)groundCheckPoint.position : (col != null ? new Vector2(col.bounds.center.x, col.bounds.min.y) : (Vector2)transform.position));
        Gizmos.DrawWireSphere(checkPos, groundCheckRadius);
    }
}
