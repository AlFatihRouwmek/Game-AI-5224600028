using UnityEngine;

/// <summary>
/// Classic Mario Bros.-style 2D side-scrolling camera controller.
/// - Smooth horizontal and vertical tracking using Vector3.SmoothDamp.
/// - Horizontal lookahead in player movement direction.
/// - Pit clamping (minY) so camera stays at ground level when player falls down pits.
/// - Left level boundary (minX) to prevent scrolling backwards past start.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Target Transform to follow. If null, automatically looks for GameObject tagged 'Player' or PlayerMovement component.")]
    [SerializeField] private Transform target;

    [Header("Offsets")]
    [Tooltip("Offset relative to target position.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.2f, -10f);

    [Header("Smoothing")]
    [Tooltip("Horizontal follow smooth time (seconds).")]
    [SerializeField] private float smoothTimeX = 0.25f;
    [Tooltip("Vertical follow smooth time (seconds).")]
    [SerializeField] private float smoothTimeY = 0.35f;

    [Header("Lookahead (Mario Style)")]
    [Tooltip("Distance ahead in the facing direction the camera aims for.")]
    [SerializeField] private float lookAheadDistance = 2.0f;
    [Tooltip("How fast the lookahead transitions when changing direction.")]
    [SerializeField] private float lookAheadSpeed = 4.0f;

    [Header("Level Boundaries & Pit Clamping")]
    [Tooltip("Enable clamping camera within bounds.")]
    [SerializeField] private bool useBounds = true;
    [Tooltip("Leftmost X boundary (cannot scroll back past start).")]
    [SerializeField] private float minX = 0f;
    [Tooltip("Rightmost X boundary.")]
    [SerializeField] private float maxX = 100f;
    [Tooltip("Lowest Y boundary (camera stops here so player falls off screen into pits).")]
    [SerializeField] private float minY = 0f;
    [Tooltip("Highest Y boundary.")]
    [SerializeField] private float maxY = 15f;

    public static CameraFollow Instance { get; private set; }

    private Vector2 currentVelocity;
    private float currentLookAheadX = 0f;
    private float targetLookAheadX = 0f;
    private float lastTargetX = 0f;

    // Screen Shake state
    private float shakeTimer = 0f;
    private float shakeTotalDuration = 0f;
    private float shakeMagnitude = 0f;

    private void Awake()
    {
        Instance = this;
        FindTargetIfNull();
    }

    private void Start()
    {
        if (target != null)
        {
            lastTargetX = target.position.x;
            Vector3 initPos = CalculateTargetPosition(0f);
            transform.position = initPos;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            FindTargetIfNull();
            if (target == null) return;
        }

        Vector3 targetPos = CalculateTargetPosition(Time.deltaTime);

        // Smooth follow on X and Y independently for fine control
        float newX = Mathf.SmoothDamp(transform.position.x, targetPos.x, ref currentVelocity.x, smoothTimeX);
        float newY = Mathf.SmoothDamp(transform.position.y, targetPos.y, ref currentVelocity.y, smoothTimeY);

        Vector3 finalPos = new Vector3(newX, newY, offset.z);

        // Apply screen shake offset if active
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float progress = Mathf.Clamp01(shakeTimer / Mathf.Max(shakeTotalDuration, 0.001f));
            float currentMag = shakeMagnitude * progress;
            Vector2 randomOffset = Random.insideUnitCircle * currentMag;
            finalPos += new Vector3(randomOffset.x, randomOffset.y, 0f);
        }

        transform.position = finalPos;
    }

    /// <summary>
    /// Triggers a screen shake effect with specified duration and magnitude.
    /// </summary>
    public void TriggerShake(float duration = 0.25f, float magnitude = 0.35f)
    {
        shakeTotalDuration = duration;
        shakeTimer = duration;
        shakeMagnitude = magnitude;
    }

    private Vector3 CalculateTargetPosition(float deltaTime)
    {
        float deltaX = target.position.x - lastTargetX;
        lastTargetX = target.position.x;

        // Detect moving direction for lookahead
        if (deltaX > 0.002f)
        {
            targetLookAheadX = lookAheadDistance;
        }
        else if (deltaX < -0.002f)
        {
            targetLookAheadX = -lookAheadDistance;
        }

        if (deltaTime > 0f)
        {
            currentLookAheadX = Mathf.MoveTowards(currentLookAheadX, targetLookAheadX, lookAheadSpeed * deltaTime);
        }
        else
        {
            currentLookAheadX = targetLookAheadX;
        }

        float desiredX = target.position.x + offset.x + currentLookAheadX;
        float desiredY = target.position.y + offset.y;

        if (useBounds)
        {
            desiredX = Mathf.Clamp(desiredX, minX, maxX);
            desiredY = Mathf.Clamp(desiredY, minY, maxY);
        }

        return new Vector3(desiredX, desiredY, offset.z);
    }

    private void FindTargetIfNull()
    {
        if (target != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            target = playerObj.transform;
            return;
        }

        PlayerMovement movement = Object.FindFirstObjectByType<PlayerMovement>();
        if (movement != null)
        {
            target = movement.transform;
        }
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            lastTargetX = target.position.x;
        }
    }
}
