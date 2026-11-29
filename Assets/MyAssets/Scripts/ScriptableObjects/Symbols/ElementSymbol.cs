using UnityEngine;

[CreateAssetMenu(fileName = "Element_", menuName = "SlotGame/Symbols/Element")]
public class ElementSymbol : ScriptableObject
{
    public string DisplayName;
    public ElementType Type;
    public Sprite Icon;
    public EffectDataSO AppliedEffect;
    [Tooltip("Apply the effect to the attacker instead of the target (Holy -> Healing)")]
    public bool AppliesEffectToAttacker = false;

    [Header("Weapon Boost (Magic strengthens Staff)")]
    public WeaponSymbol BoostedWeapon;
    public float BoostedWeaponDamageMultiplier = 1f;
    [Tooltip("Chance the applied effect lands on a hit (1 = always)")]
    [Range(0f, 1f)] public float AppliedEffectChance = 1f;
}