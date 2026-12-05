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

    public int RerollCost => Mathf.RoundToInt(RerollBaseCost * Mathf.Pow(RerollCostMultiplier, rerollCount));
    public bool CanReroll => !boughtFromCurrentStock && ShopPool != null && ShopPool.Length > 0 && Currency.Gold >= RerollCost;

    public List<ShopItemSO> GenerateStock(int count = -1)
    {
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

    public void OpenShop(System.Action onExit)
    {
        Debug.Log($"[Shop] OpenShop called. Time: {Time.time}");
        rerollCount = 0;
        boughtFromCurrentStock = false;
        var stock = GenerateStock();
        UI.Show(stock, this, onExit);
        Debug.Log($"[Shop] UI.Show finished. Time: {Time.time}");
    }

    // Charges and replaces the whole stock in one synchronous step, so a double click can't pay twice
    public List<ShopItemSO> TryReroll()
    {
        if (!CanReroll) return null;

        int cost = RerollCost;
        if (!Currency.SpendGold(cost)) return null;

        rerollCount++;
        Debug.Log($"[Shop] Rerolled for {cost} gold. Next reroll costs {RerollCost}.");
        return GenerateStock();
    }

    public bool CanAfford(ShopItemSO item) => Currency.Gold >= item.Price;

    // target is the chosen recipient for character-scoped rewards (null for party-wide ones)
    public bool TryPurchase(ShopItemSO item, PartyMember target = null)
    {
        if (!Currency.SpendGold(item.Price))
        {
            Debug.Log($"[Shop] Not enough gold for {item.Reward.DisplayName} (costs {item.Price}, have {Currency.Gold})");
            return false;
        }

        RewardSystem.ApplyReward(item.Reward, target);
        boughtFromCurrentStock = true;
        AudioManager.Instance.PlayBuyItem();
        Debug.Log($"[Shop] Purchased {item.Reward.DisplayName} for {item.Price} gold.");
        return true;
    }
}