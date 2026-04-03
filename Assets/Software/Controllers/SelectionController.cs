using System.Collections.Generic;
using UnityEngine;

public class SelectionController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public EntityController EntityController;
    public SolarSystemController SolarSystemController;
    
    [Header("Components")]
    public Camera Camera;
    public LineRenderer LineRenderer;

    WorldController AimedWorld;
    WorldController SelectedWorld;

    GridFace CurrentGridFace;
    EntityComponent AimedEntity;
    List<EntityComponent> SelectedEntities = new();

    void OnEnable()
    {
        Universe.Callbacks.OnAimedWorldUpdated += UpdateAimedWorld;
        Universe.Callbacks.OnSelectedWorldUpdated += UpdateSelectedWorld;

        Universe.Callbacks.OnAimedEntityUpdated += UpdateAimedEntity;
        Universe.Callbacks.OnSelectedEntitiesUpdated += UpdateSelectedEntities;

        Universe.Callbacks.OnBuildingBlueprintUpdated += UpdateGridLines;
    }

    void UpdateAimedWorld(World world)
    {
        if (AimedWorld != null)
        {
            AimedWorld.Outline.enabled = AimedWorld.World == SelectionManager.SelectedBody;
            AimedWorld = null;
        }

        if (world != null && 
            world != SelectionManager.SelectedBody && 
            SolarSystemController.GetWorldController(world.Name, out AimedWorld))
        {
            AimedWorld.Outline.OutlineColor = SelectionManager.AimedColor;
            AimedWorld.Outline.enabled = true;
        }
    }

    void UpdateSelectedWorld(World world)
    {
        if (SelectedWorld != null)
        {
            SelectedWorld.Outline.enabled = false;
            SelectedWorld = null;
        }

        if (world != null && SolarSystemController.GetWorldController(world.Name, out SelectedWorld))
        {
            SelectedWorld.Outline.OutlineColor = SelectionManager.SelectionColor;
            SelectedWorld.Outline.enabled = true;
        }
    }

    void UpdateAimedEntity()
    {
        if (AimedEntity != null)
        {
            AimedEntity.Outline.enabled = SelectionManager.IsSelected(AimedEntity.Entity);
            AimedEntity = null;
        }

        if (SelectionManager.AimedEntity != null && 
            !SelectionManager.IsSelected(SelectionManager.AimedEntity) && 
            EntityController.Entities.TryGetValue(SelectionManager.AimedEntity, out AimedEntity))
        {
            AimedEntity.Outline.OutlineColor = SelectionManager.AimedColor;
            AimedEntity.Outline.enabled = true;
        }
    }

    void UpdateSelectedEntities()
    {
        foreach (EntityComponent entityComponent in SelectedEntities)
        {
            entityComponent.Outline.enabled = false;
        }

        SelectedEntities.Clear();

        foreach (Entity entity in SelectionManager.SelectedEntities)
        {
            if (EntityController.Entities.TryGetValue(entity, out EntityComponent entityComponent))
            {
                entityComponent.Outline.OutlineColor = SelectionManager.SelectionColor;
                entityComponent.Outline.enabled = true;
                SelectedEntities.Add(entityComponent);
            }
        }
    }

    void UpdateGridLines(Entity blueprint)
    {
        if (blueprint == null)
        {
            CurrentGridFace = null;
            LineRenderer.enabled = false;
            return;
        }

        if (blueprint.GridFace != CurrentGridFace)
        {
            LineRenderer.positionCount = blueprint.GridFace.GridPoints.Length;
            LineRenderer.SetPositions(blueprint.GridFace.GridPoints);
            LineRenderer.enabled = true;

            CurrentGridFace = blueprint.GridFace;
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    SelectionManager SelectionManager => Universe.SelectionManager;
}
