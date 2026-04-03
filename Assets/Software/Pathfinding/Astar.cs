using System.Collections.Generic;
using UnityEngine;

public class Astar
{
    public readonly GridManager GridManager;

    public List<GridNode> HitNodes = new();

    public Astar(GridManager gridManager)
    {
        GridManager = gridManager;
    }

    public bool GeneratePath(AstarPath path, GridNode to, AstarSearchParameters parameters)
    {
        if (path.Nodes.Count == 0) { return false; }

        if (GeneratePath(path.Nodes[^1], to, parameters, out AstarPath extendedPath))
        {
            return path.ExtendPathWith(extendedPath);
        }

        return false;
    }

    public bool GeneratePath(GridNode from, GridNode to, AstarSearchParameters parameters, out AstarPath path)
    {
        HitNodes.Clear();

        System.Diagnostics.Stopwatch watch = new();
        watch.Start();

        HashSet<GridNode> OpenSet = new() { from };
        HashSet<GridNode> ClosedSet = new();

        from.GScore = 0f;
        from.HScore = parameters.GetHScore(from, from, to);
        from.FScore = from.HScore;
        from.CameFrom = null;

        int nNodesSearched = 0;
        while (OpenSet.Count > 0)
        {
            nNodesSearched++;

            GridNode current = FindCheapestNode(OpenSet);
            OpenSet.Remove(current);
            ClosedSet.Add(current);

            HitNodes.Add(current);

            if (parameters.ReachedGoal(from, current, to))
            {
                watch.Stop();
                bool bSuccess = WalkThePath(from, current, parameters, out path);

                Debug.Log("A* took " + watch.ElapsedMilliseconds + "ms to find a path with " + path.Nodes.Count + " nodes after searching " + nNodesSearched + " nodes.");

                return bSuccess;
            }

            foreach (GridNode neighbor in GridManager.GetNodeNeighborsForPathfinding(current, parameters.Size, parameters.IsRotated))
            {
                if (ClosedSet.Contains(neighbor)) { continue; }

                if (!OpenSet.Contains(neighbor))
                {
                    neighbor.GScore = float.MaxValue;
                    neighbor.HScore = parameters.GetHScore(from, neighbor, to);
                    neighbor.FScore = neighbor.HScore;

                    OpenSet.Add(neighbor);
                }

                float fTentativeGScore = current.GScore + 1f;
                if (fTentativeGScore < neighbor.GScore)
                {
                    neighbor.CameFrom = current;
                    neighbor.GScore = fTentativeGScore;
                    neighbor.FScore = neighbor.GScore + neighbor.HScore;
                }
            }
        }

        Debug.Log("A* failed to find a path in " + watch.ElapsedMilliseconds + "ms after searching " + nNodesSearched + " nodes.");
        
        path = null;
        return false;
    }

    GridNode FindCheapestNode(HashSet<GridNode> OpenSet)
    {
        GridNode cheapest = null;
        foreach (GridNode node in OpenSet)
        {
            if (cheapest == null || node.FScore < cheapest.FScore)
            {
                cheapest = node;
            }
        }

        return cheapest;
    }

    bool WalkThePath(GridNode from, GridNode to, AstarSearchParameters parameters, out AstarPath path)
    {
        List<GridNode> aNodes = new() { to };

        while (to != from)
        {
            aNodes.Add(to.CameFrom);
            to = to.CameFrom;
        }

        aNodes.Reverse();

        path = new(parameters.GridManager, aNodes, parameters.Size, parameters.IsRotated);

        return true;
    }
}