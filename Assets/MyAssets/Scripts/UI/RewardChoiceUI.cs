using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class RewardChoiceUI : MonoBehaviour
{
    public GameObject PanelRoot;
    public RewardChoiceButton[] ChoiceButtons;

    private Action<RewardData> onChosen;
    private Action onSkipped;
    private bool resolved;

    private TMP_Text goldText;
    private UnityEngine.UI.Button skipButton;
    public void Show(List<RewardData> choices, int goldEarned, Action<RewardData> onChosenCallback, Action onSkippedCallback)
    {
        onChosen = onChosenCallback;
        onSkipped = onSkippedCallback;
        resolved = false;
        PanelRoot.SetActive(true);
        ShowGold(goldEarned);
        EnsureSkipButton();
        StopAllCoroutines();
        for (int i = 0; i < ChoiceButtons.Length; i++)
        {
            if (i < choices.Count)
            {
                ChoiceButtons[i].gameObject.SetActive(true);
                ChoiceButtons[i].Setup(choices[i], HandleChoice);
                ChoiceButtons[i].Button.interactable = true;
            }
            else
            {
                ChoiceButtons[i].gameObject.SetActive(false);
            }
        }
    }

    // Built in code so no scene setup is needed
    private void ShowGold(int amount)
    {
        if (goldText == null)
        {
            goldText = RuntimeUI.CreateText((RectTransform)PanelRoot.transform, "", 44f, TextAlignmentOptions.Center);
            goldText.name = "GoldEarned";
            RuntimeUI.Anchor(goldText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 70f));
        }

        goldText.gameObject.SetActive(amount > 0);
        goldText.text = $"+{amount} Gold";
    }

    public void Reopen()
    {
        resolved = false;
        PanelRoot.SetActive(true);
    }

    // Same panel and buttons as power-up rewards, filled with unique items instead
    public void ShowItems(List<UniqueItemSO> items, Action<UniqueItemSO> onItemChosen, Action onSkippedCallback)
    {
        onSkipped = onSkippedCallback;
        resolved = false;
        PanelRoot.SetActive(true);
        if (goldText != null) goldText.gameObject.SetActive(false);
        EnsureSkipButton();
        StopAllCoroutines();
        for (int i = 0; i < ChoiceButtons.Length; i++)
        {
            bool has = i < items.Count;
            ChoiceButtons[i].gameObject.SetActive(has);
            if (!has) continue;
            ChoiceButtons[i].SetupItem(items[i], item =>
            {
                if (resolved) return;
                resolved = true;
                PanelRoot.SetActive(false);
                onItemChosen?.Invoke(item);
            });
        }

        var reveals = new List<ItemReveal>();
        for (int i = 0; i < items.Count && i < ChoiceButtons.Length; i++) reveals.Add(ChoiceButtons[i].Reveal);
        StartCoroutine(ItemReveal.Sequence(reveals, on =>
        {
            foreach (var b in ChoiceButtons) b.Button.interactable = on;
        }));
    }

    // Built in code and styled by UITheme, so no scene setup is needed
    private void EnsureSkipButton()
    {
        if (skipButton != null) return;

        var theme = UITheme.Instance;
        skipButton = RuntimeUI.CreateButton(PanelRoot.transform, theme.SkipButtonLabel, theme.SkipButtonSize,
            theme.SkipButtonColor, theme.SkipButtonFontSize, theme.SkipButtonSprite, UISound.Back);
        skipButton.name = "SkipRewardsButton";
        RuntimeUI.Anchor(skipButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), theme.SkipButtonOffset, theme.SkipButtonSize);
        skipButton.onClick.AddListener(HandleSkip);
    }

    private void HandleSkip()
    {
        if (resolved) return;
        resolved = true;
        PanelRoot.SetActive(false);
        onSkipped?.Invoke();
    }

    private void HandleChoice(RewardData reward)
    {
        if (resolved) return;
        resolved = true;
        PanelRoot.SetActive(false);
        onChosen?.Invoke(reward);
    }
}