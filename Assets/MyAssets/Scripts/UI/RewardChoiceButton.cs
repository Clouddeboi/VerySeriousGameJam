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
        TooltipTarget.Attach(gameObject, () => RewardTip(data));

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
        TooltipTarget.Attach(gameObject, item.BuildTooltip);

        if (item.Icon != null)
            ButtonImage.sprite = item.Icon;

        Button.onClick.RemoveAllListeners();
        Button.onClick.AddListener(() => callback?.Invoke(item));
    }

    public static TooltipData RewardTip(RewardData r)
    {
        if (r.Type == RewardType.Item && r.Item != null) return r.Item.BuildTooltip();

        string text = r.Type switch
        {
            RewardType.Gold => $"Gain {r.GoldAmount} gold",
            RewardType.Heal => $"Heal {r.HealAmount} HP",
            RewardType.Revive => "Revive a fallen party member at full HP with 1 round of immunity",
            _ => $"{Target(r)} weight {r.WeightDelta:+0.##;-0.##}%"
        };
        return new TooltipData { Title = r.DisplayName, Icon = r.Icon, Description = text,
            Values = r.NeedsTarget ? "Choose a party member" : "Applies to the whole party" };
    }

    private static string Target(RewardData r)
        => r.TargetElement != null ? r.TargetElement.DisplayName
         : r.TargetModifier != null ? r.TargetModifier.DisplayName
         : r.TargetWeapon != null ? r.TargetWeapon.DisplayName : "Reel";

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