using System;
using System.Collections.Generic;
using UnityEngine;

public class BlueprintNode
{
    public string EntityName;
    public bool IsRotated;
    public Vector3Int Offset;
}

public class Blueprint : Prototype
{
    public Vector3Int Midpoint = Vector3Int.zero;
    public List<BlueprintNode> Nodes = new();

    public void CreateNodesFromEntities(List<Entity> aEntities)
    {
        Nodes = new();

        int nMinX = int.MaxValue;
        int nMaxX = 0;
        int nMinY = int.MaxValue;
        int nMaxY = 0;
        foreach (Entity entity in aEntities)
        {
            nMinX = Math.Min(nMinX, entity.GridNode.Location.x);
            nMinY = Math.Min(nMinY, entity.GridNode.Location.y);
            nMaxX = Math.Max(nMaxX, entity.GridNode.Location.x);
            nMaxY = Math.Max(nMaxY, entity.GridNode.Location.y);
        }

        Midpoint = new(Mathf.FloorToInt((nMinX + nMaxX) / 2f), Mathf.FloorToInt((nMinY + nMaxY) / 2f), 0);
        foreach (Entity entity in aEntities)
        {
            BlueprintNode node = new()
            {
                EntityName = entity.Name,
                IsRotated = entity.IsRotated,
                Offset = entity.GridNode.Location - Midpoint
            };

            Nodes.Add(node);
        }
    }

    public List<Entity> CreateEntitiesFromNodes(Universe universe, GridNode startNode)
    {
        List<Entity> aEntities = new();
        foreach (BlueprintNode blueprintNode in Nodes)
        {
            EntityPrototype prototype = universe.PrototypesManager.GetPrototype<EntityPrototype>(blueprintNode.EntityName);

            GridNode gridNode = new(startNode.GridFace, startNode.Location + blueprintNode.Offset);
            Entity entity = new(prototype, universe, gridNode, FactionManager.PLAYER_FACTION, blueprintNode.IsRotated);

            aEntities.Add(entity);
        }

        return aEntities;
    }
}