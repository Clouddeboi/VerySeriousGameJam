using UnityEngine;
using TMPro;

public class EffectSlotUI : MonoBehaviour
{
    public SpriteRenderer IconRenderer;
    public TextMeshPro CountText;
    public EffectVisualSettings Settings;

    private ActiveEffect current;

    public void Show(ActiveEffect effect)
    {
        gameObject.SetActive(true);
        current = effect;

        IconRenderer.sprite = effect.Data.Icon;
        EnsureHover();
        IconRenderer.color = effect.Data.Icon != null
            ? (effect.Data.Category == EffectCategory.Buff ? Settings.BuffColor : Settings.DebuffColor)
            : Settings.NoIconColor;

        CountText.text = effect.StackCount > 1
            ? $"{effect.RemainingTurns}x{effect.StackCount}"
            : effect.RemainingTurns.ToString();

        CountText.color = Settings.TextColor;
    }

    // The icon is a world sprite, so hover needs a collider matching its cell
    private void EnsureHover()
    {
        var box = IconRenderer.GetComponent<BoxCollider2D>();
        if (box == null) box = IconRenderer.gameObject.AddComponent<BoxCollider2D>();
        if (IconRenderer.sprite != null) box.size = IconRenderer.sprite.bounds.size;
        WorldTooltipTarget.Attach(IconRenderer.gameObject, () => EffectTooltip.Build(current));
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}