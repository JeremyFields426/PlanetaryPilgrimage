using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class TransportProperty : EntityProperty
{
    public readonly TransportPrototype Prototype;

    string TransportJobID = "";
    string PickupJobID = "";

    public TransportProperty(Entity entity, TransportPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        if (TransportJobID == "")
        {
            AddTransportAction();
        }
        else
        {
            CreateTransportJob(FactionManager.PLAYER_FACTION);
        }

        if (PickupJobID == "")
        {
            AddPickupAction();
        }
        else
        {
            CreatePickupJob();
        }

        Callbacks.OnJobFinished += (job) => {
            if (job.JobID == TransportJobID) {
                AddTransportAction();
            }

            if (job.JobID == PickupJobID) {
                AddPickupAction();
            }
        };
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    public override JObject ToJSON()
    {
        JObject json = new()
        {
            ["Transport Job ID"] = TransportJobID,
            ["Pickup Job ID"] = PickupJobID,
        };

        return json;
    }

    public override void FromJSON(JObject json)
    {
        TransportJobID = json["Transport Job ID"].ToObject<string>();
        PickupJobID = json["Pickup Job ID"].ToObject<string>();
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void AddTransportAction()
    {
        Entity.Actions.Remove("Cancel " + Prototype.TransportActionName);

        EntityAction action = new(Prototype.TransportActionName, Prototype.TransportIcon, Entity.Faction, () => CreateTransportJob(FactionManager.PLAYER_FACTION));
        Entity.Actions.Add(Prototype.TransportActionName, action);

        TransportJobID = "";
    }

    public void CreateTransportJob(string sFaction)
    {
        if (sFaction == FactionManager.PLAYER_FACTION && SelectionManager.GetSelectedInterface(out IHaveInventory container) && container.IsStorable())
        {
            TransportJob job = new(this, Entity, container, sFaction);
            UnassignedJobQueue.AddNewJob(job);
            TransportJobID = job.JobID;
        }
        else
        {
            TransportJob job = new(this, Entity, sFaction);
            UnassignedJobQueue.AddNewJob(job);
            TransportJobID = job.JobID;
        }

        Entity.Actions.Remove(Prototype.TransportActionName);

        EntityAction action = new("Cancel " + Prototype.TransportActionName, "CancelIcon", Entity.Faction, CancelTransportJob);
        Entity.Actions.Add(action.Name, action);
    }

    public void CreateTransportToJob(IHaveInventory container, string sFaction)
    {
        TransportJob job = new(this, Entity, container, sFaction);
        UnassignedJobQueue.AddNewJob(job);
        TransportJobID = job.JobID;

        Entity.Actions.Remove(Prototype.TransportActionName);

        EntityAction action = new("Cancel " + Prototype.TransportActionName, "CancelIcon", Entity.Faction, CancelTransportJob);
        Entity.Actions.Add(action.Name, action);
    }

    void CancelTransportJob()
    {
        UnassignedJobQueue.CancelJob(TransportJobID);
    }

    void AddPickupAction()
    {
        Entity.Actions.Remove("Cancel " + Prototype.PickupActionName);
        
        EntityAction action = new(Prototype.PickupActionName, Prototype.PickupIcon, Entity.Faction, CreatePickupJob);
        Entity.Actions.Add(action.Name, action);

        PickupJobID = "";
    }

    public void CreatePickupJob()
    {
        List<WorkerProperty> aWorkers = SelectionManager.GetSelectedPlayerPawns();
        if (aWorkers.Count == 0)
        {
            aWorkers = EntityManager.GetPlayerPawns();
            aWorkers.Sort((a, b) => a.Entity.GridNode.GetDistanceTo(Entity.GridNode).CompareTo(b.Entity.GridNode.GetDistanceTo(Entity.GridNode)));
        }

        CreatePickupJob(aWorkers);
    }

    public void CreatePickupJob(List<WorkerProperty> aWorkers)
    {
        if (aWorkers.Count == 0)  { return; }

        WorkerProperty worker = aWorkers[0];
        PickupJob job = new(this, Entity, worker.Entity.Faction);
        worker.AddNewJob(job, false);
        PickupJobID = job.JobID;

        Entity.Actions.Remove(Prototype.PickupActionName);

        EntityAction action = new("Cancel " + Prototype.PickupActionName, "CancelIcon", Entity.Faction, CancelPickupJob);
        Entity.Actions.Add(action.Name, action);
    }

    void CancelPickupJob()
    {
        UnassignedJobQueue.CancelJob(PickupJobID);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
}

public class TransportPrototype : PropertyPrototype
{
    public string TransportActionName = "";
    public string TransportJobVerbPrefix = "";
    public string TransportIcon = "";
    public string PickupActionName = "";
    public string PickupJobVerbPrefix = "";
    public string PickupIcon = "";
    public string PickupSound = "";
    public string DropSound = "";
}

enum TransportState
{
    CHOOSE_STOCKPILE,
    GET_MATERIALS,
    BRING_MATERIALS_TO_STOCKPILE
}

public class TransportJob : Job
{
    // Job Specific Properties
    readonly InventoryProperty InventoryToTransport;
    readonly TransportProperty Transport;

    // Worker Specific Properties
    StockpileProperty Carrying;
    PathfindingProperty Pathfinding;

    // Chosen Items and Locations
    IHaveInventory ChosenStockpile;

    // Job State
    TransportState CurrentSubState;
    readonly bool IsHaulTo;

    public TransportJob(TransportProperty transport, Entity entityToTransport, string sFaction) :
        base(transport.Universe, transport.Prototype.TransportJobVerbPrefix + " " + entityToTransport.Name, sFaction, transport.Prototype.TransportIcon)
    {
        InventoryToTransport = entityToTransport.GetProperty<InventoryProperty>();
        Transport = transport;
    }

    public TransportJob(TransportProperty transport, Entity entityToTransport, IHaveInventory container, string sFaction) :
        base(transport.Universe, transport.Prototype.TransportJobVerbPrefix + " " + entityToTransport.Name, sFaction, transport.Prototype.TransportIcon)
    {
        InventoryToTransport = entityToTransport.GetProperty<InventoryProperty>();
        Transport = transport;
        ChosenStockpile = container;
        IsHaulTo = true;

        CurrentSubState = TransportState.GET_MATERIALS;
    }

    public override bool CanPerformJob(Entity worker)
    {
        if (!FindStockpileContainer(worker, InventoryToTransport.EntityName, out IHaveInventory _))
        {
            return false;
        }

        return true;
    }

    public override float GetJobCost(Entity worker)
    {
        return worker.GridNode.GetDistanceTo(InventoryToTransport.Entity.GridNode);
    }

    public override void Reset()
    {
        Pathfinding?.Path?.InterruptPath();

        Worker?.Actions.Remove("Cancel " + Name);
    }

    public override void Start(Entity worker)
    {
        Carrying = worker.GetProperty<StockpileProperty>();
        Pathfinding = worker.GetProperty<PathfindingProperty>();

        if (IsHaulTo)
        {
            CurrentSubState = TransportState.GET_MATERIALS;
        }
        else
        {
            CurrentSubState = TransportState.CHOOSE_STOCKPILE;
        }
    }

    public override void Update()
    {
        switch (CurrentSubState)
        {
            case TransportState.CHOOSE_STOCKPILE:
                ChooseStockpile();
                return;
            case TransportState.GET_MATERIALS:
                GetMaterials();
                return;
            case TransportState.BRING_MATERIALS_TO_STOCKPILE:
                BringMaterialsToStockpile();
                return;
        }
    }

    void ChooseStockpile()
    {
        foreach (var (sInventoryName, _) in Carrying.GetInventories())
        {
            if (sInventoryName == InventoryToTransport.EntityName)
            {
                CurrentSubState = TransportState.BRING_MATERIALS_TO_STOCKPILE;
                return;
            }
        }

        if (!FindStockpileContainer(Worker, InventoryToTransport.EntityName, out ChosenStockpile))
        {
            State = JobState.REQUEUE;
            return;
        }

        CurrentSubState = TransportState.GET_MATERIALS;
    }

    void GetMaterials()
    {
        if (InventoryToTransport.CurrentStackSize == 0)
        {
            State = JobState.CANCELLED;
            return;
        }

        if (!MoveNextTo(Pathfinding, InventoryToTransport.Entity, 2.0f))
        {
            return;
        }

        if (!Carrying.TransferInventory(InventoryToTransport, InventoryToTransport.EntityName))
        {
            State = JobState.REQUEUE;
            return;
        }

        GameSoundManager.PlaySound(Transport.Prototype.PickupSound, Worker.CurrentRelativePosition);

        if (InventoryToTransport.CurrentStackSize == 0)
        {
            EntityAction action = new("Cancel " + Name, "CancelIcon", () => UnassignedJobQueue.CancelJob(JobID));
            Worker.Actions.Add(action.Name, action);
        }

        CurrentSubState = TransportState.BRING_MATERIALS_TO_STOCKPILE;
    }

    void BringMaterialsToStockpile()
    {
        if (!MoveNextTo(Pathfinding, ChosenStockpile.Entity, 2.0f))
        {
            return;
        }

        if (!ChosenStockpile.TransferInventory(Carrying, InventoryToTransport.EntityName))
        {
            CurrentSubState = TransportState.CHOOSE_STOCKPILE;
            return;
        }

        GameSoundManager.PlaySound(Transport.Prototype.DropSound, Worker.CurrentRelativePosition);

        if (InventoryToTransport.CurrentStackSize > 0)
        {
            CurrentSubState = TransportState.GET_MATERIALS;
            return;
        }

        State = JobState.COMPLETED;
    }
}

public class PickupJob : Job
{
    // Job Specific Properties
    readonly InventoryProperty InventoryToPickup;
    readonly TransportProperty Transport;

    // Worker Specific Properties
    StockpileProperty Carrying;
    PathfindingProperty Pathfinding;

    // Chosen Items and Locations

    // Job State

    public PickupJob(TransportProperty transport, Entity entityToPickup, string sFaction) :
        base(transport.Universe, transport.Prototype.PickupJobVerbPrefix + " " + entityToPickup.Name, sFaction, transport.Prototype.PickupIcon)
    {
        InventoryToPickup = entityToPickup.GetProperty<InventoryProperty>();
        Transport = transport;
    }

    public override bool CanPerformJob(Entity worker)
    {
        return true;
    }

    public override float GetJobCost(Entity worker)
    {
        return worker.GridNode.GetDistanceTo(InventoryToPickup.Entity.GridNode);
    }

    public override void Reset()
    {
        Pathfinding?.Path?.InterruptPath();
    }

    public override void Start(Entity worker)
    {
        Carrying = worker.GetProperty<StockpileProperty>();
        Pathfinding = worker.GetProperty<PathfindingProperty>();
    }

    public override void Update()
    {
        if (!MoveNextTo(Pathfinding, InventoryToPickup.Entity, 2.0f))
        {
            return;
        }

        if (!Carrying.TransferInventory(InventoryToPickup, InventoryToPickup.EntityName))
        {
            State = JobState.CANCELLED;
            return;
        }

        GameSoundManager.PlaySound(Transport.Prototype.PickupSound, Worker.CurrentRelativePosition);

        State = JobState.COMPLETED;
    }
}