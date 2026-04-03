using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

enum CraftingState
{
    CHOOSE_TABLE,
    FIND_MATERIALS,
    GET_MATERIAL_FROM_STOCKPILE,
    BRING_MATERIALS_TO_TABLE,
    PERFORM_CRAFTING
}

public class WorkMaterial
{
    public string Name = "";
    public int Count = 0;

    public WorkMaterial()
    {

    }

    public WorkMaterial(string sName, int nCount)
    {
        Name = sName;
        Count = nCount;
    }

    public WorkMaterial(WorkMaterial material)
    {
        Name = material.Name;
        Count = material.Count;
    }
}

public class CraftingJob : Job
{
    // Job Specific Properties
    public readonly Recipe Recipe;
    public GameSound CraftSound;
    public Entity ChosenTable;

    // Worker Specific Properties
    IHaveInventory Carrying;
    PathfindingProperty Pathfinding;

    // Chosen Items and Locations
    IHaveInventory ChosenStockpile;

    // Job State
    float CurrentJobCompletionSec;
    CraftingState CurrentSubState;
    readonly List<WorkMaterial> CurrentRequiredMaterials = new();
    readonly Dictionary<string, InventoryProperty> PlacedMaterials = new();

    public CraftingJob(Recipe recipe, Entity table, Universe universe, string sFaction) :
        base(universe, recipe.JobVerbPrefix + " " + GetMaterialDescription(recipe.Outputs, false), sFaction, recipe.CraftingIcon)
    {
        ChosenTable = table;
        Recipe = recipe;

        foreach (WorkMaterial material in Recipe.Inputs)
        {
            CurrentRequiredMaterials.Add(new WorkMaterial(material));
        }
    }

    public override bool CanPerformJob(Entity worker)
    {
        if (!HasRequiredMaterials(worker, Recipe.Inputs))
        {
            return false;
        }

        if (ChosenTable == null)
        {
            return FindSuitableLocationForJob(worker, Recipe.CraftingTables, out Entity _);
        }

        return IsSuitableLocationForJob(worker, ChosenTable);
    }

    public override float GetJobCost(Entity worker)
    {
        if (ChosenTable != null)
        {
            worker.GridNode.GetDistanceTo(ChosenTable.GridNode);
        }

        return 0f;
    }

    public override string GetJobProgress()
    {
        if (MoreMaterialsRequired(CurrentRequiredMaterials))
        {
            return GetMaterialDescription(CurrentRequiredMaterials);
        }

        return Math.Round(Recipe.TimeToCompleteSec - CurrentJobCompletionSec, 2) + " Seconds Left";
    }

    void UpdateDescription()
    {
        ChosenTable.Description.Update("Crafting", GetJobProgress());
    }

    public override bool OnAssigned()
    {
        if (ChosenTable != null)
        {
            ChosenTable.Flags.IsReserved = true;
        }

        return true;
    }

    public override void Reset()
    {
        // State

        // Reservations
        if (ChosenTable != null)
        {
            ChosenTable.Flags.IsReserved = false;
        }

        foreach (IHaveInventory input in PlacedMaterials.Values)
        {
            input.Entity.Flags.IsReserved = false;
        }

        // Pathfinding
        Pathfinding?.Path?.InterruptPath();

        // Sounds
        GameSoundManager.StopSound(JobID, Recipe.CraftSound);

        // Descriptions
        ChosenTable?.Description.Remove("Crafting");
        ChosenTable?.Description.Remove("Resource");
    }

    public override void Start(Entity worker)
    {
        Carrying = worker.GetInterface<IHaveInventory>();
        Pathfinding = worker.GetProperty<PathfindingProperty>();

        CurrentSubState = CraftingState.CHOOSE_TABLE;
    }

    public override void Update()
    {
        switch (CurrentSubState)
        {
            case CraftingState.CHOOSE_TABLE:
                ChooseTable();
                return;
            case CraftingState.FIND_MATERIALS:
                FindMaterials();
                return;
            case CraftingState.GET_MATERIAL_FROM_STOCKPILE:
                GetMaterialsFromStockpile();
                return;
            case CraftingState.BRING_MATERIALS_TO_TABLE:
                BringMaterialsToTable();
                return;
            case CraftingState.PERFORM_CRAFTING:
                PerformCrafting();
                return;
        }
    }

    void ChooseTable()
    {
        if (ChosenTable != null || FindSuitableLocationForJob(Worker, Recipe.CraftingTables, out ChosenTable))
        {
            CurrentSubState = CraftingState.FIND_MATERIALS;
            return;
        }

        State = JobState.REQUEUE;
    }

    void FindMaterials()
    {
        if (!GetNextMaterial(CurrentRequiredMaterials, out WorkMaterial material))
        {
            CurrentSubState = CraftingState.PERFORM_CRAFTING;
            return;
        }

        foreach (var (sInventoryName, _) in Carrying.GetInventories())
        {
            if (sInventoryName == material.Name)
            {
                CurrentSubState = CraftingState.BRING_MATERIALS_TO_TABLE;
                return;
            }
        }

        if (!FindRetrievableContainer(Worker, material.Name, out ChosenStockpile))
        {
            State = JobState.REQUEUE;
            return;
        }

        CurrentSubState = CraftingState.GET_MATERIAL_FROM_STOCKPILE;
    }

    void GetMaterialsFromStockpile()
    {
        if (!MoveNextTo(Pathfinding, ChosenStockpile.Entity, 2.0f))
        {
            return;
        }

        WorkMaterial material = GetNextMaterial(CurrentRequiredMaterials);
        if (!Carrying.TransferInventory(ChosenStockpile, material.Name, material.Count))
        {
            State = JobState.REQUEUE;
            return;
        }

        if (Carrying.GetInventory(material.Name, out InventoryProperty inventory) && inventory.Entity.GetProperty(out TransportProperty transport))
        {
            GameSoundManager.PlaySound(transport.Prototype.PickupSound, Worker.CurrentRelativePosition);
        }

        CurrentSubState = CraftingState.BRING_MATERIALS_TO_TABLE;
    }

    void BringMaterialsToTable()
    {
        if (!MoveNextTo(Pathfinding, ChosenTable, 2.0f))
        {
            return;
        }

        WorkMaterial material = GetNextMaterial(CurrentRequiredMaterials);
        if (!Carrying.RemoveInventory(material.Name, material.Count, out InventoryProperty removed))
        {
            CurrentSubState = CraftingState.FIND_MATERIALS;
            return;
        }

        if (removed.Entity.GetProperty(out TransportProperty transport))
        {
            GameSoundManager.PlaySound(transport.Prototype.DropSound, Worker.CurrentRelativePosition);
        }

        material.Count -= removed.GetCurrentStackSize(removed.EntityName);
        if (PlacedMaterials.TryGetValue(material.Name, out InventoryProperty placed))
        {
            placed.TransferInventory(removed, removed.EntityName);
        }
        else
        {
            NodeInfo inputNodeInfo = ChosenTable.GridNode.NodeInfo.GetOffsetNodeInfo(new(0, 0, 1), ChosenTable.IsRotated);
            PlaceInventoryAndCombine(removed, inputNodeInfo);
            PlacedMaterials.Add(removed.EntityName, removed);
        }

        UpdateDescription();

        if (MoreMaterialsRequired(CurrentRequiredMaterials))
        {
            CurrentSubState = CraftingState.FIND_MATERIALS;
        }
        else
        {
            CurrentSubState = CraftingState.PERFORM_CRAFTING;
        }
    }

    void PerformCrafting()
    {
        if (!MoveNextTo(Pathfinding, ChosenTable, 2.0f))
        {
            return;
        }

        GameSoundManager.PlayReapetingSound(JobID, Recipe.CraftSound, ChosenTable.CurrentRelativePosition, 1f);

        CurrentJobCompletionSec += Time.deltaTime;
        if (CurrentJobCompletionSec < Recipe.TimeToCompleteSec)
        {
            UpdateDescription();
            return;
        }

        GameSoundManager.PlaySound(Recipe.CompleteSound, ChosenTable.CurrentRelativePosition);

        NodeInfo outputNodeInfo = ChosenTable.GridNode.NodeInfo.GetOffsetNodeInfo(new(2, 0, 1), ChosenTable.IsRotated);
        RemoveInputsAndPlaceOutputs(PlacedMaterials, Recipe.Outputs, outputNodeInfo, Worker.Faction);

        State = JobState.COMPLETED;
    }
}
