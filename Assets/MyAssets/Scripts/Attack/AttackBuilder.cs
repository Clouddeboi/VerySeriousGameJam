using System.Collections.Generic;
using UnityEngine;

public static class AttackBuilder
{
    public static Attack Build(SlotResult result, ResolvedSynergies synergies,
        PassiveBonuses passiveBonuses = null, Character character = null)
    {
        int baseDamage = result.Weapon ? result.Weapon.BaseDamage : 1;
        int hitCount = result.Weapon ? result.Weapon.BaseHitCount : 1;
        bool isCrit = false;
        bool isRapid = false;
        EffectDataSO selfAppliedEffect = null;
        int selfDamage = 0;

        bool spreads = false;
        float spreadPercent = 0f;
        float lifesteal = 0f;

        // The rolled modifier plus any a jackpot grants; a granted copy of the rolled one is ignored
        var modifiers = new List<ModifierSymbol>(1 + synergies.GrantedModifiers.Count);
        if (result.Modifier != null) modifiers.Add(result.Modifier);
        if (result.ExtraModifiers != null)
            foreach (var extra in result.ExtraModifiers)
                if (extra != null) modifiers.Add(extra);
        int rolledCount = modifiers.Count;
        foreach (var granted in synergies.GrantedModifiers)
            if (granted != null && !modifiers.Contains(granted)) modifiers.Add(granted);

        // Bracelet of Power strengthens every modifier's damage bonus
        float strength = character != null ? ItemEffects.Sum(character, ItemEffectType.ModifierStrength) : 0f;
        bool rolledMisses = false, rolledOneShot = false, heavy = false, healAttack = false;
        for (int m = 0; m < rolledCount; m++)
        {
            rolledMisses |= modifiers[m].Misses;
            rolledOneShot |= modifiers[m].OneShot;
            heavy |= modifiers[m].DamageMultiplier >= 2f;
            healAttack |= modifiers[m].IsHeal;
        }

        foreach (var mod in modifiers)
        {
            if (mod.OverrideDamage > 0)
            {
                baseDamage = mod.OverrideDamage;
            }
            else
            {
                baseDamage = Mathf.RoundToInt(baseDamage * Strengthen(mod.DamageMultiplier, strength));
                if (mod.IsCrit)
                {
                    isCrit = true;
                    baseDamage = Mathf.RoundToInt(baseDamage * Strengthen(mod.CritMultiplier, strength));
                }
            }

            if (mod.HitCountOverride > 0) { hitCount = mod.HitCountOverride; isRapid = true; }
            if (mod.HitDamageMultiplier != 1f)
                baseDamage = Mathf.RoundToInt(baseDamage * Strengthen(mod.HitDamageMultiplier, strength));
            if (mod.SelfDamagePercent > 0f)
                selfDamage = Mathf.Max(selfDamage, Mathf.Max(1, Mathf.RoundToInt(baseDamage * mod.SelfDamagePercent)));

            if (mod.SelfAppliedEffect != null) selfAppliedEffect = mod.SelfAppliedEffect;
            lifesteal = Mathf.Max(lifesteal, mod.LifestealPercent);
            if (mod.Spreads)
            {
                spreads = true;
                spreadPercent = Mathf.Max(spreadPercent, mod.SpreadDamagePercent);
            }
        }

        if (result.Element != null && result.Weapon != null
            && result.Element.BoostedWeapon == result.Weapon
            && result.Element.BoostedWeaponDamageMultiplier != 1f)
            baseDamage = Mathf.RoundToInt(baseDamage * result.Element.BoostedWeaponDamageMultiplier);

        if (character != null)
        {
            float itemMultiplier = ItemEffects.DamageMultiplier(character);
            if (itemMultiplier != 1f) baseDamage = Mathf.RoundToInt(baseDamage * itemMultiplier);
        }

        if (character != null)
        {
            float bonus = RunState.Current.GetCharacter(character).DamageBonusPercent;
            if (bonus != 0f) baseDamage = Mathf.RoundToInt(baseDamage * (1f + bonus));
        }

        baseDamage += synergies.BonusFlatDamage;
        baseDamage = Mathf.RoundToInt(baseDamage * (1f + synergies.BonusPercentDamage));
        hitCount += synergies.BonusHits;

        if (passiveBonuses != null)
        {
            baseDamage += passiveBonuses.FlatDamageBonus;
            baseDamage = Mathf.RoundToInt(
                baseDamage * (1f + passiveBonuses.PercentDamageBonus));
        }

        hitCount = Mathf.Max(1, hitCount);

        return new Attack
        {
            BaseDamage = baseDamage,
            HitCount = hitCount,
            Element = result.Element,
            Weapon = result.Weapon,
            IsCrit = isCrit,
            IsHealAttack = healAttack,
            IsHeavy = isCrit || rolledOneShot || heavy,
            Source = null,
            SelfDamageAmount = selfDamage,
            SelfAppliedEffect = selfAppliedEffect,
            Misses = rolledMisses,
            OneShot = rolledOneShot,
            LifestealPercent = lifesteal + synergies.LifestealBonus,
            Spreads = spreads,
            SpreadDamagePercent = spreadPercent,
            ElementEffectOverride = synergies.ElementEffectOverride,
            ElementEffectStacks = synergies.ElementEffectStacks,
            ElementChanceBonus = synergies.ElementChanceBonus,
            ExtraElements = result.ExtraElements,
            IsRapid = isRapid
        };
    }

    // Only bonuses above x1 are strengthened; penalties are left alone
    private static float Strengthen(float multiplier, float strength)
        => multiplier > 1f && strength != 0f ? 1f + (multiplier - 1f) * (1f + strength) : multiplier;
}