using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlueprintsEditor : IHaveUniverse
{
    [Header("Game Objects")]
    public TMP_InputField BlueprintName;
    public SearchableDropdown BlueprintSelection;

    readonly Dictionary<int, Entity> PlacedEntities = new();

    void OnEnable()
    {
        Universe = new(new UnityEntityRaycaster());

        Universe.BuildManager.ToggleAutoBuild(true);
        Universe.Callbacks.OnEntityPlaced += OnEntityPlaced;

        BlueprintSelection.AddOptions(Universe.PrototypesManager.GetPrototypes<Blueprint>().Map((blueprint) => blueprint.Name));

        WorldPrototype worldPrototype = new()
        {
            IsStartingWorld = true,
            Name = "Editor",
            Size = 200
        };

        World world = new(Universe, worldPrototype);
        Universe.Worlds.Add(world.Name, world);

        Universe.Start();

        EntityPrototype tablePrototype = PrototypesManager.GetPrototype<EntityPrototype>("Architect Table");
        Entity table = new(tablePrototype, Universe, Universe.PlayerManager.CurrentGrid.CenterGridNode, "");
        EntityManager.AddEntity(table);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        Time.timeScale = 1f;
    }

    void Update()
    {
        UpdateControls();

        if (!Universe.IsPaused)
        {
            Universe.Update();
        }
        else
        {
            Universe.PausedUpdate();
        }

        if (!Universe.IsPaused && Input.GetKeyDown(KeyCode.C))
        {
            if (Cursor.visible)
            {
                PlayerManager.ToggleMovement(true);
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                PlayerManager.ToggleMovement(false);
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }
    }

    void OnEntityPlaced(Entity entity)
    {
        entity.Actions.Clear();
        
        EntityAction removeAction = new("Remove", "RemoveIcon", () => {
            EntityManager.RemoveEntity(entity);
            OnEntityRemoved(entity);
        });
        
        entity.Actions.Add(removeAction.Name, removeAction);

        PlacedEntities.Add(entity.ID, entity);
    }

    void OnEntityRemoved(Entity entity)
    {
        PlacedEntities.Remove(entity.ID);
    }

    public void SaveBlueprint()
    {
        string sBlueprintName = BlueprintName.text;

        if (!PrototypesManager.GetPrototype(sBlueprintName, out Blueprint blueprint))
        {
            if (PrototypesManager.Contains(sBlueprintName))
            {
                return;
            }

            blueprint = new()
            {
                Name = BlueprintName.text,
                Properties = new()
            };

            PrototypesManager.Prototypes.Add(blueprint.Name, blueprint);

            BlueprintSelection.AddOptions(new List<string>() { sBlueprintName });
        }

        blueprint.CreateNodesFromEntities(PlacedEntities.Values.ToList());

        PrototypesManager.SavePrototypes();
    }

    public void LoadBlueprint()
    {
        if (BlueprintSelection.options.Count == 0) { return; }

        string sBlueprintName = BlueprintSelection.options[BlueprintSelection.value].text;

        if (!PrototypesManager.GetPrototype(sBlueprintName, out Blueprint blueprint)) { return; }

        GridFace grid = Universe.PlayerManager.CurrentGrid;
        GridNode gridNode = new(grid, blueprint.Midpoint);

        ClearBlueprint();
        List<Entity> aEntities = blueprint.CreateEntitiesFromNodes(Universe, gridNode);
        foreach (Entity entity in aEntities)
        {
            EntityManager.AddEntity(entity);
            OnEntityPlaced(entity);
        }

        BlueprintName.text = sBlueprintName;
    }

    public void DeleteBlueprint()
    {
        if (BlueprintSelection.options.Count == 0) { return; }

        string sBlueprintName = BlueprintSelection.options[BlueprintSelection.value].text;

        PrototypesManager.Prototypes.Remove(sBlueprintName);
        PrototypesManager.SavePrototypes();

        BlueprintSelection.ClearOptions();
        BlueprintSelection.AddOptions(Universe.PrototypesManager.GetPrototypes<Blueprint>().Map((blueprint) => blueprint.Name));
    }

    public void ClearBlueprint()
    {
        foreach (Entity entity in PlacedEntities.Values)
        {
            EntityManager.RemoveEntity(entity);
        }

        PlacedEntities.Clear();
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    PlayerManager PlayerManager => Universe.PlayerManager;
    EntityManager EntityManager => Universe.EntityManager;
    PrototypesManager PrototypesManager => Universe.PrototypesManager;
}
