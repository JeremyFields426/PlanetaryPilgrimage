using System;
using System.Xml;
using UnityEngine;

public class DraftProperty : EntityProperty
{
    public readonly DraftPrototype Prototype;

    ICanAttack Attack;
    PathfindingProperty Pathfinding;

    public GridNode AimNodeTarget { get; protected set; }
    public Entity AimEntityTarget { get; protected set; }
    public HealthProperty AimHealthTarget { get; protected set; }

    public GridNode MoveNodeTarget { get; protected set; }
    public Entity MoveEntityTarget { get; protected set; }
    public HealthProperty AttackHealthTarget { get; protected set; }

    public DraftProperty(Entity entity, DraftPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Attack = Entity.GetInterface<ICanAttack>();
        Pathfinding = Entity.GetProperty<PathfindingProperty>();

        AddDraftAction();
    }

    public override void Update()
    {
        if (!Entity.Flags.IsDrafted) { return; }

        GetAimTargets();
        TryMoveOrAttack();

        HandleMove();
        HandleAttack();
    }

    public override void PausedUpdate()
    {
        if (!Entity.Flags.IsDrafted) { return; }

        GetAimTargets();
        TryMoveOrAttack();
    }

    public override void Disabled()
    {
        Entity.Flags.IsDrafted = false;
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void AddDraftAction()
    {
        Entity.Actions.Remove(Prototype.UndraftActionName);

        EntityAction action = new(Prototype.DraftActionName, Prototype.DraftIcon, Entity.Faction, Draft);
        Entity.Actions.Add(action.Name, action);
    }

    void Draft()
    {
        Entity.Flags.IsDrafted = true;

        Attack.EquipWeapon(false);

        if (Entity.GetProperty(out WorkerProperty worker))
        {
            worker.RequeueJobs();
            worker.PauseWork = true;
        }

        GameSoundManager.PlaySound(Prototype.DraftSound, Entity.CurrentRelativePosition);

        AddUndraftAction();
    }

    void AddUndraftAction()
    {
        Entity.Actions.Remove(Prototype.DraftActionName);

        EntityAction action = new(Prototype.UndraftActionName, Prototype.UndraftIcon, Entity.Faction, Undraft);
        Entity.Actions.Add(action.Name, action);
    }

    void Undraft()
    {
        Entity.Flags.IsDrafted = false;

        Attack.SheathWeapon();

        if (Entity.GetProperty(out WorkerProperty worker))
        {
            worker.PauseWork = false;
        }

        GameSoundManager.PlaySound(Prototype.UndraftSound, Entity.CurrentRelativePosition);

        AddDraftAction();
    }

    void GetAimTargets()
    {
        AimHealthTarget = null;
        AimEntityTarget = null;
        AimNodeTarget = null;

        if (CanAttack(AimedEntity?.ParentEntity, out HealthProperty health))
        {
            AimHealthTarget = health;
        }
        else if (CanAttack(AimedEntity, out health))
        {
            AimHealthTarget = health;
        }
        else if (CanMoveTo(AimedEntity?.ParentEntity))
        {
            AimEntityTarget = AimedEntity.ParentEntity;
        }
        else if (CanMoveTo(AimedEntity))
        {
            AimEntityTarget = AimedEntity;
        }
        else if (AimedEntity == null && AimedBodyPart == null && AimedGridNode != null && GridManager.IsNodeWalkable(AimedGridNode.NodeInfo))
        {
            AimNodeTarget = AimedGridNode;
        }
    }

    void TryMoveOrAttack()
    {
        if (!Universe.Controls.LeftClick) { return; }

        if (!SelectionManager.IsSelected(Entity) && !SelectionManager.IsBodyPartSelected(Entity)) { return; }

        MoveNodeTarget = null;
        MoveEntityTarget = null;
        AttackHealthTarget = null;
        Pathfinding.InterruptPath();

        if (AimHealthTarget != null)
        {
            AttackHealthTarget = AimHealthTarget;
        }
        else if (AimEntityTarget != null)
        {
            MoveEntityTarget = AimEntityTarget;
            Pathfinding.MoveNextTo(AimEntityTarget, 2.0f);
            Attack.SetTarget(null);
        }
        else if (AimNodeTarget != null)
        {
            MoveNodeTarget = AimNodeTarget;
            Pathfinding.MoveNextTo(MoveNodeTarget, 0f);
            Attack.SetTarget(null);
        }
    }

    void HandleMove()
    {
        if ((MoveEntityTarget != null || MoveNodeTarget != null) && Pathfinding.Path == null)
        {
            MoveEntityTarget = null;
            MoveNodeTarget = null;
        }
    }

    void HandleAttack()
    {
        if (AttackHealthTarget == null) { return; }

        if (AttackHealthTarget.IsDead())
        {
            AttackHealthTarget = null;
            Attack.SetTarget(null);
        }
        else
        {
            Attack.SetTarget(AttackHealthTarget);
        }
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public Entity AimedEntity => SelectionManager.AimedEntity;
    public BodyPart AimedBodyPart => SelectionManager.AimedBodyPart;
    public GridNode AimedGridNode => SelectionManager.AimedGridNode;

    public bool CanAttack(Entity entity, out HealthProperty health)
    {
        health = null;
        return Attack.GetEquippedWeapon(out IAmWeapon _) &&
            entity != null &&
            entity.Faction != FactionManager.PLAYER_FACTION &&
            entity.GetProperty(out health) &&
            !health.IsDead() &&
            Attack.GetEquippedWeapon(out IAmWeapon _);
    }

    public bool CanMoveTo(Entity entity)
    {
        return entity != null && AimedEntity.ParentEntity == null && !entity.Prototype.IsWalkable &&
            (entity.Faction != FactionManager.PLAYER_FACTION || !entity.HasProperty<DraftProperty>());
    }

    public bool HasAimTarget()
    {
        if (AimNodeTarget != null)
        {
            return AimNodeTarget != MoveNodeTarget;
        }

        if (AimEntityTarget != null)
        {
            return AimEntityTarget != MoveEntityTarget;
        }

        if (AimHealthTarget != null)
        {
            return AimHealthTarget != AttackHealthTarget;
        }

        return false;
    }

    public Color GetAimColor()
    {
        if (AimNodeTarget != null)
        {
            return Color.white;
        }

        if (AimEntityTarget != null)
        {
            return Color.white;
        }

        if (AimHealthTarget != null)
        {
            return TypeUtils.CreateRBG(255f, 128f, 128f, 255f);
        }

        return Color.white;
    }

    public Vector3 GetAimTargetPosition()
    {
        Vector3 size = GetAimTargetSize();

        if (AimNodeTarget != null)
        {
            return AimNodeTarget.GetRelativePosition(size, false);
        }

        if (AimEntityTarget != null)
        {
            return AimEntityTarget.GridNode.GetRelativePosition(size, AimEntityTarget.IsRotated);
        }

        if (AimHealthTarget != null)
        {
            return AimHealthTarget.Entity.GridNode.GetRelativePosition(size, AimHealthTarget.Entity.IsRotated);
        }

        return Vector3.zero;
    }

    public Quaternion GetAimTargetRotation()
    {
        if (AimNodeTarget != null)
        {
            return Quaternion.LookRotation(AimNodeTarget.GridFace.Forward, AimNodeTarget.GridFace.Up);
        }

        if (AimEntityTarget != null)
        {
            return Quaternion.LookRotation(AimEntityTarget.GridFace.Forward, AimEntityTarget.GridFace.Up);
        }

        if (AimHealthTarget != null)
        {
            return Quaternion.LookRotation(AimHealthTarget.Entity.GridFace.Forward, AimHealthTarget.Entity.GridFace.Up);
        }

        return Quaternion.identity;
    }

    public Vector3 GetAimTargetSize()
    {
        if (AimNodeTarget != null)
        {
            return new(1f, 1f, 0.005f);
        }

        if (AimEntityTarget != null)
        {
            return new(AimEntityTarget.Prototype.Size.x, AimEntityTarget.Prototype.Size.y, 0.005f);
        }

        if (AimHealthTarget != null)
        {
            return new(AimHealthTarget.Entity.Prototype.Size.x, AimHealthTarget.Entity.Prototype.Size.y, 0.005f);
        }

        return Vector3.zero;
    }

    public bool HasMoveOrAttackTarget()
    {
        return MoveNodeTarget != null || MoveEntityTarget != null || AttackHealthTarget != null;
    }

    public Color GetMoveColor()
    {
        if (MoveNodeTarget != null)
        {
            return Color.cyan;
        }

        if (MoveEntityTarget != null)
        {
            return Color.cyan;
        }

        if (AttackHealthTarget != null)
        {
            return Color.red;
        }

        return Color.white;
    }

    public Vector3 GetMoveTargetPosition()
    {
        Vector3 size = GetMoveTargetSize();

        if (MoveNodeTarget != null)
        {
            return MoveNodeTarget.GetRelativePosition(size, false);
        }

        if (MoveEntityTarget != null)
        {
            return MoveEntityTarget.GridNode.GetRelativePosition(size, MoveEntityTarget.IsRotated);
        }

        if (AttackHealthTarget != null)
        {
            return AttackHealthTarget.Entity.GridNode.GetRelativePosition(size, AttackHealthTarget.Entity.IsRotated);
        }

        return Vector3.zero;
    }

    public Quaternion GetMoveTargetRotation()
    {
        if (MoveNodeTarget != null)
        {
            return Quaternion.LookRotation(MoveNodeTarget.GridFace.Forward, MoveNodeTarget.GridFace.Up);
        }

        if (MoveEntityTarget != null)
        {
            return Quaternion.LookRotation(MoveEntityTarget.GridFace.Forward, MoveEntityTarget.GridFace.Up);
        }

        if (AttackHealthTarget != null)
        {
            return Quaternion.LookRotation(AttackHealthTarget.Entity.GridFace.Forward, AttackHealthTarget.Entity.GridFace.Up);
        }

        return Quaternion.identity;
    }

    public Vector3 GetMoveTargetSize()
    {
        if (MoveNodeTarget != null)
        {
            return new(1f, 1f, 0.005f);
        }

        if (MoveEntityTarget != null)
        {
            return new(MoveEntityTarget.Prototype.Size.x, MoveEntityTarget.Prototype.Size.y, 0.005f);
        }

        if (AttackHealthTarget != null)
        {
            return new(AttackHealthTarget.Entity.Prototype.Size.x, AttackHealthTarget.Entity.Prototype.Size.y, 0.005f);
        }

        return Vector3.zero;
    }
}

public class DraftPrototype : PropertyPrototype
{
    public string DraftActionName = "";
    public string DraftIcon = "";
    public string DraftSound = "";
    public string UndraftActionName = "";
    public string UndraftIcon = "";
    public string UndraftSound = "";
}