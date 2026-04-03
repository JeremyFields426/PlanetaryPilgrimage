using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TableDisplayProperty : EntityProperty
{
    public readonly TableDisplayPrototype Prototype;

    public readonly List<Entity> Items = new();

    int ItemCount = 0;
    Vector3 ItemForward;
    Vector3 ItemRight;
    Vector3 ItemUp;
    Vector3 ItemStartPosition;

    public TableDisplayProperty(Entity entity, TableDisplayPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        ItemForward = Entity.GridFace.Forward;
        ItemRight = Entity.GridFace.Right;
        ItemUp = Entity.GridFace.Up;

        if (Entity.IsRotated)
        {
            (ItemForward, ItemRight) = (ItemRight, ItemForward);
        }

        ItemStartPosition = Entity.CurrentRelativePosition +
            Prototype.ItemStartX * ItemRight +
            Prototype.ItemStartY * ItemForward +
            Prototype.ItemStartZ * ItemUp;
    }

    public override void Update()
    {
        if (Items.Count == 0)
        {
            if (Prototype.TableType == "Recipe")
            {
                CreateRecipeTable();
            }
            else if (Prototype.TableType == "Construction")
            {
                CreateConstructionTable();
            }
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void CreateRecipeTable()
    {
        foreach (Recipe recipe in PrototypesManager.GetPrototypes<Recipe>())
        {
            if (recipe.Outputs.Count == 0 || !recipe.CraftingTables.Contains(EntityName)) { continue; }

            EntityPrototype outputPrototype = PrototypesManager.GetPrototype<EntityPrototype>(recipe.Outputs.First().Name);

            Entity entity = new(outputPrototype, Universe, Entity.GridNode, FactionManager.PLAYER_FACTION, false);

            entity.Description.Update("Input", "Requires: " + Job.GetMaterialDescription(recipe.Inputs));
            entity.Description.Update("Output", "Provides: " + Job.GetMaterialDescription(recipe.Outputs));

            EntityAction action = new(recipe.ActionName, recipe.CraftingIcon, () =>
            {
                CraftingJob job = new(recipe, Entity, Universe, Entity.Faction);
                UnassignedJobQueue.AddNewJob(job);
            });

            entity.Actions.Add(action.Name, action);

            AddItem(entity);
        }
    }

    void CreateConstructionTable()
    {
        foreach (EntityPrototype prototype in PrototypesManager.GetPrototypes<EntityPrototype>())
        {
            Entity entity = new(prototype, Universe, Entity.GridNode, FactionManager.PLAYER_FACTION, false);

            if (!entity.GetProperty(out ConstructionProperty construction) || !construction.Prototype.ConstructionTables.Contains(Entity.Prototype.Name)) { continue; }

            EntityAction action = new(construction.Prototype.ActionName, construction.Prototype.ConstructionIcon, () =>
            {
                Universe.BuildManager.SetPrototype(prototype);
            });

            entity.Actions.Add(action.Name, action);

            AddItem(entity);
        }
    }

    void AddItem(Entity entity)
    {
        ItemDisplayInfo displayInfo = GetItemDisplayInfo(entity);

        float fMaxXY = Mathf.Max(entity.Prototype.Size.x, entity.Prototype.Size.y);
        Vector3 scale = Vector3.one * (Prototype.ItemSize / fMaxXY);

        float x = ItemCount % Prototype.ItemHorizontalCount;
        float y = Mathf.FloorToInt((float)ItemCount / Prototype.ItemHorizontalCount);
        float z = (entity.Prototype.Size.z - 1) / 2f * scale.z;
        Vector3 position = ItemStartPosition +
                (Prototype.ItemHorizontalSpacing + Prototype.ItemSize) * x * ItemRight +
                (Prototype.ItemVerticalSpacing + Prototype.ItemSize) * y * -ItemForward +
                z * ItemUp;

        entity.Flags.IsBuilt = false;
        entity.UseCustomCollider = false;
        entity.UpdatePositionRotationAndScale(position, Entity.CurrentRelativeRotation, scale);
        Callbacks.OnEntityAdded?.Invoke(entity);
        Callbacks.OnUpdateChildPosition?.Invoke(entity, displayInfo.RootParentName, displayInfo.DisplayParentName);
        Items.Add(entity);

        ItemCount++;
        if (ItemCount == Prototype.ItemHorizontalCount * Prototype.ItemVerticalCount)
        {
            ItemCount = 0;
        }
    }

    public ItemDisplayInfo GetItemDisplayInfo(Entity entity)
    {
        return Prototype.ItemDisplayInfo.Find((other) => other.ItemName == entity.Name) ?? new ItemDisplayInfo();
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\
}

public class TableDisplayPrototype : PropertyPrototype
{
    public string TableType = "";
    public float ItemSize = 0f;
    public int ItemHorizontalCount = 0;
    public int ItemVerticalCount = 0;
    public float ItemVerticalSpacing = 0f;
    public float ItemHorizontalSpacing = 0f;
    public float ItemStartX = 0f;
    public float ItemStartY = 0f;
    public float ItemStartZ = 0f;
    public List<ItemDisplayInfo> ItemDisplayInfo = new();
}

public class ItemDisplayInfo
{
    public string ItemName = "";
    public string RootParentName = "";
    public string DisplayParentName = "";
}