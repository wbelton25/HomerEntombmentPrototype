using UnityEngine;
using UnityEngine.UI;
#if UNITY_TEXTMESHPRO
using TMPro;
#endif

public class UIManager : MonoBehaviour {
    [Header("HUD Elements")]
#if UNITY_TEXTMESHPRO
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI warningText;
#else
    public Text timerText;
    public Text levelText;
    public Text warningText;
#endif

    [Header("Panels")]
    public GameObject gameOverPanel;
#if UNITY_TEXTMESHPRO
    public TextMeshProUGUI gameOverText;
    public TextMeshProUGUI finalLevelText;
#else
    public Text gameOverText;
    public Text finalLevelText;
#endif
    public Button restartButton;
    public Button quitButton;

    [Header("Level Start")]
    public GameObject levelStartPanel;
#if UNITY_TEXTMESHPRO
    public TextMeshProUGUI levelStartText;
#else
    public Text levelStartText;
#endif

    private GameManager gameManager;

    void Start() {
        gameManager = FindFirstObjectByType<GameManager>();

        // Hide panels initially
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (levelStartPanel != null) levelStartPanel.SetActive(false);
        if (warningText != null) warningText.gameObject.SetActive(false);

        // Setup buttons
        if (restartButton != null) {
            restartButton.onClick.AddListener(() => gameManager?.RestartGame());
        }
        if (quitButton != null) {
            quitButton.onClick.AddListener(() => gameManager?.QuitGame());
        }
    }

    public void UpdateTimer(float timeRemaining) {
        if (timerText != null) {
            int minutes = Mathf.FloorToInt(timeRemaining / 60f);
            int seconds = Mathf.FloorToInt(timeRemaining % 60f);
            timerText.text = $"Head Start: {minutes:00}:{seconds:00}";

            // Change color when time is running out
            if (timeRemaining <= 10f) {
                timerText.color = Color.red;
            } else if (timeRemaining <= 30f) {
                timerText.color = Color.yellow;
            } else {
                timerText.color = Color.white;
            }
        }
    }

    public void ShowLevelStart(int level) {
        if (levelText != null) {
            levelText.text = $"Level {level}";
        }

        if (levelStartPanel != null && levelStartText != null) {
            levelStartText.text = $"LEVEL {level}";
            levelStartPanel.SetActive(true);
            Invoke(nameof(HideLevelStart), 2f);
        }
    }

    void HideLevelStart() {
        if (levelStartPanel != null) {
            levelStartPanel.SetActive(false);
        }
    }

    public void ShowChaseWarning() {
        if (warningText != null) {
            warningText.text = "BART IS COMING!";
            warningText.gameObject.SetActive(true);
            warningText.color = Color.red;
            Invoke(nameof(HideWarning), 3f);
        }

        // Hide timer when chase starts
        if (timerText != null) {
            timerText.gameObject.SetActive(false);
        }
    }

    void HideWarning() {
        if (warningText != null) {
            warningText.gameObject.SetActive(false);
        }
    }

    public void ShowGameOver(bool playerWon, int level) {
        if (gameOverPanel != null) {
            gameOverPanel.SetActive(true);
        }

        if (gameOverText != null) {
            if (playerWon) {
                gameOverText.text = "LEVEL COMPLETE!";
                gameOverText.color = Color.green;
            } else {
                gameOverText.text = "GAME OVER!\nBart Caught You!";
                gameOverText.color = Color.red;
            }
        }

        if (finalLevelText != null) {
            finalLevelText.text = $"Level Reached: {level}";
        }
    }
}
