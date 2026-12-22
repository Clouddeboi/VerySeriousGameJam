using System;
using System.Collections.Generic;
using UnityEngine;

// Permanent (cross-run) record of what the player has discovered, saved as JSON in PlayerPrefs ("Journal").
// Ids: synergy/character = asset name, element/room = enum name, effect = EffectId, interaction = "idA|idB".
public static class Journal
{
    [Serializable]
    private class SaveData
    {
        public List<string> Synergies = new List<string>();
        public List<string> Elements = new List<string>();
        public List<string> Effects = new List<string>();
        public List<string> Interactions = new List<string>();
        public List<string> Rooms = new List<string>();
        public List<string> Characters = new List<string>();
        public List<string> Modifiers = new List<string>();
        public List<string> Items = new List<string>();
    }

    private static SaveData data;
    private static HashSet<string> synergies, elements, effects, interactions, rooms, characters, modifiers, items;

    public static event Action OnChanged;

    private const string PrefsKey = "Journal";

    public static bool HasSynergy(WeaponSynergy s) => s != null && Has(() => synergies, s.name);
    public static bool HasElement(ElementType e) => Has(() => elements, e.ToString());
    public static bool HasEffect(EffectDataSO e) => e != null && Has(() => effects, e.EffectId);
    public static bool HasInteraction(EffectDataSO a, EffectDataSO b) => a != null && b != null && Has(() => interactions, Key(a, b));
    public static bool HasRoom(RoomType t) => Has(() => rooms, t.ToString());
    public static bool HasCharacter(Character c) => c != null && Has(() => characters, c.name);

    public static void DiscoverSynergy(WeaponSynergy s) { if (s != null) Add(ref synergies, d => d.Synergies, s.name); }
    public static void DiscoverElement(ElementType e) { if (e != ElementType.None) Add(ref elements, d => d.Elements, e.ToString()); }
    public static void DiscoverEffect(EffectDataSO e) { if (e != null) Add(ref effects, d => d.Effects, e.EffectId); }
    public static void DiscoverInteraction(EffectDataSO a, EffectDataSO b) { if (a != null && b != null) Add(ref interactions, d => d.Interactions, Key(a, b)); }
    public static bool HasElementOnEffect(ElementType e, EffectDataSO fx) => fx != null && Has(() => interactions, ElementKey(e, fx));
    public static void DiscoverElementOnEffect(ElementType e, EffectDataSO fx) { if (fx != null && e != ElementType.None) Add(ref interactions, d => d.Interactions, ElementKey(e, fx)); }
    private static string ElementKey(ElementType e, EffectDataSO fx) => "elem:" + e + "|" + fx.EffectId;

    public static bool HasModifier(ModifierSymbol m) => m != null && Has(() => modifiers, m.name);
    public static bool HasItem(UniqueItemSO i) => i != null && Has(() => items, i.name);
    public static void DiscoverModifier(ModifierSymbol m) { if (m != null) Add(ref modifiers, d => d.Modifiers, m.name); }
    public static void DiscoverItem(UniqueItemSO i) { if (i != null) Add(ref items, d => d.Items, i.name); }

    public static void DiscoverRoom(RoomType t) => Add(ref rooms, d => d.Rooms, t.ToString());
    public static void DiscoverCharacter(Character c) { if (c != null) Add(ref characters, d => d.Characters, c.name); }

    // Order-independent so the pair shows under both effects
    private static string Key(EffectDataSO a, EffectDataSO b)
        => string.CompareOrdinal(a.EffectId, b.EffectId) <= 0 ? a.EffectId + "|" + b.EffectId : b.EffectId + "|" + a.EffectId;

    private static bool Has(Func<HashSet<string>> set, string id)
    {
        if (data == null) Load();
        return set().Contains(id);
    }

    private static void Add(ref HashSet<string> set, Func<SaveData, List<string>> list, string id)
    {
        if (data == null) Load();
        if (!set.Add(id)) return;
        list(data).Add(id);
        Save();
        OnChanged?.Invoke();
    }

    private static void Load()
    {
        data = new SaveData();
        try
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, data);
        }
        catch (Exception e) { Debug.LogWarning($"[Journal] Could not read save: {e.Message}"); }

        synergies = new HashSet<string>(data.Synergies);
        elements = new HashSet<string>(data.Elements);
        effects = new HashSet<string>(data.Effects);
        interactions = new HashSet<string>(data.Interactions);
        rooms = new HashSet<string>(data.Rooms);
        characters = new HashSet<string>(data.Characters);
        modifiers = new HashSet<string>(data.Modifiers);
        items = new HashSet<string>(data.Items);
    }

    private static void Save()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    // Forgets everything the journal has discovered
    public static void Reset()
    {
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
        Load();
        OnChanged?.Invoke();
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Journal/Reset Discoveries")]
    private static void EditorReset() => Reset();
#endif
}
