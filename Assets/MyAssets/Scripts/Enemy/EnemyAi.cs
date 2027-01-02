using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    public EnemyData Data;
    public Health Health;
    public SpriteRenderer SpriteRenderer;
    public SquashStretchAnimator Animator;
    public HealthBarUI HealthBar;
    private CameraShake cameraShake;
    public StatusEffectVisual StatusVisual;
    public EffectGridUI EffectGrid;
    public EnemyTier Tier { get; private set; }

    [Header("Damage Shake")]
    public float DamageShakeDuration = 0.15f;
    public float DamageShakeMagnitude = 0.12f;

    private bool deathHandled = false;

    // Attack damage scaled by the current floor's difficulty
    public int AttackDamage => Mathf.Max(1, Mathf.RoundToInt(Data.AttackDamage * RunState.Current.DifficultyMultiplier));

    public void Initialize(EnemyData data, CameraShake shake, EnemyTier tier = EnemyTier.Normal)
    {
        Data = data;
        cameraShake = shake;
        Tier = tier;

        Health.EntityName = data.EnemyName;
        Health.SetMaxHP(Mathf.Max(1, Mathf.RoundToInt(data.MaxHP * RunState.Current.DifficultyMultiplier)));

        if (SpriteRenderer != null && data.Portrait != null)
            SpriteRenderer.sprite = data.Portrait;

        Health.OnDeath -= HandleDeath;
        Health.OnDeath += HandleDeath;
        Health.OnDamaged -= HandleDamaged;
        Health.OnDamaged += HandleDamaged;

        HealthBar.Initialize(Health, transform);
        HealthBar.SetTierIcon(tier);
        deathHandled = false;
    }

    public void InitializeStatusVisual(BuffDebuffSystem buffDebuff)
    {
        if (StatusVisual != null)
        {
            StatusVisual.Initialize(buffDebuff, Health);
        }

        if (EffectGrid != null)
            EffectGrid.Initialize(buffDebuff, Health, transform);
    }

    private void HandleDamaged()
    {
        Animator.PlayDamageReaction();
        cameraShake?.Shake(DamageShakeDuration, DamageShakeMagnitude);
        AudioManager.Instance.PlayEnemyHurt();
    }

    private void HandleDeath()
    {
        if (deathHandled) return;
        deathHandled = true;
        AudioManager.Instance?.PlayEnemyDeath();

        if (SpriteRenderer != null) SpriteRenderer.enabled = false;
        var collider = GetComponent<Collider2D>();
        if (collider != null) collider.enabled = false;

        Destroy(gameObject);
    }

    public void PlayAttackAnimationOnly() => Animator.PlayAttackReaction();
}