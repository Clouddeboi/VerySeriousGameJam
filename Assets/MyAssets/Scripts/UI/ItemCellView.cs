using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One item in the Items menu (prefab: ItemCell). Layout and look are edited on the prefab;
// this only fills in the item's data and the on/off state.
public class ItemCellView : MonoBehaviour
{
    [Tooltip("Root image, tinted with the item's rarity colour")]
    public Image Border;
    public Image Inner;
    public Image Icon;
    public TMP_Text NameLabel;
    public GameObject Checkbox;
    public GameObject Check;
    public Button Toggle;
    [Tooltip("Multiplied into the border, background and icon when the item is switched off")]
    public Color OffTint = new Color(0.3f, 0.3f, 0.3f, 1f);

    private UniqueItemSO item;
    private Color rarityColor;
    private Color innerOn;

    public void Setup(UniqueItemSO data, Color rarity)
    {
        item = data;
        rarityColor = rarity;
        innerOn = Inner != null ? Inner.color : Color.black;

        bool hasIcon = data.Icon != null;
        Icon.sprite = data.Icon;
        Icon.enabled = hasIcon;
        if (NameLabel != null)
        {
            NameLabel.text = data.ItemName;
            NameLabel.gameObject.SetActive(!hasIcon);
        }

        TooltipTarget.Attach(Border.gameObject, data.BuildTooltip);

        Checkbox.SetActive(data.Togglable);
        Toggle.enabled = data.Togglable;
        Toggle.onClick.RemoveAllListeners();
        if (data.Togglable)
            Toggle.onClick.AddListener(() =>
            {
                ItemToggles.Set(item, !ItemToggles.IsEnabled(item));
                Refresh();
            });
        Refresh();
    }

    public void Refresh()
    {
        if (item == null) return;
        bool on = !item.Togglable || ItemToggles.IsEnabled(item);
        if (item.Togglable) Check.SetActive(on);
        Border.color = on ? rarityColor : rarityColor * OffTint;
        Inner.color = on ? innerOn : innerOn * OffTint;
        Icon.color = on ? Color.white : OffTint;
    }
}
