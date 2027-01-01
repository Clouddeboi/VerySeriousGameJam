public struct Attack
{
    public int BaseDamage;
    public int HitCount;
    public ElementSymbol Element;
    public WeaponSymbol Weapon;
    public bool IsCrit;
    public bool IsHealAttack;   // rolled a Heal modifier (Golden Seed)
    public bool IsHeavy;   // Critical, Double Damage or OH-KO: longer hit stop
    public Health Source;
    public Character Owner;   // the party character attacking, used by item effects
    public int SelfDamageAmount;
    public EffectDataSO SelfAppliedEffect;
    public bool Misses;
    public bool OneShot;
    public float LifestealPercent;
    public bool Spreads;
    public float SpreadDamagePercent;
    public EffectDataSO ElementEffectOverride;
    public int ElementEffectStacks;
    public ElementSymbol[] ExtraElements;
    public bool IsRapid;
    public float ElementChanceBonus;

    public override string ToString() =>
        $"Attack(dmg={BaseDamage}, hits={HitCount}, element={Element?.DisplayName ?? "None"}, crit={IsCrit})";
}