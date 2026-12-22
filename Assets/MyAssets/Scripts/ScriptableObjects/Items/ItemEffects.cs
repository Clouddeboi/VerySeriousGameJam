using System.Collections.Generic;
using UnityEngine;

// All unique-item rules live here as plain static helpers. Items are stored per character in
// CharacterRunState, every bonus is computed from the owned items, so removing an item removes its effect.
// Percent bonuses from multiple copies add together.
public static class ItemEffects
{
    private static readonly List<EffectDataSO> chanceEffects = new List<EffectDataSO>();
    private static readonly List<float> chanceValues = new List<float>();

    private static void PlayTrigger(UniqueItemSO item) => AudioManager.Instance?.PlaySFX(item.TriggerSFX);

    // ---------- Ownership ----------

    public static List<UniqueItemSO> ItemsOf(Character c) => RunState.Current.GetCharacter(c).Items;

    public static int Count(Character c, UniqueItemSO item)
    {
        if (c == null || item == null) return 0;
        int n = 0;
        foreach (var i in ItemsOf(c)) if (i == item) n++;
        return n;
    }

    public static bool CanAdd(Character c, UniqueItemSO item) =>
        c != null && item != null && (item.MaxStack <= 0 || Count(c, item) < item.MaxStack);

    // One-time effects (reel weights) are applied here; stat bonuses are read live from the item list
    public static bool Add(Character c, UniqueItemSO item, SlotMachineSystem slots = null)
    {
        if (!CanAdd(c, item)) return false;
        ItemsOf(c).Add(item);
        Journal.DiscoverItem(item);
        ApplyReelWeights(c, item, slots, 1f);
        return true;
    }

    public static bool Remove(Character c, UniqueItemSO item, SlotMachineSystem slots = null)
    {
        if (c == null || item == null || !ItemsOf(c).Remove(item)) return false;
        ApplyReelWeights(c, item, slots, -1f);
        return true;
    }

    private static void ApplyReelWeights(Character c, UniqueItemSO item, SlotMachineSystem slots, float sign)
    {
        if (slots == null || item.Effects == null) return;
        foreach (var fx in item.Effects)
            if (fx.Type == ItemEffectType.ReelWeightBonus && fx.Modifier != null)
                slots.AdjustModifierWeight(fx.Modifier, fx.Value * sign, c);
    }

    // ---------- Stat queries ----------

    public static float Sum(Character c, ItemEffectType type)
    {
        if (c == null) return 0f;
        return SumItems(ItemsOf(c), type);
    }

    private static float SumItems(List<UniqueItemSO> items, ItemEffectType type)
    {
        float total = 0f;
        foreach (var item in items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == type) total += fx.Value;
        }
        return total;
    }

    public static int MaxHP(Character c)
    {
        var state = RunState.Current.GetCharacter(c);
        float pct = 1f + SumItems(state.Items, ItemEffectType.MaxHPPercent) + state.LeechHPFraction + state.RoomHPFraction + state.SacrificeMaxHP;
        return Mathf.Max(1, Mathf.RoundToInt(c.MaxHP * Mathf.Max(0.1f, pct))) + state.MaxHPBonus;
    }

    private static BuffDebuffSystem combatBuffs;

    // Totem of Greed: one stack per buff or debuff currently on the holder (combat only)
    private static int GreedStacks(Character c, out float attackPer, out float defensePer)
    {
        attackPer = Sum(c, ItemEffectType.GreedStacks);
        defensePer = 0f;
        if (attackPer == 0f || combatBuffs == null || PartyManager.Instance == null) return 0;
        foreach (var item in ItemsOf(c))
            if (item != null && item.Effects != null)
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.GreedStacks) defensePer += fx.Value2;
        foreach (var m in PartyManager.Instance.ActiveMembers)
            if (m != null && m.Data == c) return combatBuffs.ActiveEffectCount(m.Health);
        return 0;
    }

    public static float DamageMultiplier(Character c)
    {
        var state = RunState.Current.GetCharacter(c);
        float bonus = SumItems(state.Items, ItemEffectType.DamageBonus) + state.SacrificeDamage
            + state.DaggerStreak * SumItems(state.Items, ItemEffectType.DamagePerHitStreak);
        int greed = GreedStacks(c, out float greedAttack, out _);
        bonus += greed * greedAttack;
        return Mathf.Max(0f, c.DamageMultiplier + bonus);
    }

    public static bool IgnoresResistances(Character c)
        => c != null && Sum(c, ItemEffectType.IgnoreResistances) > 0f;

    public static float ElementEffectChanceBonus(Character c)
        => c == null ? 0f : Sum(c, ItemEffectType.ElementEffectChance);

    public static float Defense(Character c)
    {
        int greed = GreedStacks(c, out _, out float greedDefense);
        return c.BaseDefense + Sum(c, ItemEffectType.DefenseBonus) + (RunState.Current.GetCharacter(c)?.SacrificeDefense ?? 0f) - greed * greedDefense;
    }

    // Cricket: buffs the holder; the caller then spins again
    public static bool TryCricket(PartyMember member, BuffDebuffSystem buffs)
    {
        foreach (var item in ItemsOf(member.Data))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.RespinOnMiss)
                {
                    if (fx.Effect != null) buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                    return true;
                }
        }
        return false;
    }

    public static bool TryOuroboros(PartyMember member)
    {
        foreach (var item in ItemsOf(member.Data))
            if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.RespinOnKill))
            {
                PlayTrigger(item);
                return true;
            }
        return false;
    }

    // Re-applies max HP after items or kills change it, without healing the member
    public static void RefreshMaxHP(PartyMember member)
    {
        if (member == null || member.Data == null) return;
        member.Health.ChangeMaxHP(MaxHP(member.Data));
    }

    // Lucky Coin plus Relic of Gousmont from every holder; applies to the whole party's gold
    public static float GoldBonus()
    {
        float total = 0f;
        foreach (var state in RunState.Current.AllCharacters)
            total += SumItems(state.Items, ItemEffectType.GoldGainPercent) + state.RelicGoldBonus;

        if (PartyManager.Instance != null)
            foreach (var member in PartyManager.Instance.ActiveMembers)
            {
                if (member == null || member.Data == null || member.Data.Passives == null) continue;
                foreach (var passive in member.Data.Passives)
                {
                    if (passive == null) continue;
                    foreach (var fx in passive.Effects)
                        if (fx != null && fx.Type == PassiveEffectType.GoldGainPercent)
                            total += fx.GoldGainPercent;
                }
            }
        return total;
    }

    // ---------- Combat hooks ----------

    // Called once when combat starts: clears per-battle state and applies start-of-battle buffs
    public static void OnCombatStart(PartyMember member, BuffDebuffSystem buffs)
    {
        var state = RunState.Current.GetCharacter(member.Data);
        combatBuffs = buffs;
        state.DaggerStreak = 0;
        state.PendingOHKO = 0;

        if (member.Health.IsDead) return;
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.BuffOnCombatStart && fx.Effect != null)
                {
                    buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
                else if (fx.Type == ItemEffectType.PartyBuffOnCombatStart && fx.Effect != null)
                {
                    foreach (var ally in PartyManager.Instance.ActiveMembers)
                        if (ally != null && !ally.Health.IsDead)
                            buffs.ApplyEffect(ally.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
        }
    }

    // Called when a room is entered: Atlas growth plus the Guardian's and Paladin's amulets
    public static void OnRoomEnter(BuffDebuffSystem buffs)
    {
        var members = PartyManager.Instance.ActiveMembers;
        foreach (var member in members)
        {
            if (member == null || member.Health.IsDead) continue;
            var state = RunState.Current.GetCharacter(member.Data);
            bool grew = false;
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                {
                    if (fx.Type == ItemEffectType.MaxHPPerRoom)
                    {
                        state.RoomHPFraction += fx.Value;
                        grew = true;
                    }
                    else if (fx.Type == ItemEffectType.RoomEnterBuff)
                    {
                        var ally = fx.Value2 > 0.5f ? LowestHPPercent(members) : LowestDefense(members);
                        if (ally == null) continue;
                        if (fx.Effect != null) buffs.ApplyEffect(ally.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                        if (fx.Value > 0f) ally.Health.Heal(Mathf.RoundToInt(fx.Value));
                        PlayTrigger(item);
                    }
                }
            }
            if (grew) RefreshMaxHP(member);
        }
    }

    private static PartyMember LowestDefense(IEnumerable<PartyMember> members)
    {
        PartyMember best = null;
        float min = float.MaxValue;
        foreach (var m in members)
        {
            if (m == null || m.Health.IsDead) continue;
            float d = Defense(m.Data);
            if (d < min) { min = d; best = m; }
        }
        return best;
    }

    private static PartyMember LowestHPPercent(IEnumerable<PartyMember> members)
    {
        PartyMember best = null;
        float min = float.MaxValue;
        foreach (var m in members)
        {
            if (m == null || m.Health.IsDead) continue;
            float p = (float)m.Health.CurrentHP / Mathf.Max(1, m.Health.MaxHP);
            if (p < min) { min = p; best = m; }
        }
        return best;
    }

    // Adjusts a freshly built attack: damage bonuses, lifesteal, poison spread and the Totem's one shot
    public static void ModifyAttack(ref Attack attack, EnemyAI target)
    {
        var owner = attack.Owner;
        if (owner == null) return;

        var state = RunState.Current.GetCharacter(owner);
        float damage = 1f;
        if (target != null && target.Tier != EnemyTier.Normal)
            damage += SumItems(state.Items, ItemEffectType.DamageVsEliteAndBoss);

        if (target != null && target.Data != null && target.Data.Types != null)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                {
                    if (fx.Type != ItemEffectType.DamageVsEnemyType || string.IsNullOrEmpty(fx.EnemyTypeName)) continue;
                    foreach (var t in target.Data.Types)
                        if (t != null && string.Equals(t.TypeName, fx.EnemyTypeName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            damage += fx.Value;
                            break;
                        }
                }
            }

        if (attack.Element != null)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.ElementDamage && fx.Element == attack.Element.Type) damage += fx.Value;
            }

        var appliedEffect = AppliedEffect(attack);
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.PoisonSpread || fx.Effect == null || appliedEffect == null) continue;
                if (appliedEffect.EffectId != fx.Effect.EffectId) continue;

                attack.Spreads = true;
                float spread = fx.Modifier != null ? fx.Modifier.SpreadDamagePercent : 0.5f;
                attack.SpreadDamagePercent = Mathf.Max(attack.SpreadDamagePercent, spread);
                damage += fx.Value;
                PlayTrigger(item);
            }
        }

        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null || attack.Element == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.ReplaceElementEffect && fx.Effect != null
                    && fx.Element == attack.Element.Type && attack.ElementEffectOverride == null)
                {
                    attack.ElementEffectOverride = fx.Effect;
                    PlayTrigger(item);
                }
        }

        attack.LifestealPercent += SumItems(state.Items, ItemEffectType.LifestealOnHit);
        if (damage != 1f) attack.BaseDamage = Mathf.RoundToInt(attack.BaseDamage * damage);

        if (!attack.Misses && state.PendingOHKO > 0)
        {
            attack.OneShot = true;
            state.PendingOHKO--;
            foreach (var item in state.Items)
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.OHKOAfterMiss))
                    PlayTrigger(item);
        }
    }

    private static EffectDataSO AppliedEffect(Attack attack)
    {
        var element = attack.Element;
        if (element == null || element.AppliesEffectToAttacker) return null;
        return attack.ElementEffectOverride != null && element.AppliedEffect != null
            ? attack.ElementEffectOverride
            : element.AppliedEffect;
    }

    // Once per hit that connects: Cold Rocks, Moldy Bread and similar. Chances of the same effect add together.
    public static void RollOnHitEffects(Attack attack, Health target, BuffDebuffSystem buffs)
    {
        if (attack.Owner == null || attack.Misses || target == null || target.IsDead) return;

        chanceEffects.Clear();
        chanceValues.Clear();
        foreach (var item in ItemsOf(attack.Owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.ApplyEffectOnHit || fx.Effect == null) continue;
                int index = chanceEffects.IndexOf(fx.Effect);
                if (index < 0) { chanceEffects.Add(fx.Effect); chanceValues.Add(fx.Chance); }
                else chanceValues[index] += fx.Chance;
            }
        }

        for (int i = 0; i < chanceEffects.Count; i++)
        {
            if (Random.value >= chanceValues[i]) continue;
            buffs.ApplyEffect(target, chanceEffects[i]);
            foreach (var item in ItemsOf(attack.Owner))
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects,
                    e => e.Type == ItemEffectType.ApplyEffectOnHit && e.Effect == chanceEffects[i]))
                    PlayTrigger(item);
        }
    }

    // Once per attack that connects: Fat Hungry Toad steals the target's buffs and bites for extra damage
    public static void RollStealBuffs(Attack attack, Health target, BuffDebuffSystem buffs)
    {
        if (attack.Owner == null || attack.Source == null || attack.Misses || target == null || target.IsDead) return;

        foreach (var item in ItemsOf(attack.Owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.StealBuffs || Random.value >= fx.Chance) continue;
                buffs.StealBuffs(target, attack.Source);
                PlayTrigger(item);
                int extra = Mathf.Max(1, Mathf.RoundToInt(attack.Source.MaxHP * fx.Value));
                target.ApplyDamage(extra);
                if (target.IsDead) return;
            }
        }
    }

    // Crucifix and Lightning in a Bottle: called when an enemy's hit lands on the holder
    public static void OnHitTaken(Character owner, Health attacker, BuffDebuffSystem buffs)
    {
        if (owner == null || attacker == null || attacker.IsDead) return;
        var state = RunState.Current.GetCharacter(owner);
        var enemy = attacker.GetComponent<EnemyAI>();
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (attacker.IsDead) return;
                if (fx.Type == ItemEffectType.ApplyEffectWhenHit && fx.Effect != null && Random.value < fx.Chance)
                {
                    buffs.ApplyEffect(attacker, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
                else if (fx.Type == ItemEffectType.SmiteWhenHit && Random.value < fx.Chance)
                {
                    if (enemy != null && (enemy.Tier == EnemyTier.Boss || enemy.Tier == EnemyTier.MiniBoss)) continue;
                    attacker.ApplyDamage(attacker.CurrentHP);
                    PlayTrigger(item);
                }
            }
        }
    }

    // Phoenix Egg: revives the holder at full HP with the item's buffs and consumes one egg
    public static bool TryRevive(PartyMember member, BuffDebuffSystem buffs)
    {
        if (member == null || member.Data == null) return false;
        var state = RunState.Current.GetCharacter(member.Data);
        UniqueItemSO egg = null;
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.ReviveOnDeath) { egg = item; break; }
            if (egg != null) break;
        }
        if (egg == null) return false;

        state.Items.Remove(egg);
        member.Health.Revive(0);
        member.OnRevived();
        foreach (var fx in egg.Effects)
            if (fx.Type == ItemEffectType.ReviveOnDeath && fx.Effect != null)
                buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
        PlayTrigger(egg);
        return true;
    }

    // Once per enemy hit on this character: returns the fraction of the damage to reflect (Rose)
    public static float RollReflect(Character owner)
    {
        if (owner == null) return 0f;
        float reflected = 0f;
        foreach (var item in ItemsOf(owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.ReflectDamage && Random.value < fx.Chance)
                {
                    reflected += fx.Value;
                    PlayTrigger(item);
                }
        }
        return Mathf.Clamp01(reflected);
    }

    // After a player attack resolves: dagger streak, totem charge, and kill rewards (Leeches, Relic)
    public static void OnAttackResolved(PartyMember attacker, bool wasMiss, EnemyAI killed)
    {
        if (attacker == null || attacker.Data == null) return;
        var state = RunState.Current.GetCharacter(attacker.Data);

        if (wasMiss)
        {
            state.DaggerStreak = 0;
            if (SumItemsCount(state.Items, ItemEffectType.OHKOAfterMiss) > 0) state.PendingOHKO++;
        }
        else
        {
            state.DaggerStreak++;
        }

        if (killed == null) return;

        float leech = SumItems(state.Items, ItemEffectType.MaxHPPerKill);
        if (leech > 0f)
        {
            state.LeechHPFraction += leech;
            RefreshMaxHP(attacker);
            foreach (var item in state.Items)
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.MaxHPPerKill))
                    PlayTrigger(item);
        }

        // Each 300% of gold earned from the relic cuts its per-kill gain by a third, but never to 0
        float scale = Mathf.Pow(2f / 3f, Mathf.Floor(state.RelicGoldBonus / 3f));
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.GoldPerKill) continue;
                float perKill = killed.Tier == EnemyTier.Boss ? fx.Value3
                    : killed.Tier == EnemyTier.Normal ? fx.Value : fx.Value2;
                state.RelicGoldBonus += perKill * scale;
                PlayTrigger(item);
            }
        }
    }

    private static int SumItemsCount(List<UniqueItemSO> items, ItemEffectType type)
    {
        int n = 0;
        foreach (var item in items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects) if (fx.Type == type) n++;
        }
        return n;
    }
}
