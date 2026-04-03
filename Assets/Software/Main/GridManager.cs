using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class GridManager
{
    public readonly List<GridFace> Grids = new();
    public Dictionary<NodeInfo, GridNode> Nodes = new();

    /////////////////////// GRIDS \\\\\\\\\\\\\\\\\\\\\\\\

    public void AddGrid(GridFace grid)
    {
        Grids.Add(grid);
    }

    public List<GridFace> GetGrids(string sParentName)
    {
        List<GridFace> aGrids = new();
        foreach (GridFace grid in Grids)
        {
            if (grid.ParentName == sParentName)
            {
                aGrids.Add(grid);
            }
        }

        return aGrids;
    }

    public bool GetGrid(string sParentName, Vector3 up, out GridFace grid)
    {
        foreach (GridFace other in Grids)
        {
            if (other.ParentName == sParentName && other.Up == up)
            {
                grid = other;
                return true;
            }
        }

        grid = null;
        return false;
    }

    public bool GetGrid(string sParentName, string sFaceName, out GridFace grid)
    {
        foreach (GridFace other in Grids)
        {
            if (other.ParentName == sParentName && other.FaceName == sFaceName)
            {
                grid = other;
                return true;
            }
        }

        grid = null;
        return false;
    }

    public GridFace GetClosestGrid(string sParentName, Vector3 parentPosition, Vector3 position)
    {
        GridFace closestGrid = null;
        float fClosestDistance = float.MaxValue;

        foreach (GridFace grid in Grids)
        {
            if (grid.ParentName != sParentName) { continue; }

            Vector3 gridCenter = parentPosition + grid.RelativeGridCenter;

            float fDistance = gridCenter.GetDistanceTo(position);
            if (fDistance < fClosestDistance)
            {
                closestGrid = grid;
                fClosestDistance = fDistance;
            }
        }

        return closestGrid;
    }

    /////////////////////// NODES \\\\\\\\\\\\\\\\\\\\\\\\

    public void AddEntityNodes(Entity entity)
    {
        HashSet<NodeInfo> aNodes = entity.GetGridLocations();
        foreach (NodeInfo nodeInfo in aNodes)
        {
            GridNode gridNode = GetOrCreateNode(nodeInfo);

            if (gridNode.Entity == null)
            {
                gridNode.Entity = entity;
                gridNode.DoorProperty = entity.GetInterface<IAmDoor>();
                gridNode.IsWalkable = entity.Prototype.IsWalkable;
                gridNode.IsClimbable = entity.Prototype.CanClimb;
                gridNode.BlocksTravel = entity.Prototype.BlocksTravel;
            }
        }
    }

    public void RemoveEntityNodes(Entity entity)
    {
        HashSet<NodeInfo> aNodes = entity.GetGridLocations();
        foreach (NodeInfo nodeInfo in aNodes)
        {
            GridNode gridNode = GetOrCreateNode(nodeInfo);
            if (gridNode.Entity == entity)
            {
                Nodes.Remove(nodeInfo);
            }
        }
    }

    public GridNode GetOrCreateNode(NodeInfo nodeInfo)
    {
        if (!Nodes.TryGetValue(nodeInfo, out GridNode gridNode))
        {
            gridNode = new(nodeInfo);
            Nodes.Add(nodeInfo, gridNode);
        }

        return gridNode;
    }

    public List<GridNode> GetNodeNeighborsForPathfinding(GridNode gridNode, Vector3 size, bool bIsRotated)
    {
        List<GridNode> aNeighborNodes = new();

        HashSet<NodeInfo> aNeighborInfo = gridNode.AdjacentNeighborInfo;
        if (CanMoveDiagonally(gridNode))
        {
            aNeighborInfo.AddRange(gridNode.DiagonalNeighborInfo);
        }

        if (CanMoveUp(gridNode))
        {
            aNeighborInfo.Add(gridNode.UpNeighborInfo);
        }

        if (CanMoveDown(gridNode))
        {
            aNeighborInfo.Add(gridNode.DownNeighborInfo);
        }

        foreach (NodeInfo neighborInfo in aNeighborInfo)
        {
            if (!IsNodeWalkable(neighborInfo)) { continue; }

            if (!IsNodeTraversable(neighborInfo, size, bIsRotated)) { continue; } 

            GridNode neighborNode = GetOrCreateNode(neighborInfo);
            aNeighborNodes.Add(neighborNode);
        }

        return aNeighborNodes;
    }

    public bool CanMoveDiagonally(GridNode gridNode)
    {
        if (gridNode.IsAtGridEdge()) { return false; }

        foreach (NodeInfo nodeInfo in gridNode.AdjacentNeighborInfo)
        {
            if (Nodes.TryGetValue(nodeInfo, out GridNode neighborNode) && neighborNode.BlocksTravel)
            {
                return false;
            }
        }

        return true;
    }

    public bool CanMoveUp(GridNode gridNode)
    {
        return gridNode.IsClimbable;
    }

    public bool CanMoveDown(GridNode gridNode)
    {
        if (gridNode.Location.z == 0) { return false; }

        if (Nodes.TryGetValue(gridNode.DownNeighborInfo, out GridNode neighborNode))
        {
            return neighborNode.IsClimbable;
        }

        return false;
    }

    public bool IsNodeWalkable(NodeInfo nodeInfo)
    {
        if (nodeInfo.Location.z == 0) { return true; }

        NodeInfo neighborNodeInfo = new(nodeInfo.GridFace, new(nodeInfo.Location.x, nodeInfo.Location.y, nodeInfo.Location.z - 1));
        if (Nodes.TryGetValue(neighborNodeInfo, out GridNode gridNode))
        {
            return gridNode.IsWalkable;
        }

        return false;
    }

    public bool IsNodeOccupied(NodeInfo nodeInfo, Vector3 size, bool bIsRotated)
    {
        HashSet<NodeInfo> aNodeInfo = GridNode.GetGridLocations(nodeInfo, size, bIsRotated);
        foreach (NodeInfo otherNodeInfo in aNodeInfo)
        {
            if (Nodes.TryGetValue(otherNodeInfo, out GridNode gridNode) && gridNode.Entity != null)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsNodeTraversable(NodeInfo nodeInfo, Vector3 size, bool bIsRotated)
    {
        HashSet<NodeInfo> aNodeInfo = GridNode.GetGridLocations(nodeInfo, size, bIsRotated);
        foreach (NodeInfo otherNodeInfo in aNodeInfo)
        {
            if (Nodes.TryGetValue(otherNodeInfo, out GridNode gridNode) && gridNode.BlocksTravel)
            {
                return false;
            }
        }

        return true;
    }

    public bool IsNodeBlocked(NodeInfo nodeInfo, Vector3 size, bool bIsRotated)
    {
        return !IsNodeTraversable(nodeInfo, size, bIsRotated);
    }

    public bool GetAnyUnoccupiedNeighbor(GridNode startNode, Vector3 size, bool bIsRotated, out GridNode neighborNode)
    {
        size.z = 1f;
        HashSet<NodeInfo> aNodeLocations = startNode.GetGridLocations(size, bIsRotated);
        foreach (NodeInfo nodeInfo in aNodeLocations)
        {
            GridNode gridNode = GetOrCreateNode(nodeInfo);
            foreach (NodeInfo neighborInfo in gridNode.AdjacentNeighborInfo)
            {
                if (!IsNodeOccupied(neighborInfo, Vector3.one, false))
                {
                    neighborNode = GetOrCreateNode(neighborInfo);
                    return true;
                }
            }
        }

        neighborNode = null;
        return false;
    }
}