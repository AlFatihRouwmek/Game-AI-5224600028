using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the Game Over / Death scene displayed when the player dies.
/// Prompts the player with "You're dead, try again?" and allows restarting or returning to main menu.
/// </summary>
public class GameOverController : MonoBehaviour
{
    [Header("Scenes")]
    [Tooltip("Scene to load when trying again.")]
    [SerializeField] private string gameSceneName = "Level1";
    [Tooltip("Scene to load for main menu.")]
    [SerializeField] private string menuSceneName = "MainMenu";

    private void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame ||
                Keyboard.current.spaceKey.wasPressedThisFrame ||
                Keyboard.current.rKey.wasPressedThisFrame)
            {
                TryAgain();
            }
            if (Keyboard.current.escapeKey.wasPressedThisFrame ||
                Keyboard.current.mKey.wasPressedThisFrame)
            {
                GoToMainMenu();
            }
        }

        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame)
            {
                TryAgain();
            }
            if (Gamepad.current.buttonEast.wasPressedThisFrame)
            {
                GoToMainMenu();
            }
        }
    }

    public void TryAgain()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }

    private void OnGUI()
    {
        float sw = Screen.width;
        float sh = Screen.height;

        // Dark red moody banner style
        GUIStyle titleStyle = new GUIStyle(GUI.skin.box);
        titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.045f), 26, 48);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(1f, 0.25f, 0.25f);

        GUIStyle subStyle = new GUIStyle(GUI.skin.box);
        subStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.024f), 16, 26);
        subStyle.fontStyle = FontStyle.Bold;
        subStyle.alignment = TextAnchor.MiddleCenter;
        subStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);

        GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.024f), 16, 24);
        btnStyle.fontStyle = FontStyle.Bold;

        GUIStyle hintStyle = new GUIStyle(GUI.skin.box);
        hintStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.015f), 12, 16);
        hintStyle.alignment = TextAnchor.MiddleCenter;
        hintStyle.normal.textColor = new Color(0.8f, 0.85f, 0.9f);

        // Title Box: "YOU'RE DEAD"
        float boxW = Mathf.Min(600f, sw * 0.85f);
        float boxH = 90f;
        float boxX = (sw - boxW) / 2f;
        float boxY = sh * 0.14f;

        GUI.Box(new Rect(boxX, boxY, boxW, boxH), "☠ YOU ARE DEAD ☠", titleStyle);

        // Subtitle Box: "You're dead, try again?"
        float subW = Mathf.Min(480f, sw * 0.8f);
        float subH = 50f;
        float subX = (sw - subW) / 2f;
        float subY = boxY + boxH + 15f;

        GUI.Box(new Rect(subX, subY, subW, subH), "You're dead, try again?", subStyle);

        // Buttons
        float btnW = Mathf.Min(260f, sw * 0.45f);
        float btnH = 52f;
        float btnGap = 20f;
        float totalBtnW = (btnW * 2f) + btnGap;
        float btnStartX = (sw - totalBtnW) / 2f;
        float btnY = sh - 120f;

        if (GUI.Button(new Rect(btnStartX, btnY, btnW, btnH), "↺ TRY AGAIN", btnStyle))
        {
            TryAgain();
        }

        if (GUI.Button(new Rect(btnStartX + btnW + btnGap, btnY, btnW, btnH), "⌂ MAIN MENU", btnStyle))
        {
            GoToMainMenu();
        }

        // Shortcut hint
        float hintW = Mathf.Min(500f, sw * 0.8f);
        float hintH = 30f;
        float hintX = (sw - hintW) / 2f;
        float hintY = sh - 45f;
        GUI.Box(new Rect(hintX, hintY, hintW, hintH), "Press [Space] / [Enter] to Try Again   •   [Esc] for Menu", hintStyle);
    }
}
