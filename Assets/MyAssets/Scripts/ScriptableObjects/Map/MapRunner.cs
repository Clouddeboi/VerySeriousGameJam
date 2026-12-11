using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using System;

public class MapRunner : MonoBehaviour
{
    public MapGenerator Generator;
    public RoomSystem RoomSystem;
    //public Health PlayerHealth;
    public GameStateManager GameStateManager;
    public MapUI UI;
    public TransitionController Transition;
    public PartyManager Party;

    [Tooltip("Floors in order. Leave empty to run a single floor using the Generator's own sections.")]
    public FloorConfigSO[] Floors;

    private List<List<MapNode>> layers;
    private MapNode bossNode;
    private MapNode currentNode;
    private int floorIndex;
    private bool floorEnding;

    public void StartRun()
    {
        RunState.StartNew();

        // The selected character is the only starting member; without one (e.g. testing the Game scene directly) the inspector party is used
        if (RunSetup.SelectedCharacter != null)
            Party.StartingCharacters = new[] { RunSetup.SelectedCharacter };
        Party.InitializeParty();

        floorIndex = 0;
        GenerateFloor();

        Debug.Log("[Map] Run started. New map generated.");
        GameStateManager.SetState(GameState.Map);
        UI.DisplayMap(layers);
    }

    private bool HasNextFloor => Floors != null && floorIndex < Floors.Length - 1;

    private void GenerateFloor()
    {
        var floor = Floors != null && floorIndex < Floors.Length ? Floors[floorIndex] : null;
        RunState.Current.FloorConfig = floor;
        RunState.Current.DifficultyMultiplier = floor != null ? floor.DifficultyMultiplier : 1f;
        Generator.ApplyFloor(floor);
        if (AudioManager.Instance != null) AudioManager.Instance.SetFloorPlaylist(floor != null ? floor.Playlist : null);
        layers = Generator.GenerateMap(out _, out bossNode);
        currentNode = null;
        floorEnding = false;
        Debug.Log($"[Map] Floor {RunState.Current.Floor} ({(floor != null ? floor.FloorName : "default")}) x{RunState.Current.DifficultyMultiplier}");
    }

    // Boss rewards were already shown by the room; heal, then swap in the next floor's map behind a transition
    private void CompleteFloor()
    {
        if (floorEnding) return;
        floorEnding = true;

        Party.HealAllToFull();
        AudioManager.Instance.PlayExitRoom();
        RunState.Current.RoomsCleared++;
        floorIndex++;
        Transition.PlayTransition(() =>
        {
            GenerateFloor();
            GameStateManager.SetState(GameState.Map);
            UI.DisplayMap(layers);
            UI.ShowMap();
        });
    }

    public void TrySelectNode(MapNode node)
    {
        if (node.Visited)
        {
            Debug.Log("[Map] Already visited — can't re-enter.");
            return;
        }

        if (!node.IsAvailable)
        {
            Debug.Log("[Map] That node isn't reachable yet.");
            return;
        }

        EnterNode(node);
    }

    private void EnterNode(MapNode node)
    {
        Debug.Log($"[MapRunner] EnterNode: {node.Id}, instance hash: {node.GetHashCode()}");
        node.Visited = true;
        node.IsAvailable = false; 
        currentNode = node;

        LockSiblingsAndPast(node);

        foreach (var next in node.NextNodes)
            next.IsAvailable = true;

        UI.RefreshAvailability();

        // The map stays visible until the screen is fully black, so the empty room is never seen
        RoomSystem.EnterRoom(node.Room, () => OnRoomFinished(node), () =>
        {
            UI.HideMap();
            GameStateManager.SetState(GameState.Combat);
        });
    }

    private void OnRoomFinished(MapNode node)
    {
        if (!Party.IsPartyAlive())
        {
            Debug.Log("[Map] Party wiped. Run over.");
            GameStateManager.SetGameOver(GameOverReason.Defeat);
            return;
        }

        if (node.Type == MapNodeType.Boss)
        {
            if (HasNextFloor)
            {
                CompleteFloor();
                return;
            }

            Debug.Log("[Map] Final boss defeated! Run won!");
            GameStateManager.SetGameOver(GameOverReason.Victory);
            return;
        }

        if (node.Type == MapNodeType.MidBoss)
            Party.HealAllToFull();

        AudioManager.Instance.PlayExitRoom();
        RunState.Current.RoomsCleared++;
        Transition.PlayTransition(() =>
        {
            GameStateManager.SetState(GameState.Map);
            UI.ShowMap();
            UI.RefreshAvailability();
        });
    }

    private void LockSiblingsAndPast(MapNode chosen)
    {
        foreach (var layer in layers)
        {
            foreach (var node in layer)
            {
                if (node == chosen) continue;
                if (node.Visited) continue;
                node.IsAvailable = false;
            }
        }
    }
}