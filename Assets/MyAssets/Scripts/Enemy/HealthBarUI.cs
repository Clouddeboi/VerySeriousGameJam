using TMPro;
using UnityEngine;

public class HealthBarUI : MonoBehaviour
{
    public Transform FillTransform;
    public Health Target;
    public Transform FollowTarget;
    public Vector3 WorldOffset = new Vector3(0f, 1.2f, 0f);

    private float fullWidth;
    private bool captured;
    private TextMeshPro hpText;

    public void Initialize(Health target, Transform followTarget)
    {
        // Unsubscribe first in case Initialize gets called more than once on a reused instance
        Unsubscribe();

        Target = target;
        FollowTarget = followTarget;

        if (!captured)
        {
            fullWidth = FillTransform.localScale.x;
            CreateHPText();
            captured = true;
        }

        Target.OnDamaged += RefreshFill;
        Target.OnHealed += RefreshFill;
        Target.OnMaxHPChanged += RefreshFill;

        RefreshFill(); // show correct value immediately on initialization
    }

    private void LateUpdate()
    {
        if (FollowTarget != null)
            transform.position = FollowTarget.position + WorldOffset;
    }

    // Centered over the bar's full width and drawn above the fill, so it stays readable at any fill amount
    private void CreateHPText()
    {
        var go = new GameObject("HPText", typeof(RectTransform));
        go.transform.SetParent(FillTransform.parent != null ? FillTransform.parent : transform, false);
        go.transform.localPosition = FillTransform.localPosition + new Vector3(0f, 0f, -0.01f);

        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(fullWidth, FillTransform.localScale.y);

        hpText = go.AddComponent<TextMeshPro>();
        hpText.alignment = TextAlignmentOptions.Center;
        hpText.enableAutoSizing = true;
        hpText.fontSizeMin = 0.1f;
        hpText.fontSizeMax = 10f;
        hpText.enableWordWrapping = false;
        hpText.color = Color.white;
        hpText.outlineWidth = 0.3f;
        hpText.outlineColor = Color.black;

        var fillRenderer = FillTransform.GetComponent<SpriteRenderer>();
        if (fillRenderer != null)
        {
            hpText.sortingLayerID = fillRenderer.sortingLayerID;
            hpText.sortingOrder = fillRenderer.sortingOrder + 1;
        }
    }

    private void RefreshFill()
    {
        if (Target == null || FillTransform == null) return;

        float pct = Mathf.Clamp01((float)Target.CurrentHP / Mathf.Max(1, Target.MaxHP));
        Vector3 scale = FillTransform.localScale;
        float oldWidth = scale.x;
        scale.x = fullWidth * pct;
        FillTransform.localScale = scale;

        // Keep left edge fixed regardless of current fill amount
        float widthDelta = oldWidth - scale.x;
        FillTransform.localPosition -= new Vector3(widthDelta / 2f, 0f, 0f);

        if (hpText != null)
            hpText.text = $"{Target.CurrentHP} / {Target.MaxHP}";
    }

    private void Unsubscribe()
    {
        if (Target == null) return;
        Target.OnDamaged -= RefreshFill;
        Target.OnHealed -= RefreshFill;
        Target.OnMaxHPChanged -= RefreshFill;
    }

    private void OnDestroy() => Unsubscribe();
}
