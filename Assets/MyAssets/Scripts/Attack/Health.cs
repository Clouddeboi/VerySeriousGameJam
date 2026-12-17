using UnityEngine;

public class Health : MonoBehaviour
{
    public string EntityName = "Entity";
    public int MaxHP = 30;
    public int CurrentHP { get; private set; }
    public bool IsDead => CurrentHP <= 0;

    public System.Action OnDeath;
    // Return true after reviving to cancel the death (Phoenix Egg)
    public System.Func<bool> TryPreventDeath;
    public System.Action OnDamaged;
    public System.Action OnHealed;
    public System.Action OnMaxHPChanged;

    public FloatingTextSpawner TextSpawner;

    [Header("Damage Number Offset")]
    public Vector3 DamageNumberOffset = new Vector3(0f, 0.5f, 0f);
    public Vector3 HealNumberOffset = new Vector3(0f, 0.5f, 0f);

    private void Awake()
    {
        CurrentHP = MaxHP;
    }

    public void SetMaxHP(int newMax)
    {
        MaxHP = newMax;
        CurrentHP = newMax;
        OnMaxHPChanged?.Invoke();
    }

    // Changes max HP mid-run without a full heal: gains also raise current HP, losses clamp it
    public void ChangeMaxHP(int newMax)
    {
        newMax = Mathf.Max(1, newMax);
        if (newMax == MaxHP) return;
        int gain = newMax - MaxHP;
        MaxHP = newMax;
        if (!IsDead) CurrentHP = Mathf.Clamp(CurrentHP + Mathf.Max(0, gain), 1, newMax);
        OnMaxHPChanged?.Invoke();
    }

    // Changes max HP and scales current HP by the same ratio (50/100 -> 100/200)
    public void ScaleMaxHP(int newMax)
    {
        newMax = Mathf.Max(1, newMax);
        float ratio = MaxHP > 0 ? (float)CurrentHP / MaxHP : 0f;
        MaxHP = newMax;
        if (!IsDead) CurrentHP = Mathf.Clamp(Mathf.RoundToInt(newMax * ratio), 1, newMax);
        OnMaxHPChanged?.Invoke();
    }

    // Enemy rounds left in which this unit takes no damage (set when revived)
    public int ImmuneRounds;

    // Brings a dead unit back, immune for the given number of enemy rounds, at a fraction of max HP
    public void Revive(int immuneRounds, float hpFraction = 1f)
    {
        CurrentHP = hpFraction >= 1f ? MaxHP : Mathf.Max(1, Mathf.RoundToInt(MaxHP * hpFraction));
        ImmuneRounds = immuneRounds;
        OnHealed?.Invoke();
    }

    public void ApplyDamage(int amount)
    {
        if (IsDead || ImmuneRounds > 0) return;

        int actualDamage = Mathf.Min(amount, CurrentHP);
        CurrentHP -= actualDamage;

        Debug.Log($"[Health] {EntityName} took {actualDamage} dmg -> {CurrentHP}/{MaxHP} HP");

        OnDamaged?.Invoke();

        if (actualDamage > 0 && TextSpawner != null)
            TextSpawner.SpawnDamageNumber(actualDamage, transform.position + DamageNumberOffset);

        if (IsDead && TryPreventDeath != null && TryPreventDeath()) return;

        if (IsDead)
        {
            Debug.Log($"[Health] {EntityName} died.");
            OnDeath?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead) return;

        int actualHeal = Mathf.Min(amount, MaxHP - CurrentHP);
        CurrentHP += actualHeal;

        Debug.Log($"[Health] {EntityName} healed {actualHeal} -> {CurrentHP}/{MaxHP} HP");

        OnHealed?.Invoke();

        if (actualHeal > 0 && TextSpawner != null)
            TextSpawner.SpawnHealNumber(actualHeal, transform.position + HealNumberOffset);
    }
}