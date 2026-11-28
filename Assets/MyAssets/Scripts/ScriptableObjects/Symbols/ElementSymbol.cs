using UnityEngine;

[CreateAssetMenu(fileName = "Element_", menuName = "SlotGame/Symbols/Element")]
public class ElementSymbol : ScriptableObject
{
    public string DisplayName;
    public ElementType Type;
    public Sprite Icon;
    public EffectDataSO AppliedEffect;
    [Tooltip("Chance the applied effect lands on a hit (1 = always)")]
    [Range(0f, 1f)] public float AppliedEffectChance = 1f;
}