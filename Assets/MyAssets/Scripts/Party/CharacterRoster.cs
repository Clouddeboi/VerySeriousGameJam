using UnityEngine;

// Lists every playable character. Lives in Resources so unlocks and recruitment can find it from any scene.
[CreateAssetMenu(fileName = "CharacterRoster", menuName = "SlotGame/Party/Character Roster")]
public class CharacterRoster : ScriptableObject
{
    public Character[] Characters;
    public Character DefaultUnlocked;

    private static CharacterRoster cached;

    public static CharacterRoster Instance
    {
        get
        {
            if (cached == null) cached = Resources.Load<CharacterRoster>("CharacterRoster");
            if (cached == null) Debug.LogError("[Roster] Resources/CharacterRoster.asset is missing.");
            return cached;
        }
    }
}
