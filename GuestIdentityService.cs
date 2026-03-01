using System;
using UnityEngine;

public static class GuestIdentityService
{
    public static string EnsureGuestId()
    {
        string current = PlayerPrefs.GetString(GameFlowConfig.GuestIdPrefKey, "");
        if (!string.IsNullOrWhiteSpace(current))
            return current;

        string newId = Guid.NewGuid().ToString("N");
        PlayerPrefs.SetString(GameFlowConfig.GuestIdPrefKey, newId);
        PlayerPrefs.Save();
        return newId;
    }

    public static void ResetGuestId()
    {
        PlayerPrefs.DeleteKey(GameFlowConfig.GuestIdPrefKey);
        PlayerPrefs.Save();
    }
}
