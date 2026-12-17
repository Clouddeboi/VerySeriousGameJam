using System.Collections.Generic;

public class ResolvedSynergies
{
    public int BonusFlatDamage = 0;
    public float BonusPercentDamage = 0f;
    public int BonusHits = 0;
    public int HealSelfAmount = 0;
    public float HealSelfPercent = 0f;
    public float DamageSelfPercent = 0f;
    public List<ModifierSymbol> GrantedModifiers = new List<ModifierSymbol>();
    public EffectDataSO ElementEffectOverride;
    public int ElementEffectStacks = 1;
    public float ElementChanceBonus = 0f;
    public float LifestealBonus = 0f;
    public bool RemoveTargetBuffs = false;
    public bool AffectsAllEnemies = false;
    public List<SynergyEffect> PostHitEffects = new List<SynergyEffect>();
    public List<WeaponSynergy> MatchedSynergies = new List<WeaponSynergy>();
}