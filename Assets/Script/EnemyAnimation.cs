using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class EnemyAnimation : MonoBehaviour
{
#pragma warning disable CS0649
    [Header("Sprite Sequences")]
    [SerializeField] private Sprite[] walkSprites;
    [SerializeField] private Sprite[] attackSprites;
    [SerializeField] private Sprite[] dieSprites;

    [Header("Animation Speeds (FPS)")]
    [SerializeField] private float walkFps = 8f;
    [SerializeField] private float attackFps = 10f;
    [SerializeField] private float dieFps = 10f;
#pragma warning restore CS0649

    [Header("Orientation")]
    [Tooltip("Whether the sprite in the source texture faces right by default.")]
    [SerializeField] private bool defaultFacesRight = true;

    private SpriteRenderer sr;
    private Sprite[] currentSequence;
    private float targetFps;
    private float animTimer;
    private int currentFrame;
    private bool isDying = false;
    private bool isAttacking = false;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        currentSequence = (walkSprites != null && walkSprites.Length > 0) ? walkSprites : null;
        targetFps = walkFps;
    }

    private void Update()
    {
        if (currentSequence == null || currentSequence.Length == 0) return;

        animTimer += Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(targetFps, 1f);

        if (animTimer >= frameDuration)
        {
            animTimer -= frameDuration;
            currentFrame++;

            if (isDying)
            {
                if (currentFrame >= currentSequence.Length)
                {
                    currentFrame = currentSequence.Length - 1; // Stay on last death frame
                }
            }
            else if (isAttacking)
            {
                if (currentFrame >= currentSequence.Length)
                {
                    isAttacking = false;
                    currentSequence = walkSprites;
                    targetFps = walkFps;
                    currentFrame = 0;
                }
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

    public void SetFacing(float direction)
    {
        if (sr != null && Mathf.Abs(direction) > 0.01f)
        {
            bool movingLeft = direction < 0f;
            sr.flipX = defaultFacesRight ? movingLeft : !movingLeft;
        }
    }

    public void PlayDie()
    {
        if (isDying) return;
        isDying = true;
        if (dieSprites != null && dieSprites.Length > 0)
        {
            currentSequence = dieSprites;
            targetFps = dieFps;
            currentFrame = 0;
            animTimer = 0f;
        }
    }

    public void PlayAttack()
    {
        if (isDying || isAttacking) return;
        isAttacking = true;
        if (attackSprites != null && attackSprites.Length > 0)
        {
            currentSequence = attackSprites;
            targetFps = attackFps;
            currentFrame = 0;
            animTimer = 0f;
        }
    }
}
