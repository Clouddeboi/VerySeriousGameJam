using UnityEngine;

public class PartyMember : MonoBehaviour
{
    public Character Data;
    public Health Health;
    public SpriteRenderer SpriteRenderer;
    public SquashStretchAnimator Animator;
    public HealthBarUI HealthBar;
    public EffectGridUI EffectGrid;

    // Passives gained for the current battle only (e.g. Gambler's Dice Roll)
    public readonly System.Collections.Generic.List<PassiveSO> BattlePassives
        = new System.Collections.Generic.List<PassiveSO>();

    private CameraShake cameraShake;
    private CombatStateMachine combat;
    private SpriteRenderer flashOverlay;

    private void Awake()
    {
        if (Health == null) Debug.LogError($"[PartyMember] {gameObject.name} missing Health component reference.");
        if (Animator == null) Debug.LogWarning($"[PartyMember] {gameObject.name} missing SquashStretchAnimator.");
        if (HealthBar == null) Debug.LogWarning($"[PartyMember] {gameObject.name} missing SpriteHealthBar.");
        if (EffectGrid == null) Debug.LogWarning($"[PartyMember] {gameObject.name} missing EffectGridUI.");
    }

    public void Initialize(Character data, CameraShake shake,
        BuffDebuffSystem buffDebuff, FloatingTextSpawner textSpawner)
    {
        Data = data;
        cameraShake = shake;

        Health.EntityName = data.CharacterName;
        Health.SetMaxHP(ItemEffects.MaxHP(data));
        Health.TextSpawner = textSpawner;

        if (SpriteRenderer != null && data.Portrait != null)
            SpriteRenderer.sprite = data.Portrait;

        Health.OnDamaged += HandleDamaged;
        Health.OnDeath += HandleDeath;
        Health.TryPreventDeath = () => ItemEffects.TryRevive(this, buffDebuff);

        HealthBar?.Initialize(Health, transform);
        EffectGrid?.Initialize(buffDebuff, Health, transform);
    }

    private void HandleDamaged()
    {
        Animator?.PlayDamageReaction();
        cameraShake?.Shake(0.15f, 0.12f);
    }

    // Pulses a white overlay while this member is the one about to act (picking a target / waiting to spin).
    // Stops as soon as the attack starts resolving.
    private void Update()
    {
        if (combat == null) combat = FindFirstObjectByType<CombatStateMachine>();

        bool flash = combat != null
            && SpriteRenderer != null && SpriteRenderer.enabled
            && !Health.IsDead
            && combat.Enemies.Count > 0
            && combat.ActivePartyMember == this
            && (combat.CurrentState == CombatState.SelectingTarget || combat.CurrentState == CombatState.PlayerTurn);

        if (!flash)
        {
            if (flashOverlay != null && flashOverlay.enabled) flashOverlay.enabled = false;
            return;
        }

        if (flashOverlay == null) CreateFlashOverlay();

        var theme = UITheme.Instance;
        Color c = theme.TurnFlashColor;
        c.a = Mathf.PingPong(Time.time * theme.TurnFlashSpeed, 1f) * theme.TurnFlashMaxAlpha;
        flashOverlay.sprite = SpriteRenderer.sprite;
        flashOverlay.flipX = SpriteRenderer.flipX;
        flashOverlay.flipY = SpriteRenderer.flipY;
        flashOverlay.color = c;
        flashOverlay.enabled = true;
    }

    private void CreateFlashOverlay()
    {
        var go = new GameObject("TurnFlash");
        go.transform.SetParent(SpriteRenderer.transform, false);
        flashOverlay = go.AddComponent<SpriteRenderer>();
        flashOverlay.sortingLayerID = SpriteRenderer.sortingLayerID;
        flashOverlay.sortingOrder = SpriteRenderer.sortingOrder + 1;
        flashOverlay.material = new Material(Shader.Find("Sprites/Default"));
    }

    // The object stays alive so the party list and turn order keep working
    private void HandleDeath()
    {
        if (SpriteRenderer != null) SpriteRenderer.enabled = false;
        if (HealthBar != null && HealthBar.gameObject != gameObject) HealthBar.gameObject.SetActive(false);
        if (EffectGrid != null && EffectGrid.gameObject != gameObject) EffectGrid.gameObject.SetActive(false);
    }

    public void OnRevived()
    {
        if (SpriteRenderer != null) SpriteRenderer.enabled = true;
        if (HealthBar != null && HealthBar.gameObject != gameObject) HealthBar.gameObject.SetActive(true);
        if (EffectGrid != null && EffectGrid.gameObject != gameObject) EffectGrid.gameObject.SetActive(true);
    }

    public void PlayAttackAnimation() => Animator?.PlayAttackReaction();

    public System.Collections.Generic.IEnumerable<PassiveSO> PassivesFor(PassiveTriggerType trigger)
    {
        if (Data != null && Data.Passives != null)
            foreach (var p in Data.Passives)
                if (p != null && p.Trigger == trigger) yield return p;
        foreach (var p in BattlePassives)
            if (p != null && p.Trigger == trigger) yield return p;
    }

    private void OnDestroy()
    {
        if (Health != null)
        {
            Health.OnDamaged -= HandleDamaged;
            Health.OnDeath -= HandleDeath;
        }
    }
}