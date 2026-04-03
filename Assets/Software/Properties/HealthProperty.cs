using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using UnityEngine;

public class HealthProperty : EntityProperty
{
    public readonly HealthPrototype Prototype;

    public readonly WeightedList<BodyPart> WeightedBodyParts;
    public readonly Dictionary<string, BodyPart> BodyParts = new();

    public HealthProperty(Entity entity, HealthPrototype prototype) : base(entity)
    {
        Prototype = prototype;

        foreach (BodyPartPrototype bodyPartPrototype in prototype.BodyParts)
        {
            BodyParts.Add(bodyPartPrototype.BodyPartName, new BodyPart(Entity, bodyPartPrototype));
        }

        WeightedBodyParts = new(BodyParts.Values.ToList(),
        (bodyPart) => bodyPart.Prototype.HitChance,
        (bodyPart, chance) => bodyPart.HitChancePercent = chance
        );

        foreach (BodyPart bodyPart in BodyParts.Values)
        {
            if (BodyParts.TryGetValue(bodyPart.Prototype.PairedBodyPartName, out BodyPart paired))
            {
                bodyPart.PairedBodyPart = paired;
            }

            if (BodyParts.TryGetValue(bodyPart.Prototype.ParentBodyPartName, out BodyPart parent))
            {
                bodyPart.ParentBodyPart = parent;
                parent.ChildBodyParts.Add(bodyPart);
            }
        }
    }

    public override void Start()
    {
        AddCheckupAction();
    }

    public override void Update()
    {

    }

    void AddCheckupAction()
    {
        Entity.Actions.Remove(Prototype.CheckupActionName);
        Entity.Actions.Remove("Cancel " + Prototype.CheckupActionName);

        EntityAction action = new(Prototype.CheckupActionName, Prototype.CheckupIcon, Entity.Faction, StartCheckup);
        Entity.Actions.Add(action.Name, action);
    }

    void StartCheckup()
    {
        Entity.Actions.Remove(Prototype.CheckupActionName);

        foreach (BodyPart bodyPart in BodyParts.Values)
        {
            bodyPart.ShowBodyPart = true;
            Callbacks.OnBodyPartUpdated?.Invoke(bodyPart);
        }

        EntityAction action = new("Cancel " + Prototype.CheckupActionName, "CancelIcon", Entity.Faction, CancelCheckup);
        Entity.Actions.Add(action.Name, action);
    }

    void CancelCheckup()
    {
        foreach (BodyPart bodyPart in BodyParts.Values)
        {
            bodyPart.ShowBodyPart = false;
            Callbacks.OnBodyPartUpdated?.Invoke(bodyPart);
        }

        AddCheckupAction();
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\



    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void DecreaseHealth(float fHealthLoss)
    {
        BodyPart bodyPart = null;
        while (fHealthLoss > 0 && WeightedBodyParts.Count > 0)
        {
            bodyPart ??= WeightedBodyParts.GetRandomItem();

            if (fHealthLoss < bodyPart.CurrentHealth)
            {
                bodyPart.CurrentHealth -= fHealthLoss;
                fHealthLoss = 0f;
                Callbacks.OnBodyPartUpdated?.Invoke(bodyPart);
            }
            else
            {
                fHealthLoss -= bodyPart.CurrentHealth;
                DestroyBodyPart(bodyPart);
            }

            bodyPart = bodyPart.ParentBodyPart;
        }

        Vector3 decalPosition = Entity.GridNode.GetRelativePosition(new(1f, 1f, 0.01f), false) + VectorUtils.GetRandomDistanceOnAxis(Entity.GridFace.Up, Entity.GridFace.Right, 0f, 0.5f);
        Quaternion decalRotation = Entity.CurrentRelativeRotation * VectorUtils.GetRandomRotationOnAxis(Entity.GridFace.Up);
        Callbacks.OnPlayParticles?.Invoke(new(Guid.NewGuid().ToString(), "Blood",decalPosition,decalRotation));

        if (IsDead())
        {
            Die();
        }
    }

    void DestroyBodyPart(BodyPart bodyPart)
    {
        bodyPart.CurrentHealth = 0f;
        foreach (BodyPart child in bodyPart.ChildBodyParts)
        {
            DestroyBodyPart(child);
        }

        WeightedBodyParts.Remove(bodyPart);
        Callbacks.OnBodyPartUpdated?.Invoke(bodyPart);
    }

    void Die()
    {
        foreach (var (_, property) in Entity.Properties.PropertiesList.ToList())
        {
            if (property != this)
            {
                property.SetDisabled();
            }
        }

        // CancelCheckup();

        Entity.Actions.Clear();
        Entity.DisplayName = Entity.DisplayName + " (Dead)";

        Callbacks.PlayAnimation(Prototype.DeathAnimationName, Entity);
        Callbacks.OnPawnDead?.Invoke(Entity);
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

    public bool IsDead()
    {
        foreach (BodyPart bodyPart in BodyParts.Values)
        {
            if (bodyPart.CurrentHealth > 0f) { continue; }

            if (bodyPart.Prototype.IsCritical)
            {
                return true;
            }

            if (bodyPart.PairedBodyPart != null && bodyPart.PairedBodyPart.CurrentHealth <= 0f)
            {
                return true;
            }
        }

        return false;
    }

    public Color GetOverlayColor(BodyPart bodyPart)
    {
        float fHealthPercent = bodyPart.GetHealthPercent();

        if (fHealthPercent >= 75f)
        {
            return Color.Lerp(Prototype.ThreeQuarterHealthColor, Prototype.MaxHealthColor, (fHealthPercent - 75f) / 25f);
        }
        else if (fHealthPercent >= 50f)
        {
            return Color.Lerp(Prototype.HalfHealthColor, Prototype.ThreeQuarterHealthColor, (fHealthPercent - 50f) / 25f);
        }
        else if (fHealthPercent >= 25f)
        {
            return Color.Lerp(Prototype.QuarterHealthColor, Prototype.HalfHealthColor, (fHealthPercent - 25f) / 25f);
        }

        return Color.Lerp(Prototype.ZeroHealthColor, Prototype.QuarterHealthColor, fHealthPercent / 25f);
    }
}

public class BodyPart
{
    public readonly Entity Entity;
    public readonly BodyPartPrototype Prototype;

    public BodyPart ParentBodyPart = null;
    public BodyPart PairedBodyPart = null;
    public readonly List<BodyPart> ChildBodyParts = new();

    public float CurrentHealth;
    public float HitChancePercent;
    public bool ShowBodyPart;

    public EntityDescription Description { get; protected set; }

    public BodyPart(Entity entity, BodyPartPrototype prototype)
    {
        Entity = entity;
        Prototype = prototype;

        CurrentHealth = prototype.MaxHealth;
    }

    public float GetHealthPercent()
    {
        return CurrentHealth / Prototype.MaxHealth * 100f;
    }

    public string GetChildDescription(int nDepth = 0, int nMaxDepth = 4)
    {
        if (nDepth == nMaxDepth) { return ""; }

        StringBuilder builder = new();

        List<BodyPart> aChildBodyParts = ChildBodyParts;
        aChildBodyParts.Sort((a, b) => a.ChildBodyParts.Count.CompareTo(b.ChildBodyParts.Count));

        foreach (BodyPart child in ChildBodyParts)
        {
            builder.Append(child.GetDescription(nDepth, nMaxDepth));
        }

        return builder.ToString();
    }

    public string GetDescription(int nDepth = 0, int nMaxDepth = 4)
    {
        StringBuilder builder = new();

        builder
            .Append(new string(' ', nDepth * 2))
            .Append(Prototype.BodyPartName).Append(" | ")
            .Append("♥").Append(Mathf.Ceil(GetHealthPercent())).Append("%, ")
            .Append("♣").Append(HitChancePercent).Append("%\n");
        
        builder.Append(GetChildDescription( nDepth + 1, nMaxDepth));

        return builder.ToString();
    }
}

public class BodyPartPrototype
{
    public string BodyPartName = "";
    public float MaxHealth = 0f;
    public string BodyPartOverlayName = "";
    public float HitChance = 1f;
    public string ParentBodyPartName = "";
    public string PairedBodyPartName = "";
    public bool IsCritical = false;
}

public class HealthPrototype : PropertyPrototype
{
    public string CheckupActionName = "";
    public string CheckupIcon = "";
    public string DeathAnimationName = "";

    public Color MaxHealthColor = TypeUtils.CreateRBG(0f, 255f, 0f, 128f);
    public Color ThreeQuarterHealthColor = TypeUtils.CreateRBG(255f, 255f, 0f, 128f);
    public Color HalfHealthColor = TypeUtils.CreateRBG(255f, 165f, 0f, 128f);
    public Color QuarterHealthColor = TypeUtils.CreateRBG(255f, 0f, 0f, 128f);
    public Color ZeroHealthColor = TypeUtils.CreateRBG(0f, 0f, 0f, 128f);

    public List<BodyPartPrototype> BodyParts = new();
}