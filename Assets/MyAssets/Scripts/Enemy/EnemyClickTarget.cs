using UnityEngine;

public class EnemyClickTarget : MonoBehaviour
{
    public EnemyAI Enemy;
    public CombatStateMachine Combat;
    public GameObject HoverIndicator;

    [Header("Selected Target Border")]
    public Color BorderColor = new Color(1f, 0.85f, 0.1f, 1f);
    public float BorderWidth = 0.06f;
    public float BorderPadding = 0.1f;

    private LineRenderer border;

    private void Awake()
    {
        if (HoverIndicator != null) HoverIndicator.SetActive(false);
    }

    private void Start()
    {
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

        if (selected == (border != null && border.enabled)) return;
        SetBorderVisible(selected);
    }

    private void SetBorderVisible(bool visible)
    {
        if (visible && border == null) CreateBorder();
        if (border != null) border.enabled = visible;
    }

    private void CreateBorder()
    {
        var go = new GameObject("TargetBorder");
        go.transform.SetParent(transform, false);

        border = go.AddComponent<LineRenderer>();
        border.useWorldSpace = false;
        border.loop = true;
        border.positionCount = 4;
        border.startWidth = border.endWidth = BorderWidth;
        border.startColor = border.endColor = BorderColor;
        border.material = new Material(Shader.Find("Sprites/Default"));

        var sprite = Enemy.SpriteRenderer;
        if (sprite != null)
        {
            border.sortingLayerID = sprite.sortingLayerID;
            border.sortingOrder = sprite.sortingOrder + 5;
        }

        // Fit the enemy sprite's bounds (in this object's local space)
        Bounds b = sprite != null ? sprite.bounds : new Bounds(transform.position, Vector3.one);
        Vector3 min = transform.InverseTransformPoint(b.min) - new Vector3(BorderPadding, BorderPadding, 0f);
        Vector3 max = transform.InverseTransformPoint(b.max) + new Vector3(BorderPadding, BorderPadding, 0f);
        border.SetPositions(new[]
        {
            new Vector3(min.x, min.y, 0f), new Vector3(min.x, max.y, 0f),
            new Vector3(max.x, max.y, 0f), new Vector3(max.x, min.y, 0f)
        });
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