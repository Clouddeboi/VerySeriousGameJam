using System.Collections.Generic;
using System.Text;

// Builds tooltip text for a buff/debuff from its EffectDataSO fields, so no per-effect text is needed.
public static class EffectTooltip
{
    public static TooltipData Build(ActiveEffect effect)
    {
        var d = effect.Data;
        var lines = new List<string>();

        if (d.TicksDamage)
        {
            var sb = new StringBuilder("Deals ");
            if (d.TickDamageAmount > 0) sb.Append(d.TickDamageAmount);
            if (d.TickPercentMaxHP > 0f)
                sb.Append(d.TickDamageAmount > 0 ? " + " : "").Append(Pct(d.TickPercentMaxHP)).Append(" max HP");
            sb.Append(" damage each turn");
            if (d.EscalatingTick) sb.Append(", growing x").Append(d.TickEscalationFactor).Append(" every turn");
            lines.Add(sb.ToString());
        }
        if (d.HealPerTurn > 0 || d.HealPercentMaxHP > 0f)
        {
            var sb = new StringBuilder("Heals ");
            if (d.HealPerTurn > 0) sb.Append(d.HealPerTurn);
            if (d.HealPercentMaxHP > 0f)
                sb.Append(d.HealPerTurn > 0 ? " + " : "").Append(Pct(d.HealPercentMaxHP)).Append(" max HP");
            lines.Add(sb.Append(" each turn").ToString());
        }
        if (d.PreventsAction) lines.Add("Cannot act");
        if (d.BlocksIncomingDamage) lines.Add(d.OnlyBlocksEnemyAttacks ? "Blocks enemy attacks" : "Blocks incoming damage");
        if (d.BlocksDebuffs) lines.Add("Immune to debuffs");
        if (d.CleansesDebuffsOnApply) lines.Add("Removes all debuffs when applied");
        if (d.OutgoingDamageMultiplier != 1f) lines.Add($"Damage dealt x{d.OutgoingDamageMultiplier:0.##}");
        if (d.IncomingDamageMultiplier != 1f) lines.Add($"Damage taken x{d.IncomingDamageMultiplier:0.##}");
        if (d.ReflectPercent > 0f) lines.Add($"Reflects {Pct(d.ReflectPercent)} of damage taken");
        if (d.BonusDamageElement != ElementType.None && d.BonusDamageMultiplier != 1f)
            lines.Add($"{d.BonusDamageElement} damage taken x{d.BonusDamageMultiplier:0.##}"
                + (d.SpreadsBonusDamageToSameEffect ? " and spreads to others with this effect" : ""));
        if (d.ChanceBoostElement != ElementType.None && d.ChanceBoostAmount > 0f)
            lines.Add($"+{Pct(d.ChanceBoostAmount)} chance for {d.ChanceBoostElement} effects to land");

        if (d.BlockedByEffects != null)
            foreach (var b in d.BlockedByEffects)
                if (b != null)
                    lines.Add(d.ConsumesBlockingEffect
                        ? $"Removes {b.DisplayName} instead of applying when the target has it"
                        : $"Cannot be applied while the target has {b.DisplayName}");
        if (d.Interactions != null)
            foreach (var r in d.Interactions)
                if (r.TargetEffect != null)
                    lines.Add(r.InteractionType == EffectInteractionType.RemoveCompletely
                        ? $"Removes {r.TargetEffect.DisplayName}"
                        : $"Reduces {r.TargetEffect.DisplayName} by one stack");

        string turns = effect.RemainingTurns == 1 ? "1 turn remaining" : $"{effect.RemainingTurns} turns remaining";
        if (effect.StackCount > 1) turns += $" ({effect.StackCount} stacks)";

        return new TooltipData
        {
            Title = d.DisplayName,
            Icon = d.Icon,
            Description = string.Join("\n", lines),
            Duration = turns
        };
    }

    private static string Pct(float f) => $"{f * 100f:0.#}%";
}
