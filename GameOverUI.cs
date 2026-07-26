using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Attach to any persistent GameObject in the gameplay scene (e.g. "UIManager").
/// Manages the Game Over panel and the Restart button.
///
/// Inspector assignments required (see Setup section at bottom):
///   - gameOverPanel   : the root GameObject of your Game Over UI panel
///   - restartButton   : the Button component on the Restart button
///   - killsText       : (optional) TMP text showing kills on the Game Over screen
///   - deathsText      : (optional) TMP text showing deaths on the Game Over screen
///   - coinsText       : (optional) TMP text showing coins on the Game Over screen
/// </summary>
public class GameOverUI : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Panel")]
    [Tooltip("Root GameObject of the Game Over UI panel. Starts hidden.")]
    public GameObject gameOverPanel;

    [Header("Buttons")]
    public Button restartButton;

    [Header("Stat Labels on Game Over Screen (optional)")]
    public TextMeshProUGUI killsText;
    public TextMeshProUGUI deathsText;
    public TextMeshProUGUI coinsText;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += ShowGameOver;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= ShowGameOver;
    }

    private void Start()
    {
        // Make sure the panel is hidden when the scene starts / restarts
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (restartButton != null)
            restartButton.onClick.AddListener(OnRestartClicked);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Game Over
    // ─────────────────────────────────────────────────────────────────────────

    private void ShowGameOver()
    {
        Debug.Log("[GameOverUI] Showing Game Over panel.");

        // Show panel
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Pause game time (UI buttons still work; use unscaled time for animations)
        Time.timeScale = 0f;

        // Unlock cursor so the player can click Restart
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        // Populate optional stat labels
        RefreshStatLabels();
    }

    private void RefreshStatLabels()
    {
        if (AdvancedGameManager.Instance == null) return;

        if (killsText  != null) killsText.text  = $"Kills: {AdvancedGameManager.Instance.Kills}";
        if (deathsText != null) deathsText.text = $"Deaths: {AdvancedGameManager.Instance.Deaths}";
        if (coinsText  != null) coinsText.text  = $"Coins: {AdvancedGameManager.Instance.Coins}";
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Restart
    // ─────────────────────────────────────────────────────────────────────────

    private void OnRestartClicked()
    {
        Debug.Log("[GameOverUI] Restart clicked — reloading scene.");

        // AdvancedGameManager.RestartScene() sets Time.timeScale = 1 then reloads.
        // The scene reload destroys this panel; a fresh one starts hidden.
        // Cursor is re-locked by CameraController.Start() in the new scene.
        AdvancedGameManager.Instance?.RestartScene();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // SETUP GUIDE
    // ─────────────────────────────────────────────────────────────────────────
    // Scene        : game scene (your gameplay scene)
    // GameObject   : UIManager (or any non-player, non-persistent GameObject)
    // Component    : GameOverUI
    //
    // gameOverPanel  → drag the root Panel GameObject of your Game Over UI
    // restartButton  → drag the Button inside that panel
    // killsText      → (optional) drag TMP text for kills count
    // deathsText     → (optional) drag TMP text for deaths count
    // coinsText      → (optional) drag TMP text for coins count
    // ─────────────────────────────────────────────────────────────────────────
}
