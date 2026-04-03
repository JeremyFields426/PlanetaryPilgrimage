

using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

public interface IAmDoor
{
    public bool IsOpened { get; set; }

    public abstract void RequestOpen();
}

public class DoorProperty : EntityProperty, IAmDoor
{
    public readonly DoorPrototype Prototype;

    public bool IsOpened { get; set; }
    public bool RequestedToOpen { get; protected set; }
    public bool IsMoving { get; protected set; }
    public float CurrentMoveTime { get; protected set; }
    public bool HoldOpen { get; protected set; } = true;

    public DoorProperty(Entity entity, DoorPrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Start()
    {
        AddHoldOpenAction();
    }

    public override void Update()
    {
        if (!IsOpened)
        {
            if (RequestedToOpen)
            {
                HandleOpenRequest();
            }
        }
        else
        {
            CurrentMoveTime += Time.deltaTime;
            if (!HoldOpen && CurrentMoveTime > Prototype.TimeToAutoClose)
            {
                HandleCloseRequest();
            }
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    public override JObject ToJSON()
    {
        JObject json = new()
        {
            ["Opened"] = IsOpened,
            ["Hold Open"] = HoldOpen
        };

        return json;
    }

    public override void FromJSON(JObject json)
    {
        IsOpened = json["Opened"].ToObject<bool>();
        HoldOpen = json["Hold Open"].ToObject<bool>();
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void UpdateDescription()
    {
        string sStatusDescription;
        if (!IsMoving)
        {
            sStatusDescription = "";
        }
        else if (IsOpened)
        {
            sStatusDescription = "Closing: " + Math.Round(CurrentMoveTime, 2) + "s" + "/" + Prototype.TimeToClose + "s";
        }
        else
        {
            sStatusDescription = "Opening: " + Math.Round(CurrentMoveTime, 2) + "s" + "/" + Prototype.TimeToOpen + "s";
        }

        Entity.Description.Update("Status", sStatusDescription);
    }

    void HandleOpenRequest()
    {
        if (IsOpened)
        {
            RequestedToOpen = false;
            IsMoving = false;
            CurrentMoveTime = 0;
            return;
        }

        if (!IsMoving)
        {
            IsMoving = true;
            CurrentMoveTime = 0f;

            Callbacks.OnPlayAnimation?.Invoke(new(Prototype.OpenAnimation, Entity));
            GameSoundManager.PlaySound(Prototype.DoorSound, Entity.CurrentRelativePosition);
        }

        CurrentMoveTime += Time.deltaTime;
        if (CurrentMoveTime < Prototype.TimeToOpen)
        {
            UpdateDescription();
            return;
        }

        IsOpened = true;
        RequestedToOpen = false;
        IsMoving = false;

        UpdateDescription();
    }

    void HandleCloseRequest()
    {
        if (!IsMoving)
        {
            IsMoving = true;
            CurrentMoveTime = 0f;

            Callbacks.OnPlayAnimation?.Invoke(new(Prototype.CloseAnimation, Entity));
            GameSoundManager.PlaySound(Prototype.DoorSound, Entity.CurrentRelativePosition);
        }

        CurrentMoveTime += Time.deltaTime;
        if (CurrentMoveTime < Prototype.TimeToClose)
        {
            UpdateDescription();
            return;
        }

        IsOpened = false;
        IsMoving = false;

        UpdateDescription();
    }

    public void RequestOpen()
    {
        RequestedToOpen = true;
    }

    void AddHoldOpenAction()
    {
        if (HoldOpen)
        {
            Entity.Actions.Remove("Hold Open");

            EntityAction action = new("Hold Closed", Prototype.HoldClosedIcon, Entity.Faction, () => { 
                HoldOpen = false;
                AddHoldOpenAction();
            });

            Entity.Actions.Add(action.Name, action);
        }
        else
        {
            Entity.Actions.Remove("Hold Closed");

            EntityAction action = new("Hold Open", Prototype.HoldOpenIcon, Entity.Faction, () => 
            { 
                HoldOpen = true;
                AddHoldOpenAction();
            });

            Entity.Actions.Add(action.Name, action);
        }
    }

    /////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\

}

public class DoorPrototype : PropertyPrototype
{
    public string OpenAnimation = "";
    public string CloseAnimation = "";
    public string HoldOpenIcon = "";
    public string HoldClosedIcon = "";
    public string DoorSound = "";
    public float TimeToOpen = 0f;
    public float TimeToClose = 0f;
    public float TimeToAutoClose = 0f;
}