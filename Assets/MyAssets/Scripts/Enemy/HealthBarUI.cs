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
    private SpriteRenderer tierIcon;
    private SpriteRenderer trailRenderer;
    private float trailPct = 1f;
    private float trailHoldUntil;
    private float leftEdge;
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
            CreateTrail();
            captured = true;
        }

        Target.OnDamaged += OnDamagedHold;
        Target.OnDamaged += RefreshFill;
        Target.OnHealed += RefreshFill;
        Target.OnMaxHPChanged += RefreshFill;

        RefreshFill(); // show correct value immediately on initialization
    }

    // Icon sits just left of the bar, sized to the bar's height
    public void SetTierIcon(EnemyTier tier)
    {
        var theme = UITheme.Instance;
        Sprite sprite = tier == EnemyTier.Elite ? theme.EliteIcon
                      : tier == EnemyTier.MiniBoss ? theme.MiniBossIcon
                      : tier == EnemyTier.Boss ? theme.BossIcon : null;

        if (sprite == null)
        {
            if (tierIcon != null) tierIcon.enabled = false;
            return;
        }

        if (tierIcon == null)
        {
            var go = new GameObject("TierIcon");
            go.transform.SetParent(FillTransform.parent != null ? FillTransform.parent : transform, false);
            tierIcon = go.AddComponent<SpriteRenderer>();
            var fillRenderer = FillTransform.GetComponent<SpriteRenderer>();
            if (fillRenderer != null)
            {
                tierIcon.sortingLayerID = fillRenderer.sortingLayerID;
                tierIcon.sortingOrder = fillRenderer.sortingOrder + 1;
            }
        }

        float barHeight = FillTransform.localScale.y;
        float size = barHeight * 1.6f;
        float scale = size / Mathf.Max(0.0001f, sprite.bounds.size.y);
        tierIcon.sprite = sprite;
        tierIcon.enabled = true;
        tierIcon.transform.localScale = new Vector3(scale, scale, 1f);
        float leftEdge = FillTransform.localPosition.x - fullWidth * 0.5f;
        tierIcon.transform.localPosition = new Vector3(leftEdge - size * 0.5f - 0.05f, FillTransform.localPosition.y, -0.01f);
    }

    private void LateUpdate()
    {
        if (FollowTarget != null)
            transform.position = FollowTarget.position + WorldOffset;
        UpdateTrail();
    }

    // Lighter bar behind the fill that lingers, then drains down to it so the size of the hit is visible
    private void CreateTrail()
    {
        var fillRenderer = FillTransform.GetComponent<SpriteRenderer>();
        if (fillRenderer == null) return;

        var go = new GameObject("TrailFill");
        go.transform.SetParent(FillTransform.parent != null ? FillTransform.parent : transform, false);
        go.transform.localRotation = FillTransform.localRotation;
        trailRenderer = go.AddComponent<SpriteRenderer>();
        trailRenderer.sprite = fillRenderer.sprite;
        trailRenderer.sharedMaterial = fillRenderer.sharedMaterial;
        trailRenderer.color = UITheme.Instance.HealthBarTrailColor;
        trailRenderer.sortingLayerID = fillRenderer.sortingLayerID;
        trailRenderer.sortingOrder = fillRenderer.sortingOrder - 1;
        leftEdge = FillTransform.localPosition.x - fullWidth * 0.5f;
        trailPct = 1f;
        ApplyTrail();
    }

    private void UpdateTrail()
    {
        if (trailRenderer == null || Target == null) return;
        float pct = Mathf.Clamp01((float)Target.CurrentHP / Mathf.Max(1, Target.MaxHP));
        if (trailPct <= pct) { trailPct = pct; ApplyTrail(); return; }
        if (Time.unscaledTime < trailHoldUntil) return;
        trailPct = Mathf.MoveTowards(trailPct, pct, UITheme.Instance.HealthBarTrailSpeed * Time.unscaledDeltaTime);
        ApplyTrail();
    }

    private void ApplyTrail()
    {
        var t = trailRenderer.transform;
        float width = fullWidth * trailPct;
        t.localScale = new Vector3(width, FillTransform.localScale.y, FillTransform.localScale.z);
        t.localPosition = new Vector3(leftEdge + width * 0.5f, FillTransform.localPosition.y, FillTransform.localPosition.z);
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
        var theme = UITheme.Instance;
        if (theme.Font != null) hpText.font = theme.Font;
        hpText.alignment = TextAlignmentOptions.Center;
        hpText.enableAutoSizing = true;
        hpText.fontSizeMin = 0.1f;
        hpText.fontSizeMax = 10f;
        hpText.enableWordWrapping = false;
        hpText.color = theme.HPTextColor;
        hpText.outlineWidth = theme.HPTextOutlineWidth;
        hpText.outlineColor = theme.HPTextOutlineColor;

        var fillRenderer = FillTransform.GetComponent<SpriteRenderer>();
        if (fillRenderer != null)
        {
            if (theme.HealthBarFillSprite != null) fillRenderer.sprite = theme.HealthBarFillSprite;
            if (theme.OverrideFillColor) fillRenderer.color = theme.HealthBarFillColor;
            hpText.sortingLayerID = fillRenderer.sortingLayerID;
            hpText.sortingOrder = fillRenderer.sortingOrder + 1;
        }

        // The background is taken to be the sibling sprite renderer that isn't the fill
        if (theme.HealthBarBackgroundSprite != null)
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (sr != fillRenderer) { sr.sprite = theme.HealthBarBackgroundSprite; break; }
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
        Target.OnDamaged -= OnDamagedHold;
        Target.OnDamaged -= RefreshFill;
        Target.OnHealed -= RefreshFill;
        Target.OnMaxHPChanged -= RefreshFill;
    }

    private void OnDamagedHold() => trailHoldUntil = Time.unscaledTime + UITheme.Instance.HealthBarTrailDelay;

    private void OnDestroy() => Unsubscribe();
}
