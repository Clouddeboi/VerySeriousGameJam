public enum SynergyEffectType
{
    FlatDamageBonus,
    PercentDamageBonus,
    AdditionalHits,
    ApplyEffectToTarget,
    ApplyEffectToSelf,
    RemoveEffectFromTarget,
    RemoveEffectFromSelf,
    HealSelf,
    HealTarget,
    // Appended at the end so existing serialized values keep their meaning
    HealSelfPercent,
    DamageSelfPercent,
    GrantModifier,
    ReplaceElementEffect,
    ExtraElementStacks,
    ElementChanceBonus,
    LifestealBonus,
    RemoveBuffsFromTarget,
    ApplyEffectToRandomEnemy
}