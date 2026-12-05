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
        for (int i = 0; i < ChoiceButtons.Length; i++)
        {
            if (i < choices.Count)
            {
                ChoiceButtons[i].gameObject.SetActive(true);
                ChoiceButtons[i].Setup(choices[i], HandleChoice);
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