using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RewardChoiceButton : MonoBehaviour
{
    public TMP_Text NameText;
    public Button Button;
    public Image ButtonImage;

    private RewardData reward;
    private Action<RewardData> onClick;
    private Image border;
    private Outline outline;

    public void Setup(RewardData data, Action<RewardData> callback)
    {
        reward = data;
        onClick = callback;
        NameText.text = data.DisplayName;
        SetBorder(null);

        if (data.Icon != null)
            ButtonImage.sprite = data.Icon;

        Button.onClick.RemoveAllListeners();
        Button.onClick.AddListener(() => onClick?.Invoke(reward));
    }

    public void SetupItem(UniqueItemSO item, Action<UniqueItemSO> callback)
    {
        var theme = UITheme.Instance;
        NameText.text = $"{item.ItemName}\n<size={theme.ItemEffectTextPercent:0}%>{item.EffectDescription}</size>";
        SetBorder(item);

        if (item.Icon != null)
            ButtonImage.sprite = item.Icon;

        Button.onClick.RemoveAllListeners();
        Button.onClick.AddListener(() => callback?.Invoke(item));
    }

    // Rarity border for items; hidden again for ordinary rewards
    private void SetBorder(UniqueItemSO item)
    {
        var theme = UITheme.Instance;
        if (border == null)
        {
            var rt = RuntimeUI.CreatePanel(ButtonImage.transform, "RarityBorder", Color.white);
            border = rt.GetComponent<Image>();
            border.raycastTarget = false;
            border.type = Image.Type.Sliced;
        }
        if (outline == null) outline = ButtonImage.gameObject.AddComponent<Outline>();

        bool show = item != null;
        bool useSprite = show && theme.ItemBorderSprite != null;
        border.gameObject.SetActive(useSprite);
        outline.enabled = show && !useSprite;
        if (!show) return;

        Color color = theme.GetRarityColor(item.Rarity);
        if (useSprite)
        {
            border.sprite = theme.ItemBorderSprite;
            border.color = color;
            var rt = border.rectTransform;
            RuntimeUI.Stretch(rt);
            rt.offsetMin = new Vector2(-theme.ItemBorderThickness, -theme.ItemBorderThickness);
            rt.offsetMax = new Vector2(theme.ItemBorderThickness, theme.ItemBorderThickness);
        }
        else
        {
            outline.effectColor = color;
            outline.effectDistance = new Vector2(theme.ItemBorderThickness, theme.ItemBorderThickness);
        }
    }
}