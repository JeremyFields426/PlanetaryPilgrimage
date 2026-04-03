using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum JobState
{
    QUEUED,
    IN_PROGRESS,
    COMPLETED,
    CANCELLED,
    REQUEUE
}

public abstract class Job
{
    public string Name { get; protected set; }
    public string FactionPerformingJob { get; protected set; }
    public string Icon { get; protected set; }
    public string JobID { get; protected set; }

    public Universe Universe { get; protected set; }
    public Entity Worker { get; set; }

    public JobState State { get; set; } = JobState.QUEUED;
    public bool CanRequeue { get; set; } = true;

    public Job(Universe universe, string sName, string sFaction, string sIcon)
    {
        Universe = universe;
        Name = sName;
        FactionPerformingJob = sFaction;
        Icon = sIcon;
        JobID = Guid.NewGuid().ToString();
    }

    public virtual void Start(Entity worker)
    {
        
    }

    public virtual void Update()
    {
        State = JobState.COMPLETED;
    }

    public bool RequeueJob()
    {
        if (!CanRequeue)
        {
            return CancelJob();
        }

        if (!OnRequeue())
        {
            return false;
        }

        State = JobState.QUEUED;
        Worker = null;

        return true;
    }

    public bool CancelJob()
    {
        if (!OnCancel())
        {
            return false;
        }

        State = JobState.CANCELLED;

        return true;
    }

    public virtual bool OnAssigned()
    {
        return true;
    }

    public virtual bool OnCancel()
    {
        Reset();
        return true;
    }

    public virtual bool OnRequeue()
    {
        Reset();
        return true;
    }

    public virtual bool OnComplete()
    {
        Reset();
        return true;
    }

    public virtual void Reset()
    {
        
    }

    public virtual bool CanPerformJob(Entity worker)
    {
        return true;
    }

    public virtual float GetJobCost(Entity worker) 
    {
        return 0;
    }

    public virtual Vector3 GetJobPosition()
    {
        return Vector3.zero;
    }

    public virtual string GetJobProgress()
    {
        return "";
    }

    ////////////////// HELPERS \\\\\\\\\\\\\\\\\\\
    
    public bool MoveNextTo(PathfindingProperty pathfinding, Entity target, float fRange)
    {
        switch (pathfinding.MoveNextTo(target, fRange))
        {
            case MOVE_STATE.IN_PROGRESS: return false;
            case MOVE_STATE.FAILED: State = JobState.CANCELLED; return false;
            case MOVE_STATE.COMPLETED: return true;
            default: return false;
        }
    }

    public bool FindStockpileContainer(Entity worker, string sInventoryName, out IHaveInventory chosenContainer)
    {
        chosenContainer = null;

        foreach (IHaveInventory container in EntityManager.GetEntitiesByInterface<IHaveInventory>())
        {
            if (!container.Entity.Flags.IsBuilt) { continue; }
            if (!container.IsStorable()) { continue; }
            if (container.Entity.Faction != worker.Faction) { continue; }

            if (container.GetAllowedAmountRemaining(sInventoryName) == 0) { continue; }

            if (chosenContainer == null)
            {
                chosenContainer = container;
                continue;
            }
        }

        return chosenContainer != null;
    }

    public bool FindRetrievableContainer(Entity worker, string sInventoryName, out IHaveInventory chosenContainer)
    {
        chosenContainer = null;

        foreach (IHaveInventory container in EntityManager.GetEntitiesByInterface<IHaveInventory>())
        {
            if (!container.Entity.Flags.IsBuilt) { continue; }
            if (!container.IsRetrievable()) { continue; }
            if (container.Entity.Faction != worker.Faction) { continue; }

            if (container.GetCurrentStackSize(sInventoryName) == 0) { continue; }

            if (chosenContainer == null)
            {
                chosenContainer = container;
                continue;
            }
        }

        return chosenContainer != null;
    }

    public static bool FindSuitableLocationForJob(Entity worker, List<string> aTableNames, out Entity chosenTable)
    {
        foreach (string sTableName in aTableNames)
        {
            foreach (Entity entity in worker.Universe.EntityManager.GetEntitiesByName(sTableName))
            {
                if (!IsSuitableLocationForJob(worker, entity)) { continue; }

                chosenTable = entity;
                return true;
            }
        }

        chosenTable = null;
        return false;
    }

    public static bool IsSuitableLocationForJob(Entity worker, Entity table)
    {
        if (!table.Flags.IsBuilt) { return false; }

        if (table.Flags.IsReserved) { return false; }

        if (table.Faction != FactionManager.NONE_FACTION && table.Faction != worker.Faction) { return false; }

        return true;
    }

    public void RemoveInputsAndPlaceOutputs(Dictionary<string, InventoryProperty> aInputs, List<WorkMaterial> aOutputs, NodeInfo outputNodeInfo, string sFaction)
    {
        GridNode outputGridNode = GridManager.GetOrCreateNode(outputNodeInfo);

        foreach (InventoryProperty input in aInputs.Values)
        {
            EntityManager.RemoveEntity(input.Entity);
        }

        foreach (WorkMaterial material in aOutputs)
        {
            if (material.Name == "" || material.Count == 0) { return; }

            EntityPrototype prototype = PrototypesManager.GetPrototype<EntityPrototype>(material.Name);
            Entity output = new(prototype, Universe, outputGridNode, sFaction);

            if (output.GetInterface(out InventoryProperty inventory))
            {
                inventory.AddInventory(material.Name, material.Count);
                PlaceInventoryAndCombine(inventory, outputNodeInfo);
            }
        }
    }

    public void PlaceInventoryAndCombine(InventoryProperty inventory, NodeInfo inventoryNodeInfo)
    {
        bool bPlaced = false;
        GridNode currentNode = GridManager.GetOrCreateNode(inventoryNodeInfo);
        while (!bPlaced)
        {
            if (currentNode.Entity == null)
            {
                inventory.Entity.UpdateGridNode(currentNode, false);
                EntityManager.AddEntity(inventory.Entity);
                inventory.MoveToGround();
                bPlaced = true;
            }
            else if (currentNode.Entity.GetInterface(out IHaveInventory container) && container.TransferInventory(inventory, inventory.EntityName))
            {
                bPlaced = true;
            }

            currentNode = GridManager.GetOrCreateNode(currentNode.UpNeighborInfo);
        }
    }

    public static string GetMaterialDescription(List<WorkMaterial> aMaterials, bool bIncludeCounts = true)
    {
        string sMaterials = "";

        foreach (WorkMaterial material in aMaterials)
        {
            if (bIncludeCounts)
            {
                sMaterials += material.Name + " (" + material.Count + "), ";
            }
            else
            {
                sMaterials += material.Name + ", ";
            }
        }
        
        if (aMaterials.Count > 0) 
        {
            sMaterials = sMaterials[..^2];
        }

        return sMaterials;
    }

    public static bool HasRequiredMaterials(Entity worker, List<WorkMaterial> aRequiredMaterials)
    {
        List<WorkMaterial> aCopyRequiredMaterials = new();
        foreach (WorkMaterial material in aRequiredMaterials)
        {
            aCopyRequiredMaterials.Add(new WorkMaterial(material));
        }

        if (worker.GetInterface(out IHaveInventory carrying))
            {
                foreach (WorkMaterial material in aCopyRequiredMaterials)
                {
                    material.Count -= carrying.GetCurrentStackSize(material.Name);
                }
            }

        foreach (IHaveInventory container in worker.Universe.EntityManager.GetEntitiesByInterface<IHaveInventory>())
        {
            if (!container.Entity.Flags.IsBuilt) { continue; }
            if (!container.IsRetrievable()) { continue; }
            if (container.Entity.Faction != worker.Faction) { continue; }

            foreach (WorkMaterial material in aCopyRequiredMaterials)
            {
                material.Count -= container.GetCurrentStackSize(material.Name);
            }
        }

        return aCopyRequiredMaterials.All((material) => material.Count <= 0);
    }

    public static bool GetNextMaterial(List<WorkMaterial> aMaterials, out WorkMaterial nextMaterial)
    {
        foreach (WorkMaterial material in aMaterials)
        {
            if (material.Count != 0)
            {
                nextMaterial = material;
                return true;
            }
        }

        nextMaterial = new();
        return false;
    }

    public static WorkMaterial GetNextMaterial(List<WorkMaterial> aMaterials)
    {
        GetNextMaterial(aMaterials, out WorkMaterial material);
        return material;
    }

    public static bool MoreMaterialsRequired(List<WorkMaterial> aMaterials)
    {
        return GetNextMaterial(aMaterials, out WorkMaterial _);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public EntityManager EntityManager => Universe.EntityManager;
    public PrototypesManager PrototypesManager => Universe.PrototypesManager;
    public GameSoundManager GameSoundManager => Universe.GameSoundManager;
    public UnassignedJobQueue UnassignedJobQueue => Universe.UnassignedJobQueue;
    public GridManager GridManager => Universe.GridManager;
}

public abstract class TaskSequence
{
    public JobState State { get; set; }
    public Entity Worker { get; protected set; }

    public TaskSequence(Entity worker)
    {
        Worker = worker;
    }

    public abstract void Start();
    public abstract void Execute();
}
