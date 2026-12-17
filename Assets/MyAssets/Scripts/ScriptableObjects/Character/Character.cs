using UnityEngine;

[CreateAssetMenu(fileName = "Character_", menuName = "SlotGame/Party/Character")]
public class Character : ScriptableObject
{
    [Header("Identity")]
    public string CharacterName;
    [TextArea] public string Description;
    public Sprite Portrait;
    [Tooltip("Shown as the card background when this character is picked as a reward recipient. Empty = Portrait.")]
    public Sprite RewardCardPortrait;

    [Header("Role")]
    public CharacterRoleSO Role;

    [Header("Recruitment")]
    [Tooltip("Gold to hire this character at floor multiplier x1; scaled by the current floor's difficulty multiplier")]
    [Min(0)] public int RecruitCost = 100;

    [Header("Core Stats")]
    public int MaxHP = 50;
    public float DamageMultiplier = 1f;
    public float HealMultiplier = 1f;
    [Tooltip("Fraction of incoming damage ignored: 0.2 = 20% less damage. Negative = takes extra damage.")]
    public float BaseDefense = 0f;

    [Header("Elemental Weakness (legacy single weakness, still honoured)")]
    public ElementType ElementalWeakness = ElementType.None;

    [Header("Elemental Affinities (damage received, overrides the weakness above)")]
    public ElementalAffinityEntry[] ElementalAffinities;

    [Header("Weapon Lock (optional — leave null for normal weapon reel)")]
    public WeaponSymbol WeaponLock;

    [Header("Reel Configurations (character-specific weights)")]
    public WeaponReelConfig WeaponReelConfig;
    public ElementReelConfig ElementReelConfig;
    public ModifierReelConfig ModifierReelConfig;

    [Header("Passive Abilities")]
    public PassiveSO[] Passives;

    [Header("Bone Pile (Skeleton Knight only)")]
    [Tooltip("Shown while waiting to return. Empty = hidden.")]
    public Sprite BonePileSprite;

    [Header("Beast Form (Beast Man only)")]
    [Tooltip("Battle sprite while transformed. Empty = keeps the normal sprite.")]
    public Sprite BeastFormSprite;

    [Header("Animations (all optional)")]
    public CharacterAnimationConfig Animations;

    [Header("Audio (all optional)")]
    [Tooltip("One is picked at random on each attack. Empty = AudioManager's generic player attack sound.")]
    public AudioClip[] AttackSFX;

    // Explicit affinity entries win; otherwise the legacy single weakness applies
    public ElementalResponse GetElementalResponse(ElementType element)
    {
        if (ElementalAffinities != null)
            foreach (var entry in ElementalAffinities)
                if (entry.Element == element) return entry.Response;

        if (element != ElementType.None && element == ElementalWeakness)
            return ElementalResponse.Weak;

        return ElementalResponse.Normal;
    }

    public bool HasPassiveFor(PassiveTriggerType trigger)
    {
        foreach (var p in Passives)
            if (p != null && p.Trigger == trigger) return true;
        return false;
    }

    public PassiveSO[] GetPassivesFor(PassiveTriggerType trigger)
    {
        var result = new System.Collections.Generic.List<PassiveSO>();
        foreach (var p in Passives)
            if (p != null && p.Trigger == trigger) result.Add(p);
        return result.ToArray();
    }
}