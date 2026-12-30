using System.Collections.Generic;
using UnityEngine;

public enum ReelKind { Weapon, Element, Modifier }

// Everything that changes during a run lives here, never in ScriptableObjects.
// Shop items, sacrifices and blessings should write to this.
public class RunState
{
    public static RunState Current { get; private set; } = new RunState();

    public int Floor = 1;
    public float DifficultyMultiplier = 1f;
    public FloorConfigSO FloorConfig;

    // Characters who died or were replaced this run; recruitment never offers them again
    public readonly HashSet<Character> Retired = new HashSet<Character>();

    public static int RecruitPrice(Character c) =>
        Mathf.Max(0, Mathf.RoundToInt(c.RecruitCost * Current.DifficultyMultiplier));
    public int RoomsCleared;
    public int ShopGoldSpent;   // gold spent in shops this run (Philosopher's Stone)

    private readonly Dictionary<Character, CharacterRunState> characters =
        new Dictionary<Character, CharacterRunState>();

    // Discards all run data, call once when a new run begins
    public static void StartNew() => Current = new RunState();

    public CharacterRunState GetCharacter(Character character)
    {
        if (character == null) return null;
        if (!characters.TryGetValue(character, out var state))
        {
            state = new CharacterRunState();
            characters[character] = state;
        }
        return state;
    }

    // Forgets a character's run data (used when they leave the party mid-run)
    public void ClearCharacter(Character character)
    {
        if (character != null) characters.Remove(character);
    }

    public void ResetReelUpgrades()
    {
        foreach (var c in characters.Values) c.ResetReelUpgrades();
    }

    public IEnumerable<CharacterRunState> AllCharacters => characters.Values;
}

public class CharacterRunState
{
    // Saved reel weights, parallel to the character's reel config entries (null = config defaults)
    public float[] WeaponWeights;
    public float[] ElementWeights;
    public float[] ModifierWeights;

    // Locks gained this run. The character's own WeaponLock is not stored here and can't be removed.
    public WeaponSymbol LockedWeapon;
    public ElementSymbol LockedElement;
    public ModifierSymbol LockedModifier;

    public int MaxHPBonus;
    public float DamageBonusPercent;

    // Permanent stat trades from Sacrifice rooms (fractions: 0.35 = +35%, -0.5 = -50%)
    public float SacrificeMaxHP;
    public float SacrificeDamage;
    public float SacrificeDefense;

    // Unique items owned by this character (duplicates allowed unless the item has a max stack)
    public readonly List<UniqueItemSO> Items = new List<UniqueItemSO>();
    public float LeechHPFraction;     // permanent max HP gained from kills (Jar of Leeches)
    public float RelicGoldBonus;      // gold bonus earned from kills (Relic of Gousmont)
    public float RoomHPFraction;      // permanent max HP gained from rooms entered (Atlas)
    public int BigKills;              // Elite/MiniBoss/Boss kills (Hunter's Spear, Beggar's Bell)
    public int EliteKills;            // Elite kills (Champions Medal)
    public readonly HashSet<string> KilledEnemyTypes = new HashSet<string>(); // Grimoire

    // Per-battle item state, reset when combat starts
    public int SoulStacks;
    public bool LocketUsed;
    public bool GodSlayerUsed;
    public int AppleStacks;
    public int GamblerStacks;         // spins since the holder's last jackpot (Gambler's Eye)
    // Per-battle item state, reset when combat starts
    public int DaggerStreak;
    public int PendingOHKO;

    public void RemoveLock(ReelKind reel)
    {
        switch (reel)
        {
            case ReelKind.Weapon: LockedWeapon = null; break;
            case ReelKind.Element: LockedElement = null; break;
            case ReelKind.Modifier: LockedModifier = null; break;
        }
    }

    public void RemoveAllLocks()
    {
        LockedWeapon = null;
        LockedElement = null;
        LockedModifier = null;
    }

    public void ResetReelUpgrades()
    {
        WeaponWeights = null;
        ElementWeights = null;
        ModifierWeights = null;
        RemoveAllLocks();
    }
}
