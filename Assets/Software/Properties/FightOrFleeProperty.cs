using System.Xml;
using UnityEngine;

public interface ICanAttack
{
    public void SetTarget(HealthProperty target);
    public bool GetTarget(out HealthProperty target);

    public void SetAttacker(HealthProperty attacker);
    public bool GetAttacker(out HealthProperty attacker);

    public bool GetEquippedWeapon(out IAmWeapon weapon);
    public bool EquipWeapon(bool bDropEquippedItem = true);
    public bool SheathWeapon();
}

public class FightOrFlightProperty : EntityProperty, ICanAttack
{
    public readonly FightOrFlightPrototype Prototype;

    HealthProperty Target;
    HealthProperty Attacker;

    HealthProperty Health;
    IHaveInventory Carrying;
    PathfindingProperty Pathfinding;

    float TimeOutOfCombatSec;

    public FightOrFlightProperty(Entity entity, FightOrFlightPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Health = Entity.GetProperty<HealthProperty>();
        Carrying = Entity.GetInterface<IHaveInventory>();
        Pathfinding = Entity.GetProperty<PathfindingProperty>();
    }

    public override void Update()
    {
        if (Target != null && EquipWeapon() && GetEquippedWeapon(out IAmWeapon weapon))
        {
            DoFight(weapon);
            return;
        }

        if (!Entity.Flags.IsDrafted && GetEquippedWeapon(out _) && TimeOutOfCombatSec > 0 && (Time.time - TimeOutOfCombatSec) > 10f)
        {
            SheathWeapon();
            TimeOutOfCombatSec = 0f;
        }

        if (Attacker != null)
        {
            DoFlight(Attacker);
        }
    }

    public void SetTarget(HealthProperty target)
    {
        Target = target;

        if (Target == null && GetEquippedWeapon(out IAmWeapon weapon))
        {
            weapon.StopAttack();
        }
    }

    public bool GetTarget(out HealthProperty target)
    {
        target = Target;
        return target != null;
    }

    public void SetAttacker(HealthProperty attacker)
    {
        Attacker ??= attacker;
        Target ??= attacker;
    }

    public bool GetAttacker(out HealthProperty attacker)
    {
        attacker = Attacker;
        return attacker != null;
    }

    void DoFight(IAmWeapon weapon)
    {
        TimeOutOfCombatSec = Time.time;

        if (Target.IsDead())
        {
            Target = null;
            Attacker = null;
            return;
        }

        // if (!Entity.Flags.IsDrafted)
        // {
        //     foreach (BodyPart bodyPart in Health.BodyParts)
        //     {
        //         if (bodyPart.CurrentHealth <= Prototype.FleeTargetAtHealth)
        //         {
        //             DoFlight(Target);
        //             return;
        //         }
        //     }
        // }

        if (Pathfinding.Path != null) { return; }

        switch (Pathfinding.MoveNextTo(Target.Entity, weapon.GetAttackRange()))
        {
            case MOVE_STATE.IN_PROGRESS: return;
            case MOVE_STATE.FAILED: return;
        }

        weapon.StartAttack(Target);
    }

    void DoFlight(HealthProperty attacker)
    {
        if (Entity.Flags.IsDrafted) { return; }

        if (Pathfinding.Path != null) { return; }

        if (!Pathfinding.MoveAwayFrom(attacker.Entity, 30f))
        {
            return;
        }

        Target = null;
        Attacker = null;
    }

    public bool GetEquippedWeapon(out IAmWeapon weapon)
    {
        weapon = null;
        return Carrying.GetEquippedInventory(out InventoryProperty inventory) && inventory.Entity.GetInterface(out weapon);
    }

    public bool EquipWeapon(bool bDropEquippedItem = true)
    {
        if (GetEquippedWeapon(out IAmWeapon weapon) && weapon.CanAttack()) { return true; }

        foreach (var (_, inventory) in Carrying.GetInventories())
        {
            if (inventory.Entity.GetInterface(out weapon) && weapon.CanAttack())
            {
                return Carrying.EquipInventory(inventory, bDropEquippedItem);
            }
        }

        return false;
    }

    public bool SheathWeapon()
    {
        if (GetEquippedWeapon(out IAmWeapon weapon) && weapon.Entity.GetProperty(out InventoryProperty inventory))
        {
            return Carrying.SheathInventory(inventory);
        }

        return false;
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

}

public class FightOrFlightPrototype : PropertyPrototype
{
    public float FleeTargetAtHealth = 0f;
}