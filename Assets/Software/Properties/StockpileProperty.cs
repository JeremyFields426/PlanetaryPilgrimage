using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StockpileProperty : EntityProperty, IHaveInventory
{
    public readonly StockpilePrototype Prototype;
    public readonly Dictionary<string, InventoryProperty> Inventories = new();

    public IHaveInventory ParentContainer { get; set; }
    public InventoryProperty EquippedInventory { get; protected set; }

    public StockpileProperty(Entity entity, StockpilePrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {

    }

    public override void Update()
    {
        List<InventoryProperty> aInventories = Inventories.Values.ToList();
        foreach (InventoryProperty inventory in aInventories)
        {
            if (!Inventories.ContainsKey(inventory.EntityName)) { continue; }

            inventory.Entity.UpdateEntity();
        }
    }

    public override void Disabled()
    {
        foreach (InventoryProperty inventory in Inventories.Values)
        {
            if (!inventory.GetStorageInformation(out StorageInformation storageInfo)) { continue; }

            inventory.Entity.Actions.Remove(storageInfo.EquipActionName);
            inventory.Entity.Actions.Remove(storageInfo.SheathActionName);
            inventory.Entity.SetFaction(FactionManager.NONE_FACTION);

            if (!inventory.Entity.Actions.ContainsKey(Prototype.DropActionName))
            {
                EntityAction dropAction = new(Prototype.DropActionName, Prototype.DropIcon, () => DropInventory(inventory));
                inventory.Entity.Actions.Add(dropAction.Name, dropAction);
            }
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public bool AddInventory(string sInventoryName, int nAmount)
    {
        if (Inventories.TryGetValue(sInventoryName, out InventoryProperty inventory))
        {
            return inventory.AddInventory(sInventoryName, nAmount);
        }

        if (!PrototypesManager.GetPrototype(sInventoryName, out EntityPrototype prototype))
        {
            return false;
        }

        Entity entity = new(prototype, Universe, Entity.GridNode, Entity.Faction, false);

        inventory = entity.GetProperty<InventoryProperty>();
        inventory.ParentContainer = this;

        inventory.AddInventory(sInventoryName, nAmount);
        Inventories.Add(sInventoryName, inventory);

        DisplayInventory(inventory);

        if (inventory.GetStorageInformation(out StorageInformation storageInfo) && storageInfo.MustEquip)
        {
            EquipInventory(inventory);
        }

        return true;
    }

    public bool TransferInventory(IHaveInventory transfer, string sInventoryName, int nAmount = int.MaxValue)
    {
        if (Inventories.TryGetValue(sInventoryName, out InventoryProperty inventory))
        {
            return inventory.TransferInventory(transfer, sInventoryName, nAmount);
        }

        if (!transfer.RemoveInventory(sInventoryName, nAmount, out inventory))
        {
            return false;
        }

        inventory.ParentContainer = this;

        Inventories.Add(sInventoryName, inventory);
        DisplayInventory(inventory);

        if (inventory.GetStorageInformation(out StorageInformation storageInfo) && storageInfo.MustEquip)
        {
            EquipInventory(inventory);
        }

        return true;
    }

    public bool RemoveInventory(string sInventoryName, int nAmount, out InventoryProperty removed)
    {
        removed = null;
        if (!Inventories.TryGetValue(sInventoryName, out InventoryProperty inventory))
        {
            return false;
        }

        if (!inventory.RemoveInventory(sInventoryName, nAmount, out removed))
        {
            return false;
        }

        if (inventory.GetCurrentStackSize(sInventoryName) == 0)
        {
            Inventories.Remove(sInventoryName);

            if (EquippedInventory == inventory)
            {
                EquippedInventory = null;
            }
        }

        return true;
    }

    public bool DropInventory(string sInventoryName, int nAmount = int.MaxValue)
    {
        if (!Universe.GridManager.GetAnyUnoccupiedNeighbor(Entity.GridNode, Entity.Prototype.Size, Entity.IsRotated, out GridNode gridNode))
        {
            return false;
        }

        if (!RemoveInventory(sInventoryName, nAmount, out InventoryProperty removed))
        {
            return false;
        }

        removed.Entity.UpdateGridNode(gridNode, false);

        EntityManager.AddEntity(removed.Entity);

        return true;
    }

    public bool DropInventory(InventoryProperty inventory)
    {
        if (!Universe.GridManager.GetAnyUnoccupiedNeighbor(Entity.GridNode, Entity.Prototype.Size, Entity.IsRotated, out GridNode gridNode))
        {
            return false;
        }

        if (!RemoveInventory(inventory.EntityName, inventory.CurrentStackSize, out InventoryProperty removed))
        {
            return false;
        }

        removed.Entity.UpdateGridNode(gridNode, false);
        EntityManager.AddEntity(removed.Entity);
        removed.MoveToGround();

        return true;
    }

    void DisplayInventory(InventoryProperty inventory)
    {
        if (!inventory.GetStorageInformation(out StorageInformation storageInfo))
        {
            return;
        }

        if (storageInfo.CarryBoneName == "")
        {
            return;
        }

        inventory.Entity.UpdateParentEntity(Entity);
        inventory.Entity.UpdateGridNode(Entity.GridNode, false);
        inventory.Entity.UpdatePositionAndRotation(Vector3.zero, Entity.CurrentRelativeRotation);
        EntityManager.AddEntity(inventory.Entity);

        Callbacks.UpdateEntityParent(inventory.Entity, Entity, storageInfo.CarryBoneName);

        inventory.Entity.Actions.Clear();
        if (inventory.Entity.Faction == FactionManager.PLAYER_FACTION)
        {
            EntityAction dropAction = new(Prototype.DropActionName, Prototype.DropIcon, () => DropInventory(inventory));
            inventory.Entity.Actions.Add(dropAction.Name, dropAction);

            if (storageInfo.EquippedBoneName != "" && !storageInfo.MustEquip)
            {
                EntityAction equipAction = new(storageInfo.EquipActionName, storageInfo.EquipIcon, () => EquipInventory(inventory));
                inventory.Entity.Actions.Add(equipAction.Name, equipAction);
            }
        }
    }

    public bool EquipInventory(InventoryProperty inventory, bool bDropEquippedItem = true)
    {
        if (!inventory.GetStorageInformation(out StorageInformation storageInfo))
        {
            return false;
        }

        if (EquippedInventory != null && EquippedInventory.GetStorageInformation(out StorageInformation equippedStorageInfo))
        {
            if (!equippedStorageInfo.MustEquip)
            {
                SheathInventory(EquippedInventory);
            }
            else if (bDropEquippedItem)
            {
                DropInventory(EquippedInventory);
            }
            else
            {
                return false;
            }
        }

        Callbacks.PlayAnimation(storageInfo.PawnIdleAnimationName, Entity);
        Callbacks.UpdateEntityParent(inventory.Entity, Entity, storageInfo.EquippedBoneName);

        if (inventory.Entity.Faction == FactionManager.PLAYER_FACTION && !storageInfo.MustEquip)
        {
            EntityAction sheathAction = new(storageInfo.SheathActionName, storageInfo.SheathIcon, () => SheathInventory(inventory));
            inventory.Entity.Actions.Add(sheathAction.Name, sheathAction);
            inventory.Entity.Actions.Remove(storageInfo.EquipActionName);
        }
        
        EquippedInventory = inventory;
        inventory.IsEquipped = true;

        return true;
    }

    public bool SheathInventory(InventoryProperty inventory)
    {
        if (EquippedInventory == null || EquippedInventory.EntityName != inventory.EntityName)
        {
            return false;
        }

        if (!inventory.GetStorageInformation(out StorageInformation storageInfo))
        {
            return false;
        }

        Callbacks.UpdateEntityParent(inventory.Entity, Entity, storageInfo.CarryBoneName);

        EntityAction equipAction = new(storageInfo.EquipActionName, storageInfo.EquipIcon, () => EquipInventory(inventory));
        inventory.Entity.Actions.Add(equipAction.Name, equipAction);
        inventory.Entity.Actions.Remove(storageInfo.SheathActionName);
        EquippedInventory = null;
        inventory.IsEquipped = false;

        return true;
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public Dictionary<string, InventoryProperty> GetInventories()
    {
        return Inventories;
    }

    public bool GetInventory(string sInventoryName, out InventoryProperty inventory)
    {
        return Inventories.TryGetValue(sInventoryName, out inventory);
    }

    public bool GetEquippedInventory(out InventoryProperty equippedInventory)
    {
        equippedInventory = EquippedInventory;
        return equippedInventory != null;
    }

    public int GetCurrentStackSize(string sInventoryName)
    {
        if (Inventories.TryGetValue(sInventoryName, out InventoryProperty inventory))
        {
            return inventory.GetCurrentStackSize(sInventoryName);
        }

        return 0;
    }

    public int GetAllowedAmountRemaining(string sInventoryName)
    {
        if (Prototype.StorageInformation.Count == 0)
        {
            return int.MaxValue;
        }

        if (!GetStorageInformation(sInventoryName, out StorageInformation storageInfo))
        {
            return 0;
        }

        if (!Inventories.TryGetValue(sInventoryName, out InventoryProperty container))
        {
            return storageInfo.MaxInventoryCount;
        }

        return storageInfo.MaxInventoryCount - container.GetCurrentStackSize(sInventoryName);
    }

    public bool GetStorageInformation(string sInventoryName, out StorageInformation storageInfo)
    {
        storageInfo = Prototype.StorageInformation.Find((other) => other.InventoryName == sInventoryName);
        return storageInfo != null;
    }

    public bool IsStorable()
    {
        return Prototype.IsStorable;
    }

    public bool IsRetrievable()
    {
        return Prototype.IsRetrievable;
    }

    public bool CanEquip()
    {
        return Prototype.CanEquip;
    }

    public bool CanDrop()
    {
        return true;
    }
}

public class StockpilePrototype : PropertyPrototype
{
    public bool IsRetrievable = false;
    public bool IsStorable = false;
    public bool CanEquip = false;
    public string DropActionName = "";
    public string DropIcon = "";

    public List<StorageInformation> StorageInformation = new();
}