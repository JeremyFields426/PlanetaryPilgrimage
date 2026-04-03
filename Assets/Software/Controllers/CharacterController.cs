using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class BodyPartOverlay : MonoBehaviour
{
    public BodyPart BodyPart;
    public MeshRenderer MeshRenderer;
    public Collider Collider;
    public Outline Outline;
}

public class CharacterController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public EntityController EntityController;

    [Header("Prefabs")]
    public GameObject OverlayPrefab;
    public GameObject NameTagPrefab;

    MeshRenderer AimOverlay;
    readonly Dictionary<Entity, TextMeshProUGUI> NameTags = new();
    readonly Dictionary<Entity, MeshRenderer> TargetOverlays = new();
    readonly Dictionary<BodyPart, BodyPartOverlay> BodyPartOverlays = new();

    BodyPartOverlay AimedBodyPart;
    readonly List<BodyPartOverlay> SelectedBodyParts = new();

    void OnEnable()
    {
        Universe.Callbacks.OnPathCreated += DrawPath;
        Universe.Callbacks.OnPathUpdated += DrawPath;

        AimOverlay = Instantiate(OverlayPrefab, transform).GetComponent<MeshRenderer>();
        AimOverlay.gameObject.SetActive(false);

        Universe.Callbacks.OnCharacterAdded += AddNameTag;

        Universe.Callbacks.OnEntityAdded += AddBodyParts;
        Universe.Callbacks.OnBodyPartUpdated += UpdateBodyPart;
        Universe.Callbacks.OnAimedBodyPartUpdated += UpdateAimedBodyPart;
        Universe.Callbacks.OnSelectedBodyPartsUpdated += UpdateSelectedBodyParts;

        Universe.Callbacks.OnEntityRemoved += RemoveCharacterOverlays;
        Universe.Callbacks.OnPawnDead += RemoveCharacterOverlays;
    }

    void Update()
    {
        DraftProperty myDraftee = null;
        List<DraftProperty> aDraftees = Universe.EntityManager.GetEntitiesByProperty<DraftProperty>(false);
        foreach (DraftProperty draftee in aDraftees)
        {
            if (!TargetOverlays.TryGetValue(draftee.Entity, out MeshRenderer overlay))
            {
                overlay = Instantiate(OverlayPrefab, transform).GetComponent<MeshRenderer>();
                TargetOverlays.Add(draftee.Entity, overlay);
            }
            
            if (draftee.Entity.Flags.IsDrafted && (SelectionManager.IsSelected(draftee.Entity) || SelectionManager.IsBodyPartSelected(draftee.Entity)))
            {
                myDraftee = draftee;
            }

            if (draftee.Entity.Flags.IsDrafted && draftee.HasMoveOrAttackTarget())
            {
                Vector3 size = draftee.GetMoveTargetSize();
                overlay.gameObject.SetActive(true);
                overlay.transform.SetPositionAndRotation(draftee.GetMoveTargetPosition(), draftee.GetMoveTargetRotation());
                overlay.transform.localScale = new(size.x + 0.01f, size.z + 0.01f, size.y);
                overlay.material.color = draftee.GetMoveColor();
            }
            else
            {
                overlay.gameObject.SetActive(false);
            }
        }

        if (myDraftee != null && myDraftee.HasAimTarget())
        {
            Vector3 size = myDraftee.GetAimTargetSize();
            AimOverlay.gameObject.SetActive(true);
            AimOverlay.transform.SetPositionAndRotation(myDraftee.GetAimTargetPosition(), myDraftee.GetAimTargetRotation());
            AimOverlay.transform.localScale = new(size.x + 0.01f, size.z + 0.01f, size.y);
            AimOverlay.material.color = myDraftee.GetAimColor();
        }
        else
        {
            AimOverlay.gameObject.SetActive(false);
        }
    }

    void DrawPath(PathfindingProperty pathfinding)
    {
        if (!EntityController.Entities.TryGetValue(pathfinding.Entity, out EntityComponent entityComponent))
        {
            return;
        }

        if (pathfinding.Path == null)
        {
            entityComponent.LineRenderer.positionCount = 0;
            return;
        }

        entityComponent.LineRenderer.positionCount = pathfinding.Path.Positions.Count;
        entityComponent.LineRenderer.SetPositions(pathfinding.Path.Positions.ToArray());
    }

    void AddNameTag(Entity entity)
    {
        if (!EntityController.Entities.TryGetValue(entity, out EntityComponent entityComponent)) { return; }

        GameObject nameTagObj = Instantiate(NameTagPrefab);
        TextMeshProUGUI nameTagText = nameTagObj.GetComponentInChildren<TextMeshProUGUI>();

        string[] aSplit = entity.DisplayName.Split(", ");
        if (aSplit.Length == 1)
        {
            nameTagText.text = entity.DisplayName;
        }
        else
        {
            nameTagText.text = aSplit.Last();
        }

        nameTagObj.transform.SetParentToChildInOtherTransform(entityComponent.transform, "mixamorig1:HeadTop_End");

        if (entity.Faction == FactionManager.PLAYER_FACTION)
        {
            nameTagText.color = Color.cyan;
        }
        else
        {
            nameTagText.color = Color.red;
        }

        NameTags.Add(entity, nameTagText);
    }

    void AddBodyParts(Entity entity)
    {
        if (!EntityController.Entities.TryGetValue(entity, out EntityComponent entityComponent)) { return; }

        if (!entity.GetProperty(out HealthProperty health)) { return; }

        foreach (BodyPart bodyPart in health.BodyParts.Values)
        {
            if (!entityComponent.gameObject.TryGetComponentByName(bodyPart.Prototype.BodyPartOverlayName, out MeshRenderer meshRenderer)) { continue; }

            BodyPartOverlay bodyPartOverlay = meshRenderer.AddComponent<BodyPartOverlay>();
            bodyPartOverlay.Collider = meshRenderer.AddComponent<MeshCollider>();
            bodyPartOverlay.MeshRenderer = meshRenderer;
            bodyPartOverlay.BodyPart = bodyPart;

            bodyPartOverlay.Outline = meshRenderer.AddComponent<Outline>();
            bodyPartOverlay.Outline.OutlineWidth = 5f;
            bodyPartOverlay.Outline.OutlineMode = Outline.Mode.OutlineAll;
            bodyPartOverlay.Outline.enabled = false;

            meshRenderer.gameObject.SetActive(false);
            BodyPartOverlays.Add(bodyPart, bodyPartOverlay);
        }
    }

    void UpdateBodyPart(BodyPart bodyPart)
    {
        if (!bodyPart.Entity.GetProperty(out HealthProperty health)) { return; }
        if (!BodyPartOverlays.TryGetValue(bodyPart, out BodyPartOverlay bodyPartOverlay)) { return; }

        bodyPartOverlay.MeshRenderer.gameObject.SetActive(bodyPart.ShowBodyPart);
        bodyPartOverlay.MeshRenderer.material.color = health.GetOverlayColor(bodyPart);
    }

    void UpdateAimedBodyPart()
    {
        if (AimedBodyPart != null)
        {
            AimedBodyPart.Outline.enabled = SelectionManager.IsSelected(AimedBodyPart.BodyPart);
            AimedBodyPart = null;
        }

        if (SelectionManager.AimedBodyPart != null && 
            !SelectionManager.IsSelected(SelectionManager.AimedBodyPart) && 
            BodyPartOverlays.TryGetValue(SelectionManager.AimedBodyPart, out AimedBodyPart))
        {
            AimedBodyPart.Outline.OutlineColor = SelectionManager.AimedColor;
            AimedBodyPart.Outline.enabled = true;
        }
    }

    void UpdateSelectedBodyParts()
    {
        foreach (BodyPartOverlay bodyPartOverlay in SelectedBodyParts)
        {
            bodyPartOverlay.Outline.enabled = false;
        }

        SelectedBodyParts.Clear();

        foreach (BodyPart bodyPart in SelectionManager.SelectedBodyParts)
        {
            if (BodyPartOverlays.TryGetValue(bodyPart, out BodyPartOverlay bodyPartOverlay))
            {
                bodyPartOverlay.Outline.OutlineColor = SelectionManager.SelectionColor;
                bodyPartOverlay.Outline.enabled = true;
                SelectedBodyParts.Add(bodyPartOverlay);
            }
        }
    }

    void RemoveCharacterOverlays(Entity entity)
    {
        if (NameTags.TryGetValue(entity, out TextMeshProUGUI text))
        {
            Destroy(text.transform.parent.gameObject);
            NameTags.Remove(entity);
        }

        if (TargetOverlays.TryGetValue(entity, out MeshRenderer overlay))
        {
            Destroy(overlay.gameObject);
            TargetOverlays.Remove(entity);
        }

        foreach (BodyPart bodyPart in BodyPartOverlays.Keys.ToList())
        {
            if (bodyPart.Entity == entity)
            {
                BodyPartOverlays.Remove(bodyPart);
            }
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    Universe Universe => UniverseController.Universe;
    SelectionManager SelectionManager => Universe.SelectionManager;
}