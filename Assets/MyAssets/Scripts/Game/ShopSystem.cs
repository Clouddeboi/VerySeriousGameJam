using System.Collections.Generic;
using UnityEngine;

public class ShopSystem : MonoBehaviour
{
    public ShopItemSO[] ShopPool;
    public CurrencySystem Currency;
    public RewardSystem RewardSystem; // reuse ApplyReward so purchase effects match reward effects exactly
    public ShopUI UI;

    [Header("Reroll")]
    public int ItemCount = 6;
    [Tooltip("Gold for the first reroll of a visit. A future Black Market should use a higher value.")]
    public int RerollBaseCost = 10;
    [Tooltip("Each reroll in the same visit costs this much more than the last (1 = flat).")]
    public float RerollCostMultiplier = 1.25f;

    private int rerollCount;
    private bool boughtFromCurrentStock;
    private bool blackMarket;
    public bool IsBlackMarket => blackMarket;

    [Header("Black Market (unique items of Epic rarity or above)")]
    public int BlackMarketItemCount = 3;
    [Tooltip("Base price per rarity: Common, Rare, Epic, Legendary, Mythic.")]
    public int[] BlackMarketBasePrices = { 40, 60, 90, 150, 250 };
    public int PhoenixTearBasePrice = 150;
    public float BlackMarketPriceMultiplier = 2f;
    public float BlackMarketRerollMultiplier = 2f;

    private ShopItemSO phoenixTear;

    public int RerollCost => Mathf.RoundToInt(RerollBaseCost * (blackMarket ? BlackMarketRerollMultiplier : 1f) * Mathf.Pow(RerollCostMultiplier, rerollCount));
    public bool CanReroll => !boughtFromCurrentStock && (blackMarket || (ShopPool != null && ShopPool.Length > 0)) && Currency.Gold >= RerollCost;

    public List<ShopItemSO> GenerateStock(int count = -1)
    {
        if (blackMarket) return GenerateBlackMarketStock();
        if (count < 0) count = ItemCount;
        var pool = new List<ShopItemSO>(ShopPool);
        var stock = new List<ShopItemSO>();

        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int index = Random.Range(0, pool.Count);
            stock.Add(pool[index]);
            pool.RemoveAt(index);
        }
        return stock;
    }

    public void OpenShop(System.Action onExit) => Open(false, onExit);

    public void OpenBlackMarket(System.Action onExit) => Open(true, onExit);

    private void Open(bool market, System.Action onExit)
    {
        blackMarket = market;
        rerollCount = 0;
        boughtFromCurrentStock = false;
        UI.Show(GenerateStock(), this, onExit);
    }

    // Phoenix Tear takes one slot while someone is dead; the rest are Epic+ items someone can still take
    private List<ShopItemSO> GenerateBlackMarketStock()
    {
        var stock = new List<ShopItemSO>();
        if (PartyManager.Instance.HasDeadMember())
        {
            if (phoenixTear == null)
            {
                var reward = ScriptableObject.CreateInstance<RewardData>();
                reward.DisplayName = "Phoenix Tear";
                reward.Type = RewardType.Revive;
                phoenixTear = ScriptableObject.CreateInstance<ShopItemSO>();
                phoenixTear.Reward = reward;
                phoenixTear.Price = Mathf.RoundToInt(PhoenixTearBasePrice * BlackMarketPriceMultiplier);
            }
            stock.Add(phoenixTear);
        }

        var pool = new List<UniqueItemSO>();
        if (RewardSystem.ItemPool != null)
            foreach (var item in RewardSystem.ItemPool)
                if (item != null && item.Rarity >= Rarity.Epic && ItemToggles.IsEnabled(item) && RewardSystem.AnyLivingMemberCanTake(item)) pool.Add(item);

        while (stock.Count < BlackMarketItemCount && pool.Count > 0)
        {
            int index = Random.Range(0, pool.Count);
            var item = pool[index];
            pool.RemoveAt(index);

            var reward = ScriptableObject.CreateInstance<RewardData>();
            reward.DisplayName = item.ItemName;
            reward.Icon = item.Icon;
            reward.Type = RewardType.Item;
            reward.Item = item;
            var entry = ScriptableObject.CreateInstance<ShopItemSO>();
            entry.Reward = reward;
            entry.Price = Mathf.RoundToInt(BlackMarketBasePrices[(int)item.Rarity] * BlackMarketPriceMultiplier);
            stock.Add(entry);
        }
        return stock;
    }

    // Charges and replaces the whole stock in one synchronous step, so a double click can't pay twice
    public List<ShopItemSO> TryReroll()
    {
        if (!CanReroll) return null;

        int cost = RerollCost;
        if (!Currency.SpendGold(cost)) return null;
        RunState.Current.ShopGoldSpent += cost;

        rerollCount++;
        Debug.Log($"[Shop] Rerolled for {cost} gold. Next reroll costs {RerollCost}.");
        return GenerateStock();
    }

    public bool CanAfford(ShopItemSO item) => Currency.Gold >= ItemEffects.ShopPrice(item.Price);

    // target is the chosen recipient for character-scoped rewards (null for party-wide ones)
    public bool TryPurchase(ShopItemSO item, PartyMember target = null)
    {
        int price = ItemEffects.ShopPrice(item.Price);
        if (!Currency.SpendGold(price))
        {
            Debug.Log($"[Shop] Not enough gold for {item.Reward.DisplayName} (costs {price}, have {Currency.Gold})");
            return false;
        }
        RunState.Current.ShopGoldSpent += price;

        RewardSystem.ApplyReward(item.Reward, target);
        boughtFromCurrentStock = true;
        AudioManager.Instance.PlayBuyItem();
        Debug.Log($"[Shop] Purchased {item.Reward.DisplayName} for {price} gold.");
        return true;
    }
}