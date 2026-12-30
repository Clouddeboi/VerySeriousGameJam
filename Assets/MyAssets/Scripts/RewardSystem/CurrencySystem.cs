using UnityEngine;
using System;

public class CurrencySystem : MonoBehaviour
{
    public int Gold { get; private set; }
    public event Action<int> OnGoldChanged;

    private void Awake() => ItemEffects.Currency = this;

    // Returns the gold actually added after item bonuses (Lucky Coin, Relic of Gousmont)
    public int AddGold(int amount)
    {
        amount = Mathf.RoundToInt(amount * (1f + ItemEffects.GoldBonus()));
        Gold += amount;
        Debug.Log($"[Currency] ({GetInstanceID()}) +{amount} gold -> {Gold} total");
        OnGoldChanged?.Invoke(Gold);
        return amount;
    }

    public bool SpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        Debug.Log($"[Currency] ({GetInstanceID()}) -{amount} gold -> {Gold} total");
        OnGoldChanged?.Invoke(Gold);
        return true;
    }

    public void UpdateText()
    {
        OnGoldChanged?.Invoke(Gold);
    }
}