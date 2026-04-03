using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public interface IHaveInventory
{
    public bool AddInventory(string sInventoryName, int nAmount);
    public bool TransferInventory(IHaveInventory inventory, string sInventoryName, int nAmount = int.MaxValue);
    public bool RemoveInventory(string sInventoryName, int nAmount, out InventoryProperty removed);
    public bool DropInventory(string sInventoryName) { return false; }
    public bool DropInventory(InventoryProperty inventory) { return false; }
    public bool EquipInventory(InventoryProperty inventory, bool bDropEquippedItem = true) { return false; }
    public bool SheathInventory(InventoryProperty inventory) { return false; }

    public Dictionary<string, InventoryProperty> GetInventories();
    public bool GetInventory(string sInventoryName, out InventoryProperty inventory);

    public bool GetEquippedInventory(out InventoryProperty equippedInventory) { equippedInventory = null; return false; }
    public int GetCurrentStackSize(string sInventoryName);
    public int GetAllowedAmountRemaining(string sInventoryName);
    public bool GetStorageInformation(string sInventoryName, out StorageInformation storageInfo);

    public bool IsStorable();
    public bool IsRetrievable();
    public bool CanEquip();
    public bool CanDrop();

    public Entity Entity { get; set; }
    public IHaveInventory ParentContainer { get; set; }
    public EntityPrototype EntityPrototype => Entity.Prototype;

    public string EntityName => Entity.Name;
    public Entity ParentContainerEntity => ParentContainer?.Entity;
    public string ParentContainerName => ParentContainer != null ? ParentContainer.EntityName : "";
}

public class StorageInformation
{
    public string InventoryName = "";
    public int MaxInventoryCount = 0;

    public string EquipActionName = "";
    public string EquipIcon = "";
    public string SheathActionName = "";
    public string SheathIcon = "";
    public bool MustEquip = false;

    public string CarryBoneName = "";
    public string EquippedBoneName = "";

    public string PawnIdleAnimationName = "";
    public string PawnWalkAnimationName = "";
}

public class InventoryProperty : EntityProperty, IHaveInventory
{
    public readonly InventoryPrototype Prototype;

    public bool IsEquipped { get; set; }
    public int CurrentStackSize { get; protected set; }
    public IHaveInventory ParentContainer { get; set; }

    public InventoryProperty(Entity entity, InventoryPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void SetStackSize(int nStackSize)
    {
        CurrentStackSize = nStackSize;
    }

    public bool AddInventory(string sInventoryName, int nAmount)
    {
        if (EntityName != sInventoryName) { return false; }

        CurrentStackSize += nAmount;

        return true;
    }

    public bool TransferInventory(IHaveInventory inventory, string sInventoryName, int nAmount = int.MaxValue)
    {
        if (!inventory.RemoveInventory(sInventoryName, nAmount, out InventoryProperty removed)) { return false; }

        if (!AddInventory(sInventoryName, removed.GetCurrentStackSize(sInventoryName)))
        {
            inventory.AddInventory(sInventoryName, removed.GetCurrentStackSize(sInventoryName));
            return false;
        }

        return true;
    }

    public bool RemoveInventory(string sInventoryName, int nAmount, out InventoryProperty removed)
    {
        nAmount = Math.Min(nAmount, CurrentStackSize);

        removed = null;
        if (nAmount == 0) { return false; }

        Entity entity = new(Entity.Prototype, Universe, Entity.GridNode, Entity.Faction);

        CurrentStackSize -= nAmount;
        removed = entity.GetProperty<InventoryProperty>();
        removed.AddInventory(sInventoryName, nAmount);

        if (CurrentStackSize == 0)
        {
            EntityManager.RemoveEntity(Entity);
        }

        return true;
    }

    public bool GetStorageInformation(string sInventoryName, out StorageInformation storageInfo)
    {
        storageInfo = null;
        if (sInventoryName != EntityName) { return false; }

        if (ParentContainer == null) { return false; }

        return ParentContainer.GetStorageInformation(sInventoryName, out storageInfo);
    }

    public bool GetStorageInformation(out StorageInformation storageInfo)
    {
        return GetStorageInformation(EntityName, out storageInfo);
    }

    public void MoveToGround()
    {
        Callbacks.OnUpdateChildPosition?.Invoke(Entity, Prototype.RootParentName, Prototype.GroundParentName);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public Dictionary<string, InventoryProperty> GetInventories()
    {
        return new()
        {
            { EntityName, this }
        };
    }

    public bool GetInventory(string sInventoryName, out InventoryProperty inventory)
    {
        inventory = this;
        return sInventoryName == EntityName;
    }

    public int GetCurrentStackSize(string sInventoryName)
    {
        if (sInventoryName != EntityName) { return 0; }

        return CurrentStackSize;
    }

    public int GetAllowedAmountRemaining(string sInventoryName)
    {
        if (sInventoryName != EntityName) { return 0; }

        return int.MaxValue;
    }

    public bool IsStorable()
    {
        return false;
    }

    public bool IsRetrievable()
    {
        return true;
    }

    public bool CanEquip()
    {
        return false;
    }

    public bool CanDrop()
    {
        return false;
    }

    public Entity ParentContainerEntity => ParentContainer?.Entity;
    public string ParentContainerName => ParentContainer != null ? ParentContainer.EntityName : "";
}

public class InventoryPrototype : PropertyPrototype
{
    public string Category = "";
    public string RootParentName = "";
    public string GroundParentName = "";
}