using System.Collections.Generic;
using UnityEngine;

public class PartyManager : MonoBehaviour
{
    [Header("Starting Party (up to 4)")]
    public Character[] StartingCharacters;

    [Header("Scene References")]
    public CameraShake CameraShake;
    public BuffDebuffSystem BuffDebuff;
    public FloatingTextSpawner TextSpawner;

    [Header("Party Member Prefab")]
    public GameObject PartyMemberPrefab;
    public Transform[] PartySlotTransforms;

    public List<PartyMember> ActiveMembers { get; private set; } = new List<PartyMember>();
    public static PartyManager Instance { get; private set; }

    public Health ActiveHealth => ActiveMember?.Health;
    public Transform ActiveTransform => ActiveMember?.transform;
    public PartyMember ActiveMember => ActiveMembers.Count > 0 ? ActiveMembers[0] : null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public List<Health> AllLivingHealth()
    {
        var result = new List<Health>();
        foreach (var m in ActiveMembers)
            if (m != null && !m.Health.IsDead) result.Add(m.Health);
        return result;
    }


    public void InitializeParty()
    {
        Debug.Log($"[Party] InitializeParty called. Characters: {StartingCharacters?.Length}, Prefab: {PartyMemberPrefab}, Slots: {PartySlotTransforms?.Length}");
        ClearParty();

        if (PartyMemberPrefab == null)
        {
            Debug.LogError("[Party] PartyMemberPrefab is null — assign it in the Inspector.");
            return;
        }

        if (StartingCharacters == null || StartingCharacters.Length == 0)
        {
            Debug.LogError("[Party] StartingCharacters is empty — assign CharacterSO assets in the Inspector.");
            return;
        }

        for (int i = 0; i < StartingCharacters.Length && i < 4; i++)
        {
            if (StartingCharacters[i] == null)
            {
                Debug.LogWarning($"[Party] StartingCharacters[{i}] is null — skipping.");
                continue;
            }

            Transform slot = (PartySlotTransforms != null && i < PartySlotTransforms.Length && PartySlotTransforms[i] != null)
                ? PartySlotTransforms[i]
                : transform;

            Debug.Log($"[Party] Spawning {StartingCharacters[i].CharacterName} at slot {i} ({slot.name})");

            var go = Instantiate(PartyMemberPrefab, slot.position, Quaternion.identity, slot);
            go.name = $"PartyMember_{StartingCharacters[i].CharacterName}";

            var member = go.GetComponent<PartyMember>();
            if (member == null)
            {
                Debug.LogError($"[Party] PartyMemberPrefab is missing a PartyMember component!");
                Destroy(go);
                continue;
            }

            if (CameraShake == null) Debug.LogWarning("[Party] CameraShake is null — assign it.");
            if (BuffDebuff == null) Debug.LogWarning("[Party] BuffDebuff is null — assign it.");
            if (TextSpawner == null) Debug.LogWarning("[Party] TextSpawner is null — assign it.");

            member.Initialize(StartingCharacters[i], CameraShake, BuffDebuff, TextSpawner);
            member.Health.OnDeath += () => HandleMemberDeath(member);

            ActiveMembers.Add(member);
            Debug.Log($"[Party] Successfully added {StartingCharacters[i].CharacterName}. Party size: {ActiveMembers.Count}");
        }

        Debug.Log($"[Party] Initialization complete. {ActiveMembers.Count} members active.");
    }

    public const int MaxPartySize = 4;

    public bool IsFull => ActiveMembers.Count >= MaxPartySize;

    // Attack order is the list order, and each member moves to the slot matching their position
    public void MoveMember(int from, int to)
    {
        if (from < 0 || from >= ActiveMembers.Count || to < 0 || to >= ActiveMembers.Count || from == to) return;
        var member = ActiveMembers[from];
        ActiveMembers.RemoveAt(from);
        ActiveMembers.Insert(to, member);

        for (int i = 0; i < ActiveMembers.Count; i++)
        {
            var m = ActiveMembers[i];
            if (m == null || PartySlotTransforms == null || i >= PartySlotTransforms.Length || PartySlotTransforms[i] == null) continue;
            m.transform.SetParent(PartySlotTransforms[i], false);
            m.transform.position = PartySlotTransforms[i].position;
        }
    }

    public bool Contains(Character character)
    {
        foreach (var m in ActiveMembers)
            if (m != null && m.Data == character) return true;
        return false;
    }

    public bool AddMember(Character character)
    {
        if (character == null) return false;

        if (Contains(character))
        {
            Debug.Log($"[Party] {character.CharacterName} is already in the party.");
            return false;
        }

        if (IsFull)
        {
            Debug.Log("[Party] Party is full — cannot add more members.");
            return false;
        }

        SpawnMember(character, ActiveMembers.Count);
        Debug.Log($"[Party] Added {character.CharacterName} to party.");
        return true;
    }

    // The newcomer takes the replaced member's slot and turn-order position
    public bool ReplaceMember(PartyMember old, Character newCharacter)
    {
        int index = ActiveMembers.IndexOf(old);
        if (index < 0 || newCharacter == null) return false;
        if (old.Data == newCharacter || Contains(newCharacter)) return false;

        var oldData = old.Data;
        Destroy(old.gameObject);
        ActiveMembers.RemoveAt(index);
        RunState.Current.ClearCharacter(oldData);
        RunState.Current.Retired.Add(oldData);

        SpawnMember(newCharacter, index, index);
        Debug.Log($"[Party] {oldData.CharacterName} replaced by {newCharacter.CharacterName}.");
        return true;
    }

    private void SpawnMember(Character character, int slotIndex, int insertAt = -1)
    {
        Transform slot = (PartySlotTransforms != null && slotIndex < PartySlotTransforms.Length && PartySlotTransforms[slotIndex] != null)
            ? PartySlotTransforms[slotIndex] : transform;

        var go = Instantiate(PartyMemberPrefab, slot.position, Quaternion.identity, slot);
        go.name = $"PartyMember_{character.CharacterName}";

        var member = go.GetComponent<PartyMember>();
        member.Initialize(character, CameraShake, BuffDebuff, TextSpawner);
        member.Health.OnDeath += () => HandleMemberDeath(member);

        if (insertAt >= 0) ActiveMembers.Insert(insertAt, member);
        else ActiveMembers.Add(member);
    }

    public bool IsPartyAlive()
    {
        if (ActiveMembers.Count == 0)
        {
            Debug.LogWarning("[Party] IsPartyAlive called but ActiveMembers is empty — party not yet initialized.");
            return true;
        }

        foreach (var m in ActiveMembers)
            if (m != null && !m.Health.IsDead) return true;

        return false;
    }

    // Living members only; dead members are not revived
    public void HealAllToFull()
    {
        foreach (var m in ActiveMembers)
            if (m != null) m.Health.Heal(m.Health.MaxHP);
    }

    public bool HasDeadMember()
    {
        foreach (var m in ActiveMembers)
            if (m != null && m.Health.IsDead) return true;
        return false;
    }

    // Full HP, 1 enemy round of immunity. Shows the sprite and bars again.
    public void Revive(PartyMember member)
    {
        if (member == null || !member.Health.IsDead) return;
        member.Health.Revive(1);
        member.OnRevived();
    }

    public Health GetActiveHealth() => ActiveMember?.Health;

    public PartyMember GetLowestHPMember()
    {
        PartyMember lowest = null;
        float lowestPct = float.MaxValue;
        foreach (var m in ActiveMembers)
        {
            if (m == null || m.Health.IsDead) continue;
            float pct = (float)m.Health.CurrentHP / m.Health.MaxHP;
            if (pct < lowestPct)
            {
                lowestPct = pct;
                lowest = m;
            }
        }
        return lowest;
    }

    private void HandleMemberDeath(PartyMember member)
    {
        Debug.Log($"[Party] {member.Data.CharacterName} died.");
        ItemEffects.OnMemberDied(member, BuffDebuff);
        if (!member.Health.IsDead) return;
        RunState.Current.Retired.Add(member.Data);
    }

    private void ClearParty()
    {
        foreach (var m in ActiveMembers)
            if (m != null) Destroy(m.gameObject);
        ActiveMembers.Clear();
    }
}