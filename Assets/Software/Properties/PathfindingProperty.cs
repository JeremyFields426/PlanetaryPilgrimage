using Newtonsoft.Json.Linq;
using UnityEngine;

public enum MOVE_STATE
{
    IN_PROGRESS,
    COMPLETED,
    FAILED
}

public class PathfindingProperty : EntityProperty
{
    public readonly PathfindingPrototype Prototype;
    IHaveInventory Carrying;

    public AstarPath Path { get; protected set; }

    public PathfindingProperty(Entity entity, PathfindingPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Carrying = Entity.GetInterface<IHaveInventory>();
    }

    public override void Update()
    {
        PlayAnimations();

        if (Path == null)
        {
            GameSoundManager.StopSound(Entity.ID.ToString(), Prototype.FootstepsSound);
            return;
        }

        if (Path.IsComplete)
        {
            Path = null;
            return;
        }

        MovementInformation info = new()
        {
            GridNode = Entity.GridNode,
            Position = Entity.CurrentRelativePosition,
            Rotation = Entity.CurrentRelativeRotation
        };

        if (!Path.WalkThePath(Prototype.Speed, Time.deltaTime, info))
        {
            Path = null;
            Callbacks.OnPathUpdated?.Invoke(this);
            return;
        }
        
        if (info.GridNode != Entity.GridNode)
        {
            Entity.UpdateGridNode(info.GridNode, Entity.IsRotated);
            Callbacks.OnPathUpdated?.Invoke(this);
        }
        
        Entity.UpdatePositionAndRotation(info.Position, info.Rotation);

        GameSoundManager.PlayReapetingSound(Entity.ID.ToString(), Prototype.FootstepsSound, Entity.CurrentRelativePosition, 0.1f);
        GameSoundManager.UpdateRepeatingSoundPosition(Entity.ID.ToString(), Prototype.FootstepsSound, Entity.CurrentRelativePosition);
    }

    public override void Disabled()
    {
        Removed();
    }

    public override void Removed()
    {
        Path = null;
        GameSoundManager.StopSound(Entity.ID.ToString(), Prototype.FootstepsSound);
        Callbacks.OnPathUpdated?.Invoke(this);
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void PlayAnimations()
    {
        StorageInformation storageInfo = null;
        if (Carrying != null && Carrying.GetEquippedInventory(out InventoryProperty inventory))
        {
            inventory.GetStorageInformation(out storageInfo);
        }

        if (storageInfo != null && !Entity.Flags.IsIdle) { return; }

        if (Path == null || Path.IsComplete)
        {
            if (storageInfo != null)
            {
                Callbacks.PlayAnimation(storageInfo.PawnIdleAnimationName, Entity, true);
            }
            else
            {
                Callbacks.PlayAnimation(Prototype.IdleAnimationName, Entity, true);
            }
        }
        else
        {
            if (storageInfo != null)
            {
                Callbacks.PlayAnimation(storageInfo.PawnWalkAnimationName, Entity, true);
            }
            else
            {
                Callbacks.PlayAnimation(Prototype.WalkAnimationName, Entity, true);
            }
        }
    }

    public bool MoveAwayFrom(Entity target, float fRange)
    {
        AstarSearchParameters parameters = new(GridManager, Entity.Prototype.Size, Entity.IsRotated);
        parameters.SetHeuristic((_, current, to) => (target.GridFace.GridSize * 10f) - current.GetDistanceTo(to));
        parameters.AddReachedGoal((_, current, to) => AstarSearchParameters.IsFarFromDestination(current, to, fRange));

        return MoveTo(target.GridNode, parameters);
    }

    public MOVE_STATE MoveNextTo(Entity target, float fRange)
    {
        AstarSearchParameters parameters = new(GridManager, Entity.Prototype.Size, Entity.IsRotated);
        parameters.AddReachedGoal((_, current, _) => AstarSearchParameters.HasLineOfSite(Raycaster, Entity, current, target, fRange));
        parameters.AddReachedGoal((_, current, _) => AstarSearchParameters.AvoidsOtherPathfinders(EntityManager, Entity, current));

        if (Path != null && !Path.IsComplete && parameters.ReachedGoal(Path.Nodes[^1], Path.Nodes[^1], Path.Nodes[^1]))
        {
            return MOVE_STATE.IN_PROGRESS;
        }

        if (parameters.ReachedGoal(Entity.GridNode, Entity.GridNode,  target.GridNode))
        {
            return MOVE_STATE.COMPLETED;
        }

        if (!MoveTo(target.GridNode, parameters))
        {
            return MOVE_STATE.FAILED;
        }

        return MOVE_STATE.IN_PROGRESS;
    }

    public MOVE_STATE MoveNextTo(GridNode target, float fRange)
    {
        if (fRange == 0)
        {
            foreach (PathfindingProperty pathfinding in EntityManager.GetEntitiesByProperty<PathfindingProperty>())
            {
                if (pathfinding.Entity == Entity) { continue; }

                if (pathfinding.GetCurrentOrDestinationNode() == target)
                {
                    fRange = 1f;
                    break;
                }
            }
        }

        AstarSearchParameters parameters = new(GridManager, Entity.Prototype.Size, Entity.IsRotated);
        parameters.AddReachedGoal((_, current, to) => AstarSearchParameters.IsCloseToDestination(current, to, fRange));
        parameters.AddReachedGoal((_, current, _) => AstarSearchParameters.AvoidsOtherPathfinders(EntityManager, Entity, current));

        if (Path != null && !Path.IsComplete && parameters.ReachedGoal(Path.Nodes[^1], Path.Nodes[^1], target))
        {
            return MOVE_STATE.IN_PROGRESS;
        }

        if (parameters.ReachedGoal(Entity.GridNode, Entity.GridNode, target))
        {
            return MOVE_STATE.COMPLETED;
        }

        if (!MoveTo(target, parameters))
        {
            return MOVE_STATE.FAILED;
        }

        return MOVE_STATE.IN_PROGRESS;
    }

    public bool MoveTo(GridNode to, AstarSearchParameters parameters = null)
    {
        parameters ??= new(GridManager, Entity.Prototype.Size, Entity.IsRotated);

        InterruptPath();

        if (Path != null)
        {
            if (Astar.GeneratePath(Path, to, parameters))
            {
                Callbacks.OnPathUpdated?.Invoke(this);
                return true;
            }
            
            return false;
        }

        if (Astar.GeneratePath(Entity.GridNode, to, parameters, out AstarPath path))
        {
            Path = path;
            Callbacks.OnPathCreated?.Invoke(this);
            return true;
        }

        return false;
    }

    public void InterruptPath()
    {
        Path?.InterruptPath();
        
        Callbacks.OnPathUpdated?.Invoke(this);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
    
    public GridNode GetCurrentOrDestinationNode()
    {
        if (Path != null && !Path.IsComplete)
        {
            return Path.Nodes[^1];
        }

        return Entity.GridNode;
    }
}

public class PathfindingPrototype : PropertyPrototype
{
    public float Speed = 0f;
    public string FootstepsSound = "";
    public string IdleAnimationName = "";
    public string WalkAnimationName = "";
}