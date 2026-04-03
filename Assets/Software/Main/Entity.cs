using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class EntityFlags
{
    public bool IsBuilt { get; set; } = true;
    public bool IsReserved { get; set; } = false;
    public bool IsIdle { get; set; } = true;
    public bool IsDrafted { get; set; } = false;
}

public class Entity
{
    public Universe Universe;
    public EntityPrototype Prototype { get; protected set; }
    public EntityProperties Properties { get; protected set; }

    public int ID { get; protected set; }
    public string DisplayName { get; set; }
    public string Faction { get; protected set; }
    public GridNode GridNode { get; protected set; }
    public Entity ParentEntity { get; protected set; }
    public EntityDescription Description { get; protected set; }
    public Dictionary<string, EntityAction> Actions { get; protected set; }
    public EntityFlags Flags { get; protected set; }

    public string ModelName { get; set; }
    public bool UseCustomCollider { get; set; }

    public bool IsRotated { get; protected set; }
    public Vector3 CurrentRelativePosition { get; protected set; }
    public Quaternion CurrentRelativeRotation { get; protected set; }
    public Vector3 CurrentRelativeScale { get; protected set; }
    public Color CurrentColor { get; set; } = Color.white;

    public Entity(
        EntityPrototype prototype,
        Universe universe,
        GridNode gridNode,
        string sFaction,
        bool bIsRotated = false,
        Entity parent = null)
    {
        Prototype = prototype;
        Universe = universe;

        ID = EntityManager.GetNextEntityID();
        GridNode = gridNode;
        ParentEntity = parent;
        DisplayName = Name;
        Description = new(Prototype.Information);
        Actions = new();
        Flags = new();

        SetFaction(sFaction);

        ModelName = Prototype.ModelName;
        UseCustomCollider = true;

        IsRotated = bIsRotated;
        CurrentRelativePosition = gridNode.GetRelativePosition(Prototype.Size, IsRotated);
        CurrentRelativeRotation = gridNode.GetRelativeRotation(IsRotated);
        CurrentRelativeScale = Vector3.one;

        Properties = new(this, Universe.PrototypesManager, prototype.Properties);
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\

    public JObject ToJSON()
    {
        JObject json = new()
        {
            ["Name"] = Name,
            ["Faction"] = Faction,
            ["Is Rotated"] = IsRotated,
            ["Grid Node"] = GridNode.ToJSON(),
            ["Properties"] = Properties.ToJSON()
        };

        return json;
    }

    public static Entity FromJSON(Universe universe, JObject json)
    {
        string sPrototypeName = json["Name"].ToObject<string>();
        string sFaction = json["Faction"].ToObject<string>();
        bool bIsRotated = json["Is Rotated"].ToObject<bool>();
        GridNode gridNode = GridNode.FromJSON(universe.GridManager, json["Grid Node"].ToObject<JObject>());

        EntityPrototype entityPrototype = universe.PrototypesManager.GetPrototype<EntityPrototype>(sPrototypeName);
        Entity entity = new(entityPrototype, universe, gridNode, sFaction, bIsRotated);
        entity.Properties.FromJSON(json["Properties"].ToObject<JObject>());

        return entity;
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void StartEntity()
    {
        Properties.Start();
    }

    public void UpdateEntity()
    {
        Properties.Update();
    }

    public void UpdatePausedEntity()
    {
        Properties.PausedUpdate();
    }

    public void RemovedEntity()
    {
        Properties.Removed();
    }

    public void UpdateParentEntity(Entity parent)
    {
        ParentEntity = parent;
    }

    public void UpdatePositionAndRotation(Vector3 position, Quaternion rotation)
    {
        CurrentRelativePosition = position;
        CurrentRelativeRotation = rotation;

        Callbacks.OnEntityUpdated?.Invoke(this);
    }

    public void UpdatePositionRotationAndScale(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        CurrentRelativePosition = position;
        CurrentRelativeRotation = rotation;
        CurrentRelativeScale = scale;

        Callbacks.OnEntityUpdated?.Invoke(this);
    }

    public void UpdateGridNode(GridNode gridNode, bool bIsRotated)
    {
        GridNode = gridNode;

        IsRotated = bIsRotated;
        CurrentRelativePosition = gridNode.GetRelativePosition(Prototype.Size, IsRotated);
        CurrentRelativeRotation = gridNode.GetRelativeRotation(IsRotated);

        Callbacks.OnEntityUpdated?.Invoke(this);
    }

    public void FaceTowards(Entity entity)
    {
        Vector3 forward = CurrentRelativePosition.GetDirectionTo(entity.CurrentRelativePosition);
        Quaternion rotation = Quaternion.LookRotation(forward, GridFace.Up);
        UpdatePositionAndRotation(CurrentRelativePosition, rotation);
    }

    public void SetFaction(string sFaction)
    {
        Faction = sFaction;

        if (Faction != FactionManager.NONE_FACTION && Faction != FactionManager.PLAYER_FACTION)
        {
            Description.Update("Faction", Faction);
        }
    }

    /////////////////////// HELPERS \\\\\\\\\\\\\\\\\\\\\\\\

    public HashSet<NodeInfo> GetGridLocations()
    {
        return GridNode.GetGridLocations(Prototype.Size, IsRotated);
    }

    public P GetProperty<P>() where P : EntityProperty
    {
        return Properties.GetProperty<P>();
    }

    public bool GetProperty<P>(out P property) where P : EntityProperty
    {
        return Properties.GetProperty(out property);
    }

    public bool HasProperty<P>() where P : EntityProperty
    {
        return Properties.HasProperty<P>();
    }

    public I GetInterface<I>()
    {
        return Properties.GetInterface<I>();
    }

    public bool GetInterface<I>(out I i)
    {
        return Properties.GetInterface(out i);
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public string Name => Prototype.Name;
    public string GameObjectName => Name + "-" + ID;

    public GridFace GridFace => GridNode.GridFace;

    UniverseCallbacks Callbacks => Universe.Callbacks;
    EntityManager EntityManager => Universe.EntityManager;
}

public class EntityPrototype : Prototype
{
    public string ModelName = "";
    public Vector3 Size = Vector3.zero;
    public bool IsWalkable = false;
    public bool BlocksTravel = false;
    public bool CanClimb = false;
    public string Information = "";
}