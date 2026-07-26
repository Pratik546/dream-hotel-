using UnityEngine;
using TMPro;

/// <summary>
/// Gameplay HUD that displays live Kills, Deaths, and Coins.
/// Attach to a HUD Canvas GameObject. Assign the three TMP texts in the Inspector.
/// Automatically refreshes whenever AdvancedGameManager fires OnStatsChanged.
///
/// Inspector assignments required:
///   Scene      : game scene
///   GameObject : HUD (Canvas child or Canvas itself)
///   Component  : StatsHUD
///   Fields     : killsText, deathsText, coinsText → assign TMP text objects
/// </summary>
public class StatsHUD : MonoBehaviour
{
    [Header("HUD Text References")]
    public TextMeshProUGUI killsText;
    public TextMeshProUGUI deathsText;
    public TextMeshProUGUI coinsText;

    private void OnEnable()
    {
        AdvancedGameManager.OnStatsChanged += RefreshUI;
        // Refresh immediately in case stats loaded before this subscribes
        RefreshUI();
    }

    private void OnDisable()
    {
        AdvancedGameManager.OnStatsChanged -= RefreshUI;
    }

    private void RefreshUI()
    {
        if (AdvancedGameManager.Instance == null) return;

        if (killsText  != null) killsText.text  = $"Kills: {AdvancedGameManager.Instance.Kills}";
        if (deathsText != null) deathsText.text = $"Deaths: {AdvancedGameManager.Instance.Deaths}";
        if (coinsText  != null) coinsText.text  = $"Coins: {AdvancedGameManager.Instance.Coins}";
    }
}
