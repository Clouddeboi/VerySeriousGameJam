using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Everything a tooltip can show. Leave fields empty to omit them.
public struct TooltipData
{
    public string Title;
    public Sprite Icon;
    public Color? TitleColor;
    public string Description;
    public string Values;      // e.g. "+10% gold, 2 turns"
    public string Duration;    // e.g. "2 turns remaining"
    public string Condition;   // activation requirement of conditional items

    public bool IsEmpty => string.IsNullOrEmpty(Title) && string.IsNullOrEmpty(Description)
        && string.IsNullOrEmpty(Values) && string.IsNullOrEmpty(Duration) && string.IsNullOrEmpty(Condition);
}

// Put on any UI element (including ones created at runtime) to give it a tooltip:
//   TooltipTarget.Attach(gameObject, () => new TooltipData { Title = "...", Description = "..." });
// The provider runs on hover, so values such as remaining turns are always current.
// The element needs a Graphic with Raycast Target enabled to receive hover.
public class TooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Func<TooltipData> provider;

    public static TooltipTarget Attach(GameObject go, Func<TooltipData> provider)
    {
        var target = go.GetComponent<TooltipTarget>();
        if (target == null) target = go.AddComponent<TooltipTarget>();
        target.provider = provider;
        return target;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (provider != null) TooltipManager.Show(this, provider);
    }

    public void OnPointerExit(PointerEventData eventData) => TooltipManager.Hide(this);
    private void OnDisable() => TooltipManager.Hide(this);
}

// Same as TooltipTarget but for world objects (sprites with a Collider2D) via OnMouseEnter/Exit.
public class WorldTooltipTarget : MonoBehaviour
{
    private Func<TooltipData> provider;

    public static WorldTooltipTarget Attach(GameObject go, Func<TooltipData> provider)
    {
        var target = go.GetComponent<WorldTooltipTarget>();
        if (target == null) target = go.AddComponent<WorldTooltipTarget>();
        target.provider = provider;
        return target;
    }

    private void OnMouseEnter()
    {
        if (provider != null && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            TooltipManager.Show(this, provider);
    }

    private void OnMouseExit() => TooltipManager.Hide(this);
    private void OnDisable() => TooltipManager.Hide(this);
}
