using System;
using System.ComponentModel;
using System.Xml;
using UnityEngine;

public interface IAmWeapon
{
    public void StartAttack(HealthProperty target);
    public void StopAttack();
    
    public float GetAttackRange();
    public bool CanAttack();

    public Entity Entity { get; }
}

public class MeleeWeaponProperty : EntityProperty, IAmWeapon
{
    public readonly MeleeWeaponPrototype Prototype;

    InventoryProperty Inventory;
    HealthProperty Target;

    public MeleeWeaponProperty(Entity entity, MeleeWeaponPrototype prototype) : base(entity)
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
        return true;
    }

    public bool IsWithinRange(HealthProperty target)
    {
        return Inventory.ParentContainerEntity.GridNode.GetDistanceTo(target.Entity.GridNode) <= GetAttackRange();
    }

    public void StartAttack(HealthProperty target)
    {
        if (Target != null) { return; }

        if (!IsWithinRange(target)) { return; }

        Inventory.ParentContainerEntity.FaceTowards(target.Entity);
        Callbacks.PlayAnimation(Prototype.AttackAnimationName, Wielder);
        GameSoundManager.PlaySound(Prototype.HitSound, Wielder.CurrentRelativePosition);

        Target = target;
        Wielder.Flags.IsIdle = false;
    }

    void ContinueAttack()
    {
        if (Target == null) { return; }

        Wielder.FaceTowards(Target.Entity);
        if (Callbacks.IsAnimationPlaying(Prototype.AttackAnimationName, Wielder))
        {
            return;
        }

        if (Target.Entity.GetInterface(out ICanAttack attack) && Wielder.GetProperty(out HealthProperty health))
        {
            attack.SetAttacker(health);
        }

        Target.DecreaseHealth(Prototype.AttackDamage);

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

public class MeleeWeaponPrototype : PropertyPrototype
{
    public float AttackDistance = 0f;
    public float AttackSpeedSec = 0f;
    public int AttackDamage = 0;
    public string AttackAnimationName = "";
    public string MissSound = "";
    public string HitSound = "";
    public string AssociatedSkill = "";
    public int ExperienceGained = 0;
}