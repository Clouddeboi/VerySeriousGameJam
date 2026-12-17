using System.Collections.Generic;
using UnityEngine;

public class SynergyResolver : MonoBehaviour
{
    public WeaponSynergy[] AllSynergies;
    public BuffDebuffSystem BuffDebuff;
    //public Health PlayerHealth;

    public ResolvedSynergies Resolve(SlotResult result)
    {
        var resolved = new ResolvedSynergies();

        foreach (var synergy in AllSynergies)
        {
            if (synergy == null || !MatchesAny(synergy, result)) continue;

            Debug.Log($"[Synergy] Triggered: {synergy.SynergyName}");
            resolved.MatchedSynergies.Add(synergy);

            foreach (var effect in synergy.Effects)
                CollectEffect(effect, resolved);
        }

        return resolved;
    }

    private static bool MatchesAny(WeaponSynergy synergy, SlotResult result)
    {
        foreach (var combo in result.Combinations())
            if (synergy.Matches(combo)) return true;
        return false;
    }

    private void CollectEffect(SynergyEffect effect, ResolvedSynergies resolved)
    {
        switch (effect.Type)
        {
            case SynergyEffectType.FlatDamageBonus:
                resolved.BonusFlatDamage += effect.FlatDamageBonus;
                break;
            case SynergyEffectType.PercentDamageBonus:
                resolved.BonusPercentDamage += effect.PercentDamageBonus;
                break;
            case SynergyEffectType.AdditionalHits:
                resolved.BonusHits += effect.AdditionalHits;
                break;
            case SynergyEffectType.HealSelf:
                resolved.HealSelfAmount += effect.HealAmount;
                break;
            case SynergyEffectType.HealSelfPercent:
                resolved.HealSelfPercent += effect.PercentMaxHP;
                break;
            case SynergyEffectType.DamageSelfPercent:
                resolved.DamageSelfPercent += effect.PercentMaxHP;
                break;
            case SynergyEffectType.GrantModifier:
                if (effect.ModifierData != null) resolved.GrantedModifiers.Add(effect.ModifierData);
                break;
            case SynergyEffectType.ReplaceElementEffect:
                resolved.ElementEffectOverride = effect.EffectData;
                break;
            case SynergyEffectType.ExtraElementStacks:
                resolved.ElementEffectStacks = Mathf.Max(resolved.ElementEffectStacks, effect.Stacks);
                break;
            case SynergyEffectType.ElementChanceBonus:
                resolved.ElementChanceBonus += effect.Amount;
                break;
            case SynergyEffectType.LifestealBonus:
                resolved.LifestealBonus += effect.Amount;
                break;
            case SynergyEffectType.RemoveBuffsFromTarget:
                resolved.RemoveTargetBuffs = true;
                break;
            // Everything else deferred until after damage lands
            default:
                resolved.PostHitEffects.Add(effect);
                break;
        }

        if (effect.AffectsAllEnemies)
            resolved.AffectsAllEnemies = true;
    }

    public void ApplyPostHitEffects(ResolvedSynergies resolved, Health attacker,
        Health primaryTarget, List<EnemyAI> allEnemies, bool missed = false)
    {
        foreach (var effect in resolved.PostHitEffects)
        {
            // A missed attack applies nothing to targets; self effects still happen
            var targets = missed ? new List<Health>() : ResolveTargets(effect, primaryTarget, allEnemies);

            foreach (var t in targets)
            {
                switch (effect.Type)
                {
                    case SynergyEffectType.ApplyEffectToTarget:
                        if (effect.EffectData != null)
                        {
                            int dur = effect.DurationOverride > 0 ? effect.DurationOverride : -1;
                            BuffDebuff.ApplyEffect(t, effect.EffectData, dur);
                        }
                        break;
                    case SynergyEffectType.RemoveEffectFromTarget:
                        if (effect.EffectData != null)
                            BuffDebuff.RemoveEffect(t, effect.EffectData);
                        break;
                    case SynergyEffectType.HealTarget:
                        t.Heal(effect.HealAmount);
                        break;
                }
            }

            if (effect.Type == SynergyEffectType.ApplyEffectToRandomEnemy
                && effect.EffectData != null && !missed && allEnemies != null)
            {
                var living = new List<Health>();
                foreach (var e in allEnemies)
                    if (e != null && !e.Health.IsDead) living.Add(e.Health);
                if (living.Count > 0)
                    BuffDebuff.ApplyEffect(living[Random.Range(0, living.Count)], effect.EffectData,
                        effect.DurationOverride > 0 ? effect.DurationOverride : -1);
            }

            if (effect.Type == SynergyEffectType.ApplyEffectToSelf
                && effect.EffectData != null)
            {
                int dur = effect.DurationOverride > 0 ? effect.DurationOverride : -1;
                BuffDebuff.ApplyEffect(attacker, effect.EffectData, dur);
            }

            if (effect.Type == SynergyEffectType.RemoveEffectFromSelf
                && effect.EffectData != null)
                BuffDebuff.RemoveEffect(attacker, effect.EffectData);
        }

        if (attacker != null)
        {
            int heal = resolved.HealSelfAmount
                + Mathf.RoundToInt(attacker.MaxHP * resolved.HealSelfPercent);
            if (heal > 0) attacker.Heal(heal);

            if (resolved.DamageSelfPercent > 0f)
                attacker.ApplyDamage(Mathf.Max(1,
                    Mathf.RoundToInt(attacker.MaxHP * resolved.DamageSelfPercent)));
        }
    }

    private List<Health> ResolveTargets(SynergyEffect effect,
        Health primary, List<EnemyAI> allEnemies)
    {
        var targets = new List<Health>();
        if (effect.AffectsAllEnemies)
        {
            foreach (var e in allEnemies)
                if (e != null && !e.Health.IsDead) targets.Add(e.Health);
        }
        else if (primary != null && !primary.IsDead)
        {
            targets.Add(primary);
        }
        return targets;
    }
}