using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class GridNode
{
    public readonly NodeInfo NodeInfo;
    public readonly Vector3 RelativePosition;
    public readonly HashSet<NodeInfo> DiagonalNeighborInfo = new();
    public readonly HashSet<NodeInfo> AdjacentNeighborInfo = new();
    public NodeInfo UpNeighborInfo;
    public NodeInfo DownNeighborInfo;

    public Entity Entity;
    public IAmDoor DoorProperty;
    public bool IsWalkable;
    public bool BlocksTravel;
    public bool IsClimbable;

    public float GScore;
    public float HScore;
    public float FScore;
    public GridNode CameFrom;

    public static readonly List<Vector3Int> DIAGONAL_NEIGHBOR_OFFSETS = new() {
        new( -1, -1, 0 ), // top-left
        new(  1, -1, 0 ), // top-right
        new( -1,  1, 0 ), // bottom-left
        new(  1,  1, 0 )  // bottom-right
    };

    public static readonly List<Vector3Int> ADJACENT_NEIGHBOR_OFFSETS = new() {
        new( -1,  0, 0 ), // left
        new(  1,  0, 0 ), // right
        new(  0, -1, 0 ), // up 
        new(  0,  1, 0 ), // down
    };

    public GridNode(NodeInfo nodeInfo)
    {
        NodeInfo = nodeInfo;
        RelativePosition = GetRelativePosition();

        GenerateNeighborInfo();
    }

    public GridNode(GridFace grid, Vector3Int gridLocation)
    {
        NodeInfo = new(grid, gridLocation);
        RelativePosition = GetRelativePosition();

        GenerateNeighborInfo();
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\
    
    public JObject ToJSON()
    {
        JObject json = new()
        {
            ["Grid Parent Name"] = GridFace.ParentName,
            ["Grid Face Name"] = GridFace.FaceName,
            ["Location"] = JSONUtils.ToJSON(Location)
        };

        return json;
    }

    public static GridNode FromJSON(GridManager gridManager, JObject json)
    {
        string sParentName = json["Grid Parent Name"].ToObject<string>();
        string sFaceName = json["Grid Face Name"].ToObject<string>();
        Vector3Int gridLocation = json["Location"].ToObject<Vector3Int>(JSONUtils.Serializer);

        gridManager.GetGrid(sParentName, sFaceName, out GridFace grid);

        return new(grid, gridLocation);
    }

    /////////////////////// HELPERS \\\\\\\\\\\\\\\\\\\\\\\\

    void GenerateNeighborInfo()
    {
        foreach (Vector3Int offset in ADJACENT_NEIGHBOR_OFFSETS)
        {
            if (GetNodeInfoForNeighbor(offset, out NodeInfo neighborInfo))
            {
                AdjacentNeighborInfo.Add(neighborInfo);
            }
        }

        foreach (Vector3Int offset in DIAGONAL_NEIGHBOR_OFFSETS)
        {
            if (GetNodeInfoForNeighbor(offset, out NodeInfo neighborInfo))
            {
                DiagonalNeighborInfo.Add(neighborInfo);
            }
        }

        {
            if (GetNodeInfoForNeighbor(new(0, 0, 1), out NodeInfo neighborInfo))
            {
                UpNeighborInfo = neighborInfo;
            }
        }

        {
            if (GetNodeInfoForNeighbor(new(0, 0, -1), out NodeInfo neighborInfo))
            {
                DownNeighborInfo = neighborInfo;
            }
        }
    }

    public bool GetNodeInfoForNeighbor(Vector3Int offset, out NodeInfo nodeNeighbor)
    {
        Vector3Int gridLocation = Location + offset;

        if (!GridFace.GetNeighborGrid(gridLocation, out GridFace grid))
        {
            nodeNeighbor = null;
            return false;
        }

        if (GridFace != grid)
        {
            gridLocation = grid.GetBoundedGridLocation(RelativePosition);
            gridLocation.z = 0;
        }

        nodeNeighbor = new(grid, gridLocation);
        return true;
    }

    public bool IsOutsideGrid()
    {
        return Location.x < 0 || Location.y < 0 || Location.x > GridFace.MaxXY || Location.y > GridFace.MaxXY || Location.z < 0;
    }

    public static bool IsOutsideGrid(GridFace gridFace, Vector3Int gridLocation)
    {
        return gridLocation.x < 0 || gridLocation.y < 0 || gridLocation.x > gridFace.MaxXY || gridLocation.y > gridFace.MaxXY || gridLocation.z < 0;
    }

    public bool IsAtGridEdge()
    {
        return Location.x == 0 || Location.y == 0 || Location.x == GridFace.MaxXY || Location.y == GridFace.MaxXY;
    }

    public bool IsOutsideGrid(Vector3 size, bool bIsRotated)
    {
        foreach (NodeInfo nodeInfo in GetGridLocations(size, bIsRotated))
        {
            if (IsOutsideGrid(nodeInfo.GridFace, nodeInfo.Location))
            {
                return true;
            }
        }

        return false;
    }

    public Vector3 GetRelativePosition()
    {
        return GetRelativePosition(Vector3.one, false);
    }

    public Vector3 GetRelativePosition(Vector3 size, bool bIsRotated, float fVerticalOffset = 0f)
    {
        if (bIsRotated)
        {
            size = new(size.y, size.x, size.z);
        }

        size.z += fVerticalOffset;

        return GridFace.RelativeGridStart +
            (Location.x + size.x * 0.5f) * GridFace.Right +
            (Location.y + size.y * 0.5f) * GridFace.Forward +
            (Location.z + size.z * 0.5f) * GridFace.Up;
    }

    public Quaternion GetRelativeRotation(bool bIsRotated)
    {
        if (bIsRotated)
        {
            return Quaternion.LookRotation(GridFace.Right, GridFace.Up);
        }

        return Quaternion.LookRotation(GridFace.Forward, GridFace.Up);
    }

    public HashSet<NodeInfo> GetGridLocations(Vector3 size, bool bIsRotated)
    {
        return GetGridLocations(NodeInfo, size, bIsRotated);
    }

    public static HashSet<NodeInfo> GetGridLocations(NodeInfo nodeInfo, Vector3 size, bool bIsRotated)
    {
        if (bIsRotated)
        {
            size = new(size.y, size.x, size.z);
        }

        HashSet<NodeInfo> aNodeInfo = new();
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                for (int z = 0; z < size.z; z++)
                {
                    Vector3Int otherLocation = new(nodeInfo.Location.x + x, nodeInfo.Location.y + y, nodeInfo.Location.z + z);
                    NodeInfo otherNodeInfo = new(nodeInfo.GridFace, otherLocation);
                    aNodeInfo.Add(otherNodeInfo);
                }
            }
        }

        return aNodeInfo;
    }

    public float GetDistanceTo(GridNode to)
    {
        if (GridFace.ParentName != to.GridFace.ParentName) { return float.MaxValue; }

        if (GridFace.Up == to.GridFace.Up)
        {
            return RelativePosition.GetDistanceTo(to.RelativePosition);
        }

        GetClosestEdgeTo(to, out Vector3 closestEdgePosition, out float fDistanceToDestination);

        if (GridFace.Up != -to.GridFace.Up)
        {
            return RelativePosition.GetDistanceTo(closestEdgePosition) + fDistanceToDestination;
        }

        Vector3 oppositeEdgePosition = closestEdgePosition + -GridFace.Up * (GridFace.GridSize + 1);

        return RelativePosition.GetDistanceTo(closestEdgePosition) + GridFace.GridSize + oppositeEdgePosition.GetDistanceTo(to.RelativePosition);
    }

    void GetClosestEdgeTo(GridNode to, out Vector3 closestEdgePosition, out float fDistanceToDestination)
    {
        List<Vector3Int> aEdgeLocationOptions = new()
        {
            new(0, Location.y),
            new(GridFace.MaxXY, Location.y),
            new(Location.x, 0),
            new(Location.x, GridFace.MaxXY)
        };

        fDistanceToDestination = float.MaxValue;
        closestEdgePosition = Vector3.zero;
        foreach (Vector3Int edgeLocation in aEdgeLocationOptions)
        {
            Vector3 edgePosition = GridFace.RelativeGridStart + 
                (edgeLocation.x + 0.5f) * GridFace.Right + 
                (edgeLocation.y + 0.5f) * GridFace.Forward + 
                (edgeLocation.z + 0.5f) * GridFace.Up;

            float fDistance = edgePosition.GetDistanceTo(to.RelativePosition);
            if (fDistance < fDistanceToDestination)
            {
                fDistanceToDestination = fDistance;
                closestEdgePosition = edgePosition;
            }
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public GridFace GridFace => NodeInfo.GridFace;
    public Vector3Int Location => NodeInfo.Location;

    /////////////////////// OPERATORS \\\\\\\\\\\\\\\\\\\\\\\\

    public static bool operator ==(GridNode obj1, GridNode obj2)
    {
        if (obj1 is null && obj2 is null) { return true; }
        if (obj1 is null) { return false; }

        return obj1.Equals(obj2);
    }

    public static bool operator !=(GridNode obj1, GridNode obj2)
    {
        if (obj1 is null && obj2 is null) { return false; }
        if (obj1 is null) { return true; }

        return !obj1.Equals(obj2);
    }

    public override bool Equals(object obj)
    {
        if (obj is not GridNode other) { return false; }

        return NodeInfo == other.NodeInfo;
    }

    public override int GetHashCode()
    {
        return NodeInfo.GetHashCode();
    }

    public override string ToString()
    {
        return NodeInfo.ToString();
    }
}

public class NodeInfo
{
    public GridFace GridFace;
    public Vector3Int Location;

    public NodeInfo(GridFace grid, Vector3Int gridLocation)
    {
        GridFace = grid;
        Location = gridLocation;
    }

    public NodeInfo GetOffsetNodeInfo(Vector3Int offset, bool bIsRotated)
    {
        if (bIsRotated)
        {
            (offset.x, offset.y) = (offset.y, offset.x);
        }

        return new(GridFace, Location + offset);
    }

    /////////////////////// OPERATORS \\\\\\\\\\\\\\\\\\\\\\\\

    public static bool operator ==(NodeInfo obj1, NodeInfo obj2)
    {
        if (obj1 is null && obj2 is null) { return true; }
        if (obj1 is null) { return false; }

        return obj1.Equals(obj2);
    }

    public static bool operator !=(NodeInfo obj1, NodeInfo obj2)
    {
        if (obj1 is null && obj2 is null) { return false; }
        if (obj1 is null) { return true; }

        return !obj1.Equals(obj2);
    }

    public override bool Equals(object obj)
    {
        if (obj is not NodeInfo other) { return false; }

        return GridFace.ParentName == other.GridFace.ParentName && GridFace.FaceName == other.GridFace.FaceName && Location == other.Location;
    }

    public override int GetHashCode()
    {
        return GridFace.ParentName.GetHashCode() + GridFace.FaceName.GetHashCode() + Location.GetHashCode();
    }

    public override string ToString()
    {
        return GridFace.ParentName + "_" + GridFace.FaceName + "_X" + Location.x + "_Y" + Location.y + "_Z" + Location.z;
    }
}