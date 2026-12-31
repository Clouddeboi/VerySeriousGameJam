using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One item icon in a Party card's item grid (prefab: PartyItemCell): rarity frame, icon and stack count.
public class PartyItemCellView : MonoBehaviour
{
    public Image Frame;
    public Image Icon;
    public TMP_Text Letter;
    public TMP_Text Count;
    public Color NoIconColor = new Color(0.1f, 0.1f, 0.1f, 1f);

    public void Setup(UniqueItemSO item, int count, Color rarityColor)
    {
        name = "Item_" + item.ItemName;
        Frame.color = rarityColor;
        TooltipTarget.Attach(Frame.gameObject, item.BuildTooltip);

        bool hasIcon = item.Icon != null;
        Icon.sprite = item.Icon;
        Icon.color = hasIcon ? Color.white : NoIconColor;
        Letter.gameObject.SetActive(!hasIcon);
        if (!hasIcon) Letter.text = item.ItemName.Substring(0, 1);

        Count.gameObject.SetActive(count > 1);
        if (count > 1) Count.text = $"x{count}";
    }
}
