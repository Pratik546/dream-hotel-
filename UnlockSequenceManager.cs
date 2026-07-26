using System.Collections.Generic;
using UnityEngine;

namespace DreamHotel.UnlockSystem
{
    public class UnlockSequenceManager : MonoBehaviour
    {
        [Header("Unlock Sequence")]
        [SerializeField] private List<UnlockPad> unlockPads = new List<UnlockPad>();
        [SerializeField] private bool showOnlyNextPad = true;
        [SerializeField] private bool debugLogs = true;

        private int _currentIndex = -1;
        private readonly Dictionary<int, bool> _padStateCache = new Dictionary<int, bool>();

        public static UnlockSequenceManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RestoreState();
        }

        private void Start()
        {
            RefreshVisibility();
        }

        public void OnPadUnlocked(UnlockPad pad)
        {
            if (pad == null)
                return;

            int padId = pad.GetPadId();
            
            if (debugLogs)
                Debug.Log($"[UnlockSequenceManager] Unlock Pad {padId} completed", this);
            
            SaveManager.SavePadUnlocked(padId, true);
            SaveManager.SaveProgress(padId);

            if (AdsManager.Instance != null)
            {
                AdsManager.Instance.NotifyUnlockCompleted();
            }

            // Find and activate the next pad
            int nextPadIndex = GetNextLockedPadIndex();
            if (nextPadIndex >= 0 && nextPadIndex < unlockPads.Count)
            {
                UnlockPad nextPad = unlockPads[nextPadIndex];
                if (nextPad != null && debugLogs)
                    Debug.Log($"[UnlockSequenceManager] Unlock Pad {nextPad.GetPadId()} activated", this);
            }

            RefreshVisibility();
        }

        public void RestoreState()
        {
            if (unlockPads == null || unlockPads.Count == 0)
            {
                if (debugLogs)
                    Debug.LogWarning("[UnlockSequenceManager] No unlock pads configured!", this);
                return;
            }

            for (int i = 0; i < unlockPads.Count; i++)
            {
                UnlockPad pad = unlockPads[i];
                if (pad == null)
                    continue;

                int padId = pad.GetPadId();
                bool unlocked = SaveManager.IsPadUnlocked(padId);
                _padStateCache[padId] = unlocked;
                pad.SetUnlockedState(unlocked);
            }

            if (debugLogs)
                Debug.Log("[UnlockSequenceManager] State restored", this);
            
            RefreshVisibility();
        }

        public void RefreshVisibility()
        {
            if (unlockPads == null || unlockPads.Count == 0)
                return;

            int firstLockedIndex = GetNextLockedPadIndex();

            for (int i = 0; i < unlockPads.Count; i++)
            {
                UnlockPad pad = unlockPads[i];
                if (pad == null)
                    continue;

                bool isUnlocked = SaveManager.IsPadUnlocked(pad.GetPadId());
                bool shouldBeVisible = false;

                if (isUnlocked)
                {
                    shouldBeVisible = false;
                }
                else if (i == firstLockedIndex)
                {
                    shouldBeVisible = true;
                }

                pad.SetVisible(shouldBeVisible);
                pad.gameObject.SetActive(shouldBeVisible);

                if (debugLogs)
                    Debug.Log($"[UnlockSequenceManager] Pad {i} (ID: {pad.GetPadId()}) visible={shouldBeVisible} unlocked={isUnlocked}", pad);
            }

            _currentIndex = firstLockedIndex;
        }

        public int GetCurrentUnlockIndex()
        {
            return _currentIndex;
        }

        private int GetNextLockedPadIndex()
        {
            for (int i = 0; i < unlockPads.Count; i++)
            {
                UnlockPad pad = unlockPads[i];
                if (pad == null)
                    continue;

                bool isUnlocked = SaveManager.IsPadUnlocked(pad.GetPadId());
                if (!isUnlocked)
                    return i;
            }

            return -1; // All pads unlocked
        }
    }
}
