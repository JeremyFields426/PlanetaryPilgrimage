using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SelectionManager
{
    readonly Universe Universe;

    public World AimedBody { get; protected set; }
    public World SelectedBody { get; protected set; }

    public GridNode AimedGridNode { get; protected set; }
    public Entity AimedEntity { get; protected set; }
    public HashSet<Entity> SelectedEntities { get; protected set; } = new();

    public BodyPart AimedBodyPart { get; protected set; }
    public HashSet<BodyPart> SelectedBodyParts { get; protected set; } = new();

    public Color AimedColor { get; protected set; } = Color.white;
    public Color SelectionColor { get; protected set; } = TypeUtils.CreateRBG(148, 208, 255);
    public Color DefaultSelectionColor { get; protected set; } = TypeUtils.CreateRBG(148, 208, 255);

    public bool AllowSelections { get; protected set; } = true;

    public SelectionManager(Universe universe)
    {
        Universe = universe;
    }

    public void Start()
    {
        Universe.Callbacks.OnWorldRemoved += (world) => {
            if (AimedBody == world) {
                Callbacks.OnAimedWorldUpdated?.Invoke(AimedBody);
                AimedBody = null;
            }

            if (SelectedBody == world) {
                Callbacks.OnSelectedWorldUpdated?.Invoke(SelectedBody);
                SelectedBody = null;
            }
        };
    }

    public void Update()
    {
        UpdateSelectedBody();
        UpdateSelectedBodyParts();
        UpdateSelectedEntities();
    }

    /////////////////////// GENERAL \\\\\\\\\\\\\\\\\\\\\\\\

    public void ToggleSelections(bool bAllowSelections)
    {
        AllowSelections = bAllowSelections;
        SelectedEntities.Clear();
        AimedEntity = null;

        Callbacks.OnAimedEntityUpdated?.Invoke();
        Callbacks.OnSelectedEntitiesUpdated?.Invoke();
    }

    public void UpdateSelectionColor(Color color)
    {
        if (SelectionColor == color) { return; }

        SelectionColor = color;
        Callbacks.OnSelectedEntitiesUpdated?.Invoke();
    }

    public void ResetSelectionColor()
    {
        if (SelectionColor == DefaultSelectionColor) { return; }

        SelectionColor = DefaultSelectionColor;
        Callbacks.OnSelectedEntitiesUpdated?.Invoke();
    }

    /////////////////////// SELECTED BODIES \\\\\\\\\\\\\\\\\\\\\\\\

    void UpdateSelectedBody()
    {
        World currentAimedBody = null;

        if (Raycaster.Raycast(Controls.MousePosition, Controls.MouseDirection, 5000f, new(), out Vector3 hit))
        {
            float fNearestSquareDistance = float.PositiveInfinity;
            foreach (World world in Universe.Worlds.Values)
            {
                float fSquareDistance = (world.CurrentPosition - hit).sqrMagnitude;
                if (fSquareDistance < fNearestSquareDistance)
                {
                    fNearestSquareDistance = fSquareDistance;
                    currentAimedBody = world;
                }
            }
        }

        if (currentAimedBody != null)
        {
            hit -= Controls.MouseDirection * 0.05f;
            GridFace gridFace = Universe.GridManager.GetClosestGrid(currentAimedBody.Name, currentAimedBody.CurrentPosition, hit);
            AimedGridNode = gridFace.GetGridNode(hit);
        }
        else
        {
            AimedGridNode = null;
        }

        if (currentAimedBody == Universe.PlayerManager.RelativeBody)
        {
            currentAimedBody = null;
        }

        if (currentAimedBody != AimedBody)
        {
            AimedBody = currentAimedBody;
            Callbacks.OnAimedWorldUpdated?.Invoke(AimedBody);
        }

        if (Controls.LeftClick)
        {
            SelectedBody = SelectedBody != AimedBody ? AimedBody : null;
            Universe.Callbacks.OnSelectedWorldUpdated?.Invoke(SelectedBody);
        }
    }

    public void SetSelectedBody(World world)
    {
        SelectedBody = world;
        Universe.Callbacks.OnSelectedWorldUpdated?.Invoke(SelectedBody);
    }

    /////////////////////// SELECTED BODY PARTS \\\\\\\\\\\\\\\\\\\\\\\\

    public void UpdateSelectedBodyParts()
    {
        if (!AllowSelections) { return; }

        Raycaster.RaycastBodyPart(Controls.MousePosition, Controls.MouseDirection, 100f, out BodyPart aimedBodyPart);

        if (AimedBodyPart != aimedBodyPart)
        {
            AimedBodyPart = aimedBodyPart;
            Callbacks.OnAimedBodyPartUpdated?.Invoke();
        }

        bool bIsDraftSelectionMode = IsDraftSelectionMode();
        if (Controls.RightClick && bIsDraftSelectionMode)
        {
            SelectedBodyParts.Clear();

            Callbacks.OnSelectedBodyPartsUpdated?.Invoke();
            Callbacks.OnAimedBodyPartUpdated?.Invoke();
        }
        else if (Controls.LeftClick && (!bIsDraftSelectionMode || CanSelectAimedBodyPartInDraftMode()))
        {
            bool bAlreadySelected = SelectedBodyParts.Contains(AimedBodyPart);

            if (!Controls.LeftShift)
            {
                SelectedBodyParts.Clear();
                SelectedEntities.Clear();
            }

            if (AimedBodyPart != null)
            {
                if (bAlreadySelected)
                {
                    SelectedBodyParts.Remove(AimedBodyPart);
                }
                else
                {
                    SelectedBodyParts.Add(AimedBodyPart);
                }
            }

            Callbacks.OnSelectedBodyPartsUpdated?.Invoke();
            Callbacks.OnAimedBodyPartUpdated?.Invoke();
        }
    }
    
    bool CanSelectAimedBodyPartInDraftMode()
    {
        if (AimedBodyPart == null) { return false; }
        if (AimedBodyPart.Entity.Faction != FactionManager.PLAYER_FACTION) { return false; }

        return AimedBodyPart.Entity.HasProperty<DraftProperty>();
    }

    public bool IsSelected(BodyPart bodyPart)
    {
        return SelectedBodyParts.Contains(bodyPart);
    }

    /////////////////////// SELECTED ENTITIES \\\\\\\\\\\\\\\\\\\\\\\\

    public int GetSelectedEntitiesCount()
    {
        return SelectedEntities.Count;
    }

    public void UpdateSelectedEntities()
    {
        if (!AllowSelections) { return; }

        Raycaster.RaycastEntity(Controls.MousePosition, Controls.MouseDirection, 100f, new(), out Entity aimedEntity);

        if (AimedEntity != aimedEntity)
        {
            AimedEntity = aimedEntity;
            Callbacks.OnAimedEntityUpdated?.Invoke();
        }

        if (AimedBodyPart != null && AimedBodyPart.Entity == AimedEntity)
        {
            AimedEntity = null;
            Callbacks.OnAimedEntityUpdated?.Invoke();
        }

        bool bIsDraftSelectionMode = IsDraftSelectionMode();
        if (Controls.RightClick && bIsDraftSelectionMode)
        {
            SelectedEntities.Clear();

            Callbacks.OnSelectedEntitiesUpdated?.Invoke();
            Callbacks.OnAimedEntityUpdated?.Invoke();
        }
        else if (Controls.LeftClick && (!bIsDraftSelectionMode || CanSelectAimedEntityInDraftMode()))
        {
            bool bAlreadySelected = SelectedEntities.Contains(AimedEntity);

            if (!Controls.LeftShift)
            {
                SelectedEntities.Clear();
            }

            if (AimedEntity != null)
            {
                if (bAlreadySelected)
                {
                    SelectedEntities.Remove(AimedEntity);
                }
                else
                {
                    SelectedEntities.Add(AimedEntity);
                }
            }

            Callbacks.OnSelectedEntitiesUpdated?.Invoke();
            Callbacks.OnAimedEntityUpdated?.Invoke();
        }
    }

    bool CanSelectAimedEntityInDraftMode()
    {
        if (AimedEntity == null) { return false; }
        if (AimedEntity.Faction != FactionManager.PLAYER_FACTION) { return false; }

        if (AimedEntity.HasProperty<DraftProperty>())
        {
            return true;
        }

        if (AimedEntity.ParentEntity != null && AimedEntity.ParentEntity.HasProperty<DraftProperty>())
        {
            return true;
        }

        return false;
    }

    public void SelectEntity(Entity entity)
    {
        bool bAlreadySelected = SelectedEntities.Contains(entity);

        if (!Controls.LeftShift)
        {
            SelectedEntities.Clear();
        }

        if (entity != null)
        {
            if (bAlreadySelected)
            {
                SelectedEntities.Remove(entity);
            }
            else
            {
                SelectedEntities.Add(entity);
            }
        }

        Callbacks.OnSelectedEntitiesUpdated?.Invoke();
    }

    public void DeselectEntity(Entity entity)
    {
        if (AimedEntity == entity)
        {
            AimedEntity = null;
            Callbacks.OnAimedEntityUpdated?.Invoke();
        }

        SelectedEntities.Remove(entity);
        Callbacks.OnSelectedEntitiesUpdated?.Invoke();
    }

    public bool IsSelected(Entity entity)
    {
        return SelectedEntities.Contains(entity);
    }

    public bool IsBodyPartSelected(Entity entity)
    {
        return SelectedBodyParts.Any((bodyPart) => bodyPart.Entity == entity);
    }

    public bool GetSelectedProperty<P>(out P property) where P : EntityProperty
    {
        foreach (Entity entity in SelectedEntities)
        {
            if (entity.GetProperty(out property))
            {
                return true;
            }
        }

        property = null;
        return false;
    }

    public HashSet<P> GetSelectedProperties<P>() where P : EntityProperty
    {
        HashSet<P> aProperties = new();

        foreach (Entity entity in SelectedEntities)
        {
            if (entity.GetProperty(out P property))
            {
                aProperties.Add(property);
            }
        }

        foreach (BodyPart bodyPart in SelectedBodyParts)
        {
            if (bodyPart.Entity.GetProperty(out P property))
            {
                aProperties.Add(property);
            }
        }

        return aProperties;
    }

    public bool GetSelectedInterface<I>(out I i)
    {
        foreach (Entity entity in SelectedEntities)
        {
            if (entity.GetInterface(out i))
            {
                return true;
            }
        }

        i = default;
        return false;
    }

    public List<WorkerProperty> GetSelectedPlayerPawns()
    {
        List<WorkerProperty> aCharacters = new();

        foreach (Entity entity in SelectedEntities)
        {
            if (entity.GetProperty(out WorkerProperty worker) && entity.Faction == FactionManager.PLAYER_FACTION)
            {
                aCharacters.Add(worker);
            }
        }

        return aCharacters;
    }

    public bool IsDraftSelectionMode()
    {
        bool bDraftedSelectionMode = false;
        foreach (DraftProperty draftee in GetSelectedProperties<DraftProperty>())
        {
            if (draftee.Entity.Flags.IsDrafted)
            {
                bDraftedSelectionMode = true;
                break;
            }
        }

        return bDraftedSelectionMode;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

        UniverseControls Controls => Universe.Controls;
    EntityRaycaster Raycaster => Universe.Raycaster;
    UniverseCallbacks Callbacks => Universe.Callbacks;
}