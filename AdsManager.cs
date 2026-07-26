using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using UnityEngine;

namespace DreamHotel.UnlockSystem
{
    public class AdsManager : MonoBehaviour
    {
        public static AdsManager Instance { get; private set; }

        [Header("Ad Unit IDs")]
        [SerializeField] private string appOpenAdUnitId = "ca-app-pub-3940256099942544/9257395921";
        [SerializeField] private string interstitialAdUnitId = "ca-app-pub-3940256099942544/1033173712";
        [SerializeField] private string rewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";

        [Header("Behavior")]
        [SerializeField] private int interstitialEveryUnlocks = 3;
        [SerializeField] private bool showAppOpenOnLaunch = true;
        [SerializeField] private bool showAppOpenOnResume = true;

        private AppOpenAd _appOpenAd;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private int _unlockCounter;
        private bool _isAppOpenShowing;
        private bool _hasShownAppOpenForLaunch;
        private DateTime _lastBackgroundTime = DateTime.MinValue;
        private readonly List<Action> _pendingRewardActions = new List<Action>();

        public bool IsInterstitialReady => _interstitialAd != null && _interstitialAd.CanShowAd();
        public bool IsRewardedReady => _rewardedAd != null && _rewardedAd.CanShowAd();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            MobileAds.Initialize(initStatus => { });
            _unlockCounter = SaveManager.LoadUnlockCounter();
            PreloadInterstitial();
            PreloadRewarded();
        }

        private void Start()
        {
            if (showAppOpenOnLaunch && !_hasShownAppOpenForLaunch)
            {
                _hasShownAppOpenForLaunch = true;
                ShowAppOpenAd();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                if ((DateTime.UtcNow - _lastBackgroundTime).TotalSeconds >= 30f && showAppOpenOnResume)
                {
                    ShowAppOpenAd();
                }
            }
            else
            {
                _lastBackgroundTime = DateTime.UtcNow;
            }
        }

        public void NotifyUnlockCompleted()
        {
            _unlockCounter++;
            SaveManager.SaveUnlockCounter(_unlockCounter);

            if (_unlockCounter >= interstitialEveryUnlocks)
            {
                _unlockCounter = 0;
                SaveManager.SaveUnlockCounter(0);
                ShowInterstitialAd();
            }
        }

        public void ShowAppOpenAd()
        {
            if (_isAppOpenShowing || _appOpenAd == null || !_appOpenAd.CanShowAd())
            {
                PreloadAppOpen();
                return;
            }

            _isAppOpenShowing = true;
            _appOpenAd.Show();
            _appOpenAd = null;
        }

        public void ShowInterstitialAd()
        {
            if (!IsInterstitialReady)
            {
                PreloadInterstitial();
                return;
            }

            if (Screen.orientation == ScreenOrientation.LandscapeLeft ||
                Screen.orientation == ScreenOrientation.LandscapeRight)
            {
                _interstitialAd.Show();
                _interstitialAd = null;
            }
        }

        public void ShowReward(Action onRewardGranted)
        {
            if (!IsRewardedReady)
            {
                PreloadRewarded();
                return;
            }

            _pendingRewardActions.Add(onRewardGranted);
            _rewardedAd.Show(reward =>
            {
                foreach (var action in _pendingRewardActions)
                {
                    action?.Invoke();
                }

                _pendingRewardActions.Clear();
            });
            _rewardedAd = null;
        }

        public void PreloadAppOpen()
        {
            if (!string.IsNullOrEmpty(appOpenAdUnitId))
            {
                var request = new AdRequest();
                AppOpenAd.Load(appOpenAdUnitId, request, (AppOpenAd ad, LoadAdError error) =>
                {
                    if (error == null)
                    {
                        _appOpenAd = ad;
                    }
                });
            }
        }

        public void PreloadInterstitial()
        {
            if (!string.IsNullOrEmpty(interstitialAdUnitId))
            {
                var request = new AdRequest();
                InterstitialAd.Load(interstitialAdUnitId, request, (ad, error) =>
                {
                    if (error == null)
                    {
                        _interstitialAd = ad;
                    }
                });
            }
        }

        public void PreloadRewarded()
        {
            if (!string.IsNullOrEmpty(rewardedAdUnitId))
            {
                var request = new AdRequest();
                RewardedAd.Load(rewardedAdUnitId, request, (ad, error) =>
                {
                    if (error == null)
                    {
                        _rewardedAd = ad;
                    }
                });
            }
        }
    }
}
