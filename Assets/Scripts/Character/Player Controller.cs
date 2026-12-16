using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

public class PlayerController : MonoBehaviour
{
    private static readonly HashSet<int> menuMovementBlockers = new HashSet<int>();
    private static PlayerController instance;

    public MapManager mapManager;
    public WalkerGenerator walkerGenerator;

    public bool canMove = true;

    public Vector2 input;

    [SerializeField] string name;
    [SerializeField] Sprite sprite;

    public event Action OnEncountered;
    public event Action OnEnterProceduralMap;
    public event Action OnExitProceduralMap;
    public event Action<Collider2D> OnEnterTrainersView;
    public event Action<Collider2D> OnEnterNPCsView;

    private Character character;
    private Coroutine movementCoroutine;

    public Vector2Int lastMoveDir = Vector2Int.down;
    private void Awake()
    {
        character = GetComponent<Character>();
        instance = this;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetMenuMovementBlockers()
    {
        menuMovementBlockers.Clear();
        instance = null;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static void SetMenuMovementBlocked(UnityEngine.Object owner, bool blocked)
    {
        if (owner == null)
            return;

        if (blocked)
            menuMovementBlockers.Add(owner.GetInstanceID());
        else
            menuMovementBlockers.Remove(owner.GetInstanceID());

        if (blocked && instance != null)
            instance.StopPlayerMovement();
    }

    private bool IsMovementBlocked()
    {
        return !canMove || menuMovementBlockers.Count > 0 || PauseMenu.GameIsPaused
            || PixelCrushers.DialogueSystem.DialogueManager.IsConversationActive;
    }

    private void StopPlayerMovement()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        character?.StopMovement();
    }

    public void HandleUpdate()
    {
        if (IsMovementBlocked())
        {
            StopPlayerMovement();
            return;
        }

        if (!character.IsMoving)
        {
            input.x = Input.GetAxisRaw("Horizontal");
            input.y = Input.GetAxisRaw("Vertical");

            if (input.x != 0) input.y = 0;

            if (input != Vector2.zero)
            {
                // ⭐ THIS IS NEW — TRACK MOVEMENT DIRECTION
                lastMoveDir = new Vector2Int(
                    Mathf.RoundToInt(input.x),
                    Mathf.RoundToInt(input.y)
                );

                movementCoroutine = StartCoroutine(MovePlayer(input));
            }
        }

        character.HandleUpdate();

        if (Input.GetKeyDown(KeyCode.Z))
            Interact();
    }

    private IEnumerator MovePlayer(Vector2 direction)
    {
        yield return character.Move(direction, CheckFor);
        movementCoroutine = null;
    }

    void Interact()
    {
        if (IsMovementBlocked()) return;

        var facingDir = new Vector3(character.Animator.MoveX, character.Animator.MoveY);
        var interactPos = transform.position + facingDir;

        var collider = Physics2D.OverlapCircle(interactPos, 0.3f, GameLayers.i.InteractableLayer);
        if (collider != null)
        {
            collider.GetComponent<Interactable>()?.Interact(transform);
        }
    }

    private void CheckFor()
    {
        if (IsMovementBlocked()) return; // Extra safeguard

        CheckForEncounter();
        CheckForTeleport();
        CheckIfInTrainersView();
        CheckIfInNPCsView();
    }

    private void CheckForEncounter()
    {
        if (Physics2D.OverlapCircle(transform.position, 0.2f, GameLayers.i.GrassLayer) != null)
        {
            if (UnityEngine.Random.Range(1, 101) <= 10)
            {
                character.Animator.IsMoving = false;
                OnEncountered();
            }
        }
    }

    private void CheckForTeleport()
    {
        if (Physics2D.OverlapCircle(transform.position, 0.2f, GameLayers.i.HouseDoorLayer) != null)
        {
            StartCoroutine(HandleInteriorTeleport());
        }
        else if (Physics2D.OverlapCircle(transform.position, 0.2f, GameLayers.i.TunnelDoorLayer) != null)
        {
            StartCoroutine(HandleTunnelTeleport());
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            Collider2D col = Physics2D.OverlapCircle(transform.position, 0.2f, GameLayers.i.HouseDoorLayer);
            Debug.Log("InteriorDoorLayer Collider: " + (col != null ? col.name : "None"));
        }
    }

    private IEnumerator HandleTunnelTeleport()
    {
        canMove = false;
        character.Animator.IsMoving = false;
        yield return new WaitForSeconds(0.1f);

        if (mapManager == null || walkerGenerator == null)
        {
            Debug.LogError("Cannot use a tunnel because the map manager or walker generator is missing.", this);
            canMove = true;
            yield break;
        }

        Vector3Int playerTilePos = Vector3Int.FloorToInt(transform.position);
        TunnelTeleportData teleportData = null;
        bool isProceduralMapActive = mapManager.proceduralMapRoot != null && mapManager.proceduralMapRoot.activeSelf;

        if (isProceduralMapActive)
        {
            walkerGenerator.TryGetTunnelTeleportData(playerTilePos, out teleportData);
        }
        else if (mapManager.mainRoadTunnelEntranceMap != null)
        {
            TileBase mainMapTile = mapManager.mainRoadTunnelEntranceMap.GetTile(playerTilePos);
            if (mainMapTile is TeleportTile mainMapTeleportTile)
                teleportData = mainMapTeleportTile.teleportData;
        }

        if (teleportData != null)
        {
            WorldCoordinateManager coordinateManager = WorldCoordinateManager.Instance;
            WorldMapManager worldMapManager = WorldMapManager.Instance;

            if (coordinateManager == null || worldMapManager == null)
            {
                Debug.LogError("Cannot enter a procedural map because a world map manager or coordinate manager is missing.", this);
                canMove = true;
                yield break;
            }

            // Detect direction player entered from
            Vector2Int entryDir = lastMoveDir;
            if (teleportData.toProceduralMap)
            {
                Vector2Int previousCoord = coordinateManager.worldCoord;
                ProceduralMapSide previousSide = coordinateManager.EffectiveSide;
                bool wasInProceduralMap = coordinateManager.IsInProceduralMap;

                if (!wasInProceduralMap)
                {
                    coordinateManager.StartProceduralTrip(teleportData.side);
                }
                else
                {
                    coordinateManager.Move(entryDir);
                }

                WorldMapManager.MixedMapSelection selection =
                    worldMapManager.GetMapSelectionForCurrentPosition(teleportData.mapPreset);
                if (selection == null || selection.primary == null)
                {
                    coordinateManager.RestorePosition(previousCoord, previousSide);
                    coordinateManager.IsInProceduralMap = wasInProceduralMap;
                    Debug.LogWarning("No valid map selection is configured for this procedural coordinate; tunnel travel was cancelled.", this);
                    canMove = true;
                    yield break;
                }

                if (!walkerGenerator.CanGenerateMapWithSelection(selection, entryDir))
                {
                    coordinateManager.RestorePosition(previousCoord, previousSide);
                    coordinateManager.IsInProceduralMap = wasInProceduralMap;
                    Debug.LogError($"The selected map preset '{selection.primary.name}' is missing required floor, road, or directional gate tiles; tunnel travel was cancelled.", this);
                    canMove = true;
                    yield break;
                }

                walkerGenerator.lastEntryDirection = entryDir;
                walkerGenerator.ClearMap();
                walkerGenerator.GenerateMapWithSelection(selection);

                if (!walkerGenerator.HasGeneratedTunnelGates ||
                    !walkerGenerator.TryGetWalkableArrival(teleportData.destination, out Vector2Int arrivalPosition))
                {
                    coordinateManager.RestorePosition(previousCoord, previousSide);
                    coordinateManager.IsInProceduralMap = wasInProceduralMap;
                    Debug.LogError($"Generated map '{selection.primary.name}' has no usable tunnel gate or the TeleportTile-authored destination {teleportData.destination} is not walkable; tunnel travel was cancelled.", this);
                    canMove = true;
                    yield break;
                }

                mapManager.SetMapPreset(selection.primary, selection.isMixed ? selection.secondary : null);
                mapManager.ToggleMapVisibility(true);
                transform.position = new Vector3(arrivalPosition.x + 0.5f, arrivalPosition.y + 0.7f, 0f);

                if (!wasInProceduralMap)
                    OnEnterProceduralMap?.Invoke();

                yield return new WaitForSeconds(0.5f);
            }

            else
            {
                // Leaving procedural → reset state
                if (coordinateManager.IsInProceduralMap)
                {
                    coordinateManager.IsInProceduralMap = false;
                }

                mapManager.ToggleMapVisibility(false);

                Vector2Int destination = teleportData.destination;
                transform.position = new Vector3(
                    destination.x + 0.5f,
                    destination.y + 0.7f,
                    0f
                );

                yield return new WaitForSeconds(0.3f);
                OnExitProceduralMap?.Invoke();
            }
        }
        else
        {
            Debug.LogWarning("No runtime tunnel data or authored main-map teleport data was found under the player.", this);
        }

        canMove = true;
    }

    private IEnumerator HandleInteriorTeleport()
    {
        canMove = false;
        character.Animator.IsMoving = false;
        yield return new WaitForSeconds(0.1f);

        Vector3Int playerTilePos = Vector3Int.FloorToInt(transform.position);
        TileBase tile = null;
        DoorTeleportTile tpTile = null;

        tile = mapManager.interiorDoorTileMap.GetTile(playerTilePos);
        if (tile is DoorTeleportTile t1 && t1.teleportData != null)
        {
            tpTile = t1;
        }
        else
        {
            tile = mapManager.mainDoorTileMap.GetTile(playerTilePos);
            if (tile is DoorTeleportTile t2 && t2.teleportData != null)
            {
                tpTile = t2;
            }
            else
            {
                tile = mapManager.proceduralDoorTileMap.GetTile(playerTilePos);
                if (tile is DoorTeleportTile t3 && t3.teleportData != null)
                {
                    tpTile = t3;
                }
            }
        }

        if (tpTile != null)
        {
            DoorTeleportData teleportData = tpTile.teleportData;

            if (teleportData.goesToMainMap)
            {
                mapManager.ShowInteriorMap(false);
                mapManager.ToggleMapVisibility(false);
            }
            else if (teleportData.goesToProceduralMap)
            {
                mapManager.ShowInteriorMap(false);
                mapManager.ToggleMapVisibility(true);
            }
            else
            {
                mapManager.ShowInteriorMap(true, teleportData.interiorMusic);
            }

            transform.position = new Vector3(teleportData.destination.x + 0.5f, teleportData.destination.y + 0.7f, 0f);
            yield return new WaitForSeconds(0.3f);
        }
        else
        {
            Debug.LogWarning("No interior teleport tile or data found under player");
        }

        canMove = true;
    }

    private void CheckIfInTrainersView()
    {
        if (!canMove) return;

        var collider = Physics2D.OverlapCircle(transform.position, 0.2f, GameLayers.i.FOVLayer);
        if (collider != null)
        {
            character.Animator.IsMoving = false;
            OnEnterTrainersView?.Invoke(collider);
        }
    }
    private void CheckIfInNPCsView()
    {
        if (!canMove) return;

        var collider = Physics2D.OverlapCircle(transform.position, 0.2f, GameLayers.i.NPCFOVLayer);
        if (collider != null)
        {
            character.Animator.IsMoving = false;
            OnEnterNPCsView?.Invoke(collider);
        }
    }
    public string Name
    {
        get => name;
    }

    public Sprite Sprite
    {
        get => sprite;
    }
}
