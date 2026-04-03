using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EntityComponent : MonoBehaviour
{
    public Entity Entity;
    public Outline Outline;
    public MeshFilter[] MeshFilters;
    public MeshRenderer[] MeshRenderers;
    public LineRenderer LineRenderer;
    public Collider Collider;
    public Animation Animation;
    public EntityComponent ParentEntity;
    public TextMeshProUGUI NameTag;

    public List<Material> Materials = new();
}

public class EntityController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public AssetController AssetController;
    public SolarSystemController SolarSystemController;

    [Header("Prefabs")]
    public Material LineMaterial;
    public Material ColorMaterial;

    public readonly Dictionary<Entity, EntityComponent> Entities = new();
    public readonly Dictionary<string, GameObject> Models = new();

    void OnEnable()
    {
        AssetController = FindAnyObjectByType<AssetController>();
        UniverseController.Raycaster.EntityController = this;

        Universe.Callbacks.OnEntityAdded += AddEntity;
        Universe.Callbacks.OnEntityUpdated += UpdateEntity;
        Universe.Callbacks.OnEntityRemoved += RemoveEntity;

        Universe.Callbacks.OnPlayAnimation += PlayAnimation;
        Universe.Callbacks.OnStopAnimation += StopAnimation;
        Universe.Callbacks.OnIsAnimationPlaying += IsAnimationPlaying;
        Universe.Callbacks.OnUpdateEntityParent += UpdateEntityParent;
        Universe.Callbacks.OnUpdateChildPosition += UpdateChildPosition;

        Universe.Callbacks.OnGameResumed += ResumeAnimations;
        Universe.Callbacks.OnGamePaused += PauseAnimations;
    }

    void ResumeAnimations()
    {
        foreach (EntityComponent entityComponent in Entities.Values)
        {
            Animation anim = entityComponent.Animation;

            if (anim == null) { continue; }
            
            foreach (AnimationState state in anim)
            {
                if (anim.IsPlaying(state.name))
                {
                    anim[state.name].speed = 1f;
                }
            }
        }
    }

    void PauseAnimations()
    {
        foreach (EntityComponent entityComponent in Entities.Values)
        {
            Animation anim = entityComponent.Animation;

            if (anim == null) { continue; }
            
            foreach (AnimationState state in anim)
            {
                if (anim.IsPlaying(state.name))
                {
                    anim[state.name].speed = 0f;
                }
            }
        }
    }

    void AddEntity(Entity entity)
    {
        GameObject entityObj = AssetController.InstantiateModel(entity.GameObjectName, entity.ModelName);
        InitializeEntityObject(entity, entityObj);
    }

    void InitializeEntityObject(Entity entity, GameObject entityObj)
    {
        if (entityObj.TryGetComponentByName("Collider", out MeshRenderer customColliderMesh))
        {
            customColliderMesh.enabled = false;
        }

        Collider collider;
        if (entity.UseCustomCollider && customColliderMesh != null)
        {
            collider = customColliderMesh.gameObject.AddComponent<MeshCollider>();
        }
        else
        {
            BoxCollider boxCollider = entityObj.GetOrAddComponent<BoxCollider>();
            boxCollider.size = new(entity.Prototype.Size.x, entity.Prototype.Size.z, entity.Prototype.Size.y);
            collider = boxCollider;
        }

        EntityComponent entityComponent = entityObj.AddComponent<EntityComponent>();
        entityComponent.Entity = entity;

        entityComponent.Collider = collider;

        entityComponent.MeshFilters = entityObj.GetComponentsInChildren<MeshFilter>();
        entityComponent.MeshRenderers = entityObj.GetComponentsInChildren<MeshRenderer>();
        foreach (MeshRenderer renderer in entityComponent.MeshRenderers)
        {
            entityComponent.Materials.Add(renderer.material);
        }

        entityComponent.Animation = entityObj.GetComponentInChildren<Animation>();
        if (entityComponent.Animation != null)
        {
            entityComponent.Animation.Stop();
            entityComponent.Animation.playAutomatically = false;
        }

        entityComponent.Outline = entityObj.GetOrAddComponent<Outline>();
        entityComponent.Outline.OutlineWidth = 5f;
        entityComponent.Outline.OutlineMode = Outline.Mode.OutlineVisible;
        entityComponent.Outline.enabled = false;

        if (entity.HasProperty<PathfindingProperty>())
        {
            entityComponent.LineRenderer = entityComponent.gameObject.AddComponent<LineRenderer>();
            entityComponent.LineRenderer.startWidth = 0.15f;
            entityComponent.LineRenderer.endWidth = 0.15f;
            entityComponent.LineRenderer.startColor = Color.gray;
            entityComponent.LineRenderer.endColor = Color.gray;
            entityComponent.LineRenderer.material = LineMaterial;
        }

        if (entity.ParentEntity != null && Entities.TryGetValue(entity.ParentEntity, out EntityComponent parentEntityComponent))
        {
            entityObj.transform.SetParent(parentEntityComponent.transform);
            entityComponent.ParentEntity = parentEntityComponent;
        }
        else if (SolarSystemController.GetWorldController(entity.GridFace.ParentName, out WorldController worldController))
        {
            entityObj.transform.SetParent(worldController.transform);
        }

        Entities.Add(entity, entityComponent);

        UpdateEntity(entity);
    }

    void UpdateEntity(Entity entity)
    {
        if (!Entities.TryGetValue(entity, out EntityComponent entityComponent)) { return; }

        entityComponent.transform.localPosition = entity.CurrentRelativePosition;
        entityComponent.transform.rotation = entity.CurrentRelativeRotation;
        entityComponent.transform.localScale = entity.CurrentRelativeScale;

        int i = 0;
        foreach (MeshRenderer renderer in entityComponent.MeshRenderers)
        {
            if (renderer.material.color != entity.CurrentColor)
            {
                if (entity.CurrentColor == Color.white)
                {
                    renderer.materials = new[] { entityComponent.Materials[i] };
                    renderer.material = entityComponent.Materials[i];
                }
                else
                {
                    renderer.materials = new[] { ColorMaterial };
                    renderer.material = ColorMaterial;
                    renderer.material.color = entity.CurrentColor;
                }
            }

            i++;
        }
    }

    void RemoveEntity(Entity entity)
    {
        if (Entities.TryGetValue(entity, out EntityComponent entityComponent))
        {
            Destroy(entityComponent.gameObject);
            Entities.Remove(entity);
        }
    }

    void PlayAnimation(GameAnimation animation)
    {
        if (animation == null || animation.Name == "") { return; }

        if (Entities.TryGetValue(animation.Entity, out EntityComponent entityComponent))
        {
            PlayAnimation(entityComponent, animation);
        }
    }

    void PlayAnimation(EntityComponent entityComponent, GameAnimation animation)
    {
        if (animation == null || animation.Name == "") { return; }

        Animation anim = entityComponent.Animation;

        if (anim == null || anim.IsPlaying(animation.Name)) { return; }

        if (anim.GetClip(animation.Name) == null)
        {
            Debug.Log("Animation '" + animation.Name + "' does not exist on entity '" + entityComponent.Entity.Name + "'");
            return;
        }

        entityComponent.Animation.Stop();
        entityComponent.Animation.wrapMode = animation.Loop ? WrapMode.Loop : WrapMode.Clamp;
        entityComponent.Animation.Play(animation.Name);
    }

    void StopAnimation(Entity entity)
    {
        if (Entities.TryGetValue(entity, out EntityComponent entityComponent) && entityComponent.Animation != null)
        {
            entityComponent.Animation.Stop();
        }
    }

    bool IsAnimationPlaying(GameAnimation animation)
    {
        if (Entities.TryGetValue(animation.Entity, out EntityComponent entityComponent) && entityComponent.Animation != null)
        {
            return entityComponent.Animation.IsPlaying(animation.Name);
        }

        return false;
    }

    void UpdateEntityParent(Entity entity, Entity parent, string sChildName)
    {
        if (!Entities.TryGetValue(entity, out EntityComponent entityComponent) || !Entities.TryGetValue(parent, out EntityComponent parentEntityComponent))
        {
            return;
        }

        if (sChildName != "")
        {
            entityComponent.transform.SetParentToChildInOtherTransform(parentEntityComponent.transform, sChildName);
        }
        else
        {
            entityComponent.transform.SetParent(parentEntityComponent.transform);
        }
    }

    void UpdateChildPosition(Entity entity, string sChildName, string sOtherChildName)
    {
        if (!Entities.TryGetValue(entity, out EntityComponent entityComponent))
        {
            return;
        }

        entityComponent.transform.SetChildPositionToOtherChild(sChildName, sOtherChildName);
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    Universe Universe => UniverseController.Universe;
    EntityManager EntityManager => Universe.EntityManager;
}