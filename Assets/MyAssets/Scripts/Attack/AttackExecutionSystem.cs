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
            yield return null;
        }

        for (int i = 0; i < (attack.Misses ? 0 : attack.HitCount); i++)
        {
            int hpBefore = target.CurrentHP;

            if (attack.OneShot)
                ResolveOneShot(target, targetData);
            else
                DamageSystem.ResolveSingleHit(attack, target, targetData);

            int dealt = hpBefore - target.CurrentHP;

            if (attack.Spreads)
                SpreadToOthers(attack, target, allEnemies);

            if (attack.LifestealPercent > 0f && dealt > 0)
                attack.Source?.Heal(Mathf.Max(1, Mathf.RoundToInt(dealt * attack.LifestealPercent)));

            // Self-damage (Confusion) is paid on every hit
            if (attack.SelfDamageAmount > 0)
                attack.Source?.ApplyDamage(attack.SelfDamageAmount);

            if (target.IsDead) break;

            if (i < attack.HitCount - 1)
                yield return new WaitForSeconds(DelayBetweenHits);
            else
                yield return null;
        }

        if (!attack.Misses && !target.IsDead && attack.Element?.AppliedEffect != null)
            BuffDebuff.ApplyEffect(target, attack.Element.AppliedEffect);

        SynergyResolver.ApplyPostHitEffects(synergies, attack.Source, target, allEnemies);

        // Self effects go to the attacking party member
        var attacker = attack.Source;
        if (attacker != null && attack.SelfAppliedEffect != null)
            BuffDebuff.ApplyEffect(attacker, attack.SelfAppliedEffect);

        onComplete?.Invoke();
    }

    private void ResolveOneShot(Health target, EnemyData targetData)
    {
        if (targetData != null && targetData.ImmuneToOneShot)
        {
            target.TextSpawner?.SpawnDamageNumber(0, target.transform.position + target.DamageNumberOffset);
            target.TextSpawner?.SpawnEffectAppliedText("Immune!", true,
                target.transform.position + target.DamageNumberOffset + Vector3.up * 0.6f);
            return;
        }
        target.ApplyDamage(target.CurrentHP);
    }

    // Other enemies take a reduced share of the hit; element affinities still apply
    private void SpreadToOthers(Attack attack, Health primary, List<EnemyAI> allEnemies)
    {
        if (allEnemies == null) return;
        int spreadDamage = Mathf.RoundToInt(attack.BaseDamage * attack.SpreadDamagePercent);
        if (spreadDamage <= 0) return;

        ElementType element = attack.Element != null ? attack.Element.Type : ElementType.None;
        foreach (var enemy in allEnemies)
        {
            if (enemy == null || enemy.Health == primary || enemy.Health.IsDead) continue;
            DamageSystem.ResolveDamage(attack.Source, enemy.Health, spreadDamage,
                isEnemyAttack: false, element, enemy.Data);
        }
    }
}
