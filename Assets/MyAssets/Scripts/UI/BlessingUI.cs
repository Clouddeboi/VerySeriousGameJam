using System.Collections.Generic;
using UnityEngine;

// Blessing room: three choices. Each blessing boosts the whole party and fully heals the living.
// If anyone is dead, one slot is always "Revive a fallen member" (the player picks who).
public class BlessingUI : OptionRoomUI
{
    private struct Blessing
    {
        public string Name;
        public float MaxHP, Damage, Defense;
    }

    private static readonly Blessing[] AllBlessings =
    {
        new Blessing { Name = "Vitality", MaxHP = 0.15f },
        new Blessing { Name = "Fury",     Damage = 0.10f },
        new Blessing { Name = "Ward",     Defense = 0.10f },
        new Blessing { Name = "Balance",  MaxHP = 0.08f, Damage = 0.05f, Defense = 0.05f },
        new Blessing { Name = "Bulwark",  MaxHP = 0.10f, Defense = 0.05f },
        new Blessing { Name = "Warcry",   Damage = 0.08f, Defense = 0.05f },
    };

    private bool used;

    public void Open(System.Action onDone)
    {
        used = false;
        Show(Theme.BlessingTitle, Theme.BlessingSubtitle, onDone);

        int slots = 3;
        if (PartyManager.Instance.HasDeadMember())
        {
            AddOption(Theme.ReviveOptionLabel).onClick.AddListener(ChooseRevive);
            slots--;
        }

        var pool = new List<Blessing>(AllBlessings);
        for (int i = 0; i < slots && pool.Count > 0; i++)
        {
            int index = Random.Range(0, pool.Count);
            var blessing = pool[index];
            pool.RemoveAt(index);
            AddOption(Describe(blessing)).onClick.AddListener(() => ApplyBlessing(blessing));
        }
        AddLeave();
    }

    private static string Describe(Blessing b)
    {
        var parts = new List<string>();
        if (b.MaxHP > 0f) parts.Add($"+{b.MaxHP * 100f:0}% Max HP");
        if (b.Damage > 0f) parts.Add($"+{b.Damage * 100f:0}% Damage");
        if (b.Defense > 0f) parts.Add($"+{b.Defense * 100f:0}% Defense");
        return $"{b.Name}\n<size=60%>Party: {string.Join(", ", parts)}</size>";
    }

    private void ApplyBlessing(Blessing b)
    {
        if (used) return;
        used = true;

        foreach (var member in PartyManager.Instance.ActiveMembers)
        {
            if (member == null) continue;
            var state = RunState.Current.GetCharacter(member.Data);
            state.SacrificeMaxHP += b.MaxHP;
            state.SacrificeDamage += b.Damage;
            state.SacrificeDefense += b.Defense;
            ItemEffects.RefreshMaxHP(member);
        }
        PartyManager.Instance.HealAllToFull();
        Close();
    }

    private void ChooseRevive()
    {
        if (used) return;
        SetVisible(false);
        Picker.Open(Theme.RevivePickerLabel, member =>
        {
            if (used || member == null) return;
            used = true;
            PartyManager.Instance.Revive(member);
            PartyManager.Instance.HealAllToFull();
            Close();
        }, () => SetVisible(true), null, true);
    }
}
