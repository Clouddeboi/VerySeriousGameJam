using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One rarity section of the Items menu (prefab: ItemsSection): header with enable/disable-all and the cell grid.
public class ItemsSectionView : MonoBehaviour
{
    public TMP_Text Title;
    public Button EnableAll;
    public Button DisableAll;
    public RectTransform Grid;
}
