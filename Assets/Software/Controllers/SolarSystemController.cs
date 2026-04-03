using System.Collections.Generic;
using UnityEngine;

public class SolarSystemController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;

    [Header("Prefabs")]
    public GameObject Planet;

    public readonly Dictionary<World, WorldController> Worlds = new();

    void OnEnable()
    {
        Universe.Callbacks.OnWorldAdded += AddWorld;
        Universe.Callbacks.OnWorldRemoved += RemoveWorld;
        Universe.Callbacks.OnWorldUpdated += UpdateWorld;
    }

    public void AddWorld(World world)
    {
        GameObject worldObj = Instantiate(Planet, Vector3.zero, Quaternion.identity, transform);

        WorldController worldController = worldObj.GetComponent<WorldController>();
        worldController.Initialize(world);

        world.TransformFunc = worldController.transform.InverseTransformPoint;

        Worlds.Add(world, worldController);
    }

    public void RemoveWorld(World world)
    {
        if (Worlds.TryGetValue(world, out WorldController WorldController))
        {
            Destroy(WorldController.gameObject);
            Worlds.Remove(world);
        }
    }
    
    public void UpdateWorld(World world)
    {
        if (Worlds.TryGetValue(world, out WorldController worldController))
        {
            worldController.transform.position = world.CurrentPosition;
        }
    }

    /////////////////////// HELPERS \\\\\\\\\\\\\\\\\\\\\\\\
    
    public bool GetWorldController(string sWorldName, out WorldController worldController)
    {
        worldController = null;
        return Universe.Worlds.TryGetValue(sWorldName, out World world) && Worlds.TryGetValue(world, out worldController);
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
}