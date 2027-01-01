using System.Collections.Generic;
using UnityEngine;

// All unique-item rules live here as plain static helpers. Items are stored per character in
// CharacterRunState, every bonus is computed from the owned items, so removing an item removes its effect.
// Percent bonuses from multiple copies add together.
public static class ItemEffects
{
    private static readonly List<EffectDataSO> chanceEffects = new List<EffectDataSO>();
    private static readonly List<float> chanceValues = new List<float>();

    private static void PlayTrigger(UniqueItemSO item, bool major = false)
    {
        AudioManager.Instance?.PlaySFX(item.TriggerSFX);
        ItemFeedback.Show(item, major);
    }

    // ---------- Ownership ----------

    public static List<UniqueItemSO> ItemsOf(Character c) => RunState.Current.GetCharacter(c).Items;

    public static int Count(Character c, UniqueItemSO item)
    {
        if (c == null || item == null) return 0;
        int n = 0;
        foreach (var i in ItemsOf(c)) if (i == item) n++;
        return n;
    }

    public static bool CanAdd(Character c, UniqueItemSO item) =>
        c != null && item != null && (item.MaxStack <= 0 || Count(c, item) < item.MaxStack);

    // One-time effects (reel weights) are applied here; stat bonuses are read live from the item list
    public static bool Add(Character c, UniqueItemSO item, SlotMachineSystem slots = null)
    {
        if (!CanAdd(c, item)) return false;
        ItemsOf(c).Add(item);
        Journal.DiscoverItem(item);
        ApplyReelWeights(c, item, slots, 1f);
        return true;
    }

    public static bool Remove(Character c, UniqueItemSO item, SlotMachineSystem slots = null)
    {
        if (c == null || item == null || !ItemsOf(c).Remove(item)) return false;
        ApplyReelWeights(c, item, slots, -1f);
        return true;
    }

    private static void ApplyReelWeights(Character c, UniqueItemSO item, SlotMachineSystem slots, float sign)
    {
        if (slots == null || item.Effects == null) return;
        foreach (var fx in item.Effects)
            if (fx.Type == ItemEffectType.ReelWeightBonus && fx.Modifier != null)
                slots.AdjustModifierWeight(fx.Modifier, fx.Value * sign, c);
    }

    // ---------- Stat queries ----------

    public static float Sum(Character c, ItemEffectType type)
    {
        if (c == null) return 0f;
        return SumItems(ItemsOf(c), type);
    }

    // For on/off effects that carry no Value in the item data (Cursed Dice, Fool's Necklace, ...)
    public static bool Has(Character c, ItemEffectType type)
        => c != null && SumItemsCount(ItemsOf(c), type) > 0;

    // Shows the activation of the holder's item with this effect type
    public static void Triggered(Character c, ItemEffectType type)
    {
        if (c == null) return;
        foreach (var item in ItemsOf(c))
            if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == type))
            {
                PlayTrigger(item);
                return;
            }
    }

    private static float SumItems(List<UniqueItemSO> items, ItemEffectType type)
    {
        float total = 0f;
        foreach (var item in items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == type) total += fx.Value;
        }
        return total;
    }

    private static float SumItemsValue2(List<UniqueItemSO> items, ItemEffectType type)
    {
        float total = 0f;
        foreach (var item in items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == type) total += fx.Value2;
        }
        return total;
    }

    public static int MaxHP(Character c)
    {
        var state = RunState.Current.GetCharacter(c);
        float pct = 1f + SumItems(state.Items, ItemEffectType.MaxHPPercent) + state.LeechHPFraction + state.RoomHPFraction + state.SacrificeMaxHP
            + state.EliteKills * SumItems(state.Items, ItemEffectType.StatsPerEliteKill)
            - state.BigKills * SumItemsValue2(state.Items, ItemEffectType.DamagePerBigKill);
        return Mathf.Max(1, Mathf.RoundToInt(c.MaxHP * Mathf.Max(0.1f, pct))) + state.MaxHPBonus;
    }

    private static BuffDebuffSystem combatBuffs;

    // Totem of Greed: every buff or debuff the holder receives adds one stack of its Greed buff
    private static void OnEffectReceived(Health target, EffectDataSO received)
    {
        if (combatBuffs == null || PartyManager.Instance == null || received == null) return;
        foreach (var m in PartyManager.Instance.ActiveMembers)
        {
            if (m == null || m.Health != target) continue;
            foreach (var item in ItemsOf(m.Data))
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                {
                    if (fx.Effect == null) continue;
                    if (fx.Type == ItemEffectType.GreedStacks && fx.Effect.EffectId != received.EffectId)
                        combatBuffs.ApplyEffect(target, fx.Effect);
                    else if (fx.Type == ItemEffectType.ExtraBuffOnBuff && received.Category == EffectCategory.Buff
                        && fx.Effect.EffectId != received.EffectId)
                        combatBuffs.ApplyEffect(target, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                }
            }
            return;
        }
    }

    // Cracked Mirror and Ring of Reversal: returns true when the debuff was redirected or turned into a buff
    private static bool InterceptDebuff(Health target, EffectDataSO debuff)
    {
        if (PartyManager.Instance == null) return false;
        foreach (var m in PartyManager.Instance.ActiveMembers)
        {
            if (m == null || m.Health != target || m.Data == null) continue;
            var items = ItemsOf(m.Data);

            foreach (var item in items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.ReflectDebuff && Random.value < fx.Chance)
                    {
                        var enemy = RandomLivingEnemy();
                        if (enemy == null) continue;
                        PlayTrigger(item);
                        combatBuffs.ApplyEffect(enemy.Health, debuff);
                        return true;
                    }
            }

            foreach (var item in items)
            {
                if (item == null || item.Effects == null) continue;
                float chance = 0f;
                var pool = new List<EffectDataSO>();
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.ReverseDebuff && fx.Effect != null)
                    {
                        chance = Mathf.Max(chance, fx.Chance);
                        pool.Add(fx.Effect);
                    }
                if (pool.Count == 0 || Random.value >= chance) continue;
                PlayTrigger(item);
                var buff = pool[Random.Range(0, pool.Count)];
                combatBuffs.ApplyEffect(target, buff, 1);
                return true;
            }
            return false;
        }
        return false;
    }

    public static float DamageMultiplier(Character c)
    {
        var state = RunState.Current.GetCharacter(c);
        float bonus = SumItems(state.Items, ItemEffectType.DamageBonus) + state.SacrificeDamage
            + state.DaggerStreak * SumItems(state.Items, ItemEffectType.DamagePerHitStreak)
            + state.BigKills * SumItems(state.Items, ItemEffectType.DamagePerBigKill)
            + state.EliteKills * SumItems(state.Items, ItemEffectType.StatsPerEliteKill)
            + state.SoulStacks * SumItems(state.Items, ItemEffectType.SoulStacks)
            + state.GamblerStacks * SumItems(state.Items, ItemEffectType.DamagePerNoJackpot)
            + state.AppleStacks * SumItems(state.Items, ItemEffectType.StatsOnJackpot);

        // Philosopher's Stone: per block of gold spent in shops
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.DamagePerShopGold && fx.Value2 > 0f)
                    bonus += fx.Value * Mathf.Floor(RunState.Current.ShopGoldSpent / fx.Value2);
        }
        return Mathf.Max(0f, c.DamageMultiplier + bonus);
    }

    public static bool IgnoresResistances(Character c)
        => Has(c, ItemEffectType.IgnoreResistances);

    public static float ElementEffectChanceBonus(Character c)
        => c == null ? 0f : Sum(c, ItemEffectType.ElementEffectChance);

    public static float Defense(Character c)
    {
        var runState = RunState.Current.GetCharacter(c);
        float defense = c.BaseDefense + Sum(c, ItemEffectType.DefenseBonus) + (runState?.SacrificeDefense ?? 0f)
            + (runState?.KilledEnemyTypes.Count ?? 0) * Sum(c, ItemEffectType.DefensePerUniqueKill)
            + (runState?.AppleStacks ?? 0) * Sum(c, ItemEffectType.StatsOnJackpot);
        // Crown of Battle: permanent Defense Down
        return defense * (1f - Mathf.Clamp01(Sum(c, ItemEffectType.DefenseReduction)));
    }

    public static CurrencySystem Currency;
    // Enemies of the current battle, set when combat starts
    public static List<EnemyAI> Enemies;

    private static EnemyAI RandomLivingEnemy(Health except = null)
    {
        if (Enemies == null) return null;
        var pool = new List<EnemyAI>();
        foreach (var e in Enemies)
            if (e != null && !e.Health.IsDead && e.Health != except) pool.Add(e);
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
    }

    // Bitter Tonic and Crown of Battle
    public static float HealReceivedMultiplier(Character c)
        => c == null ? 1f : Mathf.Max(0f, 1f + Sum(c, ItemEffectType.HealReceivedPercent));

    // Goblin's Purse and Dragon Scale: what the holder takes from an incoming hit of this element
    public static float DamageTakenMultiplier(Character c, ElementType element)
    {
        if (c == null) return 1f;
        float total = Sum(c, ItemEffectType.DamageTakenPercent);
        if (element != ElementType.None)
            foreach (var item in ItemsOf(c))
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.ElementDamageTaken && fx.Element == element) total += fx.Value;
            }
        return Mathf.Max(0f, 1f + total);
    }

    // Black Flame: fraction of an enemy hit that goes to the attacker instead of the holder
    public static float SplitDamageFraction(Character c)
        => c == null ? 0f : Mathf.Clamp01(Sum(c, ItemEffectType.SplitDamageTaken));

    // Eternal Flame: any living party member's copies boost Burn and Inferno ticks on enemies
    public static float TickDamageMultiplier(Health target, EffectDataSO data)
    {
        if (data == null || PartyManager.Instance == null) return 1f;
        if (!data.EffectId.StartsWith("effect_burn") && !data.EffectId.StartsWith("effect_inferno")) return 1f;
        float bonus = 0f;
        foreach (var m in PartyManager.Instance.ActiveMembers)
        {
            if (m == null || m.Data == null) continue;
            if (m.Health == target) return 1f;
            if (!m.Health.IsDead) bonus += Sum(m.Data, ItemEffectType.BurnDamageBonus);
        }
        return 1f + bonus;
    }

    // Thorn Armor: end of every round, never lethal
    public static void OnRoundEnd(PartyMember member)
    {
        if (member == null || member.Data == null || member.Health.IsDead) return;
        int thorn = Mathf.RoundToInt(Sum(member.Data, ItemEffectType.ThornDamage));
        if (thorn <= 0) return;
        member.Health.ApplyDamage(Mathf.Min(thorn, member.Health.CurrentHP - 1));
    }

    // Cricket: buffs the holder; the caller then spins again
    public static bool TryCricket(PartyMember member, BuffDebuffSystem buffs)
    {
        foreach (var item in ItemsOf(member.Data))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.RespinOnMiss)
                {
                    if (fx.Effect != null) buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                    return true;
                }
        }
        return false;
    }

    public static bool TryOuroboros(PartyMember member)
    {
        foreach (var item in ItemsOf(member.Data))
            if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.RespinOnKill))
            {
                PlayTrigger(item, true);
                return true;
            }
        return false;
    }

    // Re-applies max HP after items or kills change it, without healing the member
    public static void RefreshMaxHP(PartyMember member)
    {
        if (member == null || member.Data == null) return;
        member.Health.ChangeMaxHP(MaxHP(member.Data));
    }

    // Lucky Coin plus Relic of Gousmont from every holder; applies to the whole party's gold
    public static float GoldBonus()
    {
        float total = 0f;
        foreach (var state in RunState.Current.AllCharacters)
            total += SumItems(state.Items, ItemEffectType.GoldGainPercent) + state.RelicGoldBonus
                + state.BigKills * SumItems(state.Items, ItemEffectType.GoldPerBigKill);

        if (PartyManager.Instance != null)
            foreach (var member in PartyManager.Instance.ActiveMembers)
            {
                if (member == null || member.Data == null || member.Data.Passives == null) continue;
                foreach (var passive in member.Data.Passives)
                {
                    if (passive == null) continue;
                    foreach (var fx in passive.Effects)
                        if (fx != null && fx.Type == PassiveEffectType.GoldGainPercent)
                            total += fx.GoldGainPercent;
                }
            }
        return total;
    }

    // ---------- Economy and luck (party-wide) ----------

    private static float SumParty(ItemEffectType type)
    {
        float total = 0f;
        foreach (var state in RunState.Current.AllCharacters) total += SumItems(state.Items, type);
        return total;
    }

    // Rabbit's Foot: Rare+ item rarities get +1% weight per luck point
    public static float LuckMultiplier() => 1f + SumParty(ItemEffectType.Luck) / 100f;

    // Gambler's Hand
    public static int ShopPrice(int price)
        => Mathf.Max(1, Mathf.RoundToInt(price * (1f - Mathf.Clamp01(SumParty(ItemEffectType.ShopDiscount)))));

    // Golden Pickaxe: each copy cuts the chance by 15% of itself, so it never reaches 0
    public static float AmbushChanceMultiplier()
    {
        float multiplier = 1f;
        foreach (var state in RunState.Current.AllCharacters)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.AmbushReduction) multiplier *= 1f - Mathf.Clamp01(fx.Value);
            }
        return multiplier;
    }

    public static void OnAmbushAvoided()
    {
        float gold = SumItemsValue2Party(ItemEffectType.AmbushReduction);
        if (gold > 0f && Currency != null) Currency.AddGold(Mathf.RoundToInt(gold));
    }

    public static void OnRoomCompleted()
    {
        float gold = SumParty(ItemEffectType.GoldOnRoomClear);
        if (gold > 0f && Currency != null) Currency.AddGold(Mathf.RoundToInt(gold));
    }

    // Mimic: one roll for the whole party
    public static bool RollMimic() => Random.value < SumPartyChance(ItemEffectType.DuplicateReward);

    private static float SumItemsValue2Party(ItemEffectType type)
    {
        float total = 0f;
        foreach (var state in RunState.Current.AllCharacters) total += SumItemsValue2(state.Items, type);
        return total;
    }

    private static float SumPartyChance(ItemEffectType type)
    {
        float total = 0f;
        foreach (var state in RunState.Current.AllCharacters)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects) if (fx.Type == type) total += fx.Chance;
            }
        return total;
    }

    // Light Feather: enemy attacks on the holder can miss; Bosses and Mini-Bosses ignore it
    public static bool RollDodge(Character owner, EnemyAI attacker)
    {
        if (owner == null || attacker == null) return false;
        if (attacker.Tier == EnemyTier.Boss || attacker.Tier == EnemyTier.MiniBoss) return false;
        return Random.value < Sum(owner, ItemEffectType.Dodge);
    }

    // Crown of Wrath: OHKO also works on Elites and Mini-Bosses; Bosses take Value of their max HP instead
    public static float OneShotBossFraction(Character owner)
        => owner == null ? 0f : MaxItems(ItemsOf(owner), ItemEffectType.OneShotAffectsBig);

    // ---------- Extra spins ----------

    // Spins a party member makes outside their own turn (Vengeful Soul, Angel's Tear). Target null = random enemy.
    public struct Reaction { public PartyMember Who; public EnemyAI Target; }
    public static readonly List<Reaction> Reactions = new List<Reaction>();

    private static PartyMember FindMember(Character c)
    {
        if (PartyManager.Instance == null) return null;
        foreach (var m in PartyManager.Instance.ActiveMembers)
            if (m != null && m.Data == c) return m;
        return null;
    }

    // Unlucky Charm: Confusion self-damage hits a random living enemy instead
    public static Health ConfusionTarget(Character owner)
    {
        if (owner == null || !Has(owner, ItemEffectType.ConfusionHurtsEnemy)) return null;
        return RandomLivingEnemy()?.Health;
    }

    // Celestial Compass, Dice of Madness and God Slayer: true when the attack should spin again
    public static bool TryExtraSpin(PartyMember member, ElementType element, EnemyAI target)
    {
        if (member == null || member.Data == null || target == null || target.Health.IsDead) return false;
        var state = RunState.Current.GetCharacter(member.Data);
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                bool hit = false;
                if (fx.Type == ItemEffectType.RespinOnElement) hit = fx.Element == element;
                else if (fx.Type == ItemEffectType.RespinChance) hit = Random.value < fx.Chance;
                else if (fx.Type == ItemEffectType.RespinOnBoss && target.Tier == EnemyTier.Boss && !state.GodSlayerUsed)
                {
                    state.GodSlayerUsed = true;
                    hit = true;
                }
                if (!hit) continue;
                PlayTrigger(item);
                return true;
            }
        }
        return false;
    }

    // Gambler's Eye and Forbidden Apple: counted once per spin of the holder
    public static void OnSpinResolved(PartyMember member, bool jackpot)
    {
        if (member == null || member.Data == null) return;
        var state = RunState.Current.GetCharacter(member.Data);
        state.GamblerStacks = jackpot ? 0 : state.GamblerStacks + 1;
        if (jackpot && SumItems(state.Items, ItemEffectType.StatsOnJackpot) > 0f) state.AppleStacks++;
    }

    // ---------- Combat hooks ----------

    // Called once when combat starts: clears per-battle state and applies start-of-battle buffs
    public static void OnCombatStart(PartyMember member, BuffDebuffSystem buffs)
    {
        var state = RunState.Current.GetCharacter(member.Data);
        combatBuffs = buffs;
        buffs.OnEffectReceived -= OnEffectReceived;
        buffs.OnEffectReceived += OnEffectReceived;
        buffs.InterceptDebuff = InterceptDebuff;
        state.DaggerStreak = 0;
        state.PendingOHKO = 0;
        state.SoulStacks = 0;
        state.LocketUsed = false;
        state.GodSlayerUsed = false;
        state.AppleStacks = 0;
        Reactions.Clear();

        if (member.Health.IsDead) return;
        bool bigFight = Enemies != null && Enemies.Exists(e => e != null && (e.Tier == EnemyTier.Boss || e.Tier == EnemyTier.MiniBoss));
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.DamageAllOnCombatStart && Enemies != null)
                {
                    // Never lethal here, so combat always starts with a valid target
                    int dmg = Mathf.Max(1, Mathf.RoundToInt(member.Health.MaxHP * fx.Value));
                    foreach (var e in Enemies)
                        if (e != null && !e.Health.IsDead) e.Health.ApplyDamage(Mathf.Min(dmg, e.Health.CurrentHP - 1));
                    PlayTrigger(item);
                }
                else if (fx.Type == ItemEffectType.PartyBuffOnBigRoom && fx.Effect != null && bigFight)
                {
                    foreach (var ally in PartyManager.Instance.ActiveMembers)
                        if (ally != null && !ally.Health.IsDead)
                            buffs.ApplyEffect(ally.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
        }
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.BuffOnCombatStart && fx.Effect != null)
                {
                    buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
                else if (fx.Type == ItemEffectType.PartyBuffOnCombatStart && fx.Effect != null)
                {
                    foreach (var ally in PartyManager.Instance.ActiveMembers)
                        if (ally != null && !ally.Health.IsDead)
                            buffs.ApplyEffect(ally.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
        }
    }

    // Called when a room is entered: Atlas growth plus the Guardian's and Paladin's amulets
    public static void OnRoomEnter(BuffDebuffSystem buffs)
    {
        var members = PartyManager.Instance.ActiveMembers;
        foreach (var member in members)
        {
            if (member == null || member.Health.IsDead) continue;
            var state = RunState.Current.GetCharacter(member.Data);
            bool grew = false;
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                {
                    if (fx.Type == ItemEffectType.MaxHPPerRoom)
                    {
                        state.RoomHPFraction += fx.Value;
                        grew = true;
                    }
                    else if (fx.Type == ItemEffectType.RoomEnterBuff)
                    {
                        var ally = fx.Value2 > 0.5f ? LowestHPPercent(members) : LowestDefense(members);
                        if (ally == null) continue;
                        if (fx.Effect != null) buffs.ApplyEffect(ally.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                        if (fx.Value > 0f) ally.Health.Heal(Mathf.RoundToInt(fx.Value));
                        PlayTrigger(item);
                    }
                }
            }
            if (grew)
            {
                RefreshMaxHP(member);
                foreach (var item in state.Items)
                    if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.MaxHPPerRoom))
                        PlayTrigger(item);
            }
        }
    }

    private static PartyMember LowestDefense(IEnumerable<PartyMember> members)
    {
        PartyMember best = null;
        float min = float.MaxValue;
        foreach (var m in members)
        {
            if (m == null || m.Health.IsDead) continue;
            float d = Defense(m.Data);
            if (d < min) { min = d; best = m; }
        }
        return best;
    }

    private static PartyMember LowestHPPercent(IEnumerable<PartyMember> members)
    {
        PartyMember best = null;
        float min = float.MaxValue;
        foreach (var m in members)
        {
            if (m == null || m.Health.IsDead) continue;
            float p = (float)m.Health.CurrentHP / Mathf.Max(1, m.Health.MaxHP);
            if (p < min) { min = p; best = m; }
        }
        return best;
    }

    // Adjusts a freshly built attack: damage bonuses, lifesteal, poison spread and the Totem's one shot
    public static void ModifyAttack(ref Attack attack, EnemyAI target)
    {
        var owner = attack.Owner;
        if (owner == null) return;

        var state = RunState.Current.GetCharacter(owner);
        float damage = 1f;
        if (target != null && target.Tier != EnemyTier.Normal)
            damage += SumItems(state.Items, ItemEffectType.DamageVsEliteAndBoss);

        if (target != null && target.Data != null && target.Data.Types != null)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                {
                    if (fx.Type != ItemEffectType.DamageVsEnemyType || string.IsNullOrEmpty(fx.EnemyTypeName)) continue;
                    foreach (var t in target.Data.Types)
                        if (t != null && string.Equals(t.TypeName, fx.EnemyTypeName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            damage += fx.Value;
                            break;
                        }
                }
            }

        if (attack.Element != null)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.ElementDamage && fx.Element == attack.Element.Type) damage += fx.Value;
            }

        var appliedEffect = AppliedEffect(attack);
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.PoisonSpread || fx.Effect == null || appliedEffect == null) continue;
                if (appliedEffect.EffectId != fx.Effect.EffectId) continue;

                attack.Spreads = true;
                float spread = fx.Modifier != null ? fx.Modifier.SpreadDamagePercent : 0.5f;
                attack.SpreadDamagePercent = Mathf.Max(attack.SpreadDamagePercent, spread);
                damage += fx.Value;
                PlayTrigger(item);
            }
        }

        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null || attack.Element == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.ReplaceElementEffect && fx.Effect != null
                    && fx.Element == attack.Element.Type && attack.ElementEffectOverride == null)
                {
                    attack.ElementEffectOverride = fx.Effect;
                    PlayTrigger(item);
                }
        }

        if (attack.LifestealPercent > 0f) attack.LifestealPercent += SumItems(state.Items, ItemEffectType.LifestealAttackBonus);
        if (attack.IsHealAttack && Has(owner, ItemEffectType.HealAttackBonus))
        {
            attack.LifestealPercent *= 1f + SumItems(state.Items, ItemEffectType.HealAttackBonus);
            Triggered(owner, ItemEffectType.HealAttackBonus);
        }
        attack.LifestealPercent += SumItems(state.Items, ItemEffectType.LifestealOnHit);

        if (attack.IsRapid)
        {
            damage += SumItems(state.Items, ItemEffectType.DamageOnRapidAttacks);
            int rapidHits = Mathf.RoundToInt(MaxItems(state.Items, ItemEffectType.RapidHitCount));
            if (rapidHits > attack.HitCount) attack.HitCount = rapidHits;
        }
        if (attack.IsCrit) damage += SumItems(state.Items, ItemEffectType.DamageOnCritAttacks);

        // Broken Crown: per 10% of the holder's HP missing
        float perMissing = SumItems(state.Items, ItemEffectType.DamagePerMissingHP);
        if (perMissing > 0f && attack.Source != null)
        {
            float missingTens = (1f - (float)attack.Source.CurrentHP / Mathf.Max(1, attack.Source.MaxHP)) * 10f;
            damage += perMissing * Mathf.Floor(missingTens + 0.0001f);
        }

        // Ledger: per block of gold currently held
        if (Currency != null)
            foreach (var item in state.Items)
            {
                if (item == null || item.Effects == null) continue;
                foreach (var fx in item.Effects)
                    if (fx.Type == ItemEffectType.DamagePerGold && fx.Value2 > 0f)
                        damage += fx.Value * Mathf.Floor(Currency.Gold / fx.Value2);
            }

        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type == ItemEffectType.DamageWithWeapons && attack.Weapon != null && ListContains(fx.EnemyTypeName, attack.Weapon.DisplayName))
                    damage += fx.Value;
                else if (fx.Type == ItemEffectType.VersusWet && target != null && combatBuffs != null && combatBuffs.HasEffectId(target.Health, "effect_wet"))
                    damage += fx.Value;
                else if (fx.Type == ItemEffectType.ElementAlwaysSpreads && attack.Element != null && attack.Element.Type == fx.Element)
                {
                    attack.Spreads = true;
                    attack.SpreadDamagePercent = Mathf.Max(attack.SpreadDamagePercent, 0.5f);
                }
            }
        }
        if (damage != 1f) attack.BaseDamage = Mathf.RoundToInt(attack.BaseDamage * damage);

        if (!attack.Misses && state.PendingOHKO > 0)
        {
            attack.OneShot = true;
            state.PendingOHKO--;
            foreach (var item in state.Items)
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.OHKOAfterMiss))
                    PlayTrigger(item);
        }
    }

    private static float MaxItems(List<UniqueItemSO> items, ItemEffectType type)
    {
        float best = 0f;
        foreach (var item in items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == type) best = Mathf.Max(best, fx.Value);
        }
        return best;
    }

    private static bool ListContains(string commaList, string name)
    {
        if (string.IsNullOrEmpty(commaList) || string.IsNullOrEmpty(name)) return false;
        foreach (var part in commaList.Split(','))
            if (string.Equals(part.Trim(), name, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private static EffectDataSO AppliedEffect(Attack attack)
    {
        var element = attack.Element;
        if (element == null || element.AppliesEffectToAttacker) return null;
        return attack.ElementEffectOverride != null && element.AppliedEffect != null
            ? attack.ElementEffectOverride
            : element.AppliedEffect;
    }

    // Once per hit that connects: Cold Rocks, Moldy Bread and similar. Chances of the same effect add together.
    public static void RollOnHitEffects(Attack attack, Health target, BuffDebuffSystem buffs)
    {
        if (attack.Owner == null || attack.Misses || target == null || target.IsDead) return;

        chanceEffects.Clear();
        chanceValues.Clear();
        foreach (var item in ItemsOf(attack.Owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.ApplyEffectOnHit || fx.Effect == null) continue;
                int index = chanceEffects.IndexOf(fx.Effect);
                if (index < 0) { chanceEffects.Add(fx.Effect); chanceValues.Add(fx.Chance); }
                else chanceValues[index] += fx.Chance;
            }
        }

        for (int i = 0; i < chanceEffects.Count; i++)
        {
            if (Random.value >= chanceValues[i]) continue;
            buffs.ApplyEffect(target, chanceEffects[i]);
            foreach (var item in ItemsOf(attack.Owner))
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects,
                    e => e.Type == ItemEffectType.ApplyEffectOnHit && e.Effect == chanceEffects[i]))
                    PlayTrigger(item);
        }
    }

    // Once per hit that connects: element and status based item triggers
    public static void RollOnHitExtras(Attack attack, Health target, BuffDebuffSystem buffs)
    {
        if (attack.Owner == null || attack.Misses || target == null || target.IsDead) return;

        foreach (var item in ItemsOf(attack.Owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (target.IsDead) return;
                bool hasEffect = fx.Effect != null && buffs.HasEffectId(target, fx.Effect.EffectId);
                switch (fx.Type)
                {
                    case ItemEffectType.ApplyEffectOnElementHit:
                        if (fx.Effect == null || attack.Element == null || attack.Element.Type != fx.Element) break;
                        if (fx.Value2 > 0f && !buffs.HasEffectId(target, "effect_wet")) break;
                        if (Random.value >= fx.Chance) break;
                        buffs.ApplyEffect(target, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                        PlayTrigger(item);
                        break;

                    case ItemEffectType.VersusWet:
                        if (fx.Effect == null || !buffs.HasEffectId(target, "effect_wet") || Random.value >= fx.Chance) break;
                        buffs.ApplyEffect(target, fx.Effect);
                        PlayTrigger(item);
                        break;

                    case ItemEffectType.ExtendOnHit:
                        if (!hasEffect) break;
                        buffs.ApplyEffect(target, fx.Effect, fx.Duration > 0 ? fx.Duration : 1);
                        PlayTrigger(item);
                        break;

                    case ItemEffectType.SpreadEffectOnHit:
                        if (!hasEffect || Random.value >= fx.Chance) break;
                        var other = RandomLivingEnemy(target);
                        if (other == null) break;
                        buffs.ApplyEffect(other.Health, fx.Effect);
                        PlayTrigger(item);
                        break;

                    case ItemEffectType.ExecuteBelowHP:
                        var execTarget = target.GetComponent<EnemyAI>();
                        if (execTarget == null || execTarget.Tier == EnemyTier.Boss) break;
                        if ((float)target.CurrentHP / Mathf.Max(1, target.MaxHP) >= fx.Value) break;
                        target.ApplyDamage(target.CurrentHP);
                        PlayTrigger(item);
                        break;

                    case ItemEffectType.HealOnElementHit:
                        if (attack.Element == null || attack.Element.Type != fx.Element || attack.Source == null) break;
                        attack.Source.Heal(Mathf.Max(1, Mathf.RoundToInt(attack.Source.MaxHP * fx.Value)));
                        PlayTrigger(item);
                        break;
                }
            }
        }
    }

    // Once per attack that connects: Fat Hungry Toad steals the target's buffs and bites for extra damage
    public static void RollStealBuffs(Attack attack, Health target, BuffDebuffSystem buffs)
    {
        if (attack.Owner == null || attack.Source == null || attack.Misses || target == null || target.IsDead) return;

        foreach (var item in ItemsOf(attack.Owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.StealBuffs || Random.value >= fx.Chance) continue;
                buffs.StealBuffs(target, attack.Source);
                PlayTrigger(item);
                int extra = Mathf.Max(1, Mathf.RoundToInt(attack.Source.MaxHP * fx.Value));
                target.ApplyDamage(extra);
                if (target.IsDead) return;
            }
        }
    }

    // Crucifix and Lightning in a Bottle: called when an enemy's hit lands on the holder
    public static void OnHitTaken(Character owner, Health attacker, BuffDebuffSystem buffs, ElementType element = ElementType.None)
    {
        if (owner != null)
        {
            // Soul Vial: being hit loses stacks
            var holder = RunState.Current.GetCharacter(owner);
            float lost = SumItemsValue2(holder.Items, ItemEffectType.SoulStacks);
            if (lost > 0f) holder.SoulStacks = Mathf.Max(0, holder.SoulStacks - Mathf.RoundToInt(lost));

            // Vengeful Soul: hit by an element the holder is weak to, the holder spins back (queued; dead holders are skipped later)
            if (attacker != null && element != ElementType.None && Has(owner, ItemEffectType.RespinWhenHitWeak)
                && owner.GetElementalResponse(element) == ElementalResponse.Weak)
            {
                var enemyAI = attacker.GetComponent<EnemyAI>();
                var holderMember = FindMember(owner);
                if (enemyAI != null && holderMember != null)
                {
                    Reactions.Add(new Reaction { Who = holderMember, Target = enemyAI });
                    Triggered(owner, ItemEffectType.RespinWhenHitWeak);
                }
            }
        }
        if (owner == null || attacker == null || attacker.IsDead) return;
        var state = RunState.Current.GetCharacter(owner);
        var enemy = attacker.GetComponent<EnemyAI>();
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (attacker.IsDead) return;
                if (fx.Type == ItemEffectType.ApplyEffectWhenHit && fx.Effect != null && Random.value < fx.Chance)
                {
                    buffs.ApplyEffect(attacker, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(item);
                }
                else if (fx.Type == ItemEffectType.SmiteWhenHit && Random.value < fx.Chance)
                {
                    if (enemy != null && (enemy.Tier == EnemyTier.Boss || enemy.Tier == EnemyTier.MiniBoss)) continue;
                    attacker.ApplyDamage(attacker.CurrentHP);
                    PlayTrigger(item);
                }
            }
        }
    }

    // Phoenix Egg: revives the holder at full HP with the item's buffs and consumes one egg
    public static bool TryRevive(PartyMember member, BuffDebuffSystem buffs)
    {
        if (member == null || member.Data == null) return false;
        var state = RunState.Current.GetCharacter(member.Data);

        // Holy Locket: survives lethal damage at 1 HP, once per battle
        if (!state.LocketUsed)
            foreach (var locket in state.Items)
            {
                if (locket == null || locket.Effects == null) continue;
                foreach (var fx in locket.Effects)
                {
                    if (fx.Type != ItemEffectType.SurviveLethal) continue;
                    state.LocketUsed = true;
                    member.Health.Revive(0, 0f);
                    if (fx.Effect != null) buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                    PlayTrigger(locket);
                    return true;
                }
            }

        UniqueItemSO egg = null;
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.ReviveOnDeath) { egg = item; break; }
            if (egg != null) break;
        }
        if (egg == null) return false;

        state.Items.Remove(egg);
        member.Health.Revive(0);
        member.OnRevived();
        foreach (var fx in egg.Effects)
            if (fx.Type == ItemEffectType.ReviveOnDeath && fx.Effect != null)
                buffs.ApplyEffect(member.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
        PlayTrigger(egg);
        return true;
    }

    // Widow's Veil and Angel's Tear: called once when a party member has died for good
    public static void OnMemberDied(PartyMember dead, BuffDebuffSystem buffs)
    {
        if (dead == null || PartyManager.Instance == null) return;
        foreach (var holder in new List<PartyMember>(PartyManager.Instance.ActiveMembers))
        {
            if (holder == null || holder.Data == null) continue;
            if (holder != dead && holder.Health.IsDead) continue;
            var items = ItemsOf(holder.Data);
            foreach (var item in new List<UniqueItemSO>(items))
            {
                if (item == null || item.Effects == null) continue;
                bool used = false;
                foreach (var fx in item.Effects)
                {
                    if (fx.Type == ItemEffectType.PartyReactOnDeath)
                    {
                        foreach (var ally in PartyManager.Instance.ActiveMembers)
                        {
                            if (ally == null || ally.Health.IsDead) continue;
                            if (fx.Effect != null) buffs.ApplyEffect(ally.Health, fx.Effect, fx.Duration > 0 ? fx.Duration : -1);
                            ally.Health.Heal(Mathf.Max(1, Mathf.RoundToInt(ally.Health.MaxHP * fx.Value)));
                        }
                        used = true;
                    }
                    else if (fx.Type == ItemEffectType.ReviveAllyOnDeath && holder != dead && dead.Health.IsDead)
                    {
                        dead.Health.Revive(0, 0f);
                        dead.OnRevived();
                        Reactions.Add(new Reaction { Who = dead, Target = null });
                        used = true;
                    }
                }
                if (!used) continue;
                PlayTrigger(item);
                items.Remove(item);
            }
        }
    }

    // Once per enemy hit on this character: returns the fraction of the damage to reflect (Rose)
    public static float RollReflect(Character owner)
    {
        if (owner == null) return 0f;
        float reflected = 0f;
        foreach (var item in ItemsOf(owner))
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.ReflectDamage && Random.value < fx.Chance)
                {
                    reflected += fx.Value;
                    PlayTrigger(item);
                }
        }
        return Mathf.Clamp01(reflected);
    }

    // After a player attack resolves: dagger streak, totem charge, and kill rewards (Leeches, Relic)
    public static void OnAttackResolved(PartyMember attacker, bool wasMiss, EnemyAI killed)
    {
        if (attacker == null || attacker.Data == null) return;
        var state = RunState.Current.GetCharacter(attacker.Data);

        if (wasMiss)
        {
            state.DaggerStreak = 0;
            if (SumItemsCount(state.Items, ItemEffectType.OHKOAfterMiss) > 0) state.PendingOHKO++;
        }
        else
        {
            state.DaggerStreak++;
        }

        if (killed == null) return;

        bool big = killed.Tier != EnemyTier.Normal;
        if (big) state.BigKills++;
        if (big)
            foreach (var item in state.Items)
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.GoldPerBigKill))
                    PlayTrigger(item, true);
        if (killed.Tier == EnemyTier.Elite) state.EliteKills++;
        if (killed.Data != null) state.KilledEnemyTypes.Add(killed.Data.name);

        float souls = SumItems(state.Items, ItemEffectType.SoulStacks);
        if (souls > 0f) state.SoulStacks++;

        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
                if (fx.Type == ItemEffectType.HealPartyOnKill)
                {
                    foreach (var ally in PartyManager.Instance.ActiveMembers)
                        if (ally != null && !ally.Health.IsDead)
                            ally.Health.Heal(Mathf.Max(1, Mathf.RoundToInt(ally.Health.MaxHP * fx.Value)), true);
                    PlayTrigger(item, true);
                }
        }

        float leech = SumItems(state.Items, ItemEffectType.MaxHPPerKill);
        if (leech > 0f) state.LeechHPFraction += leech;
        if (leech > 0f || big)
        {
            RefreshMaxHP(attacker);
            foreach (var item in state.Items)
                if (item != null && item.Effects != null && System.Array.Exists(item.Effects, e => e.Type == ItemEffectType.MaxHPPerKill))
                                    PlayTrigger(item, true);
        }

        // Each 300% of gold earned from the relic cuts its per-kill gain by a third, but never to 0
        float scale = Mathf.Pow(2f / 3f, Mathf.Floor(state.RelicGoldBonus / 3f));
        foreach (var item in state.Items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects)
            {
                if (fx.Type != ItemEffectType.GoldPerKill) continue;
                float perKill = killed.Tier == EnemyTier.Boss ? fx.Value3
                    : killed.Tier == EnemyTier.Normal ? fx.Value : fx.Value2;
                state.RelicGoldBonus += perKill * scale;
                                PlayTrigger(item, true);
            }
        }
    }

    private static int SumItemsCount(List<UniqueItemSO> items, ItemEffectType type)
    {
        int n = 0;
        foreach (var item in items)
        {
            if (item == null || item.Effects == null) continue;
            foreach (var fx in item.Effects) if (fx.Type == type) n++;
        }
        return n;
    }
}
