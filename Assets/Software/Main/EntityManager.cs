using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class EntityManager
{
    readonly Universe Universe;

    int CurrentEntityID = 0;
    public Dictionary<int, Entity> EntitiesByID { get; protected set; } = new();
    public Dictionary<string, List<Entity>> EntitiesByName { get; protected set; } = new();
    public Dictionary<Type, List<EntityProperty>> EntitiesByProperty { get; protected set; } = new();
    public Dictionary<Type, List<EntityProperty>> EntitiesByInterface { get; protected set; } = new();

    public EntityManager(Universe universe)
    {
        Universe = universe;
    }

    public void Start()
    {
        foreach (Entity entity in EntitiesByID.Values)
        {
            entity.StartEntity();
        }
    }

    public void Update()
    {
        List<Entity> aEntities = EntitiesByID.Values.ToList();
        foreach (Entity entity in aEntities)
        {
            entity.UpdateEntity();
        }
    }

    public bool AddEntity(Entity entity)
    {
        if (EntitiesByID.ContainsKey(entity.ID)) { return false; }

        AddEntityToCaches(entity);

        entity.StartEntity();

        Callbacks.OnEntityAdded?.Invoke(entity);

        if (entity.HasProperty<WorkerProperty>())
        {
            Callbacks.OnCharacterAdded?.Invoke(entity);
        }

        return true;
    }

    public bool RemoveEntity(Entity entity)
    {
        if (!EntitiesByID.ContainsKey(entity.ID)) { return false; }

        RemoveEntityFromCaches(entity);

        entity.RemovedEntity();

        Universe.SelectionManager.DeselectEntity(entity);

        Callbacks.OnEntityRemoved?.Invoke(entity);

        if (entity.HasProperty<WorkerProperty>())
        {
            Callbacks.OnCharacterRemoved?.Invoke(entity);
        }

        return true;
    }

    void AddEntityToCaches(Entity entity)
    {
        EntitiesByID.Add(entity.ID, entity);
        EntitiesByName.AddOrCreate(entity.Name, entity);

        foreach (var (type, property) in entity.Properties.PropertiesList)
        {
            EntitiesByProperty.AddOrCreate(type, property);

            foreach (Type interfaceType in property.GetType().GetInterfaces())
            {
                ListUtils.AddOrCreate(EntitiesByInterface, interfaceType, property);
            }
        }

        Universe.GridManager.AddEntityNodes(entity);
    }

    void RemoveEntityFromCaches(Entity entity)
    {
        EntitiesByID.Remove(entity.ID);
        EntitiesByName.Remove(entity.Name, entity);

        foreach (var (type, property) in entity.Properties.PropertiesList)
        {
            EntitiesByProperty.Remove(type, property);

            foreach (Type interfaceType in property.GetType().GetInterfaces())
            {
                ListUtils.Remove(EntitiesByInterface, interfaceType, property);
            }
        }

        Universe.GridManager.RemoveEntityNodes(entity);
    }

    public int GetNextEntityID()
    {
        return CurrentEntityID++;
    }

    public List<Entity> GetEntitiesByName(string sName)
    {
        return EntitiesByName.GetOrCreate(sName);
    }

    public List<P> GetEntitiesByProperty<P>(bool bAllowDisabled = true) where P : EntityProperty
    {
        return EntitiesByProperty.GetOrCreate(typeof(P))
            .Filter((property) => bAllowDisabled || !property.IsDisabled)
            .Map((property) => property.Cast<P>());
    }

    public List<I> GetEntitiesByInterface<I>()
    {
        return EntitiesByInterface.GetOrCreate(typeof(I))
            .Map((property) => property.Cast<I>());
    }

    public List<WorkerProperty> GetPlayerPawns()
    {
        return EntitiesByProperty.GetOrCreate(typeof(WorkerProperty))
            .FilterMap((worker) => worker.Cast<WorkerProperty>(), (worker) => worker.Entity.Faction == FactionManager.PLAYER_FACTION);
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\

    public JObject ToJSON()
    {
        JObject json = new();

        List<JToken> aEntities = new();
        foreach (Entity entity in EntitiesByID.Values)
        {
            aEntities.Add(entity.ToJSON());
        }

        json["Current Entity ID"] = CurrentEntityID;
        json["Entities"] = JToken.FromObject(aEntities);

        return json;
    }

    public void FromJSON(JObject json)
    {
        CurrentEntityID = json["Current Entity ID"].ToObject<int>();

        List<JObject> aEntities = json["Entities"].ToObject<List<JObject>>();
        foreach (JObject entityJson in aEntities)
        {
            Entity entity = Entity.FromJSON(Universe, entityJson);
            AddEntity(entity);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    UniverseCallbacks Callbacks => Universe.Callbacks;
}