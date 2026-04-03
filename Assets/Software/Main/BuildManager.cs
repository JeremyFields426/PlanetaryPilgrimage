using System.Collections.Generic;
using UnityEngine;

public class BuildManager
{
    readonly Universe Universe;

    public Entity Blueprint { get; protected set; }
    public EntityPrototype BuildPrototype { get; protected set; }
    public bool Rotate { get; protected set; }
    public bool AutoBuild { get; protected set; }

    public BuildManager(Universe universe)
    {
        Universe = universe;
    }

    public void Start()
    {
        
    }

    public void Update()
    {
        if (BuildPrototype == null)
        {
            return;
        }

        if (!ToggleBuilding())
        {
            return;
        }

        ToggleRotation();

        if (!Raycaster.Raycast(Controls.MousePosition, Controls.MouseDirection, 100f, GetIgnoredEntitiesForRaycast(), out Vector3 hit))
        {
            RemoveBlueprint();
            return;
        }

        hit -= Controls.MouseDirection * 0.05f;

        GridFace gridFace = Universe.GridManager.GetClosestGrid(RelativeBody.Name, RelativeBody.CurrentPosition, hit);
        GridNode gridNode = gridFace.GetGridNode(hit);

        CreateOrUpdateBlueprint( gridNode);

        bool bCanPlaceBlueprint = CanPlaceBlueprint();
        SelectionManager.UpdateSelectionColor(bCanPlaceBlueprint ? Color.green : Color.red);
        if (bCanPlaceBlueprint && Controls.LeftClick)
        {
            PlaceBlueprint();
        }
    }

    bool ToggleBuilding()
    {
        if (Controls.RightClick)
        {
            SetPrototype(null);
            return false;
        }

        return true;
    }

    void ToggleRotation()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            Rotate = !Rotate;
        }
    }

    public void SetPrototype(EntityPrototype prototype)
    {
        RemoveBlueprint();

        if (prototype != null)
        {
            BuildPrototype = prototype;
            SelectionManager.ToggleSelections(false);
        }
        else
        {
            BuildPrototype = null;
            SelectionManager.ResetSelectionColor();
            SelectionManager.ToggleSelections(true);
        }
    }

    void CreateOrUpdateBlueprint(GridNode gridNode)
    {
        if (Blueprint == null)
        {
            Blueprint = new(BuildPrototype, Universe, gridNode, FactionManager.PLAYER_FACTION, Rotate);
            
            Callbacks.OnEntityAdded?.Invoke(Blueprint);
            Callbacks.OnBuildingBlueprintUpdated?.Invoke(Blueprint);

            SelectionManager.SelectEntity(Blueprint);
        }
        else
        {
            Blueprint.UpdateGridNode(gridNode, Rotate);
            Callbacks.OnBuildingBlueprintUpdated?.Invoke(Blueprint);
        }
    }

    void PlaceBlueprint()
    {
        Entity blueprint = Blueprint;

        if (AutoBuild)
        {
            blueprint.Flags.IsBuilt = true;
        }
        else
        {
            blueprint.Flags.IsBuilt = false;
        }

        RemoveBlueprint();

        EntityManager.AddEntity(blueprint);

        Callbacks.OnEntityPlaced?.Invoke(blueprint);
    }

    void RemoveBlueprint()
    {
        if (Blueprint != null)
        {
            SelectionManager.DeselectEntity(Blueprint);

            Callbacks.OnEntityRemoved?.Invoke(Blueprint);
            Callbacks.OnBuildingBlueprintUpdated?.Invoke(null);
            Blueprint = null;
        }
    }

    HashSet<string> GetIgnoredEntitiesForRaycast()
    {
        HashSet<string> aIgnored = new();
        if (Blueprint != null)
        {
            aIgnored.Add(Blueprint.GameObjectName);
        }

        return aIgnored;
    }

    public bool CanPlaceBlueprint()
    {
        if (Blueprint == null) { return false; }

        if (Blueprint.GridNode.IsOutsideGrid(BuildPrototype.Size, Rotate)) { return false; }

        if (Universe.GridManager.IsNodeBlocked(Blueprint.GridNode.NodeInfo, Blueprint.Prototype.Size, Blueprint.IsRotated)) { return false; }

        return true;
    }

    public void ToggleAutoBuild(bool bAutoBuild)
    {
        AutoBuild = bAutoBuild;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    UniverseControls Controls => Universe.Controls;
    UniverseCallbacks Callbacks => Universe.Callbacks;
    PlayerManager PlayerManager => Universe.PlayerManager;
    EntityManager EntityManager => Universe.EntityManager;
    SelectionManager SelectionManager => Universe.SelectionManager;
    PrototypesManager PrototypesManager => Universe.PrototypesManager;
    EntityRaycaster Raycaster => Universe.Raycaster;

    World RelativeBody => PlayerManager.RelativeBody;
}