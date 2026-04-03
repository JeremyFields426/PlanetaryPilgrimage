using System;
using System.Xml;
using UnityEngine;

public class RangedWeaponProperty : EntityProperty, IAmWeapon
{
    public readonly RangedWeaponPrototype Prototype;

    InventoryProperty Inventory;
    HealthProperty Target;

    public RangedWeaponProperty(Entity entity, RangedWeaponPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Inventory = Entity.GetProperty<InventoryProperty>();
    }

    public override void Update()
    {
        if (Target != null)
        {
            ContinueAttack();
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public bool CanAttack()
    {
        return Inventory.ParentContainer.GetInventory(Prototype.ProjectileName, out _);
    }

    public bool IsWithinRange(HealthProperty target)
    {
        return Wielder.GridNode.GetDistanceTo(target.Entity.GridNode) <= GetAttackRange();
    }

    public void StartAttack(HealthProperty target)
    {
        if (Target != null) { return; }

        if (!CanAttack()) { return; }
        if (!IsWithinRange(target)) { return; }

        Inventory.ParentContainerEntity.FaceTowards(target.Entity);
        Callbacks.PlayAnimation(Prototype.AttackAnimationName, Entity);
        Callbacks.PlayAnimation(Prototype.PawnAttackAnimationName, Wielder);
        GameSoundManager.PlaySound(Prototype.AttackSound, Wielder.CurrentRelativePosition);

        Target = target;
        Wielder.Flags.IsIdle = false;
    }

    void ContinueAttack()
    {
        if (Target == null) { return; }

        Wielder.FaceTowards(Target.Entity);
        if (Callbacks.IsAnimationPlaying(Prototype.PawnAttackAnimationName, Wielder))
        {
            return;
        }

        if (Target.Entity.GetInterface(out ICanAttack attack) && Wielder.GetProperty(out HealthProperty health))
        {
            attack.SetAttacker(health);
        }

        if (!Inventory.ParentContainer.RemoveInventory(Prototype.ProjectileName, 1, out InventoryProperty projectileInventory))
        {
            Target = null;
            return;
        }

        if (projectileInventory.Entity.GetProperty(out ProjectileProperty projectile))
        {
            projectile.Shoot(Wielder, Target.Entity);
        }

        Target = null;
        Wielder.Flags.IsIdle = true;
    }

    public void StopAttack()
    {
        if (Target == null) { return; }

        Callbacks.OnStopAnimation(Wielder);

        Target = null;
        Wielder.Flags.IsIdle = true;
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public float GetAttackRange()
    {
        return Prototype.AttackDistance;
    }
    
    public Entity Wielder => Inventory.ParentContainerEntity;
}

public class RangedWeaponPrototype : PropertyPrototype
{
    public float AttackDistance = 0f;
    public float AttackSpeedSec = 0f;
    public int AttackDamage = 0;
    public string AttackAnimationName = "";
    public string PawnAttackAnimationName = "";
    public string AttackSound = "";
    public string ProjectileName = "";
    public string AssociatedSkill = "";
    public int ExperienceGained = 0;
}