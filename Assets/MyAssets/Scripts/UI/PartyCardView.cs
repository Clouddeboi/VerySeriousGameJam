using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One party member card inside the Party panel (prefab: PartyCard). Layout and look are edited on the prefab.
public class PartyCardView : MonoBehaviour
{
    public LayoutElement Layout;
    public Image Background;
    public Image Portrait;
    public TMP_Text StripText;
    public TMP_Text Header;
    public TMP_Text Elements;
    public TMP_Text Modifiers;
    public RectTransform ItemsGrid;
}
