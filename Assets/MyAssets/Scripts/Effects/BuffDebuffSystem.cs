using System.Collections.Generic;
using UnityEngine;

public class BuffDebuffSystem : MonoBehaviour
{
    private Dictionary<Health, List<ActiveEffect>> activeEffects
        = new Dictionary<Health, List<ActiveEffect>>();

    private static readonly List<ActiveEffect> emptyEffects = new List<ActiveEffect>();
    private readonly List<Health> staleTargets = new List<Health>();

    public System.Action<Health, ActiveEffect> OnEffectApplied;
    public System.Action<Health, ActiveEffect> OnEffectTick;
    public System.Action<Health, string> OnInteraction;
    public System.Action<Health> OnEffectsChanged;
    // Fires for every buff or debuff that lands on a target (item hooks such as Totem of Greed)
    public System.Action<Health, EffectDataSO> OnEffectReceived;
    public System.Func<Health, EffectDataSO, bool> InterceptDebuff;

    private void Awake()
    {
        activeEffects.Clear();
    }

    public void ApplyEffect(Health target, EffectDataSO data, int durationOverride = -1, bool ignoreImmunity = false)
    {
        if (target == null || data == null || target.IsDead) return;

        PruneDestroyedTargets();

        if (IsApplicationBlocked(target, data, ignoreImmunity)) return;

        // Item hook (Cracked Mirror, Ring of Reversal): true means the effect was redirected or replaced
        if (data.Category == EffectCategory.Debuff && InterceptDebuff != null && InterceptDebuff(target, data)) return;

        if (data.CleansesDebuffsOnApply) CleanseDebuffs(target);

        if (data.Interactions != null)
        {
            foreach (var rule in data.Interactions)
                ResolveInteraction(target, rule, data);
        }

        int duration = durationOverride > 0 ? durationOverride : data.DurationTurns;

        if (duration <= 0) return;

        if (!activeEffects.ContainsKey(target))
            activeEffects[target] = new List<ActiveEffect>();

        var list = activeEffects[target];
        var existing = list.Find(e => e.Data.EffectId == data.EffectId);

        if (existing != null)
        {
            switch (data.Stacking)
            {
                case StackBehavior.StackDuration:
                    existing.RemainingTurns += duration;
                    break;
                case StackBehavior.StackCount:
                    existing.StackCount++;
                    if (data.MaxStacks > 0)
                        existing.StackCount = Mathf.Min(existing.StackCount, data.MaxStacks);
                    existing.RemainingTurns = Mathf.Max(existing.RemainingTurns, duration);
                    break;
                case StackBehavior.RefreshDuration:
                    existing.RemainingTurns = duration;
                    break;
                case StackBehavior.ReplaceExisting:
                    existing.RemainingTurns = duration;
                    existing.StackCount = 1;
                    break;
            }
            Debug.Log($"[BuffDebuff] {data.DisplayName} stacked on {target.EntityName} -> {existing.RemainingTurns} turns, {existing.StackCount} stacks");
            MarkDeferred(existing);
            OnEffectApplied?.Invoke(target, existing);
        }
        else
        {
            var effect = new ActiveEffect { Data = data, RemainingTurns = duration, StackCount = 1 };
            MarkDeferred(effect);
            list.Add(effect);
            ApplyMaxHPBonus(target, effect);
            Debug.Log($"[BuffDebuff] Applied {data.DisplayName} to {target.EntityName} ({duration} turns)");
            OnEffectApplied?.Invoke(target, effect);
        }

        AudioManager.Instance?.PlaySFX(data.ApplySFX);
        Journal.DiscoverEffect(data);
        OnEffectsChanged?.Invoke(target);
        OnEffectReceived?.Invoke(target, data);
    }

    // Beast Mode style max HP bonus: applied once when the effect lands, reverted whenever it is removed
    private static void ApplyMaxHPBonus(Health target, ActiveEffect effect)
    {
        if (effect.Data.MaxHPBonusPercent <= 0f) return;
        int before = target.MaxHP;
        target.ChangeMaxHP(Mathf.RoundToInt(before * (1f + effect.Data.MaxHPBonusPercent)));
        effect.MaxHPBonusGiven = target.MaxHP - before;
    }

    private static void RevertMaxHPBonus(Health target, ActiveEffect effect)
    {
        if (effect.MaxHPBonusGiven <= 0 || target == null) return;
        target.ChangeMaxHP(target.MaxHP - effect.MaxHPBonusGiven);
        effect.MaxHPBonusGiven = 0;
    }

    private static void RevertMaxHPBonuses(Health target, List<ActiveEffect> removed)
    {
        foreach (var e in removed) RevertMaxHPBonus(target, e);
    }

    // Set by combat once a party member has acted this round
    public bool DeferNewBuffTicks;

    private void MarkDeferred(ActiveEffect effect)
    {
        if (DeferNewBuffTicks && effect.Data.Category == EffectCategory.Buff)
            effect.SkipNextTick = true;
    }

    // Debuff immunity and "blocked by" rules (e.g. Wet prevents Burn)
    private bool IsApplicationBlocked(Health target, EffectDataSO data, bool ignoreImmunity = false)
    {
        if (!activeEffects.TryGetValue(target, out var list)) return false;

        if (!ignoreImmunity && data.Category == EffectCategory.Debuff && list.Exists(e => e.Data.BlocksDebuffs))
        {
            OnInteraction?.Invoke(target, "Immune!");
            return true;
        }

        if (data.BlockedByEffects == null) return false;
        foreach (var blocker in data.BlockedByEffects)
        {
            if (blocker == null) continue;
            var match = list.Find(e => e.Data.EffectId == blocker.EffectId);
            if (match == null) continue;
            Journal.DiscoverInteraction(data, blocker);

            if (data.ConsumesBlockingEffect)
            {
                list.Remove(match);
                OnInteraction?.Invoke(target, $"{blocker.DisplayName} removed!");
                OnEffectsChanged?.Invoke(target);
            }
            return true;
        }
        return false;
    }

    public void CleanseDebuffs(Health target)
    {
        if (target == null || !activeEffects.TryGetValue(target, out var list)) return;
        if (list.RemoveAll(e => e.Data.Category == EffectCategory.Debuff) > 0)
        {
            Debug.Log($"[BuffDebuff] Cleansed debuffs from {target.EntityName}");
            OnEffectsChanged?.Invoke(target);
        }
    }

    public void RemoveBuffs(Health target)
    {
        if (target == null || !activeEffects.TryGetValue(target, out var list)) return;
        var removed = list.FindAll(e => e.Data.Category == EffectCategory.Buff);
        if (removed.Count == 0) return;
        list.RemoveAll(e => e.Data.Category == EffectCategory.Buff);
        RevertMaxHPBonuses(target, removed);
        OnEffectsChanged?.Invoke(target);
    }

    // Called when a battle ends: drops stack buffs such as Greed and Knowledge
    public void ClearBattleEffects()
    {
        PruneDestroyedTargets();
        foreach (var pair in activeEffects)
        {
            var removed = pair.Value.FindAll(e => e.Data.ExpiresAfterBattle);
            if (removed.Count == 0) continue;
            pair.Value.RemoveAll(e => e.Data.ExpiresAfterBattle);
            OnEffectsChanged?.Invoke(pair.Key);
        }
    }

    public void RemoveEffect(Health target, EffectDataSO data)
    {
        if (data == null || !activeEffects.ContainsKey(target)) return;
        var list = activeEffects[target];
        var removed = list.FindAll(e => e.Data.EffectId == data.EffectId);
        list.RemoveAll(e => e.Data.EffectId == data.EffectId);
        RevertMaxHPBonuses(target, removed);
        if (removed.Count > 0)
        {
            Debug.Log($"[BuffDebuff] Removed {data.DisplayName} from {target.EntityName}");
            OnEffectsChanged?.Invoke(target);
        }
    }

    public void TickEffects(Health target)
    {
        if (target == null || !activeEffects.ContainsKey(target)) return;

        var list = activeEffects[target];
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var effect = list[i];

            if (effect.SkipNextTick)
            {
                effect.SkipNextTick = false;
                continue;
            }

            if (effect.Data.TicksDamage)
            {
                int damage = effect.Data.TickDamageAmount
                    + Mathf.RoundToInt(target.MaxHP * effect.Data.TickPercentMaxHP);
                if (effect.Data.EscalatingTick)
                    damage = Mathf.RoundToInt(damage *
                        Mathf.Pow(effect.Data.TickEscalationFactor, effect.TurnsActive));
                damage *= effect.StackCount;
                damage = Mathf.RoundToInt(damage * ItemEffects.TickDamageMultiplier(target, effect.Data));
                if (damage > 0)
                {
                    target.ApplyDamage(damage);
                    OnEffectTick?.Invoke(target, effect);
                }
            }
            effect.TurnsActive++;

            int heal = effect.Data.HealPerTurn
                + Mathf.RoundToInt(target.MaxHP * effect.Data.HealPercentMaxHP);
            if (heal > 0)
            {
                target.Heal(heal * effect.StackCount);
                OnEffectTick?.Invoke(target, effect);
            }

            effect.RemainingTurns--;
            if (effect.RemainingTurns <= 0)
            {
                Debug.Log($"[BuffDebuff] {effect.Data.DisplayName} expired on {target.EntityName}");
                RevertMaxHPBonus(target, effect);
                list.RemoveAt(i);
            }
        }

        if (list.Count == 0)
            activeEffects.Remove(target);

        OnEffectsChanged?.Invoke(target);
    }

    private void ResolveInteraction(Health target, EffectInteractionRule rule, EffectDataSO source)
    {
        if (rule.TargetEffect == null || !activeEffects.ContainsKey(target)) return;

        var list = activeEffects[target];
        var match = list.Find(e => e.Data.EffectId == rule.TargetEffect.EffectId);
        if (match == null) return;

        string sourceName = source.DisplayName;
        Journal.DiscoverInteraction(source, match.Data);
        string interactionText = $"{rule.TargetEffect.DisplayName} removed!";

        switch (rule.InteractionType)
        {
            case EffectInteractionType.RemoveCompletely:
                list.Remove(match);
                Debug.Log($"[BuffDebuff] {sourceName} removed {match.Data.DisplayName} from {target.EntityName}");
                break;
            case EffectInteractionType.ReduceOneStack:
                match.StackCount--;
                if (match.StackCount <= 0) list.Remove(match);
                Debug.Log($"[BuffDebuff] {sourceName} reduced {match.Data.DisplayName} stack on {target.EntityName}");
                interactionText = $"{rule.TargetEffect.DisplayName} weakened!";
                break;
        }

        OnInteraction?.Invoke(target, interactionText);
        OnEffectsChanged?.Invoke(target);
    }

    public bool IsActionPrevented(Health target)
    {
        if (!activeEffects.ContainsKey(target)) return false;
        return activeEffects[target].Exists(e => e.Data.PreventsAction);
    }

    public int ActiveEffectCount(Health target)
        => activeEffects.TryGetValue(target, out var list) ? list.Count : 0;

    public bool IsTaunting(Health target)
    {
        return activeEffects.TryGetValue(target, out var list) && list.Exists(e => e.Data.Taunts);
    }

    public bool IsIncomingDamageBlocked(Health target, bool isEnemyAttack)
    {
        if (!activeEffects.ContainsKey(target)) return false;
        return activeEffects[target].Exists(e =>
            e.Data.BlocksIncomingDamage &&
            (!e.Data.OnlyBlocksEnemyAttacks || isEnemyAttack));
    }

    public float GetOutgoingDamageMultiplier(Health source)
    {
        if (source == null || !activeEffects.ContainsKey(source)) return 1f;
        // Attack buffs never multiply each other: only the strongest applies. Debuffs (<1) still multiply.
        float mult = 1f;
        float bestBuff = 1f;
        float attackBonus = 0f;
        foreach (var e in activeEffects[source])
        {
            float m = e.Data.OutgoingDamageMultiplier;
            if (m > 1f) bestBuff = Mathf.Max(bestBuff, m);
            else mult *= m;
            attackBonus += e.Data.AttackPercentPerStack * e.StackCount;
        }
        return mult * bestBuff * Mathf.Max(0f, 1f + attackBonus);
    }

    // Knowledge / Greed style Defense stat changes (0.05 = +5% Defense)
    public float GetDefenseBonus(Health target)
    {
        if (target == null || !activeEffects.TryGetValue(target, out var list)) return 0f;
        float bonus = 0f;
        foreach (var e in list) bonus += e.Data.DefensePercentPerStack * e.StackCount;
        return bonus;
    }

    // Defense Down: strongest reduction wins
    public float GetDefenseReduction(Health target)
    {
        if (target == null || !activeEffects.TryGetValue(target, out var list)) return 0f;
        float best = 0f;
        foreach (var e in list) best = Mathf.Max(best, e.Data.DefenseReductionPercent);
        return best;
    }

    public bool IsUntargetable(Health target)
        => target != null && activeEffects.TryGetValue(target, out var list) && list.Exists(e => e.Data.Untargetable);

    public float GetLifestealPercent(Health source)
    {
        if (source == null || !activeEffects.TryGetValue(source, out var list)) return 0f;
        float total = 0f;
        foreach (var e in list) total += e.Data.LifestealPercent;
        return total;
    }

    public float GetIncomingDamageMultiplier(Health target)
    {
        if (target == null || !activeEffects.ContainsKey(target)) return 1f;
        float mult = 1f;
        foreach (var e in activeEffects[target])
            mult *= e.Data.IncomingDamageMultiplier;
        return mult;
    }

    // Wet + Lightning style bonuses: multiplier for damage of this element on the target
    public float GetElementDamageMultiplier(Health target, ElementType element)
    {
        if (element == ElementType.None || target == null || !activeEffects.ContainsKey(target)) return 1f;
        float mult = 1f;
        foreach (var e in activeEffects[target])
            if (e.Data.BonusDamageElement == element) mult *= e.Data.BonusDamageMultiplier;
        return mult;
    }

    // Wet + Ice style bonuses: extra chance for this element's effect to land
    // Records for the journal that this element hit a target whose effect reacts to it
    public void NoteElementHit(Health target, ElementType element)
    {
        if (element == ElementType.None || target == null || !activeEffects.ContainsKey(target)) return;
        foreach (var e in activeEffects[target])
            if (e.Data.ChanceBoostElement == element || (e.Data.BonusDamageElement == element && e.Data.SpreadsBonusDamageToSameEffect))
                Journal.DiscoverElementOnEffect(element, e.Data);
    }

    public float GetChanceBoost(Health target, ElementType element)
    {
        if (element == ElementType.None || target == null || !activeEffects.ContainsKey(target)) return 0f;
        float boost = 0f;
        foreach (var e in activeEffects[target])
            if (e.Data.ChanceBoostElement == element) boost += e.Data.ChanceBoostAmount;
        return boost;
    }

    // True if the target has an effect that spreads this element's damage to others with the same effect
    public EffectDataSO GetSpreadingEffect(Health target, ElementType element)
    {
        if (element == ElementType.None || target == null || !activeEffects.ContainsKey(target)) return null;
        foreach (var e in activeEffects[target])
            if (e.Data.SpreadsBonusDamageToSameEffect && e.Data.BonusDamageElement == element)
                return e.Data;
        return null;
    }

    public float GetReflectPercent(Health target)
    {
        if (target == null || !activeEffects.ContainsKey(target)) return 0f;
        float total = 0f;
        foreach (var e in activeEffects[target])
            total += e.Data.ReflectPercent;
        return Mathf.Clamp01(total);
    }

    // Returns the live list (no copy); callers must not modify it or hold it across effect changes.
    public IReadOnlyList<ActiveEffect> GetActiveEffects(Health target)
    {
        if (target != null && activeEffects.TryGetValue(target, out var list)) return list;
        return emptyEffects;
    }

    // Moves every buff from one entity to another, keeping the remaining duration
    public int StealBuffs(Health from, Health to)
    {
        if (from == null || to == null || !activeEffects.TryGetValue(from, out var list)) return 0;

        var stolen = list.FindAll(e => e.Data.Category == EffectCategory.Buff);
        if (stolen.Count == 0) return 0;

        list.RemoveAll(e => e.Data.Category == EffectCategory.Buff);
        RevertMaxHPBonuses(from, stolen);
        OnEffectsChanged?.Invoke(from);
        foreach (var e in stolen)
            ApplyEffect(to, e.Data, Mathf.Max(1, e.RemainingTurns));
        return stolen.Count;
    }

    private void PruneDestroyedTargets()
    {
        staleTargets.Clear();
        foreach (var key in activeEffects.Keys)
            if (key == null) staleTargets.Add(key);
        foreach (var key in staleTargets)
            activeEffects.Remove(key);
    }

    public bool HasEffect(Health target, EffectDataSO data)
    {
        if (!activeEffects.ContainsKey(target)) return false;
        return activeEffects[target].Exists(e => e.Data.EffectId == data.EffectId);
    }

    // Matches the base id or any of its levels, e.g. "effect_freeze" also finds "effect_freeze_l3"
    public bool HasEffectId(Health target, string baseId)
    {
        if (target == null || !activeEffects.TryGetValue(target, out var list)) return false;
        return list.Exists(e => e.Data.EffectId == baseId || e.Data.EffectId.StartsWith(baseId + "_l"));
    }
}