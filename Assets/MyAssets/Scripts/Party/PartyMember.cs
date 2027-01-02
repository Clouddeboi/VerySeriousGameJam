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
    private BuffDebuffSystem buffDebuff;
    private int bonePileRoundsLeft = -1;
    private int beastRoundsLeft;
    private bool isBeast;
    private float beastHPMultiplier = 1f;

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
        Journal.DiscoverCharacter(data);
        this.buffDebuff = buffDebuff;
        bonePileRoundsLeft = -1;
        cameraShake = shake;

        Health.EntityName = data.CharacterName;
        Health.SetMaxHP(ItemEffects.MaxHP(data));
        Health.TextSpawner = textSpawner;

        if (SpriteRenderer != null && data.Portrait != null)
            SpriteRenderer.sprite = data.Portrait;

        Health.OnDamaged += HandleDamaged;
        Health.OnDeath += HandleDeath;
        Health.TryPreventDeath = () => ItemEffects.TryRevive(this, buffDebuff);
        Health.HealReceivedMultiplier = () => ItemEffects.HealReceivedMultiplier(data);
        Health.OverhealEnabled = () => ItemEffects.Has(data, ItemEffectType.AllowOverheal);

        HealthBar?.Initialize(Health, transform);
        EffectGrid?.Initialize(buffDebuff, Health, transform);

        var visual = GetComponent<StatusEffectVisual>();
        if (visual == null) visual = gameObject.AddComponent<StatusEffectVisual>();
        visual.BodyRenderer = SpriteRenderer;
        visual.Initialize(buffDebuff, Health);
    }

    private void HandleDamaged()
    {
        Animator?.PlayDamageReaction();
        cameraShake?.Shake(0.15f, 0.12f);
        AudioManager.Instance?.PlayPlayerHurt();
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
        AudioManager.Instance?.PlayPartyDeath();
        EndBeastForm(null);
        var bones = FindPassiveEffect(PassiveEffectType.BonePileRevive);
        bool showBones = bones != null && Data.BonePileSprite != null && SpriteRenderer != null;
        if (bones != null) bonePileRoundsLeft = Mathf.Max(1, bones.ReviveRounds);

        if (showBones) SpriteRenderer.sprite = Data.BonePileSprite;
        else if (SpriteRenderer != null) SpriteRenderer.enabled = false;
        if (HealthBar != null && HealthBar.gameObject != gameObject) HealthBar.gameObject.SetActive(false);
        if (EffectGrid != null && EffectGrid.gameObject != gameObject) EffectGrid.gameObject.SetActive(false);
    }

    public void OnRevived()
    {
        bonePileRoundsLeft = -1;
        if (SpriteRenderer != null)
        {
            SpriteRenderer.enabled = true;
            if (Data != null && Data.Portrait != null) SpriteRenderer.sprite = Data.Portrait;
        }
        if (HealthBar != null && HealthBar.gameObject != gameObject) HealthBar.gameObject.SetActive(true);
        if (EffectGrid != null && EffectGrid.gameObject != gameObject) EffectGrid.gameObject.SetActive(true);
    }

    // Called once per full party round: human -> beast for FormRounds -> human with a debuff
    public void TickBeastForm(PassiveEffect fx)
    {
        if (Health.IsDead || buffDebuff == null) return;

        if (isBeast)
        {
            if (--beastRoundsLeft <= 0) EndBeastForm(fx);
            return;
        }

        isBeast = true;
        beastRoundsLeft = Mathf.Max(1, fx.FormRounds);
        beastHPMultiplier = Mathf.Max(1f, fx.FormHPMultiplier);
        Health.ScaleMaxHP(Mathf.RoundToInt(Health.MaxHP * beastHPMultiplier));
        if (fx.FormEffects != null)
            foreach (var buff in fx.FormEffects)
                if (buff != null) buffDebuff.ApplyEffect(Health, buff, beastRoundsLeft);
        if (SpriteRenderer != null && Data.BeastFormSprite != null) SpriteRenderer.sprite = Data.BeastFormSprite;
        Health.TextSpawner?.SpawnEffectAppliedText("Beast Form!", true, transform.position + Vector3.up * 2f);
    }

    // debuffFx = null ends the form silently (room end, death)
    public void EndBeastForm(PassiveEffect debuffFx)
    {
        if (!isBeast) return;
        isBeast = false;
        beastRoundsLeft = 0;
        Health.ScaleMaxHP(Mathf.RoundToInt(Health.MaxHP / beastHPMultiplier));
        if (SpriteRenderer != null && Data.Portrait != null && !Health.IsDead) SpriteRenderer.sprite = Data.Portrait;
        if (debuffFx != null && debuffFx.EffectData != null && !Health.IsDead)
            buffDebuff.ApplyEffect(Health, debuffFx.EffectData);
    }

    // Called once per full party round; returns the knight when the pile has waited long enough
    public void TickBonePile() => ReviveFromBonePile(false);

    // force = true when the room ends
    public void ReviveFromBonePile(bool force)
    {
        if (bonePileRoundsLeft < 0 || !Health.IsDead) return;
        if (!force && --bonePileRoundsLeft > 0) return;

        var bones = FindPassiveEffect(PassiveEffectType.BonePileRevive);
        if (bones == null) { bonePileRoundsLeft = -1; return; }

        Health.Revive(0, bones.HealPercentMaxHP);
        OnRevived();
        if (bones.EffectData != null && buffDebuff != null)
            buffDebuff.ApplyEffect(Health, bones.EffectData, bones.DurationOverride > 0 ? bones.DurationOverride : -1);
    }

    private PassiveEffect FindPassiveEffect(PassiveEffectType type)
    {
        if (Data == null || Data.Passives == null) return null;
        foreach (var p in Data.Passives)
        {
            if (p == null) continue;
            foreach (var fx in p.Effects)
                if (fx != null && fx.Type == type) return fx;
        }
        return null;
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