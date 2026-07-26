using System;
using UnityEngine;

namespace DreamHotel.UnlockSystem
{
    public class RewardManager : MonoBehaviour
    {
        public static RewardManager Instance { get; private set; }

        [Header("Reward Settings")]
        [SerializeField] private float moneyMultiplierDuration = 60f;
        [SerializeField] private float speedBoostDuration = 30f;
        [SerializeField] private float cookingBoostDuration = 30f;
        [SerializeField] private float incomeBoostDuration = 60f;

        private bool _doubleMoneyActive;
        private bool _speedBoostActive;
        private bool _cookingBoostActive;
        private bool _incomeBoostActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void ClaimReward(RewardType rewardType)
        {
            switch (rewardType)
            {
                case RewardType.DoubleMoney:
                    ApplyDoubleMoney();
                    break;
                case RewardType.InstantUnlock:
                    TryInstantUnlock();
                    break;
                case RewardType.FreeEmployee:
                    GiveFreeEmployee();
                    break;
                case RewardType.SpeedBoost:
                    ApplySpeedBoost();
                    break;
                case RewardType.CookingSpeedBoost:
                    ApplyCookingBoost();
                    break;
                case RewardType.CustomerIncomeBoost:
                    ApplyIncomeBoost();
                    break;
            }
        }

        public void ShowRewardedAd(Action onRewardGranted)
        {
            if (AdsManager.Instance != null)
            {
                AdsManager.Instance.ShowReward(onRewardGranted);
            }
        }

        private void ApplyDoubleMoney()
        {
            _doubleMoneyActive = true;
            Invoke(nameof(EndDoubleMoney), moneyMultiplierDuration);
        }

        private void EndDoubleMoney()
        {
            _doubleMoneyActive = false;
        }

        private void ApplySpeedBoost()
        {
            _speedBoostActive = true;
            Invoke(nameof(EndSpeedBoost), speedBoostDuration);
        }

        private void EndSpeedBoost()
        {
            _speedBoostActive = false;
        }

        private void ApplyCookingBoost()
        {
            _cookingBoostActive = true;
            Invoke(nameof(EndCookingBoost), cookingBoostDuration);
        }

        private void EndCookingBoost()
        {
            _cookingBoostActive = false;
        }

        private void ApplyIncomeBoost()
        {
            _incomeBoostActive = true;
            Invoke(nameof(EndIncomeBoost), incomeBoostDuration);
        }

        private void EndIncomeBoost()
        {
            _incomeBoostActive = false;
        }

        private void TryInstantUnlock()
        {
            if (UnlockSequenceManager.Instance != null)
            {
                UnlockPad currentPad = FindFirstObjectByType<UnlockPad>();
                if (currentPad != null)
                {
                    currentPad.UnlockInstantly();
                }
            }
        }

        private void GiveFreeEmployee()
        {
            Debug.Log("RewardManager: Free employee reward granted.");
        }

        public enum RewardType
        {
            DoubleMoney,
            InstantUnlock,
            FreeEmployee,
            SpeedBoost,
            CookingSpeedBoost,
            CustomerIncomeBoost
        }
    }
}
