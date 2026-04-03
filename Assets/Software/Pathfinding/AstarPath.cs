using System.Collections.Generic;
using UnityEngine;

public class MovementInformation
{
    public GridNode GridNode;
    public Vector3 Position;
    public Quaternion Rotation;
}

public enum MOVE_STATUS
{
    FREE,
    MUST_WAIT,
    IMPOSSIBLE
}

public class AstarPath
{
    public readonly GridManager GridManager;

    public readonly List<GridNode> Nodes = new();
    public readonly List<Vector3> Positions = new();

    public readonly Vector3 Size;
    public readonly bool IsRotated; 

    float CurrentDistance;

    public AstarPath(GridManager gridManager, List<GridNode> aNodes, Vector3 size, bool bIsRotated)
    {
        GridManager = gridManager;

        Nodes = aNodes;
        Size = size;
        IsRotated = bIsRotated;

        foreach (GridNode node in Nodes)
        {
            Positions.Add(node.GetRelativePosition(size, bIsRotated));
        }
    }

    public bool WalkThePath(float fSpeed, float fDeltaTime, MovementInformation info)
    {
        CurrentDistance += fSpeed * fDeltaTime;

        while (Positions.Count > 1)
        {
            Vector3 current = Positions[0];
            Vector3 next = Positions[1];
            GridNode currentNode = Nodes[0];
            GridNode nextNode = Nodes[1];

            MOVE_STATUS eMoveStatus = CheckMoveStatus(nextNode);
            switch (eMoveStatus)
            {
                case MOVE_STATUS.MUST_WAIT:
                    CurrentDistance = 0f;
                    return true;
                case MOVE_STATUS.IMPOSSIBLE:
                    return false;
                case MOVE_STATUS.FREE:
                    break;
            }

            float fTotalDistance = current.GetDistanceTo(next);

            float fPercentMoved = Mathf.Min(CurrentDistance / fTotalDistance, 1.0f);

            info.GridNode = currentNode;
            info.Position = Vector3.Lerp(current, next, fPercentMoved);

            Vector3 forwardDirection = current.GetDirectionTo(next);
            if (currentNode.GridFace != nextNode.GridFace)
            {
                Vector3 upDirection = Vector3.zero.GetDirectionTo(Vector3.Lerp(current, next, 0.5f));
                info.Rotation = Quaternion.LookRotation(forwardDirection, upDirection);
            }
            else if (forwardDirection != currentNode.GridFace.Up && forwardDirection != -currentNode.GridFace.Up)
            {
                Vector3 upDirection = currentNode.GridFace.Up;
                info.Rotation = Quaternion.LookRotation(forwardDirection, upDirection);
            }

            if (fPercentMoved < 1.0f)
            {
                break;
            }

            info.GridNode = nextNode;

            Nodes.RemoveAt(0);
            Positions.RemoveAt(0);
            CurrentDistance -= fTotalDistance;
        }

        if (Positions.Count < 1)
        {
            Nodes.Clear();
            Positions.Clear();
            CurrentDistance = 0f;
        }

        return true;
    }

    MOVE_STATUS CheckMoveStatus(GridNode gridNode)
    {
        if (GridManager.IsNodeBlocked(gridNode.NodeInfo, Size, IsRotated)) { return MOVE_STATUS.IMPOSSIBLE; }

        if (gridNode.DoorProperty == null || gridNode.DoorProperty.IsOpened) { return MOVE_STATUS.FREE; }

        gridNode.DoorProperty.RequestOpen();
        return MOVE_STATUS.MUST_WAIT;
    }

    public void InterruptPath()
    {
        if (CurrentDistance == 0f)
        {
            Nodes.Clear();
            Positions.Clear();
            return;
        }
        
        int nStoppingIndex = 2;
        for (int i = Positions.Count - 1; i > nStoppingIndex; i--)
        {
            Nodes.RemoveAt(i);
            Positions.RemoveAt(i);
        }
    }

    public bool ExtendPathWith(AstarPath extendedPath)
    {
        if (Nodes.Count == 0 || extendedPath.Nodes.Count == 0 || Nodes[^1] != extendedPath.Nodes[0]) { return false; }

        Nodes.RemoveAt(Nodes.Count - 1);
        Positions.RemoveAt(Positions.Count - 1);

        Nodes.AddRange(extendedPath.Nodes);
        Positions.AddRange(extendedPath.Positions);
        return true;
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
    
    public bool IsEmpty => Positions.Count == 0;
    public bool IsComplete => Positions.Count < 2;
}