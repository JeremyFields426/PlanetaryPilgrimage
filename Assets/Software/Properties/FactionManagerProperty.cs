
using System.Collections.Generic;
using UnityEngine;

public class Faction
{
    public readonly Universe Universe;
    public readonly FactionManagerPrototype Prototype;

    public readonly string FactionName;
    public readonly List<WorkerProperty> Pawns = new();

    public Faction(Universe universe, string sFactionName, FactionManagerPrototype prototype)
    {
        Universe = universe;
        Prototype = prototype;
        FactionName = sFactionName;
    }

    public void StartRaid()
    {
        List<WorkerProperty> aPawnsInRaid = new();
        foreach (WorkerProperty pawn in Pawns)
        {
            RaidJob job = new(Universe, FactionName, FactionManager.PLAYER_FACTION);
            pawn.AddNewJob(job, false);

            aPawnsInRaid.Add(pawn);

            if (aPawnsInRaid.Count == Prototype.EnemiesPerRaid)
            {
                break;
            }
        }
    }
}

public class FactionManagerProperty : WorldProperty
{
    public readonly FactionManagerPrototype Prototype;

    public readonly Dictionary<string, Faction> Factions = new();

    float RaidTimerSec;

    public FactionManagerProperty(World world, FactionManagerPrototype prototype) : base(world)
    {
        Prototype = prototype;

        Callbacks.OnEntityAdded += AddFactionEntity;
        Callbacks.OnEntityRemoved += RemoveFactionEntity;
    }

    public override void Start()
    {
        
    }

    public override void Update()
    {
        RaidTimerSec += Time.deltaTime;

        if (RaidTimerSec > Prototype.TimeBetweenRaidsSec)
        {
            StartRaid();
        }
    }

    void AddFactionEntity(Entity entity)
    {
        if (entity.Faction == FactionManager.NONE_FACTION || entity.Faction == FactionManager.PLAYER_FACTION) { return; }

        if (!WorldPrototype.Factions.Contains(entity.Faction)) { return; }

        if (!Factions.TryGetValue(entity.Faction, out Faction faction))
        {
            faction = new(Universe, entity.Faction, Prototype);
            Factions.Add(entity.Faction, faction);
        }

        if (entity.GetProperty(out WorkerProperty worker))
        {
            faction.Pawns.Add(worker);
        }
    }

    void RemoveFactionEntity(Entity entity)
    {
        if (!Factions.TryGetValue(entity.Faction, out Faction faction)) { return; }

        if (entity.GetProperty(out WorkerProperty worker))
        {
            faction.Pawns.Remove(worker);
        }
    }

    void StartRaid()
    {
        RaidTimerSec = 0f;

        if (Factions.Count == 0) { return; }

        Faction faction = ListUtils.GetRandomItem(Factions);

        faction.StartRaid();
    }
}

public class FactionManagerPrototype : PropertyPrototype
{
    public int EnemiesPerRaid;
    public float TimeBetweenRaidsSec;
}

public class RaidJob : Job
{
    // Job Specific Properties
    readonly string TargetFaction;

    // Worker Specific Properties
    ICanAttack Attack;
    PathfindingProperty Pathfinding;

    // Chosen Items and Locations

    // Job State
    HealthProperty TargetHealth;
    readonly List<HealthProperty> Targets = new();

    public RaidJob(Universe universe, string sAttackingFaction, string sTargetFaction) :
        base(universe, "Raiding", sAttackingFaction, "")
    {
        TargetFaction = sTargetFaction;
    }

    public override void Start(Entity worker)
    {
        Attack = worker.GetInterface<ICanAttack>();
        Pathfinding = worker.GetProperty<PathfindingProperty>();

        foreach (HealthProperty target in EntityManager.GetEntitiesByProperty<HealthProperty>())
        {
            if (target.Entity.Faction == TargetFaction)
            {
                Targets.Add(target);
            }
        }
    }

    public override void Update()
    {
        if (Targets.Count == 0)
        {
            State = JobState.COMPLETED;
            return;
        }

        if (TargetHealth == null)
        {
            ChooseTarget();
            return;
        }

        if (TargetHealth.IsDead())
        {
            Targets.Remove(TargetHealth);
            TargetHealth = null;
            return;
        }

        Attack.SetTarget(TargetHealth);
    }

    void ChooseTarget()
    {
        TargetHealth = ListUtils.GetRandomItem(Targets);
    }
}
