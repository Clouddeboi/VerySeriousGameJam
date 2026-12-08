using UnityEngine;

public class EnemyClickTarget : MonoBehaviour
{
    public EnemyAI Enemy;
    public CombatStateMachine Combat;
    public GameObject HoverIndicator;

    private GameObject border;

    private void Awake()
    {
        if (HoverIndicator != null) HoverIndicator.SetActive(false);
    }

    private void Start()
    {
        WorldTooltipTarget.Attach(gameObject, BuildTooltip);
        Enemy.Health.OnDeath += () =>
        {
            if (HoverIndicator != null) HoverIndicator.SetActive(false);
            SetBorderVisible(false);
        };
    }

    // Polling keeps the border in sync with every way the target can change (reselect, clear, death, combat end)
    private void Update()
    {
        bool selected = Combat != null
            && Combat.CurrentTarget == Enemy
            && !Enemy.Health.IsDead
            && (Combat.CurrentState == CombatState.PlayerTurn || Combat.CurrentState == CombatState.ResolvingPlayerAttack);

        if (selected == (border != null && border.activeSelf)) return;
        SetBorderVisible(selected);
    }

    private void SetBorderVisible(bool visible)
    {
        if (visible && border == null) CreateBorder();
        if (border != null) border.SetActive(visible);
    }

    // Styled by UITheme: a (9-sliced) frame sprite if one is set, otherwise a coloured line rectangle
    private void CreateBorder()
    {
        var theme = UITheme.Instance;
        border = new GameObject("TargetBorder");
        border.transform.SetParent(transform, false);

        var sprite = Enemy.SpriteRenderer;
        Bounds b = sprite != null ? sprite.bounds : new Bounds(transform.position, Vector3.one);
        float pad = theme.TargetBorderPadding;
        Vector3 min = transform.InverseTransformPoint(b.min) - new Vector3(pad, pad, 0f);
        Vector3 max = transform.InverseTransformPoint(b.max) + new Vector3(pad, pad, 0f);

        int layerId = sprite != null ? sprite.sortingLayerID : 0;
        int order = sprite != null ? sprite.sortingOrder + 5 : 5;

        if (theme.TargetBorderSprite != null)
        {
            var sr = border.AddComponent<SpriteRenderer>();
            sr.sprite = theme.TargetBorderSprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(max.x - min.x, max.y - min.y);
            sr.color = theme.TargetBorderColor;
            sr.sortingLayerID = layerId;
            sr.sortingOrder = order;
            border.transform.localPosition = (min + max) * 0.5f;
            return;
        }

        var line = border.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 4;
        line.startWidth = line.endWidth = theme.TargetBorderWidth;
        line.startColor = line.endColor = theme.TargetBorderColor;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.sortingLayerID = layerId;
        line.sortingOrder = order;
        line.SetPositions(new[]
        {
            new Vector3(min.x, min.y, 0f), new Vector3(min.x, max.y, 0f),
            new Vector3(max.x, max.y, 0f), new Vector3(max.x, min.y, 0f)
        });
    }
    private TooltipData BuildTooltip()
    {
        if (Enemy.Health.IsDead || Enemy.Data == null) return default;

        var types = new System.Collections.Generic.List<string>();
        if (Enemy.Data.Types != null)
            foreach (var t in Enemy.Data.Types)
                if (t != null) types.Add(t.TypeName);

        return new TooltipData
        {
            Title = Enemy.Data.EnemyName,
            Icon = Enemy.Data.Portrait,
            Description = $"HP: {Enemy.Health.CurrentHP}/{Enemy.Health.MaxHP}\n"
                + $"Type: {(types.Count > 0 ? string.Join(", ", types) : "None")}\n"
                + $"Tier: {Enemy.Tier}"
        };
    }

    private void OnMouseDown()
    {
        if (Enemy.Health.IsDead) return;
        Combat.SelectTarget(Enemy);
    }

    private void OnMouseEnter()
    {
        if (Enemy.Health.IsDead) return;
        if (HoverIndicator != null) HoverIndicator.SetActive(true);
    }

    private void OnMouseExit()
    {
        if (HoverIndicator != null) HoverIndicator.SetActive(false);
    }
}