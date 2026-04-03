using System;
using System.Collections.Generic;
using System.Drawing;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class World
{
    public readonly Universe Universe;
    public readonly WorldPrototype Prototype;
    public WorldProperties Properties { get; protected set; }

    public Func<Vector3, Vector3> TransformFunc;

    public WorldGenerator WorldGenerator { get; protected set; }

    public Vector3 CurrentPosition { get; protected set; }
    public Vector3 SimulatedPosition { get; protected set; }
    public Vector3 SimulatedVelocity { get; protected set; }
    public Vector3 SimulatedPositionRelativeToBody { get; protected set; }

    public World(Universe universe, WorldPrototype prototype)
    {
        Universe = universe;
        Prototype = prototype;
        Properties = new(this, universe.PrototypesManager, prototype.Properties);

        WorldGenerator = new(this);

        CreateGridFaces();
    }
    
    void CreateGridFaces()
    {
        foreach (Vector3 up in CubeUtils.FaceDirections)
        {
            Vector3 relativeGridCenter = Prototype.Radius * up;
            GridFace grid = new(Name, Prototype.Size, relativeGridCenter, up);

            Universe.GridManager.AddGrid(grid);
        }

        foreach (GridFace grid in Universe.GridManager.GetGrids(Name))
        {
            if (GridManager.GetGrid(Name, grid.Forward, out GridFace forward))
            {
                grid.NeighborGrids.Add(forward.Up, forward);
            }

            if (GridManager.GetGrid(Name, -grid.Forward, out GridFace backward))
            {
                grid.NeighborGrids.Add(backward.Up, backward);
            }

            if (GridManager.GetGrid(Name, grid.Right, out GridFace right))
            {
                grid.NeighborGrids.Add(right.Up, right);
            }

            if (GridManager.GetGrid(Name, -grid.Right, out GridFace left))
            {
                grid.NeighborGrids.Add(left.Up, left);
            }
        }
    }

    public void Start()
    {
        Properties.Start();
    }

    public void Update()
    {
        Properties.Update();
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\

    public JObject ToJSON()
    {
        JObject json = new()
        {
            ["Name"] = Name,
            ["Current Position"] = JSONUtils.ToJSON(CurrentPosition),
            ["Simulated Position"] = JSONUtils.ToJSON(SimulatedPosition),
            ["Simulated Velocity"] = JSONUtils.ToJSON(SimulatedVelocity)
        };

        return json;
    }

    public static World FromJSON(Universe universe, JObject json)
    {
        string sWorldName = json["Name"].ToObject<string>();

        WorldPrototype worldPrototype = universe.PrototypesManager.GetPrototype<WorldPrototype>(sWorldName);
        return new(universe, worldPrototype)
        {
            CurrentPosition = json["Current Position"].ToObject<Vector3>(JSONUtils.Serializer),
            SimulatedPosition = json["Simulated Position"].ToObject<Vector3>(JSONUtils.Serializer),
            SimulatedVelocity = json["Simulated Velocity"].ToObject<Vector3>(JSONUtils.Serializer),
        };
    }
    
    public void CreateWorld()
    {
        CurrentPosition = SimulatedPosition = GetInitialPosition();
        SimulatedVelocity = GetInitialVelocity();

        WorldGenerator.Generate();
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void UpdatePosition()
    {
        World relativeBody = Universe.PlayerManager.RelativeBody;

        if (relativeBody == this)
        {
            CurrentPosition = Vector3.zero;
        }
        else
        {
            CurrentPosition = SimulatedPosition - relativeBody.SimulatedPosition;
        }
        
        Universe.Callbacks.OnWorldUpdated?.Invoke(this);
    }

    public void UpdateSimulatedPosition(float fFixedDeltaTime, World relativeBody, bool bIsRelativeToBody)
    {
        SimulatedPosition += SimulatedVelocity * fFixedDeltaTime;

        SimulatedPositionRelativeToBody = SimulatedPosition;
        if (bIsRelativeToBody && relativeBody != null)
        {
            if (relativeBody.Name == Name)
            {
                SimulatedPositionRelativeToBody = GetInitialPosition();
            }
            else
            {
                SimulatedPositionRelativeToBody -= relativeBody.SimulatedPosition - relativeBody.GetInitialPosition();
            }
        }
    }

    public void UpdateSimulatedVelocity(float fFixedDeltaTime) 
    {
        Vector3 acceleration = Vector3.zero;
        foreach (var (sWorldName, world) in Universe.Worlds) 
        {
            if (sWorldName == Name) { continue; }

            Vector3 direction = SimulatedPosition.GetDirectionTo(world.SimulatedPosition);
            float fSquareDistance = (world.SimulatedPosition - SimulatedPosition).sqrMagnitude;
            acceleration += MathUtils.GravitationalConstant * world.Prototype.Mass * direction / fSquareDistance;
        }

        SimulatedVelocity += acceleration * fFixedDeltaTime;
    }

    public void ResetSimulation()
    {
        SimulatedPosition = GetInitialPosition();
        SimulatedVelocity = GetInitialVelocity();
    }

    /////////////////////// HELPERS \\\\\\\\\\\\\\\\\\\\\\\\
    
    public Vector3 GetInitialPosition()
    {
        Vector3 origin = Vector3.zero;
        foreach (var (sWorldName, world) in Universe.Worlds)
        {
            if (sWorldName == Prototype.OrbitTarget)
            {
                if (world.Prototype.OrbitTarget == Name)
                {
                    Debug.LogError("Circular orbit targets for starting position. Aborting...");
                    break;
                }

                origin = world.GetInitialPosition();
                break;
            }
        }

        return MathUtils.GetPointOnCircle(origin, Prototype.StartOrbitDistance, Prototype.StartOrbitDegrees % 360f);
    }

    public Vector3 GetInitialVelocity()
    {
        return new(0f, Prototype.InitialVelocity, 0f);
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public string Name => Prototype.Name;

    public GridManager GridManager => Universe.GridManager;
}

public class FactionPrototype : Prototype
{
    public string WorldName = "";
    public string WorldSideName = "";
    public string PawnName = "";
    public int PawnCount = 0;
    public string StartingBase = "";
    public List<WorkMaterial> StartingInventory = new();
}

public class WorldNatureData
{
    public string EntityName = "";
    public int Count = 0;
}

public class WorldPrototype : Prototype
{
    public int Size = 0;
    public float SurfaceGravity = 0f;
    public float InitialVelocity = 0f;
    public float StartOrbitDistance = 0f;
    public float StartOrbitDegrees = 0f;
    public string OrbitTarget = "";
    public bool EmitsLight = false;
    public bool IsStartingWorld = false;

    public List<string> Factions = new();
    public List<WorldNatureData> Nature = new();

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public float Radius => Size / 2f;
    public float Mass => SurfaceGravity * Radius * Radius / MathUtils.GravitationalConstant;
}
