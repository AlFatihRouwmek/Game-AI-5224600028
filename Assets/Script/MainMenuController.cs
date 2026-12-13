using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [Tooltip("Scene name to load when starting the game.")]
    [SerializeField] private string gameSceneName = "Level1";

    private void Update()
    {
        // Support Space or Enter to quickly start
        if (Keyboard.current != null)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                StartGame();
            }
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                QuitGame();
            }
        }

        if (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame))
        {
            StartGame();
        }
    }

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnGUI()
    {
        float sw = Screen.width;
        float sh = Screen.height;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.box);
        titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.045f), 24, 48);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);

        GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.025f), 16, 26);
        btnStyle.fontStyle = FontStyle.Bold;

        GUIStyle hintStyle = new GUIStyle(GUI.skin.box);
        hintStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.016f), 12, 17);
        hintStyle.alignment = TextAnchor.MiddleCenter;
        hintStyle.normal.textColor = new Color(0.85f, 0.95f, 1f);

        // Title Box
        float boxW = Mathf.Min(600f, sw * 0.85f);
        float boxH = 100f;
        float boxX = (sw - boxW) / 2f;
        float boxY = sh * 0.12f;

        GUI.Box(new Rect(boxX, boxY, boxW, boxH), "★ CASTLE QUEST ★\nPIXEL PLATFORMER", titleStyle);

        // Menu Buttons
        float btnW = Mathf.Min(320f, sw * 0.6f);
        float btnH = 50f;
        float btnX = (sw - btnW) / 2f;
        float startBtnY = boxY + boxH + 40f;

        if (GUI.Button(new Rect(btnX, startBtnY, btnW, btnH), "▶ START GAME", btnStyle))
        {
            StartGame();
        }

        if (GUI.Button(new Rect(btnX, startBtnY + 65f, btnW, btnH), "✕ QUIT", btnStyle))
        {
            QuitGame();
        }

        // Controls Guide Box at bottom
        float infoW = Mathf.Min(640f, sw * 0.9f);
        float infoH = 80f;
        float infoX = (sw - infoW) / 2f;
        float infoY = sh - infoH - 30f;

        string controlsText = "CONTROLS:\n[A] [D] / Arrows : Move   |   [Space] / [W] : Jump   |   [Shift] : Sprint\n[Left Click] / [J] : Sword Attack   |   Stomp enemies from above!";
        GUI.Box(new Rect(infoX, infoY, infoW, infoH), controlsText, hintStyle);
    }
}
