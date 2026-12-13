using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
#pragma warning disable CS0649
    [Header("Visuals")]
    [Tooltip("SpriteRenderer of the castle to swap on goal reach.")]
    [SerializeField] private SpriteRenderer castleRenderer;
    [Tooltip("Sprite displayed when castle opens.")]
    [SerializeField] private Sprite castleOpenSprite;
    [Tooltip("Optional flagpole or goal prop animator.")]
    [SerializeField] private SpriteRenderer flagRenderer;
    [SerializeField] private Sprite flagUpSprite;

    [Header("Effects (Optional)")]
    [SerializeField] private GameObject victoryParticles;

    [Header("Scene Transition")]
    [Tooltip("Winning scene to load when reaching the castle.")]
    [SerializeField] private string winSceneName = "WinScene";
    [Tooltip("Delay in seconds before automatically loading the winning scene.")]
    [SerializeField] private float transitionDelay = 2.0f;
#pragma warning restore CS0649

    private bool isLevelCompleted = false;

    public bool IsLevelCompleted => isLevelCompleted;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isLevelCompleted) return;

        if (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null)
        {
            CompleteLevel(other.gameObject);
        }
    }

    private void CompleteLevel(GameObject playerObj)
    {
        isLevelCompleted = true;

        // Open the castle gate visually
        if (castleRenderer != null && castleOpenSprite != null)
        {
            castleRenderer.sprite = castleOpenSprite;
        }

        if (flagRenderer != null && flagUpSprite != null)
        {
            flagRenderer.sprite = flagUpSprite;
        }

        if (victoryParticles != null)
        {
            victoryParticles.SetActive(true);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWin();
        }

        Debug.Log("LEVEL COMPLETE! You reached the castle!");

        if (!string.IsNullOrEmpty(winSceneName))
        {
            Invoke(nameof(LoadWinScene), transitionDelay);
        }
    }

    private void LoadWinScene()
    {
        if (!string.IsNullOrEmpty(winSceneName))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(winSceneName);
        }
    }

    private void Update()
    {
        if (isLevelCompleted)
        {
            // Allow immediate advance to winning scene or restart
            if (Keyboard.current != null)
            {
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    CancelInvoke(nameof(LoadWinScene));
                    LoadWinScene();
                }
                else if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    CancelInvoke(nameof(LoadWinScene));
                    UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                }
            }
        }
    }

    private void OnGUI()
    {
        if (!isLevelCompleted) return;

        int screenW = Screen.width;
        int screenH = Screen.height;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.box);
        titleStyle.fontSize = 28;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.yellow;

        GUIStyle subStyle = new GUIStyle(GUI.skin.label);
        subStyle.fontSize = 18;
        subStyle.alignment = TextAnchor.MiddleCenter;
        subStyle.normal.textColor = Color.white;

        float boxW = 460f;
        float boxH = 160f;
        float boxX = (screenW - boxW) / 2f;
        float boxY = screenH * 0.25f;

        GUI.Box(new Rect(boxX, boxY, boxW, boxH), "\n★ STAGE CLEAR! ★\nYOU REACHED THE CASTLE!", titleStyle);
        GUI.Label(new Rect(boxX, boxY + boxH - 45f, boxW, 30f), "Press [R] to Play Again", subStyle);
    }
}
