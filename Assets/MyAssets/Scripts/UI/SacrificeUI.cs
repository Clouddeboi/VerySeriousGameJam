using System.Collections.Generic;
using UnityEngine;

// Sacrifice room: offers three stat trades; the player picks one, then the character it applies to.
// Leaving applies nothing.
public class SacrificeUI : OptionRoomUI
{
    private enum Stat { MaxHP, Damage, Defense }

    private struct Trade
    {
        public Stat Lose, Gain;
        public float LoseAmount, GainAmount;
    }

    private static readonly Trade[] AllTrades =
    {
        new Trade { Lose = Stat.MaxHP,   LoseAmount = 0.50f, Gain = Stat.Damage,  GainAmount = 0.35f },
        new Trade { Lose = Stat.Damage,  LoseAmount = 0.30f, Gain = Stat.Defense, GainAmount = 0.25f },
        new Trade { Lose = Stat.Defense, LoseAmount = 0.30f, Gain = Stat.MaxHP,   GainAmount = 0.30f },
        new Trade { Lose = Stat.MaxHP,   LoseAmount = 0.30f, Gain = Stat.Defense, GainAmount = 0.20f },
        new Trade { Lose = Stat.Damage,  LoseAmount = 0.25f, Gain = Stat.MaxHP,   GainAmount = 0.40f },
        new Trade { Lose = Stat.Defense, LoseAmount = 0.20f, Gain = Stat.Damage,  GainAmount = 0.30f },
    };

    private bool used;

    public void Open(System.Action onDone)
    {
        used = false;
        Show(Theme.SacrificeTitle, Theme.SacrificeSubtitle, onDone);

        var pool = new List<Trade>(AllTrades);
        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int index = Random.Range(0, pool.Count);
            var trade = pool[index];
            pool.RemoveAt(index);

            AddOption(Describe(trade)).onClick.AddListener(() => Choose(trade));
        }
        AddLeave();
    }

    private static string StatName(Stat s) => s == Stat.MaxHP ? "Max HP" : s == Stat.Damage ? "Damage" : "Defense";

    private static string Describe(Trade t)
        => $"Lose {t.LoseAmount * 100f:0}% {StatName(t.Lose)}   →   Gain {t.GainAmount * 100f:0}% {StatName(t.Gain)}";

    private void Choose(Trade trade)
    {
        if (used) return;
        SetVisible(false);
        Picker.Open(Describe(trade), member => Apply(trade, member), () => SetVisible(true));
    }

    private void Apply(Trade trade, PartyMember member)
    {
        if (used || member == null) return;
        used = true;

        var state = RunState.Current.GetCharacter(member.Data);
        Add(state, trade.Lose, -trade.LoseAmount);
        Add(state, trade.Gain, trade.GainAmount);
        ItemEffects.RefreshMaxHP(member);
        Close();
    }

    private static void Add(CharacterRunState state, Stat stat, float amount)
    {
        if (stat == Stat.MaxHP) state.SacrificeMaxHP += amount;
        else if (stat == Stat.Damage) state.SacrificeDamage += amount;
        else state.SacrificeDefense += amount;
    }
}
