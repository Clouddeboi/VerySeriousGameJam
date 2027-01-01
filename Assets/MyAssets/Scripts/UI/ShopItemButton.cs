using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemButton : MonoBehaviour
{
    public TMP_Text NameText;
    public TMP_Text PriceText;
    public Button Button;
    public Image ButtonImage;

    public ShopItemSO CurrentItem { get; private set; }
    private Action<ShopItemSO> onClick;

    public ItemReveal Reveal { get; private set; }

    public void Setup(ShopItemSO item, Action<ShopItemSO> callback, bool reveal = false)
    {
        CurrentItem = item;
        onClick = callback;
        NameText.text = item.Reward.Type == RewardType.Item && item.Reward.Item != null
            ? UITheme.Instance.ItemTitle(item.Reward.DisplayName, item.Reward.Item.Rarity, UITheme.Instance.ShopItemNameSize)
            : item.Reward.DisplayName;
        Reveal = ItemReveal.For(ButtonImage, NameText, PriceText);
        if (reveal && item.Reward.Type == RewardType.Item && item.Reward.Item != null) Reveal.Show(item.Reward.Item.Rarity);
        else Reveal.Hide();
        int price = ItemEffects.ShopPrice(item.Price);
        PriceText.text = $"{price}g";
        TooltipTarget.Attach(gameObject, () =>
        {
            var tip = RewardChoiceButton.RewardTip(item.Reward);
            tip.Values = string.IsNullOrEmpty(tip.Values) ? $"Price: {price}g" : $"{tip.Values}\nPrice: {price}g";
            return tip;
        });

        if (item.Reward.Icon != null)
            ButtonImage.sprite = item.Reward.Icon;

        Button.interactable = true;
        Button.onClick.RemoveAllListeners();
        Button.onClick.AddListener(() => onClick?.Invoke(CurrentItem));
    }

    public void SetPurchased()
    {
        Button.interactable = false;
        PriceText.text = "Sold";
    }
}