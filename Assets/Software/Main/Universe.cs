using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using System;
using System.Linq;
using System.IO;
using Newtonsoft.Json.Linq;

public class Universe
{
    public EntityRaycaster Raycaster { get; protected set; }

    public PlayerManager PlayerManager { get; protected set; }
    public SelectionManager SelectionManager { get; protected set; }
    public BuildManager BuildManager { get; protected set; }
    public EntityManager EntityManager { get; protected set; }
    public PrototypesManager PrototypesManager { get; protected set; }
    public GridManager GridManager { get; protected set; }
    public GameSoundManager GameSoundManager { get; protected set; }
    public UnassignedJobQueue UnassignedJobQueue { get; protected set; }

    public Astar Astar { get; protected set; }

    public UniverseCallbacks Callbacks { get; protected set; }
    public UniverseControls Controls { get; protected set; }

    public Dictionary<string, World> Worlds { get; protected set; }

    public bool IsPaused { get; protected set; }
    public bool AllowInteractionWhilePaused { get; protected set; }
    public bool LockCursorAfterResumed { get; set; } = true;

    public Universe(EntityRaycaster raycaster)
    {
        Raycaster = raycaster;
        Raycaster.SetUniverse(this);

        PlayerManager = new(this);
        SelectionManager = new(this);
        BuildManager = new(this);
        EntityManager = new(this);
        PrototypesManager = new("Prototypes");
        GridManager = new();
        GameSoundManager = new(this);
        UnassignedJobQueue = new(this);

        Astar = new(GridManager);

        Callbacks = new();
        Controls = new();

        Worlds = new();

        IsPaused = false;
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\

    public void CreateUniverse()
    {
        foreach (WorldPrototype worldPrototype in PrototypesManager.GetPrototypes<WorldPrototype>())
        {
            World world = new(this, worldPrototype);
            Worlds.Add(world.Name, world);
            Callbacks.OnWorldAdded?.Invoke(world);

            world.CreateWorld();
        }

        Start();
    }

    public void SaveUniverse(string sSaveFileName)
    {
        JObject json = new();

        List<JObject> aWorlds = new();
        foreach (World world in Worlds.Values)
        {
            aWorlds.Add(world.ToJSON());
        }

        json["Worlds"] = JSONUtils.ToJSON(aWorlds);
        json["Entity Manager"] = EntityManager.ToJSON();
        json["Player Manager"] = PlayerManager.ToJSON();
        
        string sSaveFileFullName = sSaveFileName + ".json";
        string sSaveFilePath = Path.Combine(Application.streamingAssetsPath, "Saves", sSaveFileFullName);
        using StreamWriter writer = new(sSaveFilePath);

        writer.Write(json);
    }

    public void LoadUniverse(string sSaveFileName)
    {
        string sSaveFileFullName = sSaveFileName + ".json";
        string sSaveFilePath = Path.Combine(Application.streamingAssetsPath, "Saves", sSaveFileFullName);
        using StreamReader reader = new(sSaveFilePath);

        JObject json = JObject.Parse(reader.ReadToEnd());

        List<JObject> aWorlds = json["Worlds"].ToObject<List<JObject>>();
        foreach (JObject worldJson in aWorlds)
        {
            World world = World.FromJSON(this, worldJson);
            Worlds.Add(world.Name, world);
        }

        EntityManager.FromJSON(json["Entity Manager"].ToObject<JObject>());
        PlayerManager.FromJSON(json["Player Manager"].ToObject<JObject>());

        Start();
    }

    public void ReloadUniverse()
    {
        foreach (World world in Worlds.Values)
        {
            Callbacks.OnWorldRemoved?.Invoke(world);
        }

        Worlds.Clear();

        CreateUniverse();
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void Start()
    {
        foreach (World world in Worlds.Values)
        {
            world.Start();
        }

        PlayerManager.Start();
        SelectionManager.Start();
        BuildManager.Start();
    }

    public void Update()
    {
        UpdateOrbitSimulation(0.05f, null, false);

        foreach (World world in Worlds.Values)
        {
            world.UpdatePosition();
            world.Update();
        }

        PlayerManager.Update();
        BuildManager.Update();
        SelectionManager.Update();
        UnassignedJobQueue.Update();
        EntityManager.Update();
        GameSoundManager.Update();
    }

    public void PausedUpdate()
    {
        if (AllowInteractionWhilePaused)
        {
            PlayerManager.Update();
            BuildManager.Update();
            SelectionManager.Update();
        }
    }

    public void UpdateOrbitSimulation(float fFixedDeltaTime, World relativeBody, bool bIsRelativeToBody)
    {
        if (IsPaused) { return; }

        foreach (World world in Worlds.Values)
        {
            world.UpdateSimulatedVelocity(fFixedDeltaTime);
        }   

        foreach (World world in Worlds.Values)
        {
            world.UpdateSimulatedPosition(fFixedDeltaTime, relativeBody, bIsRelativeToBody);
        }
    }

    public void ResetSimulation()
    {
        foreach (World world in Worlds.Values)
        {
            world.ResetSimulation();
        }
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public void ResumeGame()
    {
        IsPaused = false;
        AllowInteractionWhilePaused = false;
        Callbacks.OnGameResumed?.Invoke();
    }

    public void PauseGame(bool bAllowInteraction)
    {
        IsPaused = true;
        AllowInteractionWhilePaused = bAllowInteraction;
        Callbacks.OnGamePaused?.Invoke();
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public bool GetSun(out World sun)
    {
        foreach (World world in Worlds.Values)
        {
            if (world.Prototype.EmitsLight)
            {
                sun = world;
                return true;
            }
        }

        sun = null;
        return false;
    }
}
