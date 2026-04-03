using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class WorldGenerator
{
    public readonly World World;

    public WorldGenerator(World world)
    {
        World = world;
    }

    public void Generate()
    {
        CreateFactions();

        CreateNature();
    }

    void CreateFactions()
    {
        foreach (string sFactionName in WorldPrototype.Factions)
        {
            FactionPrototype faction = PrototypesManager.GetPrototype<FactionPrototype>(sFactionName);

            if (!Universe.GridManager.GetGrid(faction.WorldName, faction.WorldSideName, out GridFace grid)) { continue; }

            if (faction.StartingBase != "")
            {
                PrototypesManager.GetPrototype(faction.StartingBase, out Blueprint baseBlueprint);
                GridNode gridNode = GetRandomUnoccupiedGridNode(grid, grid.RelativeGridCenter, Vector3.one, 5f);
                CreateBlueprint(baseBlueprint, gridNode);
            }

            PrototypesManager.GetPrototype(faction.PawnName, out EntityPrototype pawnPrototype);
            for (int i = 0; i < faction.PawnCount; i++)
            {
                GridNode gridNode = GetRandomUnoccupiedGridNode(grid, grid.RelativeGridCenter, pawnPrototype.Size, 5f);

                Entity pawn = new(pawnPrototype, Universe, gridNode, faction.Name);
                EntityManager.AddEntity(pawn);

                if (pawn.GetInterface(out IHaveInventory carrying))
                {
                    foreach (WorkMaterial material in faction.StartingInventory)
                    {
                        carrying.AddInventory(material.Name, material.Count);
                    }
                }
            }
        }
    }

    void CreateNature()
    {
        foreach (WorldNatureData nature in WorldPrototype.Nature)
        {
            foreach (GridFace grid in Universe.GridManager.GetGrids(World.Name))
            {
                PrototypesManager.GetPrototype(nature.EntityName, out EntityPrototype prototype);

                for (int i = 0; i < nature.Count; i++)
                {
                    GridNode gridNode = GetRandomUnoccupiedGridNode(grid, grid.RelativeGridCenter, prototype.Size, (grid.GridSize - 1) / 2f);

                    Entity entity = new(prototype, Universe, gridNode, FactionManager.NONE_FACTION);
                    EntityManager.AddEntity(entity);
                }
            }
        }

    }

    GridNode GetRandomUnoccupiedGridNode(GridFace grid, Vector3 position, Vector3 size, float fRadius)
    {
        GridNode gridNode = null;
        while (gridNode == null)
        {
            gridNode = grid.GetRandomGridNodeFromPosition(position, fRadius);
            foreach (NodeInfo nodeInfo in gridNode.GetGridLocations(size, false))
            {
                if (GridManager.GetOrCreateNode(nodeInfo).Entity != null)
                {
                    gridNode = null;
                    break;
                }
            }
        }

        return gridNode;
    }

    public void CreateBlueprint(Blueprint blueprint, GridNode gridNode)
    {
        List<Entity> aEntities = blueprint.CreateEntitiesFromNodes(Universe, gridNode);

        foreach (Entity entity in aEntities)
        {
            EntityManager.AddEntity(entity);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    WorldPrototype WorldPrototype => World.Prototype;

    Universe Universe => World.Universe;
    GridManager GridManager => Universe.GridManager;
    EntityManager EntityManager => Universe.EntityManager;
    PrototypesManager PrototypesManager => Universe.PrototypesManager;
}
