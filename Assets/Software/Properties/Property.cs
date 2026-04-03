using Newtonsoft.Json.Linq;

public class Property
{
    public bool IsDisabled { get; protected set; }

    public virtual void Start()
    {

    }

    public virtual void Update()
    {
        
    }

    public virtual void PausedUpdate()
    {
        
    }

    public virtual void Removed()
    {
        
    }

    public void SetEnabled()
    {
        IsDisabled = false;
        Enabled();
    }

    public void SetDisabled()
    {
        IsDisabled = true;
        Disabled();
    }

    public virtual void Enabled()
    {

    }

    public virtual void Disabled()
    {

    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\

    public virtual JObject ToJSON()
    {
        JObject json = new();

        return json;
    }

    public virtual void FromJSON(JObject json)
    {
        
    }
}

public class EntityProperty : Property
{
    public Entity Entity { get; set; }

    public EntityProperty(Entity entity)
    {
        Entity = entity;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public EntityPrototype EntityPrototype => Entity.Prototype;
    public string EntityName => EntityPrototype.Name;

    public Universe Universe => Entity.Universe;
    public Astar Astar => Universe.Astar;
    public UniverseCallbacks Callbacks => Universe.Callbacks;
    public UniverseControls Controls => Universe.Controls;
    public EntityRaycaster Raycaster => Universe.Raycaster;
    public SelectionManager SelectionManager => Universe.SelectionManager;
    public UnassignedJobQueue UnassignedJobQueue => Universe.UnassignedJobQueue;
    public EntityManager EntityManager => Universe.EntityManager;
    public GridManager GridManager => Universe.GridManager;
    public GameSoundManager GameSoundManager => Universe.GameSoundManager;
    public PrototypesManager PrototypesManager => Universe.PrototypesManager;
}

public class WorldProperty : Property
{
    public World World { get; set; }

    public WorldProperty(World world)
    {
        World = world;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public WorldPrototype WorldPrototype => World.Prototype;

    public Universe Universe => World.Universe;
    public Astar Astar => Universe.Astar;
    public UniverseCallbacks Callbacks => Universe.Callbacks;
    public UniverseControls Controls => Universe.Controls;
    public EntityRaycaster Raycaster => Universe.Raycaster;
    public SelectionManager SelectionManager => Universe.SelectionManager;
    public UnassignedJobQueue UnassignedJobQueue => Universe.UnassignedJobQueue;
    public EntityManager EntityManager => Universe.EntityManager;
    public GridManager GridManager => Universe.GridManager;
    public GameSoundManager GameSoundManager => Universe.GameSoundManager;
    public PrototypesManager PrototypesManager => Universe.PrototypesManager;
}