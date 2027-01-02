using UnityEngine;

public class DamageSystem : MonoBehaviour
{
    public BuffDebuffSystem BuffDebuff;

    public void ResolveDamage(Health source, Health target, int baseAmount, bool isEnemyAttack,
        ElementType element = ElementType.None, EnemyData targetData = null,
        Character targetCharacter = null, bool ignoreResistances = false, float damageScale = 1f)
    {
        float mult = source != null ? BuffDebuff.GetOutgoingDamageMultiplier(source) : 1f;
        float damageF = baseAmount * mult;

        // Elemental affinity comes from the enemy data or the character, whichever is the target
        if (element != ElementType.None && (targetData != null || targetCharacter != null))
        {
            var response = targetData != null
                ? targetData.GetElementalResponse(element)
                : targetCharacter.GetElementalResponse(element);

            // Fool's Necklace: immunities and resistances don't count
            if (ignoreResistances && (response == ElementalResponse.Immune || response == ElementalResponse.Resistant))
                response = ElementalResponse.Normal;

            if (response == ElementalResponse.Immune)
            {
                Debug.Log($"[Damage] {target.EntityName} is immune to {element}: 0 damage");
                ShowImmune(target);
                return;
            }
            damageF *= AffinityMultiplier(response);
        }

        // Defense Up/Down and similar effects on the target; rounded once at the end so steps don't compound rounding error
        float incoming = BuffDebuff.GetIncomingDamageMultiplier(target);
        float elementBonus = BuffDebuff.GetElementDamageMultiplier(target, element);
        damageF *= incoming * elementBonus;

        // Base Defense multiplies with buffs/debuffs; clamped so extreme values never heal
        if (targetCharacter != null)
        {
            float defense = ItemEffects.Defense(targetCharacter) + BuffDebuff.GetDefenseBonus(target);
            defense *= 1f - BuffDebuff.GetDefenseReduction(target);
            damageF *= Mathf.Max(0f, 1f - defense);
            damageF *= ItemEffects.DamageTakenMultiplier(targetCharacter, element);
        }
        else
        {
            // Enemies have no Defense stat, so Defense Down simply makes them take more damage
            float reduction = BuffDebuff.GetDefenseReduction(target);
            if (reduction > 0f) damageF /= 1f - Mathf.Min(reduction, 0.95f);
        }
        damageF *= damageScale; // parry
        int damage = Mathf.RoundToInt(damageF);
        // Rounding must never turn a real hit into 0 (e.g. 1 damage x 0.5 resistance)
        if (damage < 1 && baseAmount > 0 && damageF > 0f) damage = 1;
        Debug.Log($"[Damage] {source?.EntityName} -> {target.EntityName}: base {baseAmount} x out {mult} x incoming {incoming} x elementBonus {elementBonus} (after affinity) = {damage}");

        // Reflection is independent of blocking: it uses the damage that would have landed
        float reflect = BuffDebuff.GetReflectPercent(target);
        if (reflect > 0f && source != null && source != target && damage > 0)
        {
            int reflected = Mathf.RoundToInt(damage * reflect);
            if (reflected > 0)
            {
                Debug.Log($"[Damage] {target.EntityName} reflects {reflected} damage to {source.EntityName}");
                source.ApplyDamage(reflected);
            }
        }

        if (BuffDebuff.IsIncomingDamageBlocked(target, isEnemyAttack))
        {
            Debug.Log($"[Damage] {target.EntityName}'s Shield blocked the attack.");
            return;
        }

        // Rose: only hits that actually land on a party member from an enemy attack
        if (targetCharacter != null && isEnemyAttack && source != null && damage > 0)
        {
            float itemReflect = ItemEffects.RollReflect(targetCharacter);
            int itemReflected = Mathf.RoundToInt(damage * itemReflect);
            if (itemReflected > 0)
            {
                Debug.Log($"[Damage] {target.EntityName}'s items reflect {itemReflected} damage to {source.EntityName}");
                source.ApplyDamage(itemReflected);
            }
        }

        if (targetCharacter != null && isEnemyAttack && source != null && damage > 0)
            ItemEffects.OnHitTaken(targetCharacter, source, BuffDebuff, element);

        // Black Flame: part of the hit goes back to the attacker instead
        if (targetCharacter != null && isEnemyAttack && source != null && damage > 0)
        {
            float split = ItemEffects.SplitDamageFraction(targetCharacter);
            int redirected = Mathf.Min(damage, Mathf.RoundToInt(damage * split));
            if (redirected > 0)
            {
                damage -= redirected;
                source.ApplyDamage(redirected);
            }
        }

        target.ApplyDamage(damage);

        // Lifesteal buff: heals the attacker for a share of the damage that landed
        float lifesteal = BuffDebuff.GetLifestealPercent(source);
        if (lifesteal > 0f && damage > 0 && source != null && source != target)
            source.Heal(Mathf.Max(1, Mathf.RoundToInt(damage * lifesteal)));
    }

    private void ShowImmune(Health target)
    {
        if (target.TextSpawner == null) return;
        target.TextSpawner.SpawnDamageNumber(0, target.transform.position + target.DamageNumberOffset);
        target.TextSpawner.SpawnEffectAppliedText("Immune!", true,
            target.transform.position + target.DamageNumberOffset + Vector3.up * 0.6f);
    }

    private static float AffinityMultiplier(ElementalResponse response)
    {
        switch (response)
        {
            case ElementalResponse.Weak: return 1.5f;
            case ElementalResponse.Resistant: return 0.5f;
            case ElementalResponse.Immune: return 0f;
            default: return 1f;
        }
    }

    public void ResolveSingleHit(Attack attack, Health target, EnemyData targetData = null)
    {
        ElementType element = attack.Element != null ? attack.Element.Type : ElementType.None;
        ResolveDamage(attack.Source, target, attack.BaseDamage,
            isEnemyAttack: false, element, targetData, null, ItemEffects.IgnoresResistances(attack.Owner));
    }
}