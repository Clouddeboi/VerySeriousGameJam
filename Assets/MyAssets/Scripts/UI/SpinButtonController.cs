using UnityEngine;
using UnityEngine.UI;

public class SpinButtonController : MonoBehaviour
{
    public Button SpinButton;
    public CombatStateMachine Combat;

    private Button skipButton;

    private void Start()
    {
        // The Image must raycast for hover, even while the button is disabled
        TooltipTarget.Attach(SpinButton.gameObject, () => new TooltipData
        {
            Description = Combat.CurrentTarget != null && !Combat.CurrentTarget.Health.IsDead
                ? "Spin the slots"
                : "Select an enemy"
        });
        BuildSkipButton();
    }

    // Built in code next to the spin button and styled by UITheme, so no scene setup is needed
    private void BuildSkipButton()
    {
        var theme = UITheme.Instance;
        var spin = (RectTransform)SpinButton.transform;
        skipButton = RuntimeUI.CreateButton(spin.parent, string.Format(theme.SkipTurnLabel, Combat.SkipTurnKey),
            theme.SkipTurnButtonSize, theme.SkipButtonColor, theme.SkipButtonFontSize, theme.SkipButtonSprite, UISound.Back);
        skipButton.name = "SkipTurnButton";
        var rt = (RectTransform)skipButton.transform;
        rt.anchorMin = spin.anchorMin;
        rt.anchorMax = spin.anchorMax;
        rt.pivot = spin.pivot;
        rt.anchoredPosition = spin.anchoredPosition + theme.SkipTurnButtonOffset;
        skipButton.onClick.AddListener(Combat.SkipTurn);
        TooltipTarget.Attach(skipButton.gameObject, () => new TooltipData
        {
            Title = "Skip Turn",
            Description = "Pass without attacking. Buffs and debuffs still tick down."
        });
    }

    private void Update()
    {
        SpinButton.interactable = Combat.CurrentState == CombatState.PlayerTurn;
        if (skipButton != null) skipButton.interactable = Combat.CanSkipTurn;
    }
}