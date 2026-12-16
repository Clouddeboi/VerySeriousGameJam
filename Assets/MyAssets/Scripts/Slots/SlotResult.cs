public struct SlotResult
{
    public WeaponSymbol Weapon;
    public ElementSymbol Element;
    public ModifierSymbol Modifier;

    // Extra reels from Weather Changing Orb / Weighted Dice (null = none)
    public ElementSymbol[] ExtraElements;
    public ModifierSymbol[] ExtraModifiers;

    // Every element x modifier pairing of the rolled reels, so combos can match any of them
    public System.Collections.Generic.IEnumerable<SlotResult> Combinations()
    {
        int elements = 1 + (ExtraElements != null ? ExtraElements.Length : 0);
        int modifiers = 1 + (ExtraModifiers != null ? ExtraModifiers.Length : 0);
        for (int i = 0; i < elements; i++)
            for (int j = 0; j < modifiers; j++)
                yield return new SlotResult
                {
                    Weapon = Weapon,
                    Element = i == 0 ? Element : ExtraElements[i - 1],
                    Modifier = j == 0 ? Modifier : ExtraModifiers[j - 1]
                };
    }

    public override string ToString()
    {
        string w = Weapon ? Weapon.DisplayName : "None";
        string e = Element ? Element.DisplayName : "None";
        string m = Modifier ? Modifier.DisplayName : "None";
        return $"{w} | {e} | {m}";
    }
}