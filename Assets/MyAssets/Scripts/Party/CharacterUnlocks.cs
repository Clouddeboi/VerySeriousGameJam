using System.Collections.Generic;
using UnityEngine;

// Permanent (cross-run) unlocks, stored in PlayerPrefs by asset name. Never touches the Character assets.
public static class CharacterUnlocks
{
    private const string Key = "CasinoDungeon.UnlockedCharacters";

    public static bool IsUnlocked(Character character)
    {
        if (character == null) return false;

        var roster = CharacterRoster.Instance;
        if (roster != null && roster.DefaultUnlocked == character) return true;

        return Load().Contains(character.name);
    }

    public static void Unlock(Character character)
    {
        if (character == null) return;

        var set = Load();
        if (!set.Add(character.name)) return;

        PlayerPrefs.SetString(Key, string.Join("|", set));
        PlayerPrefs.Save();
        Debug.Log($"[Unlocks] {character.CharacterName} permanently unlocked.");
    }

    private static HashSet<string> Load()
    {
        string raw = PlayerPrefs.GetString(Key, "");
        return new HashSet<string>(raw.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));
    }
}

// Character chosen on the selection screen; consumed when the run starts.
public static class RunSetup
{
    public static Character SelectedCharacter;
}
