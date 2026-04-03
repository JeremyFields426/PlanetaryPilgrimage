using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class GridFace
{
    public readonly string ParentName;
    public readonly string FaceName;
    public readonly int GridSize;
    public readonly Vector3 Up;
    public readonly Vector3 Right;
    public readonly Vector3 Forward;

    public readonly GridNode CenterGridNode;
    public readonly Vector3 RelativeGridCenter;
    public readonly Vector3 RelativeGridStart;

    public readonly Vector3[] GridPoints;
    public readonly Dictionary<Vector3, GridFace> NeighborGrids = new();

    public GridFace(string sParentName, int nGridSize, Vector3 relativeGridCenter, Vector3 up)
    {
        ParentName = sParentName;
        FaceName = CubeUtils.GetFaceName(up);
        GridSize = nGridSize;

        Up = up;
        CubeUtils.GetRightAndForwardDirectionsFromUp(up, out Right, out Forward);

        RelativeGridCenter = relativeGridCenter;
        RelativeGridStart = RelativeGridCenter - GridSize / 2f * Right - GridSize / 2f * Forward;
        CenterGridNode = new(this, new(GridSize / 2, GridSize / 2, 0));

        GridPoints = GenerateGridPoints().ToArray();
    }

    public bool GetNeighborGrid(Vector3Int gridLocation, out GridFace neighborGrid)
    {
        if (gridLocation.x < 0)
        {
            return NeighborGrids.TryGetValue(-Right, out neighborGrid);
        }
        else if (gridLocation.x > MaxXY)
        {
            return NeighborGrids.TryGetValue(Right, out neighborGrid);
        }
        else if (gridLocation.y < 0)
        {
            return NeighborGrids.TryGetValue(-Forward, out neighborGrid);
        }
        else if (gridLocation.y > MaxXY)
        {
            return NeighborGrids.TryGetValue(Forward, out neighborGrid);
        }
        else
        {
            neighborGrid = this;
            return true;
        }
    }

    /////////////////////// HELPERS \\\\\\\\\\\\\\\\\\\\\\\\

    public GridNode GetUnboundedGridNode(Vector3 position)
    {
        Vector3Int gridLocation = GetUnboundedGridLocation(position);

        return new(this, gridLocation);
    }

    public GridNode GetGridNode(Vector3 position)
    {
        Vector3Int gridLocation = GetBoundedGridLocation(position);

        return new(this, gridLocation);
    }

    public Vector3Int GetUnboundedGridLocation(Vector3 position)
    {
        int x = Mathf.FloorToInt(Vector3.Dot(position - RelativeGridStart, Right));
        int y = Mathf.FloorToInt(Vector3.Dot(position - RelativeGridStart, Forward));
        int z = Mathf.FloorToInt(Vector3.Dot(position - RelativeGridStart, Up));

        return new(x, y, z);
    }

    public Vector3Int GetBoundedGridLocation(Vector3 position)
    {
        Vector3Int gridLocation = GetUnboundedGridLocation(position);

        gridLocation.x = MathUtils.MinMax(gridLocation.x, 0, MaxXY);
        gridLocation.y = MathUtils.MinMax(gridLocation.y, 0, MaxXY);
        gridLocation.z = MathUtils.MinMax(gridLocation.z, 0, int.MaxValue);

        return gridLocation;
    }

    public GridNode GetRandomGridNodeFromPosition(Vector3 relativePosition, float fDistance)
    {
        float x = Random.Range(-fDistance, fDistance);
        float y = Random.Range(-fDistance, fDistance);

        relativePosition += Right * x + Forward * y;

        return GetGridNode(relativePosition);
    }

    public bool IsPositionOutsideGrid(Vector3 position)
    {
        return IsOutsideGrid(GetUnboundedGridLocation(position));
    }

    public bool IsOutsideGrid(Vector3Int gridLocation)
    {
        return GridNode.IsOutsideGrid(this, gridLocation);
    }

    public List<Vector3> GenerateGridPoints()
    {
        List<Vector3> aPositions = new();
        
        float z = 0.1f;

        for (int x = 0; x < GridSize; x++)
        {
            aPositions.Add(RelativeGridStart + x * Right + z * Up);
            aPositions.Add(RelativeGridStart + x * Right + GridSize * Forward + z * Up);
            aPositions.Add(RelativeGridStart + (x + 1) * Right + GridSize * Forward + z * Up);
            aPositions.Add(RelativeGridStart + (x + 1) * Right + z * Up);
        }

        for (int y = 0; y < GridSize; y++)
        {
            aPositions.Add(RelativeGridStart + y * Forward + z * Up);
            aPositions.Add(RelativeGridStart + y * Forward + GridSize * Right + z * Up);
            aPositions.Add(RelativeGridStart + (y + 1) * Forward + GridSize * Right + z * Up);
            aPositions.Add(RelativeGridStart + (y + 1) * Forward + z * Up);
        }

        return aPositions;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public int MaxXY => GridSize - 1;
    public Quaternion Rotation => Up.GetRotation();
}