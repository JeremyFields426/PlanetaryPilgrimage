using System.Collections;
using System.Collections.Generic;
using System.Xml;
using UnityEngine;

public class WanderProperty : EntityProperty
{
    public readonly WanderPrototype Prototype;

    WorkerProperty Worker;
    PathfindingProperty Pathfinding;

    float CurrentIdleTimeSec;
    float MaxIdleTimeSec;
    
    public WanderProperty(Entity entity, WanderPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Worker = Entity.GetProperty<WorkerProperty>();
        Pathfinding = Entity.GetProperty<PathfindingProperty>();
    }

    public override void Update()
    {
        if (Worker.PauseWork)
        {
            CurrentIdleTimeSec = 0f;
            return;
        }

        if (Worker.CurrentJob != null || Pathfinding.Path != null) 
        { 
            CurrentIdleTimeSec = 0;
            MaxIdleTimeSec = Random.Range(Prototype.MinimumIdleTime, Prototype.MaximumIdleTime);
            return;
        }

        CurrentIdleTimeSec += Time.deltaTime;
        if (CurrentIdleTimeSec < MaxIdleTimeSec)
        {
            return;
        }

        WanderJob job = new(this, Entity.Universe);
        Worker.AddNewJob(job);

        CurrentIdleTimeSec = 0;
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    
}

public class WanderPrototype : PropertyPrototype
{
    public string WanderVerbPrefix = "";
    public float MinimumIdleTime = 0f;
    public float MaximumIdleTime = 0f;
    public float MinimumWanderDistance = 0f;
    public float MaximumWanderDistance = 0f;
}

public class WanderJob : Job
{
    // Job Specific Properties
    readonly WanderProperty Wander;

    // Worker Specific Properties
    PathfindingProperty Pathfinding;

    // Job State
    bool StartedWander;
    float WanderDistance;

    public WanderJob(WanderProperty wander, Universe universe) : base(universe, wander.Prototype.WanderVerbPrefix, wander.Entity.Faction, "")
    {
        Wander = wander;
    }

    public override void Start(Entity worker)
    {
        Pathfinding = worker.GetProperty<PathfindingProperty>();

        WanderDistance = Random.Range(Wander.Prototype.MaximumWanderDistance, Wander.Prototype.MaximumWanderDistance);
    }

    public override void Update()
    {
        if (Pathfinding.Path != null) { return; }

        if (StartedWander)
        {
            State = JobState.COMPLETED;
            return;
        }

        if (!Pathfinding.MoveAwayFrom(Wander.Entity, WanderDistance))
        {
            State = JobState.CANCELLED;
            return;
        }

        StartedWander = true;
    }
}