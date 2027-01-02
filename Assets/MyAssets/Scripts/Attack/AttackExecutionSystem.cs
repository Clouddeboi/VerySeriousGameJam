using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AttackExecutionSystem : MonoBehaviour
{
    public DamageSystem DamageSystem;
    public BuffDebuffSystem BuffDebuff;
    //public Health PlayerHealth;
    public SynergyResolver SynergyResolver;

    [Header("Multi-Hit Pacing")]
    public float DelayBetweenHits = 0.15f;

   public void Execute(Attack attack, Health target, ResolvedSynergies synergies,
        List<EnemyAI> allEnemies, EnemyData targetData = null,
        System.Action onComplete = null)
    {
        StartCoroutine(ExecuteRoutine(attack, target, synergies,
            allEnemies, targetData, onComplete));
    }

    private IEnumerator ExecuteRoutine(Attack attack, Health target,
        ResolvedSynergies synergies, List<EnemyAI> allEnemies,
        EnemyData targetData, System.Action onComplete)
    {
        if (attack.Misses)
        {
            target.TextSpawner?.SpawnEffectAppliedText("Miss!", false,
                target.transform.position + target.DamageNumberOffset);
            AudioManager.Instance?.PlayAttackMiss();
            yield return null;
        }

        // Read before damage lands, Wet+Lightning spreads to every other target with the same effect
        var spreadingEffect = attack.Misses || attack.Element == null ? null
            : BuffDebuff.GetSpreadingEffect(target, attack.Element.Type);

        for (int i = 0; i < (attack.Misses ? 0 : attack.HitCount); i++)
        {
            int hpBefore = target.CurrentHP;
            FloatingTextSpawner.HitIndex = i;

            if (attack.OneShot)
                ResolveOneShot(attack, target, targetData);
            else
                DamageSystem.ResolveSingleHit(attack, target, targetData);

            int dealt = hpBefore - target.CurrentHP;
            var theme = UITheme.Instance;
            HitStop.Play(attack.IsHeavy || attack.OneShot ? theme.HitStopHeavy : theme.HitStopNormal);
            SpawnHitParticle(target, dealt);

            if (attack.Spreads)
                SpreadToOthers(attack, target, allEnemies);
            else if (spreadingEffect != null)
                SpreadToOthers(attack, target, allEnemies, spreadingEffect, 1f);

            if (attack.LifestealPercent > 0f && dealt > 0)
                attack.Source?.Heal(Mathf.Max(1, Mathf.RoundToInt(dealt * attack.LifestealPercent)));

            // Self-damage (Confusion) is paid on every hit
            if (attack.SelfDamageAmount > 0)
            {
                var redirect = ItemEffects.ConfusionTarget(attack.Owner);
                if (redirect != null) redirect.ApplyDamage(attack.SelfDamageAmount);
                else attack.Source?.ApplyDamage(attack.SelfDamageAmount);
            }

            // Applied on every hit so multi-hit attacks stack their effect (e.g. 3 hits of poison = 3 stacks)
            ApplyElementEffect(attack, target);
            ItemEffects.RollOnHitEffects(attack, target, BuffDebuff);
            ItemEffects.RollOnHitExtras(attack, target, BuffDebuff);

            if (target.IsDead) break;

            if (i < attack.HitCount - 1)
                yield return new WaitForSeconds(DelayBetweenHits);
            else
                yield return null;
        }

        FloatingTextSpawner.HitIndex = 0;
        ItemEffects.RollStealBuffs(attack, target, BuffDebuff);

        if (synergies.RemoveTargetBuffs && !attack.Misses)
        {
            BuffDebuff.RemoveBuffs(target);
            if (attack.Spreads && allEnemies != null)
                foreach (var enemy in allEnemies)
                    if (enemy != null && enemy.Health != target && !enemy.Health.IsDead)
                        BuffDebuff.RemoveBuffs(enemy.Health);
        }

        SynergyResolver.ApplyPostHitEffects(synergies, attack.Source, target, allEnemies, attack.Misses);

        // Self effects go to the attacking party member
        var attacker = attack.Source;
        if (attacker != null && attack.SelfAppliedEffect != null)
            BuffDebuff.ApplyEffect(attacker, attack.SelfAppliedEffect);

        onComplete?.Invoke();
    }

    // One particle per hit at a random point on the target's sprite, bigger for stronger hits up to a cap
    private static void SpawnHitParticle(Health target, int damage)
    {
        var theme = UITheme.Instance;
        if (theme == null || theme.HitParticlePrefab == null || target == null) return;

        Vector3 pos = target.transform.position;
        var sr = target.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            Bounds b = sr.bounds;
            pos = new Vector3(UnityEngine.Random.Range(b.min.x, b.max.x), UnityEngine.Random.Range(b.min.y, b.max.y), b.center.z);
        }

        float strength = theme.HitParticleMaxDamage > 0f ? Mathf.Clamp01(damage / theme.HitParticleMaxDamage) : 0f;
        var fx = UnityEngine.Object.Instantiate(theme.HitParticlePrefab, pos, Quaternion.identity);
        HitMarkerFX.Apply(fx, theme.HitParticleBaseScale + theme.HitParticleMaxExtra * strength);
        UnityEngine.Object.Destroy(fx, theme.HitParticleLifetime);
    }

    private void ApplyElementEffect(Attack attack, Health target)
    {
        ApplyElementEffect(attack, target, attack.Element, true);
        if (attack.ExtraElements != null)
            foreach (var extra in attack.ExtraElements)
                ApplyElementEffect(attack, target, extra, false);
    }

    private void ApplyElementEffect(Attack attack, Health target, ElementSymbol element, bool isPrimary)
    {
        // A jackpot can swap the element's effect (e.g. Inferno instead of Burn)
        var effect = isPrimary && attack.ElementEffectOverride != null && element != null && element.AppliedEffect != null
            ? attack.ElementEffectOverride
            : element?.AppliedEffect;
        if (!attack.Misses && element != null) BuffDebuff.NoteElementHit(target, element.Type);
        if (attack.Misses || element == null || effect == null) return;

        Health recipient = element.AppliesEffectToAttacker ? attack.Source : target;
        if (recipient == null || recipient.IsDead) return;

        // Boosts (Wet + Ice) are read from the target, never the attacker
        float chance = element.AppliedEffectChance + BuffDebuff.GetChanceBoost(target, element.Type);
        if (recipient == target) chance += ItemEffects.ElementEffectChanceBonus(attack.Owner) + attack.ElementChanceBonus;
        if (chance < 1f && UnityEngine.Random.value > chance) return;

        int stacks = isPrimary ? Mathf.Max(1, attack.ElementEffectStacks) : 1;
        for (int s = 0; s < stacks; s++)
            BuffDebuff.ApplyEffect(recipient, effect, -1, recipient == target && ItemEffects.IgnoresResistances(attack.Owner));
    }

    private void ResolveOneShot(Attack attack, Health target, EnemyData targetData)
    {
        float bossFraction = ItemEffects.OneShotBossFraction(attack.Owner);
        if (bossFraction > 0f)
        {
            var enemy = target.GetComponent<EnemyAI>();
            if (enemy != null && enemy.Tier == EnemyTier.Boss)
            {
                target.ApplyDamage(Mathf.Max(1, Mathf.RoundToInt(target.MaxHP * bossFraction)));
                return;
            }
            target.ApplyDamage(target.CurrentHP);
            return;
        }

        if (targetData != null && targetData.ImmuneToOneShot)
        {
            target.TextSpawner?.SpawnDamageNumber(0, target.transform.position + target.DamageNumberOffset);
            target.TextSpawner?.SpawnEffectAppliedText("Immune!", true,
                target.transform.position + target.DamageNumberOffset + Vector3.up * 0.6f);
            return;
        }
        target.ApplyDamage(target.CurrentHP);
    }

    // Other enemies take a reduced share of the hit, element affinities still apply.
    // With requiredEffect, only enemies that have it are hit (Wet + Lightning).
    private void SpreadToOthers(Attack attack, Health primary, List<EnemyAI> allEnemies,
        EffectDataSO requiredEffect = null, float? percentOverride = null)
    {
        if (allEnemies == null) return;
        int spreadDamage = Mathf.RoundToInt(
            attack.BaseDamage * (percentOverride ?? attack.SpreadDamagePercent));
        if (spreadDamage <= 0) return;

        ElementType element = attack.Element != null ? attack.Element.Type : ElementType.None;
        foreach (var enemy in allEnemies)
        {
            if (enemy == null || enemy.Health == primary || enemy.Health.IsDead) continue;
            if (requiredEffect != null && !BuffDebuff.HasEffect(enemy.Health, requiredEffect)) continue;
            DamageSystem.ResolveDamage(attack.Source, enemy.Health, spreadDamage,
                isEnemyAttack: false, element, enemy.Data, null, ItemEffects.IgnoresResistances(attack.Owner));
            if (attack.Element == null || !attack.Element.AppliesEffectToAttacker)
                ApplyElementEffect(attack, enemy.Health);
        }
    }
}
