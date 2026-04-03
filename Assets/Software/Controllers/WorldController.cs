using System.Collections.Generic;
using UnityEngine;

public class WorldController : MonoBehaviour
{
    [Header("Components")]
    public CubeWorld CubeWorld;
    public BoxCollider Collider;
    public LineRenderer LineRenderer;
    public Outline Outline;

    [Header("Prefabs")]
    public Material SunMaterial;
    public Material RegularMaterial;

    public World World;
    Light Light;

    public void Initialize(World world)
    {
        World = world;

        Material material = RegularMaterial;

        if (World.Prototype.EmitsLight)
        {
            material = SunMaterial;
            // InitializeLights();
        }

        CubeWorld.Generate(material, world.Prototype.Size, world.Prototype.Size);
        Collider.size = Vector3.one * world.Prototype.Size;
        transform.position = world.CurrentPosition;

        Outline = gameObject.AddComponent<Outline>();
        Outline.enabled = false;
    }

    void InitializeLights()
    {
        GameObject lightObj = new("Light");
        lightObj.transform.parent = transform;
        lightObj.transform.position = World.CurrentPosition;

        Light = lightObj.AddComponent<Light>();
        Light.type = LightType.Spot;
        Light.intensity = 1f;
        Light.areaSize = new(1000f, 1000f);
        Light.color = TypeUtils.CreateRBG(255, 252, 182);
        Light.shadows = LightShadows.None;
    }

    void Update()
    {
        if (Light != null)
        {
            Light.transform.LookAt(Universe.PlayerManager.RelativeBody.CurrentPosition);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => World.Universe;
}
