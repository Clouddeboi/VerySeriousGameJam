using System.Collections.Generic;
using UnityEngine;

// Permanent (cross-run) on/off switches for items that may appear in a run. Stores only the disabled
// asset names in PlayerPrefs; everything is on by default and non-togglable items are always on.
public static class ItemToggles
{
    private const string Key = "CasinoDungeon.DisabledItems";
    private static HashSet<string> disabled;

    public static bool IsEnabled(UniqueItemSO item)
    {
        if (item == null) return false;
        if (!item.Togglable) return true;
        return !Disabled().Contains(item.name);
    }

    public static void Set(UniqueItemSO item, bool enabled)
    {
        if (item == null || !item.Togglable) return;
        ApplyChange(item, enabled);
        Save();
    }

    public static void SetAll(IEnumerable<UniqueItemSO> items, bool enabled)
    {
        foreach (var item in items)
            if (item != null && item.Togglable) ApplyChange(item, enabled);
        Save();
    }

    private static void ApplyChange(UniqueItemSO item, bool enabled)
    {
        if (enabled) Disabled().Remove(item.name);
        else Disabled().Add(item.name);
    }

    private static HashSet<string> Disabled()
    {
        if (disabled == null)
        {
            string raw = PlayerPrefs.GetString(Key, "");
            disabled = new HashSet<string>(raw.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));
        }
        return disabled;
    }

    private static void Save()
    {
        PlayerPrefs.SetString(Key, string.Join("|", Disabled()));
        PlayerPrefs.Save();
    }

    // Domain reload may be disabled in the editor, so don't keep a stale cache between play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => disabled = null;
}
