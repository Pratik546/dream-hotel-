using UnityEngine;

/// <summary>
/// Global debug-log toggle. Individual scripts keep their own [SerializeField] debugLogs
/// flag for per-prefab overrides; this is an additional project-wide switch so all of them
/// (and scripts that don't have their own flag) can be turned on/off from one place.
/// </summary>
public static class DebugConfig
{
    private const string PrefKey = "DreamHotel_DebugMode";

    private static bool? _enabled;

    public static bool Enabled
    {
        get
        {
            if (_enabled == null)
                _enabled = PlayerPrefs.GetInt(PrefKey, 0) == 1;
            return _enabled.Value;
        }
        set
        {
            _enabled = value;
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
