using System;
using UnityEngine;

// A powerful, situational item owned by one character. Separate from shop power-ups (RewardData).
[CreateAssetMenu(fileName = "Item_", menuName = "SlotGame/Items/Unique Item")]
public class UniqueItemSO : ScriptableObject
{
    public string ItemName;
    [TextArea] public string Description;
    [TextArea] public string EffectDescription;
    public Sprite Icon;
    public Rarity Rarity;

    [Tooltip("Most copies one character can hold. 0 = unlimited.")]
    public int MaxStack;

    public ItemEffect[] Effects;
}

// One generic effect slot: which fields matter depends on Type (see ItemEffectType)
[Serializable]
public class ItemEffect
{
    public ItemEffectType Type;
    public float Value;
    public float Value2;
    public float Value3;
    [Range(0f, 1f)] public float Chance = 1f;
    public int Duration;
    public EffectDataSO Effect;
    public ModifierSymbol Modifier;
}
