using System;
using UnityEngine;

namespace DreamHotel.UnlockSystem
{
    [Serializable]
    public class UnlockProgress
    {
        public bool[] unlockedPads;
        public int unlockCounter;
        public int currentProgress;
    }

    public static class SaveManager
    {
        private const string Prefix = "Unlock_";
        private const string UnlockCounterKey = "UnlockCounter";
        private const string ProgressKey = "UnlockProgress";

        // Player upgrade keys
        private const string CapacityLevelKey = "PlayerUpgrade_CapacityLevel";
        private const string SpeedLevelKey = "PlayerUpgrade_SpeedLevel";
        private const string ProfitLevelKey = "PlayerUpgrade_ProfitLevel";

        // Employee unlock keys
        private const string EmployeePrefix = "Employee_";

        public static void SavePadUnlocked(int padId, bool unlocked)
        {
            PlayerPrefs.SetInt(Prefix + padId, unlocked ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool IsPadUnlocked(int padId)
        {
            return PlayerPrefs.GetInt(Prefix + padId, 0) == 1;
        }

        public static void SaveUnlockCounter(int value)
        {
            PlayerPrefs.SetInt(UnlockCounterKey, value);
            PlayerPrefs.Save();
        }

        public static int LoadUnlockCounter()
        {
            return PlayerPrefs.GetInt(UnlockCounterKey, 0);
        }

        public static void SaveProgress(int value)
        {
            PlayerPrefs.SetInt(ProgressKey, value);
            PlayerPrefs.Save();
        }

        public static int LoadProgress()
        {
            return PlayerPrefs.GetInt(ProgressKey, 0);
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // ===== PLAYER UPGRADE METHODS =====

        public static void SavePlayerUpgrades(int capacityLevel, int speedLevel, int profitLevel)
        {
            PlayerPrefs.SetInt(CapacityLevelKey, capacityLevel);
            PlayerPrefs.SetInt(SpeedLevelKey, speedLevel);
            PlayerPrefs.SetInt(ProfitLevelKey, profitLevel);
            PlayerPrefs.Save();
        }

        public static void LoadPlayerUpgrades(out int capacityLevel, out int speedLevel, out int profitLevel)
        {
            capacityLevel = PlayerPrefs.GetInt(CapacityLevelKey, 0);
            speedLevel = PlayerPrefs.GetInt(SpeedLevelKey, 0);
            profitLevel = PlayerPrefs.GetInt(ProfitLevelKey, 0);
        }

        // ===== EMPLOYEE UNLOCK METHODS =====

        public static void SaveEmployeeUnlocked(int employeeIndex, bool unlocked)
        {
            PlayerPrefs.SetInt(EmployeePrefix + employeeIndex, unlocked ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool IsEmployeeUnlocked(int employeeIndex)
        {
            return PlayerPrefs.GetInt(EmployeePrefix + employeeIndex, 0) == 1;
        }

        // ===== PLAYER UPGRADE STATS (PlayerUpgradeStats: per-stat levels) =====

        private const string StatLevelPrefix = "PlayerStatLevel_";

        public static void SavePlayerStatLevel(int statIndex, int level)
        {
            PlayerPrefs.SetInt(StatLevelPrefix + statIndex, level);
            PlayerPrefs.Save();
        }

        public static int LoadPlayerStatLevel(int statIndex, int defaultLevel)
        {
            return PlayerPrefs.GetInt(StatLevelPrefix + statIndex, defaultLevel);
        }

        // ===== PLAYER STATISTICS METHODS =====

        private const string KillsKey      = "Stats_Kills";
        private const string DeathsKey     = "Stats_Deaths";
        private const string CoinsKey      = "Stats_Coins";
        private const string TimePlayedKey = "Stats_TimePlayed";
        private const string AppleCountKey = "Stats_AppleCount";

        public static void SaveStats(int kills, int deaths, int coins, float timePlayed, int appleCount)
        {
            PlayerPrefs.SetInt(KillsKey,       kills);
            PlayerPrefs.SetInt(DeathsKey,      deaths);
            PlayerPrefs.SetInt(CoinsKey,       coins);
            PlayerPrefs.SetFloat(TimePlayedKey, timePlayed);
            PlayerPrefs.SetInt(AppleCountKey,  appleCount);
            PlayerPrefs.Save();
        }

        public static void LoadStats(out int kills, out int deaths, out int coins,
                                     out float timePlayed, out int appleCount)
        {
            kills      = PlayerPrefs.GetInt(KillsKey,       0);
            deaths     = PlayerPrefs.GetInt(DeathsKey,      0);
            coins      = PlayerPrefs.GetInt(CoinsKey,       0);
            timePlayed = PlayerPrefs.GetFloat(TimePlayedKey, 0f);
            appleCount = PlayerPrefs.GetInt(AppleCountKey,  0);
        }
    }
}
