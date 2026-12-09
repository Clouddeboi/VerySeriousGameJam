using UnityEngine;
using UnityEngine.UI;

public class MapNodeButton : MonoBehaviour
{
    public Image IconImage;
    public Button Button;

    [Header("State Colors")]
    public Color AvailableColor = Color.white;
    public Color LockedColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
    public Color VisitedColor = new Color(0.6f, 0.8f, 1f);

    private MapNode node;

    public void Setup(MapNode mapNode, Sprite icon, System.Action onClick)
    {
        node = mapNode;
        IconImage.sprite = icon;
        TooltipTarget.Attach(gameObject, () => new TooltipData { Title = RoomName(node) });

        Button.onClick.RemoveAllListeners();
        Button.onClick.AddListener(() => onClick?.Invoke());
    }

    private static string RoomName(MapNode n) => n.Type switch
    {
        MapNodeType.MidBoss => "Mini-Boss",
        MapNodeType.Recruitment => "Recruitment",
        MapNodeType.Sacrifice => "Sacrifice Altar",
        MapNodeType.Blessing => "Blessing Altar",
        MapNodeType.BlackMarket => "Black Market",
        _ => n.Type.ToString()
    };

    public void SetAvailability(bool available, bool visited)
    {
        Button.interactable = available;
        IconImage.color = visited ? VisitedColor : (available ? AvailableColor : LockedColor);
    }
}