using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimation : MonoBehaviour
{
#pragma warning disable CS0649
    [Header("Sprite Sequences")]
    [SerializeField] private Sprite[] idleSprites;
    [SerializeField] private Sprite[] runSprites;
    [SerializeField] private Sprite[] jumpSprites;
    [SerializeField] private Sprite[] fallSprites;
    [SerializeField] private Sprite[] attackSprites;
    [SerializeField] private Sprite[] hurtSprites;

    [Header("Playback Speed (FPS)")]
    [SerializeField] private float idleFps = 6f;
    [SerializeField] private float runFps = 10f;
    [SerializeField] private float sprintFps = 15f;
    [SerializeField] private float jumpFps = 8f;
    [SerializeField] private float attackFps = 14f;
    [SerializeField] private float hurtFps = 8f;

    [Header("Attack Reach & Hitbox")]
    [Tooltip("Forward reach offset from player center.")]
    [SerializeField] private float attackRangeOffset = 1.0f;
    [Tooltip("Radius of the sword slash hit circle.")]
    [SerializeField] private float attackRadius = 0.85f;
#pragma warning restore CS0649

    private SpriteRenderer sr;
    private PlayerMovement movement;

    private float animTimer;
    private int currentFrame;
    private Sprite[] currentSequence;
    private bool isAttacking;
    private bool isHurt;

    public bool IsAttacking => isAttacking;
    public bool IsHurt => isHurt;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        CheckAttackInput();

        Sprite[] targetSequence;
        float targetFps;

        if (isHurt)
        {
            targetSequence = (hurtSprites != null && hurtSprites.Length > 0) ? hurtSprites : idleSprites;
            targetFps = hurtFps;
        }
        else if (isAttacking)
        {
            targetSequence = attackSprites;
            targetFps = attackFps;
            // Actively check attack reach on swing frames
            PerformAttackHitCheck();
        }
        else if (!movement.IsGrounded)
        {
            if (movement.VelocityY > 0.1f)
            {
                targetSequence = (jumpSprites != null && jumpSprites.Length > 0) ? jumpSprites : idleSprites;
                targetFps = jumpFps;
            }
            else
            {
                targetSequence = (fallSprites != null && fallSprites.Length > 0) ? fallSprites : ((jumpSprites != null && jumpSprites.Length > 0) ? jumpSprites : idleSprites);
                targetFps = jumpFps;
            }
        }
        else if (movement.IsMoving)
        {
            targetSequence = (runSprites != null && runSprites.Length > 0) ? runSprites : idleSprites;
            targetFps = movement.IsSprinting ? sprintFps : runFps;
        }
        else
        {
            targetSequence = idleSprites;
            targetFps = idleFps;
        }

        // Switch animation sequence
        if (targetSequence != currentSequence)
        {
            currentSequence = targetSequence;
            currentFrame = 0;
            animTimer = 0f;
        }

        // Advance animation frames
        if (currentSequence != null && currentSequence.Length > 0)
        {
            animTimer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(targetFps, 1f);

            if (animTimer >= frameDuration)
            {
                animTimer -= frameDuration;
                currentFrame++;

                if (isHurt)
                {
                    if (currentFrame >= currentSequence.Length)
                    {
                        currentFrame = currentSequence.Length - 1; // Stay down on last frame
                    }
                }
                else if (isAttacking)
                {
                    if (currentFrame >= currentSequence.Length)
                    {
                        isAttacking = false;
                        currentFrame = 0;
                        return;
                    }
                    PerformAttackHitCheck();
                }
                else
                {
                    currentFrame %= currentSequence.Length;
                }
            }

            if (currentFrame < currentSequence.Length && currentSequence[currentFrame] != null)
            {
                sr.sprite = currentSequence[currentFrame];
            }
        }
    }

    /// <summary>
    /// Checks for enemies within the extended forward sword reach and destroys them.
    /// </summary>
    public void PerformAttackHitCheck()
    {
        float dir = (movement != null && !movement.IsFacingRight) ? -1f : 1f;
        Vector2 attackCenter = (Vector2)transform.position + new Vector2(dir * attackRangeOffset, 0.1f);
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackCenter, attackRadius);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy == null)
            {
                enemy = hit.GetComponentInParent<Enemy>();
            }

            if (enemy != null && !enemy.IsDead)
            {
                enemy.Die();
            }
        }
    }

    public void PlayHurt()
    {
        isHurt = true;
        isAttacking = false;
        currentSequence = (hurtSprites != null && hurtSprites.Length > 0) ? hurtSprites : idleSprites;
        currentFrame = 0;
        animTimer = 0f;

        if (currentSequence != null && currentSequence.Length > 0 && currentSequence[0] != null)
        {
            sr.sprite = currentSequence[0];
        }
    }

    public void ResetAnimation()
    {
        isHurt = false;
        isAttacking = false;
        currentSequence = idleSprites;
        currentFrame = 0;
        animTimer = 0f;

        if (currentSequence != null && currentSequence.Length > 0 && currentSequence[0] != null)
        {
            sr.sprite = currentSequence[0];
        }
    }

    private void CheckAttackInput()
    {
        if (isAttacking || isHurt) return;

        bool attackPressed = false;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) attackPressed = true;
        if (Keyboard.current != null && (Keyboard.current.jKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame)) attackPressed = true;
        if (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame) attackPressed = true;

        if (attackPressed && attackSprites != null && attackSprites.Length > 0)
        {
            isAttacking = true;
            currentSequence = attackSprites;
            currentFrame = 0;
            animTimer = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayAttack();
            }
            PerformAttackHitCheck();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        float dir = (movement != null && !movement.IsFacingRight) ? -1f : 1f;
        Vector2 attackCenter = (Vector2)transform.position + new Vector2(dir * attackRangeOffset, 0.1f);
        Gizmos.DrawWireSphere(attackCenter, attackRadius);
    }
}
