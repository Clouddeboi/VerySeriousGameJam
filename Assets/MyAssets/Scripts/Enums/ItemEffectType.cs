// Serialized by index: only ever append new values at the end.
public enum ItemEffectType
{
    GoldGainPercent,        // Value = fraction added to all gold gained
    MaxHPPercent,           // Value = fraction of base max HP
    DamageBonus,            // Value = added to the character's DamageMultiplier (can be negative)
    DefenseBonus,           // Value = added to BaseDefense (can be negative)
    DamageVsEliteAndBoss,   // Value = fraction extra damage to Elite, MiniBoss and Boss enemies
    ApplyEffectOnHit,       // Chance to apply Effect to the target on any hit
    BuffOnCombatStart,      // Applies Effect (Duration turns, 0 = its own) when combat starts
    ReelWeightBonus,        // Value = permanent weight points added to Modifier on the holder's reel
    LifestealOnHit,         // Value = fraction of damage dealt returned as healing
    MaxHPPerKill,           // Value = permanent fraction of base max HP gained per kill
    ReflectDamage,          // Chance to reflect Value (fraction) of damage taken to the attacker
    DamagePerHitStreak,     // Value = damage bonus per connecting hit, reset on a miss
    GoldPerKill,            // Value/Value2/Value3 = gold bonus per regular/elite/boss kill by the holder
    PoisonSpread,           // Attacks applying Effect also get Modifier (spread) and +Value damage
    OHKOAfterMiss,          // Each miss queues one attack that gets Modifier (one shot)
    StealBuffs,             // Chance on attack to steal the target's buffs and deal Value of holder max HP extra
    ElementDamage,          // Element = which element's attacks; Value = fraction added (negative lowers)
    DamageVsEnemyType,      // EnemyTypeName = enemy type (matches EnemyType.TypeName); Value = fraction extra damage
    RoomEnterBuff,          // On entering a room: Effect to one ally + heal Value. Value2 0 = lowest Defense ally, 1 = lowest HP% ally
    MaxHPPerRoom,           // Value = permanent fraction of base max HP gained per room entered
    PartyBuffOnCombatStart  // Applies Effect (Duration turns) to every living party member when combat starts
}
