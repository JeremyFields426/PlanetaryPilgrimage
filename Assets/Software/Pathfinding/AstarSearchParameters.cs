using System;
using System.Collections.Generic;
using UnityEngine;

public class AstarSearchParameters
{
    public Func<GridNode, GridNode, GridNode, float> HeuristicFn;
    public List<Func<GridNode, GridNode, GridNode, bool>> ReachedGoalFuncs = new();
    
    public readonly GridManager GridManager;
    public readonly Vector3 Size;
    public readonly bool IsRotated;

    public AstarSearchParameters(GridManager gridManager, Vector3 size, bool bIsRotated)
    {
        GridManager = gridManager;
        Size = size;
        IsRotated = bIsRotated;
    }

    public void SetHeuristic(Func<GridNode, GridNode, GridNode, float> fnHeuristic)
    {
        HeuristicFn = fnHeuristic;
    }

    public void AddReachedGoal(params Func<GridNode, GridNode, GridNode, bool>[] aReachedGoalFuncs)
    {
        foreach (var fnReachedGoal in aReachedGoalFuncs)
        {
            ReachedGoalFuncs.Add(fnReachedGoal);
        }
    }

    public bool ReachedGoal(GridNode from, GridNode current, GridNode to)
    {
        if (ReachedGoalFuncs.Count == 0)
        {
            return current == to;
        }

        foreach (var fnReachedGoal in ReachedGoalFuncs)
        {
            if (!fnReachedGoal(from, current, to))
            {
                return false;
            }
        }

        return true;
    }

    public float GetHScore(GridNode from, GridNode current, GridNode to)
    {
        if (HeuristicFn != null)
        {
            return HeuristicFn(from, current, to);
        }

        return current.GetDistanceTo(to);
    }

    public static bool IsCloseToDestination(GridNode current, GridNode to, float fRange)
    {
        return current.GetDistanceTo(to) <= fRange;
    }

    public static bool HasLineOfSite(EntityRaycaster raycaster, Entity mover, GridNode current, Entity targetEntity, float fRange)
    {
        GridNode targetNode = targetEntity.GridNode;
        if (targetEntity.GetProperty(out PathfindingProperty pathfinding))
        {
            targetNode = pathfinding.GetCurrentOrDestinationNode();
        }

        if (current.GetDistanceTo(targetEntity.GridNode) > fRange)
        {
            return false;
        }

        float fFromVerticalOffset = (mover.Prototype.Size.z - 1f) / 2f;
        float fToVerticalOffset = (targetEntity.Prototype.Size.z - 1f) / 2f;
        Vector3 from = current.GetRelativePosition(mover.Prototype.Size, mover.IsRotated, fFromVerticalOffset);
        Vector3 to = targetNode.GetRelativePosition(targetEntity.Prototype.Size, targetEntity.IsRotated, fToVerticalOffset);

        return raycaster.HasLineOfSite(from, to, targetEntity, fRange);
    }

    public static bool IsFarFromDestination(GridNode current, GridNode to, float fRange)
    {
        return current.GetDistanceTo(to) >= fRange;
    }

    public static bool AvoidsOtherPathfinders(EntityManager entityManager, Entity mover, GridNode current)
    {
        foreach (PathfindingProperty pathfinding in entityManager.GetEntitiesByProperty<PathfindingProperty>())
        {
            if (pathfinding.Entity == mover) { continue; }
            
            if (current == pathfinding.GetCurrentOrDestinationNode())
            {
                return false;
            }
        }

        return true;
    }
}