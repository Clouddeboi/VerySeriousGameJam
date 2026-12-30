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
    ApplyEffectWhenHit,     // When an enemy hits the holder: Chance to apply Effect (Duration turns) to the attacker
    SmiteWhenHit,           // When an enemy hits the holder: Chance to one-hit kill the attacker (Boss and MiniBoss immune)
    ReviveOnDeath,          // On the holder's death: revive at full HP, apply Effect (Duration turns) once per entry; the item is consumed
    RespinOnMiss,           // Cricket: on a miss apply Effect (Duration turns) to the holder and spin again (once per turn)
    RespinOnKill,           // Ouroboros: on a kill spin again at a random enemy (once per turn)
    GreedStacks,            // Totem of Greed: each buff/debuff received adds one stack of Effect (a Greed buff)
    ExtraElementReel,       // Each copy rolls one additional element reel per attack (effects of every rolled element apply)
    ExtraModifierReel,      // Each copy rolls one additional modifier reel per attack
    IgnoreResistances,      // Hits ignore enemy elemental immunities and resistances
    ElementEffectChance,    // Value = added to the chance of an element's on-hit debuff landing on enemies
    ModifierStrength,       // Value = fraction by which every modifier's damage bonus is strengthened
    ReplaceElementEffect,   // Element's on-hit effect becomes Effect (Cube of Permafrost)
    PartyBuffOnCombatStart, // Applies Effect (Duration turns) to every living party member when combat starts
    DamageTakenPercent,     // Value = fraction more (or less, negative) damage the holder takes from every hit
    DamagePerMissingHP,     // Value = attack bonus per 10% of the holder's HP missing
    DamagePerGold,          // Value = attack bonus per Value2 gold currently held
    ElementDamageTaken,     // Element = incoming element; Value = fraction change in damage the holder takes (negative reduces)
    DefenseReduction,       // Value = permanent Defense Down: fraction of the holder's Defense stat removed
    HealReceivedPercent,    // Value = fraction change in all healing the holder receives (negative reduces)
    ThornDamage,            // Value = HP the holder loses at the end of every round (never lethal)
    DamageOnRapidAttacks,   // Value = fraction extra damage on attacks that roll Rapid
    DamageOnCritAttacks,    // Value = fraction extra damage on Critical attacks
    LifestealAttackBonus,   // Value = lifesteal added to attacks that already steal life
    DamageWithWeapons,      // EnemyTypeName = comma separated weapon names (WeaponSymbol.DisplayName); Value = fraction extra damage
    RapidHitCount,          // Value = number of hits a Rapid attack makes (replaces the modifier's own count)
    ApplyEffectOnElementHit,// Element = attack element; Chance to apply Effect on hit. Value2 > 0 = only against Wet targets
    ExtendOnHit,            // On hit, if the target already has Effect, add Duration more turns of it (Frozen Heart)
    SpreadEffectOnHit,      // On hit, if the target has Effect, Chance to also apply it to another random enemy (Thunder Stone)
    HealOnElementHit,       // Element = attack element; Value = fraction of the holder's max HP healed per hit
    VersusWet,              // Attacks against Wet targets deal +Value damage and Chance to apply Effect
    BurnDamageBonus,        // Value = extra damage dealt by Burn and Inferno ticks on enemies
    ElementAlwaysSpreads,   // Element = attack element whose attacks always hit every enemy
    ExtraBuffOnBuff,        // Whenever the holder receives a buff, also apply Effect (Holy Shield)
    ReflectDebuff,          // Chance a debuff aimed at the holder lands on a random enemy instead (Cracked Mirror)
    ReverseDebuff,          // Chance a debuff aimed at the holder becomes one random buff instead; each entry's Effect is one candidate (Ring of Reversal)
    SplitDamageTaken,       // Value = fraction of every enemy hit on the holder dealt back to the attacker instead (Black Flame)
    DamagePerBigKill,       // Hunter's Spear: per Elite/MiniBoss/Boss kill by the holder, +Value damage and -Value2 max HP (permanent)
    StatsPerEliteKill,      // Champions Medal: per Elite kill by the holder, +Value max HP and damage (permanent)
    GoldPerBigKill,         // Beggar's Bell: per Elite/MiniBoss/Boss kill by the holder, +Value gold gain (permanent)
    DefensePerUniqueKill,   // Grimoire: +Value defense per different enemy type the holder has killed this run
    SoulStacks,             // Soul Vial: each kill adds a stack worth +Value damage for the battle; being hit loses Value2 stacks
    DamagePerShopGold,      // Philosopher's Stone: +Value damage per Value2 gold spent in shops this run
    DamageAllOnCombatStart, // World Eater: when combat starts, every enemy takes Value of the holder's max HP as damage
    HealPartyOnKill,        // Blood Moon: when the holder kills, every living ally heals Value of its max HP
    PartyBuffOnBigRoom,     // Trumpet: Effect (Duration turns) on the whole party when a MiniBoss or Boss fight starts
    ExecuteBelowHP,         // Scythe: after a hit, enemies below Value of their max HP die (Bosses are immune)
    PartyReactOnDeath,      // Widow's Veil: when the holder or an ally dies, party gets Effect and heals Value of max HP; item is consumed
    ReviveAllyOnDeath,      // Angel's Tear: when an ally dies, revive it at 1 HP; item is consumed
    SurviveLethal,          // Holy Locket: once per battle survive lethal damage at 1 HP and gain Effect (Duration turns)
    RespinOnElement,        // Celestial Compass: an attack with Element spins again (once per turn, not on bonus spins)
    RespinChance,           // Dice of Madness: Chance that an attack spins again (once per turn, not on bonus spins)
    RespinOnBoss,           // God Slayer: spin again against a Boss, once per battle
    RespinWhenHitWeak,      // Vengeful Soul: after an enemy hits the holder with an element it is Weak to, the holder spins at that enemy
    RerollOnBadModifier,    // Cursed Dice: a Miss or Confusion modifier is re-rolled once
    MissBecomesConfusion,   // Unlucky Charm: Miss modifier rolls become Confusion
    ConfusionHurtsEnemy,    // Unlucky Charm: Confusion self-damage goes to a random living enemy
    RerollOnImmune,         // Eye of Fate: if the target is immune to the rolled element, re-roll to an element it is Weak to plus an extra modifier
    ExtraReelsOnJackpot,    // Golden Slot: a jackpot adds one extra element and one extra modifier reel (per copy)
    DamagePerNoJackpot,     // Gambler's Eye: +Value damage per spin since the holder's last jackpot
    StatsOnJackpot,         // Forbidden Apple: each jackpot adds +Value damage and defense for the battle
    Luck,                   // Rabbit's Foot: Value luck points, party-wide; each point raises the weight of Rare+ item rarities by 1%
    ShopDiscount,           // Gambler's Hand: Value fraction off shop prices (party-wide)
    AmbushReduction,        // Golden Pickaxe: ambush chance is multiplied by (1 - Value) per copy; Value2 gold when the ambush is avoided
    GoldOnRoomClear,        // Golden Goose: Value gold when a room is completed
    DuplicateReward,        // Mimic: Chance to apply a chosen or purchased reward twice (party-wide)
    Dodge,                  // Light Feather: Value chance to dodge enemy attacks (Bosses and Mini-Bosses ignore it)
    AllowOverheal,          // Angel's Halo: healing beyond max HP becomes overheal on top of max HP
    OneShotAffectsBig,      // Crown of Wrath: OHKO works on Elites and Mini-Bosses and deals Value of a Boss's max HP
    HealAttackBonus         // Golden Seed: Value extra healing from Heal attacks (needs the Heal modifier to heal)
}
