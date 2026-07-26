using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUpgradeUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerUpgradeStats upgradeStats;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform panelRoot;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button rewardButton;
    [SerializeField] private Button[] upgradeButtons;
    [SerializeField] private GameObject overlay;
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip upgradeSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private GameObject floatingTextPrefab;

    [Header("UI Text")]
    [SerializeField] private TextMeshProUGUI currentCashText;
    [SerializeField] private TextMeshProUGUI[] labelTexts;
    [SerializeField] private TextMeshProUGUI[] levelTexts;
    [SerializeField] private TextMeshProUGUI[] costTexts;
    [SerializeField] private Image[] fillImages;

    [Header("Animation")]
    [SerializeField] private float openDuration = 0.2f;
    [SerializeField] private float closeDuration = 0.18f;
    [SerializeField] private Vector3 openScale = Vector3.one;
    [SerializeField] private Vector3 closedScale = new Vector3(0.96f, 0.96f, 0.96f);

    private bool _isOpen;
    private bool _isAnimating;

    private void Awake()
    {
        if (upgradeStats == null)
            upgradeStats = FindFirstObjectByType<PlayerUpgradeStats>();
        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();
        if (canvas == null)
            canvas = GetComponentInChildren<Canvas>();

        if (panelRoot != null)
            panelRoot.localScale = closedScale;
        if (overlay != null)
            overlay.SetActive(false);
        if (panelRoot != null)
            panelRoot.gameObject.SetActive(false);
    }

    private void Start()
    {
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            if (upgradeButtons[i] == null)
                continue;

            int index = i;
            upgradeButtons[i].onClick.RemoveAllListeners();
            upgradeButtons[i].onClick.AddListener(() => UpgradeStat(index));
        }

        RefreshAll();
    }

    public void OpenPanel()
    {
        if (_isOpen || _isAnimating)
            return;

        _isOpen = true;
        _isAnimating = true;
        if (panelRoot != null)
            panelRoot.gameObject.SetActive(true);
        if (overlay != null)
            overlay.SetActive(true);
        if (playerController != null)
            playerController.canMove = false;
        if (uiAudioSource != null && openSound != null)
            uiAudioSource.PlayOneShot(openSound);
        StartCoroutine(AnimatePanel(true));
        RefreshAll();
    }

    public void ClosePanel()
    {
        if (!_isOpen || _isAnimating)
            return;

        _isOpen = false;
        _isAnimating = true;
        if (uiAudioSource != null && closeSound != null)
            uiAudioSource.PlayOneShot(closeSound);
        StartCoroutine(AnimatePanel(false));
    }

    public void OnOverlayTapped()
    {
        ClosePanel();
    }

    public void UpgradeStat(int index)
    {
        if (upgradeStats == null || index < 0 || index >= upgradeButtons.Length)
            return;

        if (upgradeStats.IsMaxLevel(index))
            return;

        int cost = upgradeStats.GetUpgradeCost(index);
        if (EconomyManager.Instance == null || !EconomyManager.Instance.CanSpend(cost))
            return;

        bool upgraded;
        switch (index)
        {
            case 0:
                upgraded = upgradeStats.UpgradeMoveSpeed();
                break;
            case 1:
                upgraded = upgradeStats.UpgradeCarryCapacity();
                break;
            case 2:
                upgraded = upgradeStats.UpgradeProfit();
                break;
            case 3:
                upgraded = upgradeStats.UpgradeServeSpeed();
                break;
            case 4:
                upgraded = upgradeStats.UpgradeCleaningSpeed();
                break;
            case 5:
                upgraded = upgradeStats.UpgradeMoneyMagnet();
                break;
            default:
                upgraded = false;
                break;
        }

        if (!upgraded)
            return;

        EconomyManager.Instance.SpendCash(cost);

        if (DebugConfig.Enabled)
            Debug.Log($"[PlayerUpgradeUI] Upgrade Purchased: stat {index}, cost ${cost}", this);

        if (uiAudioSource != null && upgradeSound != null)
            uiAudioSource.PlayOneShot(upgradeSound);

        SpawnFloatingText("+1");
        RefreshAll();
    }

    public void OnRewardButtonClicked()
    {
        if (rewardButton != null)
            rewardButton.interactable = false;

        if (upgradeStats != null)
        {
            if (DreamHotel.UnlockSystem.AdsManager.Instance != null)
            {
                DreamHotel.UnlockSystem.AdsManager.Instance.ShowReward(() =>
                {
                    upgradeStats.ApplyReward();
                    RefreshAll();
                });
            }
        }
    }

    private IEnumerator AnimatePanel(bool open)
    {
        float elapsed = 0f;
        Vector3 start = open ? closedScale : openScale;
        Vector3 end = open ? openScale : closedScale;
        while (elapsed < (open ? openDuration : closeDuration))
        {
            float t = elapsed / (open ? openDuration : closeDuration);
            panelRoot.localScale = Vector3.Lerp(start, end, t);
            elapsed += Time.deltaTime;
            yield return null;
        }

        panelRoot.localScale = end;
        if (!open)
        {
            if (overlay != null)
                overlay.SetActive(false);
            if (panelRoot != null)
                panelRoot.gameObject.SetActive(false);
            if (playerController != null)
                playerController.canMove = true;
        }

        _isAnimating = false;
    }

    private void RefreshAll()
    {
        if (upgradeStats == null)
            return;

        if (currentCashText != null)
            currentCashText.text = "$" + (EconomyManager.Instance != null ? EconomyManager.Instance.currentCash : 0);

        for (int i = 0; i < fillImages.Length; i++)
        {
            if (fillImages[i] == null)
                continue;
            fillImages[i].fillAmount = Mathf.Clamp01(upgradeStats.GetProgress(i));
        }

        for (int i = 0; i < levelTexts.Length; i++)
        {
            if (levelTexts[i] != null)
                levelTexts[i].text = "Lv. " + upgradeStats.GetLevel(i);
        }

        for (int i = 0; i < costTexts.Length; i++)
        {
            if (costTexts[i] != null)
                costTexts[i].text = "$" + upgradeStats.GetUpgradeCost(i);
        }

        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            if (upgradeButtons[i] != null)
                upgradeButtons[i].interactable = !upgradeStats.IsMaxLevel(i);
        }

        if (rewardButton != null)
            rewardButton.interactable = DreamHotel.UnlockSystem.AdsManager.Instance != null && DreamHotel.UnlockSystem.AdsManager.Instance.IsRewardedReady;
    }

    private void SpawnFloatingText(string text)
    {
        if (floatingTextPrefab == null || panelRoot == null)
            return;

        GameObject obj = Instantiate(floatingTextPrefab, panelRoot.position, Quaternion.identity, panelRoot);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
            tmp.text = text;
        StartCoroutine(FlyFloatingText(obj));
    }

    private IEnumerator FlyFloatingText(GameObject obj)
    {
        if (obj == null)
            yield break;

        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt == null)
            yield break;

        Vector3 start = rt.anchoredPosition;
        Vector3 end = start + new Vector3(0f, 40f, 0f);
        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            rt.anchoredPosition = Vector3.Lerp(start, end, t / 0.7f);
            rt.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.8f, t / 0.7f);
            yield return null;
        }

        Destroy(obj);
    }
}
