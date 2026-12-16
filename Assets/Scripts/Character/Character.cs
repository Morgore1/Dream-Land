using System;
using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor.Experimental.GraphView;
#endif
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Windows;

public class Character : MonoBehaviour
{
    CharacterAnimator animator;
    public float moveSpeed;
    public bool IsMoving {  get; private set; }
    private void Awake()
    {
        animator = GetComponent<CharacterAnimator>();
    }

    public IEnumerator Move(Vector3 moveVec, Action OnMoveOver = null)
    {
        animator.MoveX = Mathf.Clamp(moveVec.x, -1f, 1f);
        animator.MoveY = Mathf.Clamp(moveVec.y, -1f, 1f);

        var targetPos = transform.position;
        targetPos.x += moveVec.x;
        targetPos.y += moveVec.y;

        if (!IsPathClear(targetPos))
            yield break;

        IsMoving = true;

        while ((targetPos - transform.position).sqrMagnitude > Mathf.Epsilon)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPos;

        IsMoving = false;

        OnMoveOver?.Invoke();
    }

    public void HandleUpdate()
    {
        animator.IsMoving = IsMoving;
    }

    public void StopMovement()
    {
        IsMoving = false;
        if (animator != null)
            animator.IsMoving = false;
    }

    private bool IsPathClear(Vector3 targetPos)
    {
        int blockingLayers = GameLayers.i.SolidLayer | GameLayers.i.InteractableLayer | GameLayers.i.PlayerLayer;
        return Physics2D.OverlapBox(targetPos, new Vector2(0.2f, 0.2f), 0f, blockingLayers) == null;
    }

    public bool CanNPCMoveTo(Vector3 targetPos)
    {
        LayerMask blockingLayers = GameLayers.i != null
            ? GameLayers.i.SolidLayer | GameLayers.i.InteractableLayer | GameLayers.i.PlayerLayer
            : 0;
        Collider2D[] overlaps = Physics2D.OverlapBoxAll(targetPos, new Vector2(0.2f, 0.2f), 0f);

        foreach (Collider2D collider in overlaps)
        {
            if (collider.transform == transform || collider.transform.IsChildOf(transform))
                continue;

            bool isGrassLayer = GameLayers.i != null
                && (GameLayers.i.GrassLayer.value & (1 << collider.gameObject.layer)) != 0;
            if (isGrassLayer)
                continue;

            bool isBlockingLayer = (blockingLayers.value & (1 << collider.gameObject.layer)) != 0;
            bool belongsToTilemap = collider.GetComponentInParent<TilemapCollider2D>() != null;
            if (isBlockingLayer || belongsToTilemap || !collider.isTrigger)
                return false;
        }

        return true;
    }

    private bool IsWalkable(Vector3 targetPos)
    {
        if (Physics2D.OverlapCircle(targetPos, 0.2f, GameLayers.i.SolidLayer | GameLayers.i.InteractableLayer) != null)
        {
            return false;
        }
        return true;
    }

    public void LookTowards(Vector3 targetPos) 
    {
        var xdiff = Mathf.Floor(targetPos.x) - Mathf.Floor(transform.position.x);
        var ydiff = Mathf.Floor(targetPos.y) - Mathf.Floor(transform.position.y);

        if (xdiff == 0 || ydiff == 0)
        {
            animator.MoveX = Mathf.Clamp(xdiff, -1f, 1f);
            animator.MoveY = Mathf.Clamp(ydiff, -1f, 1f);
        }
        else
            Debug.LogError("Error in Look Towards: You can't ask the character to look diagonally");
    }
    public void ForceIdle()
    {
        StopAllCoroutines();          // stop any active Move coroutines
        IsMoving = false;             // stop the movement flag
        animator.IsMoving = false;    // stop walking animation
        animator.MoveX = 0;
        animator.MoveY = 0;
    }

    public CharacterAnimator Animator
    {
        get => animator;
    }
}
