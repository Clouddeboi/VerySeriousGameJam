using System;
using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
#endif

// What the journal can list. Put one asset named "JournalCatalog" in a Resources folder, then use the
// asset's context menu "Fill From Project" and write the element/room descriptions.
[CreateAssetMenu(fileName = "JournalCatalog", menuName = "SlotGame/Journal Catalog")]
public class JournalCatalog : ScriptableObject
{
    [Serializable]
    public class ElementEntry
    {
        public ElementSymbol Symbol;
        [TextArea] public string Description;
    }

    [Serializable]
    public class ModifierEntry
    {
        public ModifierSymbol Symbol;
        [TextArea] public string Description;
    }

    [Serializable]
    public class RoomEntry
    {
        public RoomType Type;
        public Sprite Icon;
        [TextArea] public string Description;
    }

    public WeaponSynergy[] Synergies;
    public ElementEntry[] Elements;
    public ModifierEntry[] Modifiers;
    public UniqueItemSO[] Items;
    [Tooltip("Buffs and debuffs; split into tabs by their category")]
    public EffectDataSO[] Effects;
    [Tooltip("One entry per room type")]
    public RoomEntry[] Rooms;

    private static JournalCatalog cached;

    public static JournalCatalog Instance
    {
        get
        {
            if (cached == null) cached = Resources.Load<JournalCatalog>("JournalCatalog");
            if (cached == null) Debug.LogError("[Journal] Resources/JournalCatalog.asset is missing.");
            return cached;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Fill From Project")]
    private void FillFromProject()
    {
        Synergies = All<WeaponSynergy>();
        Effects = All<EffectDataSO>();
        Items = All<UniqueItemSO>();

        var oldMods = new Dictionary<ModifierSymbol, string>();
        if (Modifiers != null) foreach (var m in Modifiers) if (m.Symbol != null) oldMods[m.Symbol] = m.Description;
        Modifiers = All<ModifierSymbol>().Select(s => new ModifierEntry
        {
            Symbol = s,
            Description = oldMods.TryGetValue(s, out var md) ? md : ""
        }).ToArray();

        var oldElements = new Dictionary<ElementSymbol, string>();
        if (Elements != null) foreach (var e in Elements) if (e.Symbol != null) oldElements[e.Symbol] = e.Description;
        Elements = All<ElementSymbol>().Select(s => new ElementEntry
        {
            Symbol = s,
            Description = oldElements.TryGetValue(s, out var d) ? d : ""
        }).ToArray();

        var oldRooms = new Dictionary<RoomType, RoomEntry>();
        if (Rooms != null) foreach (var r in Rooms) oldRooms[r.Type] = r;
        Rooms = ((RoomType[])Enum.GetValues(typeof(RoomType))).Select(t =>
            oldRooms.TryGetValue(t, out var r) ? r : new RoomEntry { Type = t }).ToArray();

        EditorUtility.SetDirty(this);
    }

    private static T[] All<T>() where T : UnityEngine.Object =>
        AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(a => a != null).OrderBy(a => a.name).ToArray();
#endif
}
