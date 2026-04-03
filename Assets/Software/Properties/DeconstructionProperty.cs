using System;
using System.Xml;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class DeconstructionProperty : EntityProperty
{
    public readonly DeconstructionPrototype Prototype;

    bool IsHaulJob = false;
    bool IsDestroyJob = false;
    string DeconstructionJobFaction = "";
    string DeconstructionJobID = "";

    public DeconstructionProperty(Entity entity, DeconstructionPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        if (DeconstructionJobID == "")
        {
            AddDeconstructionAction();
        }
        else
        {
            CreateDeconstructionJob(DeconstructionJobFaction, IsHaulJob, IsDestroyJob);
        }

        Callbacks.OnJobFinished += (job) => {
            if (job.JobID == DeconstructionJobID) {
                AddDeconstructionAction();
            }
        };

        UpdateDescription();
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    public override JObject ToJSON()
    {
        JObject json = new()
        {
            ["Job ID"] = DeconstructionJobID,
            ["Job Faction"] = DeconstructionJobFaction,
            ["Haul"] = IsHaulJob,
            ["Destroy"] = IsDestroyJob
        };

        return json;
    }

    public override void FromJSON(JObject json)
    {
        DeconstructionJobID = json["Job ID"].ToObject<string>();
        DeconstructionJobFaction = json["Job Faction"].ToObject<string>();
        IsHaulJob = json["Haul"].ToObject<bool>();
        IsDestroyJob = json["Destroy"].ToObject<bool>();
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    void UpdateDescription()
    {
        if (Prototype.InventoryName != "")
        {
            string sResourceDescription = "Provides " + GetYield() + " " + Prototype.InventoryName;
            Entity.Description.Update("Resource", sResourceDescription);
        }
    }


    void AddDeconstructionAction()
    {
        Entity.Actions.Remove("Cancel " + Prototype.ActionName);

        EntityAction action = new(Prototype.ActionName, Prototype.DeconstructionIcon, () => CreateDeconstructionJob(FactionManager.PLAYER_FACTION, false, true));
        Entity.Actions.Add(action.Name, action);

        IsHaulJob = false;
        IsDestroyJob = false;
        DeconstructionJobID = "";
        DeconstructionJobFaction = "";
    }

    void CreateDeconstructionJob(string sFaction, bool bHaulInventory, bool bDestroyEntity)
    {
        DeconstructionJob job = new(this, Entity, sFaction, bHaulInventory, bDestroyEntity);
        UnassignedJobQueue.AddNewJob(job);
        DeconstructionJobID = job.JobID;
        DeconstructionJobFaction = sFaction;
        IsHaulJob = bHaulInventory;

        Entity.Actions.Remove(Prototype.ActionName);
        Entity.Actions.Remove(Prototype.ActionName + "+Haul");
        Entity.Actions.Remove(Prototype.ActionName + "+Destroy");

        EntityAction action = new("Cancel " + Prototype.ActionName, "CancelIcon", CancelJob);
        Entity.Actions.Add(action.Name, action);
    }

    void CancelJob()
    {
        UnassignedJobQueue.CancelJob(DeconstructionJobID);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public int GetYield()
    {
        return Prototype.InventoryCount;
    }
}

public class DeconstructionPrototype : PropertyPrototype
{
    public string ActionName = "";
    public string JobVerbPrefix = "";
    public string DeconstructionIcon = "";
    public string ActionSound = "";
    public string InventoryName = "";
    public int InventoryCount = 0;
    public string DeconstructionAnimation = "";
    public int TimeToCompleteSec = 0;
    public string CompleteSound = "";
    public string AssociatedSkill = "";
    public int ExperienceGained = 0;
}

public enum DeconstructionState
{
    PERFORM_DECONSTRUCTION,
    FINISH_DECONSTRUCTION
}

public class DeconstructionJob : Job
{
    // Job Specific Properties
    readonly Entity EntityToDeconstruct;
    readonly DeconstructionProperty Deconstruction;
    
    // Worker Specific Properties
    PathfindingProperty Pathfinding;

    // Job State
    float CurrentJobCompletionSec;
    DeconstructionState CurrentSubState;
    readonly bool HaulInventory;
    readonly bool DestroyEntity;

    public DeconstructionJob(
        DeconstructionProperty deconstruction, 
        Entity entityToDeconstruct, 
        string sFaction,
        bool bHaulInventory, 
        bool bDestroyEntity
    ) :
        base(deconstruction.Universe, deconstruction.Prototype.JobVerbPrefix + " " + entityToDeconstruct.Prototype.Name, sFaction, deconstruction.Prototype.DeconstructionIcon)
    {
        EntityToDeconstruct = entityToDeconstruct;
        Deconstruction = deconstruction;
        HaulInventory = bHaulInventory;
        DestroyEntity = bDestroyEntity;
    }

    public override bool CanPerformJob(Entity worker)
    {
        return true;
    }

    public override float GetJobCost(Entity worker)
    {
        return worker.GridNode.GetDistanceTo(EntityToDeconstruct.GridNode);
    }

    public override string GetJobProgress()
    {
        return Math.Round(Deconstruction.Prototype.TimeToCompleteSec - CurrentJobCompletionSec, 2) + " Seconds Left";
    }

    public override void Reset()
    {
        // State

        // Reservations

        // Pathfinding
        Pathfinding?.Path?.InterruptPath();

        // Sounds
        GameSoundManager.StopSound(JobID, Deconstruction.Prototype.ActionSound);

        // Descriptions
        EntityToDeconstruct.Description.Remove("Deconstruction");
    }

    void UpdateDescription()
    {
        EntityToDeconstruct.Description.Update("Deconstruction", GetJobProgress());
    }

    public override void Start(Entity worker)
    {
        Pathfinding = worker.GetProperty<PathfindingProperty>();
    }

    public override void Update()
    {
        switch (CurrentSubState)
        {
            case DeconstructionState.PERFORM_DECONSTRUCTION:
                PerformDeconstruction();
                break;
            case DeconstructionState.FINISH_DECONSTRUCTION:
                FinishDeconstruction();
                break;
        }
    }

    void PerformDeconstruction()
    {
        if (!MoveNextTo(Pathfinding, EntityToDeconstruct, 2.0f)) { return; }

        CurrentJobCompletionSec += Time.deltaTime;
        if (CurrentJobCompletionSec < Deconstruction.Prototype.TimeToCompleteSec)
        {
            GameSoundManager.PlayReapetingSound(JobID, Deconstruction.Prototype.ActionSound, Worker.CurrentRelativePosition, 1f);
            UpdateDescription();
            return;
        }

        EntityToDeconstruct.Actions.Remove("Cancel " + Deconstruction.Prototype.ActionName);

        GameSoundManager.StopSound(JobID, Deconstruction.Prototype.ActionSound);
        GameSoundManager.PlaySound(JobID, Deconstruction.Prototype.CompleteSound, EntityToDeconstruct.CurrentRelativePosition);

        Universe.Callbacks.OnPlayAnimation?.Invoke(new(Deconstruction.Prototype.DeconstructionAnimation, EntityToDeconstruct));

        CurrentSubState = DeconstructionState.FINISH_DECONSTRUCTION;
    }

    void FinishDeconstruction()
    {
        if (Universe.Callbacks.IsAnimationPlaying(Deconstruction.Prototype.DeconstructionAnimation, EntityToDeconstruct))
        {
            return;
        }

        if (!EntityManager.RemoveEntity(EntityToDeconstruct))
        {
            State = JobState.CANCELLED;
            return;
        }

        if (Deconstruction.Prototype.InventoryName != "")
        {
            EntityPrototype inventoryPrototype = PrototypesManager.GetPrototype<EntityPrototype>(Deconstruction.Prototype.InventoryName);
            Entity entity = new(inventoryPrototype, Universe, EntityToDeconstruct.GridNode, FactionPerformingJob);
            EntityManager.AddEntity(entity);

            if (entity.GetProperty(out InventoryProperty inventory))
            {
                inventory.AddInventory(entity.Name, Deconstruction.Prototype.InventoryCount);
            }
        }

        State = JobState.COMPLETED;
    }
}
