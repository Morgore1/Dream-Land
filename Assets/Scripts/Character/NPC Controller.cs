using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NPCController : MonoBehaviour, Interactable
{
    [SerializeField] List<Vector2> movementPattern;
    [SerializeField] float timeBetweenPattern;
    [SerializeField, Min(0f)] private float initialWanderDelayMin = 0f;
    [SerializeField, Min(0f)] private float initialWanderDelayMax = 3f;
    [SerializeField, Min(0f)] private float pauseBetweenMovesMin = 0.25f;
    [SerializeField, Min(0f)] private float pauseBetweenMovesMax = 2f;
    [SerializeField, Min(1)] private int minWanderTiles = 1;
    [SerializeField, Min(1)] private int maxWanderTiles = 4;
    [SerializeField] GameObject exclamation;
    [SerializeField] GameObject Fov;
    [SerializeField] bool isEncounter;
    [SerializeField] ShopDefinition shop;
    [SerializeField] ShopMenu shopMenu;

    float idleTimer = 0f;
    NPCState state;
    Character character;
    WalkerGenerator wanderMap;
    float nextWanderDelay;

    private Vector3 startingLocalPosition;
    private bool hasCapturedStart = false;

    private void Awake()
    {
        character = GetComponent<Character>();
        if (character == null)
            character = GetComponentInParent<Character>();
    }

    private void OnEnable()
    {
        CaptureStartingPosition();
        idleTimer = 0f;
        nextWanderDelay = Random.Range(initialWanderDelayMin, Mathf.Max(initialWanderDelayMin, initialWanderDelayMax));
    }
    private void Start()
    {
        if (wanderMap == null)
            wanderMap = GetComponentInParent<WalkerGenerator>();

        // FOV setup remains
        if (isEncounter && Fov != null && character != null)
        {
            Fov.SetActive(true);
        }
        else if (Fov != null && GetComponent<TrainerController>() == null)
            Fov.SetActive(false);

        if (character != null)
            UpdateFovRotation(character.Animator.DefaultDirection);
    }

    /// <summary>
    /// Capture the NPC's starting local position relative to its parent map
    /// </summary>
    public void CaptureStartingPosition(bool overwrite = false)
    {
        if (!hasCapturedStart || overwrite)
        {
            startingLocalPosition = transform.localPosition;
            hasCapturedStart = true;
        }
    }

    public void ResetToStartPosition()
    {
        StopAllCoroutines();      // stop walking
        state = NPCState.Idle;
        idleTimer = 0f;

        transform.localPosition = startingLocalPosition; // teleport back

        if (character != null)
            character.ForceIdle();
    }

    public void SetIdle()
    {
        state = NPCState.Idle;
        idleTimer = 0f;
    }

    public void OpenShop()
    {
        if (shop == null || shopMenu == null)
        {
            Debug.LogWarning($"{name} has no shop definition or shop menu assigned.", this);
            return;
        }

        shopMenu.Open(shop);
    }

    public void Interact(Transform initiator)
    {
        if (state == NPCState.Idle)
        {
            state = NPCState.Dialogue;
            character?.LookTowards(initiator.position);
            if (character != null)
                UpdateFovRotation(character.Animator.CurrentDirection);

            // Dialogue trigger
            GetComponent<PixelCrushers.DialogueSystem.DialogueSystemTrigger>()?.OnUse();
            if (Fov != null)
                Fov.SetActive(false);
        }
    }

    public void NPCEncounterDialogue()
    {
        if (state == NPCState.Idle)
        {
            state = NPCState.Dialogue;
            GetComponent<PixelCrushers.DialogueSystem.DialogueSystemTrigger>()?.OnUse();
        }
    }

    public IEnumerator TriggerEncounterDialogue(PlayerController player)
    {
        if (exclamation != null)
            exclamation.SetActive(true);
        yield return new WaitForSeconds(0.5f);
        if (exclamation != null)
            exclamation.SetActive(false);

        var diff = player.transform.position - transform.position;
        var moveVec = diff - diff.normalized;
        moveVec = new Vector2(Mathf.Round(moveVec.x), Mathf.Round(moveVec.y));

        if (character != null)
            yield return character.Move(moveVec);
        if (character != null)
            UpdateFovRotation(character.Animator.CurrentDirection);

        NPCEncounterDialogue();
        if (Fov != null)
            Fov.SetActive(false);
    }

    private void Update()
    {
        if (state == NPCState.Idle)
        {
            idleTimer += Time.deltaTime;
            if (idleTimer >= nextWanderDelay && character != null)
            {
                StartCoroutine(Walk());
            }
        }

        character?.HandleUpdate();
    }

    IEnumerator Walk()
    {
        state = NPCState.Walking;

        List<Vector2> availableMoves = new List<Vector2>();
        foreach (Vector2 direction in GetCandidateDirections())
        {
            int maxDistance = Mathf.Max(minWanderTiles, maxWanderTiles);
            int reachableDistance = 0;

            for (int distance = 1; distance <= maxDistance; distance++)
            {
                Vector3 targetPosition = transform.position + (Vector3)(direction * distance);
                if ((wanderMap != null && !wanderMap.IsWalkablePosition(targetPosition))
                    || !character.CanNPCMoveTo(targetPosition))
                    break;

                reachableDistance = distance;
            }

            if (reachableDistance >= minWanderTiles)
            {
                int distance = Random.Range(minWanderTiles, reachableDistance + 1);
                availableMoves.Add(direction * distance);
            }
        }

        if (availableMoves.Count > 0)
        {
            Vector2 move = availableMoves[Random.Range(0, availableMoves.Count)];
            UpdateFovRotation(GetFacingDirection(move));
            yield return character.Move(move);
        }

        state = NPCState.Idle;
        idleTimer = 0f;
        nextWanderDelay = Mathf.Max(timeBetweenPattern,
            Random.Range(pauseBetweenMovesMin, Mathf.Max(pauseBetweenMovesMin, pauseBetweenMovesMax)));
    }

    private FacingDirection GetFacingDirection(Vector2 direction)
    {
        if (direction.x > 0) return FacingDirection.Right;
        if (direction.x < 0) return FacingDirection.Left;
        if (direction.y > 0) return FacingDirection.Up;
        return FacingDirection.Down;
    }

    public void SetWanderMap(WalkerGenerator map)
    {
        wanderMap = map;
    }

    private List<Vector2> GetCandidateDirections()
    {
        List<Vector2> directions = new List<Vector2>();
        if (movementPattern != null)
        {
            foreach (Vector2 direction in movementPattern)
            {
                if (IsCardinalDirection(direction))
                    directions.Add(direction);
            }
        }

        if (directions.Count == 0)
        {
            directions.Add(Vector2.up);
            directions.Add(Vector2.down);
            directions.Add(Vector2.left);
            directions.Add(Vector2.right);
        }

        return directions;
    }

    private bool IsCardinalDirection(Vector2 direction)
    {
        return (Mathf.Abs(direction.x) == 1f && direction.y == 0f)
            || (Mathf.Abs(direction.y) == 1f && direction.x == 0f);
    }

    public void SetFovRotation(FacingDirection dir)
    {
        float angle = 0f;
        if (dir == FacingDirection.Right)
            angle = 90f;
        else if (dir == FacingDirection.Up)
            angle = 180f;
        else if (dir == FacingDirection.Left)
            angle = 270f;

        if (Fov != null)
            Fov.transform.eulerAngles = new Vector3(0f, 0f, angle);
    }

    private void UpdateFovRotation(FacingDirection direction)
    {
        SetFovRotation(direction);
        GetComponent<TrainerController>()?.SetFovRotation(direction);
    }
}

public enum NPCState { Idle, Walking, Dialogue }