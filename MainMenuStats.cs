using UnityEngine;
using TMPro;

/// <summary>
/// Displays persistent stats on the Main Menu screen.
/// Falls back to PlayerPrefs directly if AdvancedGameManager hasn't loaded yet.
/// Attach to the Stats panel inside your Main Menu canvas.
///
/// Inspector assignments required:
///   Scene      : Main Menu scene (or game scene if no separate menu)
///   GameObject : MainMenuStatsPanel (or similar)
///   Component  : MainMenuStats
///   Fields     : assign each TMP text reference below
/// </summary>
public class MainMenuStats : MonoBehaviour
{
    [Header("Stat Text References")]
    public TextMeshProUGUI killsText;
    public TextMeshProUGUI deathsText;
    public TextMeshProUGUI coinsText;
    public TextMeshProUGUI timePlayedText;
    public TextMeshProUGUI appleCountText;

    // PlayerPrefs keys — must match AdvancedGameManager
    private const string KEY_KILLS  = "Stats_Kills";
    private const string KEY_DEATHS = "Stats_Deaths";
    private const string KEY_COINS  = "Stats_Coins";
    private const string KEY_TIME   = "Stats_TimePlayed";
    private const string KEY_APPLES = "Stats_AppleCount";

    private void OnEnable()
    {
        AdvancedGameManager.OnStatsChanged += RefreshUI;
        RefreshUI();
    }

    private void OnDisable()
    {
        AdvancedGameManager.OnStatsChanged -= RefreshUI;
    }

    private void Start()
    {
        RefreshUI();
    }

    private void RefreshUI()
    {
        // Read from manager if present; fall back to PlayerPrefs otherwise
        int kills   = AdvancedGameManager.Instance != null
                        ? AdvancedGameManager.Instance.Kills
                        : PlayerPrefs.GetInt(KEY_KILLS, 0);

        int deaths  = AdvancedGameManager.Instance != null
                        ? AdvancedGameManager.Instance.Deaths
                        : PlayerPrefs.GetInt(KEY_DEATHS, 0);

        int coins   = AdvancedGameManager.Instance != null
                        ? AdvancedGameManager.Instance.Coins
                        : PlayerPrefs.GetInt(KEY_COINS, 0);

        float time  = AdvancedGameManager.Instance != null
                        ? AdvancedGameManager.Instance.TimePlayed
                        : PlayerPrefs.GetFloat(KEY_TIME, 0f);

        int apples  = AdvancedGameManager.Instance != null
                        ? AdvancedGameManager.Instance.AppleCount
                        : PlayerPrefs.GetInt(KEY_APPLES, 0);

        if (killsText      != null) killsText.text      = $"Kills: {kills}";
        if (deathsText     != null) deathsText.text     = $"Deaths: {deaths}";
        if (coinsText      != null) coinsText.text      = $"Coins: {coins}";
        if (appleCountText != null) appleCountText.text = $"Apples: {apples}";

        if (timePlayedText != null)
        {
            int h = Mathf.FloorToInt(time / 3600f);
            int m = Mathf.FloorToInt((time % 3600f) / 60f);
            int s = Mathf.FloorToInt(time % 60f);
            timePlayedText.text = h > 0
                ? $"Time Played: {h}h {m:00}m"
                : $"Time Played: {m:00}:{s:00}";
        }
    }
}
