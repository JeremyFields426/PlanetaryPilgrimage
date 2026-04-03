using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class InventoryDisplayProperty : EntityProperty
{
    public readonly InventoryDisplayPrototype Prototype;

    IHaveInventory Container;

    public List<InventoryProperty> InventoryItems = new();

    public InventoryDisplayProperty(Entity entity, InventoryDisplayPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        Container = Entity.GetInterface<IHaveInventory>();
    }

    public override void Update()
    {
        if (Container.GetInventories().Count == 0)
        {
            InventoryItems.ForEach((inventory) => EntityManager.RemoveEntity(inventory.Entity));
            InventoryItems.Clear();
            return;
        }
        
        IHaveInventory inventory = Container.GetInventories().First().Value;

        int nCurrentStackSize = Container.GetCurrentStackSize(inventory.EntityName);
        int nMaxStackSize = nCurrentStackSize + Container.GetAllowedAmountRemaining(inventory.EntityName);

        float fPercentFilled = (float)nCurrentStackSize / nMaxStackSize;
        int nMaxItemCount = Prototype.ItemHorizontalCount * Prototype.ItemVerticalCount;
        int nCurrentItemCount = Mathf.CeilToInt(fPercentFilled * nMaxItemCount);

        int nStackSizePerInventory = nMaxStackSize / nMaxItemCount;

        Vector3 forward = Entity.GridFace.Forward;
        Vector3 right = Entity.GridFace.Right;
        if (Entity.IsRotated)
        {
            (forward, right) = (right, forward);
        }

        Vector3 startPosition = Entity.CurrentRelativePosition + 
            Prototype.ItemStartPosition.x * -right + 
            Prototype.ItemStartPosition.y * forward +
            Prototype.ItemStartPosition.z * Entity.GridFace.Up;

        for (int i = InventoryItems.Count - 1; i >= nCurrentItemCount; i--)
        {
            EntityManager.RemoveEntity(InventoryItems[i].Entity);
            InventoryItems.RemoveAt(i);
        }

        for (int i = 0; i < nCurrentItemCount; i++)
        {
            int x = i % Prototype.ItemHorizontalCount;
            int y = Mathf.FloorToInt((float)i / Prototype.ItemHorizontalCount);

            Vector3 position = startPosition + 
                    (Prototype.ItemHorizontalSpacing + Prototype.ItemSize) * x * -forward +
                    (Prototype.ItemVerticalSpacing + Prototype.ItemSize) * y * Entity.GridFace.Up;

            InventoryProperty inventoryItem;
            if (i < InventoryItems.Count)
            {
                inventoryItem = InventoryItems[i];
            }
            else
            {
                Entity item = new(inventory.EntityPrototype, Universe, Entity.GridNode, Entity.Faction, Entity.IsRotated);
                item.ModelName = "StockpiledWoodLog";
                EntityManager.AddEntity(item);

                inventoryItem = item.GetProperty<InventoryProperty>();
                InventoryItems.Add(inventoryItem);

                item.Actions.Clear();
                if (item.Faction == FactionManager.PLAYER_FACTION)
                {
                    item.Actions.Add("Drop", new("Drop", Prototype.DropIcon, () => Container.DropInventory(inventoryItem)));
                }
            }

            inventoryItem.SetStackSize(nCurrentStackSize >= nStackSizePerInventory ? nStackSizePerInventory : nCurrentStackSize);
            nCurrentStackSize -= inventoryItem.CurrentStackSize;

            if (inventoryItem.Entity.CurrentRelativePosition != position)
            {
                inventoryItem.Entity.UpdatePositionAndRotation(position, Entity.CurrentRelativeRotation);
            }
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
}

public class InventoryDisplayPrototype : PropertyPrototype
{
    public float ItemSize = 0f;
    public int ItemHorizontalCount = 0;
    public int ItemVerticalCount = 0;
    public float ItemVerticalSpacing = 0f;
    public float ItemHorizontalSpacing = 0f;
    public Vector3 ItemStartPosition = Vector3.zero;
    public string DropIcon = "";
}