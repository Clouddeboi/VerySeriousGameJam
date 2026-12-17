using System.Collections.Generic;
using UnityEngine;

public class PartyPassiveHandler : MonoBehaviour
{
    public PartyManager Party;
    public BuffDebuffSystem BuffDebuff;
    public FloatingTextSpawner TextSpawner;

    public void HandleCombatStart(List<EnemyAI> enemies)
    {
        foreach (var member in Party.ActiveMembers)
            if (member != null) { member.BattlePassives.Clear(); member.EndBeastForm(null); }

        foreach (var member in Party.ActiveMembers)
        {
            if (member == null) continue;
            ItemEffects.OnCombatStart(member, BuffDebuff);
        }

        foreach (var member in Party.ActiveMembers)
        {
            if (member == null || member.Health.IsDead) continue;
            var passives = new List<PassiveSO>(member.PassivesFor(PassiveTriggerType.OnCombatStart));
            foreach (var passive in passives)
                ApplyPassiveEffects(passive, member, null, enemies);
        }
    }

    // Fires the owner's passives for a trigger. Element-restricted passives only fire for that element.
    public void Fire(PassiveTriggerType trigger, PartyMember owner,
        ElementType element = ElementType.None)
    {
        if (owner == null || owner.Health.IsDead) return;

        var passives = new List<PassiveSO>(owner.PassivesFor(trigger));
        foreach (var passive in passives)
            if (passive.MatchesElement(element))
                ApplyPassiveEffects(passive, owner, null, null);
    }

    // Glorp-style passives: after a landed attack, apply the rolled element's buff/debuff pair
    public void HandleAttackResolved(PartyMember attacker, EnemyAI target, ElementType element,
        bool confusion, List<EnemyAI> allEnemies)
    {
        if (attacker == null || attacker.Health.IsDead || element == ElementType.None) return;

        var passives = new List<PassiveSO>(attacker.PassivesFor(PassiveTriggerType.OnAttackResolved));
        foreach (var passive in passives)
        {
            if (!passive.MatchesElement(element)) continue;
            foreach (var effect in passive.Effects)
                if (effect != null && effect.Type == PassiveEffectType.ElementBuffDebuff)
                    ApplyElementPair(effect, attacker, target, element, confusion, allEnemies);
        }
    }

    private void ApplyElementPair(PassiveEffect effect, PartyMember self, EnemyAI target,
        ElementType element, bool confusion, List<EnemyAI> allEnemies)
    {
        if (effect.ElementTable == null) return;

        foreach (var entry in effect.ElementTable)
        {
            if (entry == null || entry.Element != element) continue;

            // Confusion: the debuff lands on an ally and the buff on an enemy
            var buffHealth = confusion ? PickRandomLivingEnemy(target, allEnemies)?.Health : PickRandomLivingAlly()?.Health;
            var debuffHealth = confusion ? PickRandomLivingAlly()?.Health : target?.Health;

            if (entry.Buff != null && buffHealth != null && !buffHealth.IsDead)
                BuffDebuff.ApplyEffect(buffHealth, entry.Buff, entry.BuffDuration > 0 ? entry.BuffDuration : -1);
            if (entry.Debuff != null && debuffHealth != null && !debuffHealth.IsDead)
                BuffDebuff.ApplyEffect(debuffHealth, entry.Debuff, entry.DebuffDuration > 0 ? entry.DebuffDuration : -1);

            TextSpawner?.SpawnEffectAppliedText($"Passive: {effect.Description}", true,
                self.transform.position + Vector3.up * 2f);
            return;
        }
    }

    // Falls back to the attack's own target when no other living enemy exists
    private static EnemyAI PickRandomLivingEnemy(EnemyAI fallback, List<EnemyAI> allEnemies)
    {
        var living = new List<EnemyAI>();
        if (allEnemies != null)
            foreach (var e in allEnemies)
                if (e != null && !e.Health.IsDead) living.Add(e);
        return living.Count == 0 ? fallback : living[Random.Range(0, living.Count)];
    }

    // Called after an enemy hit lands on a party member
    public void HandleDamageTaken(PartyMember defender, ElementType element)
    {
        if (defender == null) return;
        Fire(PassiveTriggerType.OnDamageTaken, defender, element);

        if (element != ElementType.None
            && defender.Data.GetElementalResponse(element) == ElementalResponse.Weak)
            Fire(PassiveTriggerType.OnWeakElementHit, defender, element);
    }

    public PassiveBonuses EvaluateOffensivePassives(PartyMember attacker,
        EnemyAI target, ElementType element, bool isCrit)
    {
        var bonuses = new PassiveBonuses();
        if (attacker?.Data?.Passives == null) return bonuses;

        foreach (var passive in attacker.Data.Passives)
        {
            if (passive == null) continue;

            bool triggered = false;

            if (passive.Trigger == PassiveTriggerType.OnAttackingEnemyType
                && target != null)
            {
                foreach (var type in target.Data.Types)
                    if (passive.MatchesEnemyType(type)) { triggered = true; break; }
            }
            else if (passive.Trigger == PassiveTriggerType.OnElementUsed
                && passive.MatchesElement(element))
            {
                triggered = true;
            }
            else if (passive.Trigger == PassiveTriggerType.OnCriticalHit && isCrit)
            {
                triggered = true;
            }

            if (triggered)
                CollectPassiveBonuses(passive, bonuses);
        }

        return bonuses;
    }

    public void HandlePlayerAttacked(PartyMember defender,
        EnemyAI attacker, List<EnemyAI> allEnemies)
    {
        if (defender?.Data?.Passives == null) return;

        foreach (var passive in defender.Data.Passives)
        {
            if (passive == null
                || passive.Trigger != PassiveTriggerType.OnAttackedByEnemyType)
                continue;

            bool matched = false;
            foreach (var type in attacker.Data.Types)
                if (passive.MatchesEnemyType(type)) { matched = true; break; }

            if (matched)
                ApplyPassiveEffects(passive, defender, null, allEnemies);
        }
    }

    public bool IsImmuneToEnemyType(PartyMember member, EnemyType enemyType)
    {
        foreach (var passive in member.Data.Passives)
        {
            if (passive == null || !passive.IsImmunity) continue;
            if (passive.ImmuneToEnemyType == enemyType) return true;
        }
        return false;
    }

    public bool IsImmuneToElement(PartyMember member, ElementType element)
    {
        foreach (var passive in member.Data.Passives)
        {
            if (passive == null || !passive.IsImmunity) continue;
            if (passive.ImmuneToElement == element) return true;
        }
        return false;
    }

    public bool IsImmuneToEffect(PartyMember member, EffectDataSO effect)
    {
        foreach (var passive in member.Data.Passives)
        {
            if (passive == null || !passive.IsImmunity) continue;
            if (passive.ImmuneToEffect == effect) return true;
        }
        return false;
    }

    private static float HpFraction(PartyMember m) => (float)m.Health.CurrentHP / m.Health.MaxHP;

    private PartyMember PickRandomLivingAlly()
    {
        var living = new List<PartyMember>();
        foreach (var m in Party.ActiveMembers)
            if (m != null && !m.Health.IsDead) living.Add(m);
        return living.Count == 0 ? null : living[Random.Range(0, living.Count)];
    }

    private void GrantRandomPassive(PassiveEffect effect, PartyMember self, List<EnemyAI> allEnemies)
    {
        if (effect.RandomPool == null || effect.RandomPool.Length == 0) return;

        var granted = effect.RandomPool[Random.Range(0, effect.RandomPool.Length)];
        if (granted == null) return;

        self.BattlePassives.Add(granted);
        Debug.Log($"[Passive] {self.Data.CharacterName} rolled {granted.PassiveName}");

        if (granted.Trigger == PassiveTriggerType.OnCombatStart)
            ApplyPassiveEffects(granted, self, null, allEnemies);
    }

    private void ApplyPassiveEffects(PassiveSO passive, PartyMember self,
        EnemyAI primaryTarget, List<EnemyAI> allEnemies)
    {
        foreach (var effect in passive.Effects)
        {
            if (effect == null) continue;
            ApplySinglePassiveEffect(effect, self, primaryTarget, allEnemies);
        }
    }

    private void ApplySinglePassiveEffect(PassiveEffect effect, PartyMember self,
        EnemyAI primaryTarget, List<EnemyAI> allEnemies)
    {
        int duration = effect.DurationOverride > 0 ? effect.DurationOverride : -1;

        switch (effect.Type)
        {
            case PassiveEffectType.ApplyBuffToSelf:
                if (effect.EffectData != null)
                    BuffDebuff.ApplyEffect(self.Health, effect.EffectData, duration);
                break;

            case PassiveEffectType.ApplyDebuffToAllEnemies:
                if (effect.EffectData != null && allEnemies != null)
                    foreach (var e in allEnemies)
                        if (e != null && !e.Health.IsDead)
                            BuffDebuff.ApplyEffect(e.Health, effect.EffectData, duration);
                break;

            case PassiveEffectType.ApplyDebuffToTarget:
                if (effect.EffectData != null && primaryTarget != null
                    && !primaryTarget.Health.IsDead)
                    BuffDebuff.ApplyEffect(primaryTarget.Health, effect.EffectData, duration);
                break;

            case PassiveEffectType.HealSelf:
                self.Health.Heal(effect.HealAmount
                    + Mathf.RoundToInt(self.Health.MaxHP * effect.HealPercentMaxHP));
                break;

            case PassiveEffectType.ApplyBuffToAllAllies:
                if (effect.EffectData != null)
                    foreach (var ally in Party.ActiveMembers)
                        if (ally != null && !ally.Health.IsDead)
                            BuffDebuff.ApplyEffect(ally.Health, effect.EffectData, duration);
                break;

            case PassiveEffectType.ApplyBuffToRandomAlly:
                var randomAlly = PickRandomLivingAlly();
                if (effect.EffectData != null && randomAlly != null)
                    BuffDebuff.ApplyEffect(randomAlly.Health, effect.EffectData, duration);
                break;

            case PassiveEffectType.HealLowestAllyPercent:
                PartyMember lowest = null;
                foreach (var ally in Party.ActiveMembers)
                {
                    if (ally == null || ally.Health.IsDead) continue;
                    if (lowest == null || HpFraction(ally) < HpFraction(lowest)) lowest = ally;
                }
                if (lowest != null)
                    lowest.Health.Heal(Mathf.RoundToInt(lowest.Health.MaxHP * effect.HealPercentMaxHP));
                break;

            case PassiveEffectType.BeastForm:
                self.TickBeastForm(effect);
                return;

            case PassiveEffectType.GrantRandomPassive:
                GrantRandomPassive(effect, self, allEnemies);
                break;
        }

        TextSpawner?.SpawnEffectAppliedText(
            $"Passive: {effect.Description}",
            true,
            self.transform.position + Vector3.up * 2f);
    }

    private void CollectPassiveBonuses(PassiveSO passive, PassiveBonuses bonuses)
    {
        foreach (var effect in passive.Effects)
        {
            if (effect == null) continue;
            switch (effect.Type)
            {
                case PassiveEffectType.FlatDamageBonus:
                    bonuses.FlatDamageBonus += effect.FlatDamageBonus;
                    break;
                case PassiveEffectType.PercentDamageBonus:
                    bonuses.PercentDamageBonus += effect.PercentDamageBonus;
                    break;
                case PassiveEffectType.AdditionalEffectStacks:
                    bonuses.AdditionalEffectStacks += effect.AdditionalStacks;
                    break;
                case PassiveEffectType.ApplyBuffToSelf:
                    bonuses.BuffsToApplyToSelf.Add(effect.EffectData);
                    break;
                case PassiveEffectType.ApplyDebuffToTarget:
                    bonuses.DebuffsToApplyToTarget.Add(effect.EffectData);
                    break;
            }
        }
    }
}