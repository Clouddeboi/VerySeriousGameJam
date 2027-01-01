using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ShopUI : MonoBehaviour
{
    public GameObject PanelRoot;
    public ShopItemButton[] ItemButtons;
    public TMP_Text GoldText;
    public UnityEngine.UI.Button ExitButton;
    public TransitionController Transition;

    private ShopSystem shop;
    private CurrencySystem currency;
    private System.Action pendingExit;
    private UnityEngine.UI.Button rerollButton;
    private TMP_Text rerollLabel;

    public void Show(List<ShopItemSO> stock, ShopSystem shopSystem, System.Action onExit)
    {
        shop = shopSystem;
        currency = shopSystem.Currency;
        pendingExit = onExit;

        PanelRoot.SetActive(true);
        RefreshGoldText();
        ShowStock(stock);
        EnsureRerollButton();
        RefreshReroll();

        ExitButton.onClick.RemoveAllListeners();
        ExitButton.onClick.AddListener(HandleExitClicked);
    }

    private void ShowStock(List<ShopItemSO> stock)
    {
        StopAllCoroutines();
        var reveals = new List<ItemReveal>();
        for (int i = 0; i < ItemButtons.Length; i++)
        {
            if (i < stock.Count)
            {
                ItemButtons[i].gameObject.SetActive(true);
                ItemButtons[i].Setup(stock[i], HandlePurchaseClicked, shop.IsBlackMarket);
                var r = stock[i].Reward;
                if (shop.IsBlackMarket && r.Type == RewardType.Item && r.Item != null) reveals.Add(ItemButtons[i].Reveal);
            }
            else
            {
                ItemButtons[i].gameObject.SetActive(false);
            }
        }

        if (reveals.Count == 0) return;
        var revealing = new HashSet<ItemReveal>(reveals);
        StartCoroutine(ItemReveal.Sequence(reveals, on =>
        {
            foreach (var b in ItemButtons)
                if (b.Reveal != null && revealing.Contains(b.Reveal)) b.Button.interactable = on;
        }));
    }

    // Built in code and styled by UITheme, so no scene setup is needed
    private void EnsureRerollButton()
    {
        if (rerollButton != null) return;

        var theme = UITheme.Instance;
        rerollButton = RuntimeUI.CreateButton(PanelRoot.transform, "", theme.RerollButtonSize,
            theme.RerollButtonColor, theme.RerollButtonFontSize, theme.RerollButtonSprite);
        rerollButton.name = "RerollButton";
        rerollLabel = rerollButton.GetComponentInChildren<TMP_Text>();
        RuntimeUI.Anchor(rerollButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), theme.RerollButtonOffset, theme.RerollButtonSize);
        rerollButton.onClick.AddListener(HandleRerollClicked);
    }

    private void RefreshReroll()
    {
        if (rerollButton == null) return;
        rerollLabel.text = string.Format(UITheme.Instance.RerollButtonLabel, shop.RerollCost);
        rerollButton.interactable = shop.CanReroll;
    }

    private void HandleRerollClicked()
    {
        var stock = shop.TryReroll();
        if (stock == null) return;

        ShowStock(stock);
        RefreshGoldText();
        RefreshReroll();
    }

    private void HandleExitClicked()
    {
        ExitButton.interactable = false;

        Transition.PlayTransitionOneWay(() =>
        {
            PanelRoot.SetActive(false);
            ExitButton.interactable = true;
            pendingExit?.Invoke();
        });
    }

    private void HandlePurchaseClicked(ShopItemSO item)
    {
        if (!shop.CanAfford(item)) return;

        // Pick the recipient first, so backing out never costs gold
        var reward = item.Reward;
        if (reward.Type == RewardType.Item)
            shop.RewardSystem.ChooseTarget(reward.DisplayName, member => CompletePurchase(item, member), null,
                member => ItemEffects.CanAdd(member.Data, reward.Item));
        else if (reward.Type == RewardType.Revive)
            shop.RewardSystem.ChooseTarget(reward.DisplayName, member => CompletePurchase(item, member), null, null, true);
        else if (reward.NeedsTarget)
            shop.RewardSystem.ChooseTarget(item.Reward, member => CompletePurchase(item, member));
        else
            CompletePurchase(item, null);
    }

    private void CompletePurchase(ShopItemSO item, PartyMember target)
    {
        bool success = shop.TryPurchase(item, target);
        if (success)
        {
            RefreshGoldText();
            RefreshReroll();
            foreach (var btn in ItemButtons)
                if (btn.CurrentItem == item) btn.SetPurchased();
        }
    }

    private void RefreshGoldText()
    {
        //GoldText.text = $"Gold: {currency.Gold}";
    }
}