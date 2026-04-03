using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ConstructionProperty : EntityProperty
{
    public readonly ConstructionPrototype Prototype;

    string ConstructionJobID = "";

    public ConstructionProperty(Entity entity, ConstructionPrototype prototype) : base(entity)
    {
        Prototype = prototype;

        Entity.Description.Update("Construction", Job.GetMaterialDescription(prototype.RequiredMaterials));
    }

    public override void Start()
    {
        if (!Entity.Flags.IsBuilt)
        {
            CreateConstructionJob(Entity.Faction);
        }
        else
        {
            Entity.Description.Remove("Construction");
        }
    }

    public override void Update()
    {
        
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void CreateConstructionJob(string sFaction)
    {
        GridManager.RemoveEntityNodes(Entity);

        Entity.CurrentColor = new(0.0f, 1.0f, 1.0f, 0.25f);

        ConstructionJob job = new(this, Entity, sFaction);
        ConstructionJobID = job.JobID;
        UnassignedJobQueue.AddNewJob(job);

        Entity.Actions.Remove(Prototype.ActionName);

        EntityAction action = new("Cancel " + Prototype.ActionName, "CancelIcon", CancelJob);
        Entity.Actions.Add(action.Name, action);
    }

    public void CompleteConstruction()
    {
        GridManager.AddEntityNodes(Entity);

        Entity.Flags.IsBuilt = true;
        Entity.CurrentColor = Color.white;
        Entity.Actions.Remove("Cancel " + Prototype.ActionName);
        Universe.Callbacks.OnEntityUpdated(Entity);
    }

    void CancelJob()
    {
        UnassignedJobQueue.CancelJob(ConstructionJobID);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
}

public class ConstructionPrototype : PropertyPrototype
{
    public string ActionName = "";
    public string JobVerbPrefix = "";
    public string ConstructionIcon = "";
    public string ConstructionSound = ""; 
    public int TimeToCompleteSec = 0;
    public string CompleteSound = "";
    public string AssociatedSkill = "";
    public int ExperienceGained = 0;
    public List<WorkMaterial> RequiredMaterials = new(); 
    public List<string> ConstructionTables = new();
}

enum ConstructionState
{
    FIND_MATERIALS,
    GET_MATERIAL_FROM_STOCKPILE,
    BRING_MATERIALS_TO_CONSTRUCTION,
    PERFORM_CONSTRUCTION
}

public class ConstructionJob : Job
{
    // Job Specific Properties
    readonly Entity EntityToConstruct;
    readonly ConstructionProperty Construction;
    
    // Worker Specific Properties
    PathfindingProperty Pathfinding;
    IHaveInventory Carrying;

    // Chosen Items and Locations
    IHaveInventory ChosenStockpile;

    // Job State
    float CurrentJobCompletionSec;
    ConstructionState CurrentSubState;
    readonly List<WorkMaterial> CurrentRequiredMaterials;

    public ConstructionJob(
        ConstructionProperty construction, 
        Entity entityToConstruct, 
        string sFaction
    ) :
        base(construction.Universe, construction.Prototype.JobVerbPrefix + " " + entityToConstruct.Prototype.Name, sFaction, construction.Prototype.ConstructionIcon)
    {
        EntityToConstruct = entityToConstruct;
        Construction = construction;

        CurrentRequiredMaterials = new(Construction.Prototype.RequiredMaterials);
    }

    public override bool CanPerformJob(Entity worker)
    {
        if (!HasRequiredMaterials(worker, CurrentRequiredMaterials))
        {
            return false;
        }

        return true;
    }

    public override float GetJobCost(Entity worker)
    {
        return worker.GridNode.GetDistanceTo(EntityToConstruct.GridNode);
    }

    public override string GetJobProgress()
    {
        if (MoreMaterialsRequired(CurrentRequiredMaterials))
        {
            return GetMaterialDescription(CurrentRequiredMaterials);
        }

        return Math.Round(Construction.Prototype.TimeToCompleteSec - CurrentJobCompletionSec, 2) + " Seconds Left";
    }

    public override bool OnCancel()
    {
        Reset();
        return EntityManager.RemoveEntity(EntityToConstruct);
    }

    public override void Reset()
    {
        // State

        // Reservations

        // Pathfinding
        Pathfinding?.Path?.InterruptPath();

        // Sounds
        GameSoundManager.StopSound(JobID, Construction.Prototype.ConstructionSound);

        // Descriptions
        if (!MoreMaterialsRequired(CurrentRequiredMaterials))
        {
            EntityToConstruct.Description.Remove("Construction");
        }
    }

    void UpdateDescription()
    {
        EntityToConstruct.Description.Update("Construction", GetJobProgress());
    }

    public override void Start(Entity worker)
    {
        Pathfinding = worker.GetProperty<PathfindingProperty>();
        Carrying = worker.GetInterface<IHaveInventory>();

        CurrentSubState = ConstructionState.FIND_MATERIALS;

        UpdateDescription();
    }

    public override void Update()
    {
        switch (CurrentSubState)
        {
            case ConstructionState.FIND_MATERIALS:
                ChooseStockpile();
                return;
            case ConstructionState.GET_MATERIAL_FROM_STOCKPILE:
                GetMaterialsFromStockpile();
                return;
            case ConstructionState.BRING_MATERIALS_TO_CONSTRUCTION:
                BringMaterialsToConstruction();
                return;
            case ConstructionState.PERFORM_CONSTRUCTION:
                PerformConstruction();
                return;
        }
    }

    void ChooseStockpile()
    {
        if (!GetNextMaterial(CurrentRequiredMaterials, out WorkMaterial material))
        {
            CurrentSubState = ConstructionState.PERFORM_CONSTRUCTION;
            return;
        }

        foreach (var (sInventoryName, _) in Carrying.GetInventories())
        {
            if (sInventoryName == material.Name)
            {
                CurrentSubState = ConstructionState.BRING_MATERIALS_TO_CONSTRUCTION;
                return;
            }
        }

        if (!FindRetrievableContainer(Worker, material.Name, out ChosenStockpile))
        {
            State = JobState.REQUEUE;
            return;
        }

        CurrentSubState = ConstructionState.GET_MATERIAL_FROM_STOCKPILE;
    }

    void GetMaterialsFromStockpile()
    {
        if (!MoveNextTo(Pathfinding, ChosenStockpile.Entity, 2.0f))
        {
            return;
        }

        if (!GetNextMaterial(CurrentRequiredMaterials, out WorkMaterial material))
        {
            CurrentSubState = ConstructionState.PERFORM_CONSTRUCTION;
            return;
        }

        if (!Carrying.TransferInventory(ChosenStockpile, material.Name, material.Count))
        {
            State = JobState.REQUEUE;
            return;
        }

        if (Carrying.GetInventory(material.Name, out InventoryProperty inventory) && inventory.Entity.GetProperty(out TransportProperty transport))
        {
            GameSoundManager.PlaySound(transport.Prototype.PickupSound, Worker.CurrentRelativePosition);
        }

        CurrentSubState = ConstructionState.BRING_MATERIALS_TO_CONSTRUCTION;
    }

    void BringMaterialsToConstruction()
    {
        if (!MoveNextTo(Pathfinding, EntityToConstruct, 2.0f))
        {
            return;
        }

        WorkMaterial material = GetNextMaterial(CurrentRequiredMaterials);
        if (!Carrying.RemoveInventory(material.Name, material.Count, out InventoryProperty removed))
        {
            CurrentSubState = ConstructionState.FIND_MATERIALS;
            return;
        }

        if (removed.Entity.GetProperty(out TransportProperty transport))
        {
            GameSoundManager.PlaySound(transport.Prototype.DropSound, Worker.CurrentRelativePosition);
        }

        material.Count -= removed.GetCurrentStackSize(removed.EntityName);

        UpdateDescription();

        if (MoreMaterialsRequired(CurrentRequiredMaterials))
        {
            CurrentSubState = ConstructionState.FIND_MATERIALS;
        }
        else
        {
            CurrentSubState = ConstructionState.PERFORM_CONSTRUCTION;
        }
    }

    void PerformConstruction()
    {
        if (!MoveNextTo(Pathfinding, EntityToConstruct, 2.0f))
        {
            return;
        }

        GameSoundManager.PlayReapetingSound(JobID, Construction.Prototype.ConstructionSound, Worker.CurrentRelativePosition, 1f);

        CurrentJobCompletionSec += Time.deltaTime;
        if (CurrentJobCompletionSec < Construction.Prototype.TimeToCompleteSec)
        {
            UpdateDescription();
            return;
        }

        GameSoundManager.PlaySound(Construction.Prototype.CompleteSound, EntityToConstruct.CurrentRelativePosition);

        Construction.CompleteConstruction();

        State = JobState.COMPLETED;
    }
}
