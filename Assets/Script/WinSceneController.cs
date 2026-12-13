using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class WinSceneController : MonoBehaviour
{
    [Header("Scenes")]
    [Tooltip("Scene name to load when playing again.")]
    [SerializeField] private string gameSceneName = "Level1";
    [Tooltip("Scene name to load for main menu.")]
    [SerializeField] private string menuSceneName = "MainMenu";

    private void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.rKey.wasPressedThisFrame)
            {
                PlayAgain();
            }
            if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.mKey.wasPressedThisFrame)
            {
                GoToMainMenu();
            }
        }

        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                PlayAgain();
            }
            if (Gamepad.current.buttonEast.wasPressedThisFrame)
            {
                GoToMainMenu();
            }
        }
    }

    public void PlayAgain()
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

        GUIStyle titleStyle = new GUIStyle(GUI.skin.box);
        titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.045f), 26, 48);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(1f, 0.9f, 0.2f);

        GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.024f), 16, 24);
        btnStyle.fontStyle = FontStyle.Bold;

        GUIStyle subStyle = new GUIStyle(GUI.skin.box);
        subStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sw * 0.02f), 14, 20);
        subStyle.alignment = TextAnchor.MiddleCenter;
        subStyle.normal.textColor = Color.white;

        // Victory Box
        float boxW = Mathf.Min(600f, sw * 0.85f);
        float boxH = 110f;
        float boxX = (sw - boxW) / 2f;
        float boxY = sh * 0.12f;

        GUI.Box(new Rect(boxX, boxY, boxW, boxH), "★ VICTORY! ★\nYOU REACHED THE CASTLE!", titleStyle);

        // Subtitle congratulations
        float subW = Mathf.Min(480f, sw * 0.8f);
        float subH = 45f;
        float subX = (sw - subW) / 2f;
        float subY = boxY + boxH + 15f;
        GUI.Box(new Rect(subX, subY, subW, subH), "Congratulations! The realm has been saved!", subStyle);

        // Buttons
        float btnW = Mathf.Min(260f, sw * 0.5f);
        float btnH = 50f;
        float btnGap = 20f;
        float totalBtnW = (btnW * 2f) + btnGap;
        float btnStartX = (sw - totalBtnW) / 2f;
        float btnY = sh - 110f;

        if (GUI.Button(new Rect(btnStartX, btnY, btnW, btnH), "↺ PLAY AGAIN", btnStyle))
        {
            PlayAgain();
        }

        if (GUI.Button(new Rect(btnStartX + btnW + btnGap, btnY, btnW, btnH), "⌂ MAIN MENU", btnStyle))
        {
            GoToMainMenu();
        }
    }
}
