using System;
using UnityEngine;

// A powerful, situational item owned by one character. Separate from shop power-ups (RewardData).
[CreateAssetMenu(fileName = "Item_", menuName = "SlotGame/Items/Unique Item")]
public class UniqueItemSO : ScriptableObject
{
    public string ItemName;
    [TextArea] public string Description;
    [TextArea] public string EffectDescription;
    [Tooltip("Shown in its own tooltip section, e.g. 'Activates when hit for more than 20 damage'. Leave empty for unconditional items.")]
    [TextArea] public string ConditionText;
    public Sprite Icon;
    public Rarity Rarity;

    [Tooltip("Most copies one character can hold. 0 = unlimited.")]
    public int MaxStack;

    [Tooltip("If false, the item is always in the run pool and can't be switched off in the Items menu.")]
    public bool Togglable = true;

    public ItemEffect[] Effects;

    [Header("Audio (optional)")]
    [Tooltip("Plays when the item actually triggers (e.g. Cobra on a Poison roll). Leave empty for plain stat items.")]
    public AudioClip TriggerSFX;

    [Tooltip("Show this item's activation in the centre of the screen with a slam and screen shake (on-kill and other big effects)")]
    public bool IsMajor;

    public TooltipData BuildTooltip() => new TooltipData
    {
        Title = ItemName,
        Icon = Icon,
        TitleColor = UITheme.Instance.GetRarityColor(Rarity),
        Description = string.IsNullOrEmpty(Description) ? EffectDescription : Description + "\n\n" + EffectDescription,
        Condition = ConditionText,
        Values = MaxStack > 0 ? $"{Rarity} - max {MaxStack} per character" : Rarity.ToString()
    };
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
    public ElementType Element;
    public string EnemyTypeName;
}
