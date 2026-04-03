using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerManager
{
    readonly Universe Universe;

    public Func<Vector3, Vector3> TransformFunc;

    public Vector3 RelativePosition { get; protected set; }
    public float TargetYaw { get; protected set; }
    public float CurrentYaw { get; protected set; }
    public float TargetPitch { get; protected set; }
    public float CurrentPitch { get; protected set; }
    public Quaternion CurrentCameraRotation { get; protected set; }
    public Quaternion DeltaPlayerRotation { get; protected set; }
    public Vector3 CurrentVelocity { get; protected set; }
    public Vector3 TargetVelocity { get; protected set; }
    public bool AllowMovement { get; protected set; } = true;

    public World RelativeBody { get; protected set; }
    public Vector3 CurrentUpDirection { get; protected set; }
    public GridFace CurrentGrid { get; protected set; }

    Vector3 SmoothMovementOverTime;
    float SmoothYawOverTime;
    float SmoothPitchOverTime;

    readonly float MinPitch = -80.0f;
    readonly float MaxPitch = 85.0f;
    readonly float WalkSpeed = 8.0f;
    readonly float RunSpeed = 14.0f;
    readonly float RotationSpeed = 5.0f;
    readonly float RotationSmoothTime = 0.01f;
    readonly float MovementSmoothTime = 0.1f;

    public PlayerManager(Universe universe)
    {
        Universe = universe;
    }

    public void Start()
    {
        if (CurrentGrid == null)
        {
            CurrentUpDirection = Vector3.up;
            foreach (World world in Universe.Worlds.Values)
            {
                if (!world.Prototype.IsStartingWorld) { continue; }

                RelativeBody = world;
                RelativePosition = CurrentUpDirection * (world.Prototype.Radius + 5f);
            }

            if (Universe.GridManager.GetGrid(RelativeBody.Name, CurrentUpDirection, out GridFace grid))
            {
                CurrentGrid = grid;
            }
        }

        Callbacks.OnPlayerUpdated?.Invoke();

        DeltaPlayerRotation = Quaternion.identity;
    }

    public void Update()
    {
        if (!AllowMovement) { return; }

        UpdateFaceAndUpDirections();
        UpdatePitchAndYaw(Controls.RotationInput);
        UpdatePlayerVelocityAndPosition(Controls.MoveInput.x, Controls.MoveInput.y, Controls.MoveInput.z, Controls.LeftShift);

        Callbacks.OnPlayerUpdated?.Invoke();

        DeltaPlayerRotation = Quaternion.identity;
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\
    
    public JObject ToJSON()
    {
        JObject json = new()
        {
            ["Relative Body"] = RelativeBody.Name,
            ["Position"] = JSONUtils.ToJSON(RelativePosition),
            ["Current Pitch"] = CurrentPitch,
            ["Current Yaw"] = CurrentYaw
        };

        return json;
    }

    public void FromJSON(JObject json)
    {
        RelativeBody = Universe.Worlds[json["Relative Body"].ToObject<string>()];
        RelativePosition = json["Position"].ToObject<Vector3>(JSONUtils.Serializer);
        CurrentPitch = json["Current Pitch"].ToObject<float>();
        CurrentYaw = json["Current Yaw"].ToObject<float>();

        CurrentGrid = Universe.GridManager.GetClosestGrid(RelativeBody.Name, RelativeBody.CurrentPosition, CurrentPosition);
        CurrentUpDirection = CurrentGrid.Up;

        CurrentCameraRotation = Quaternion.Euler(CurrentPitch * Vector3.right);
        DeltaPlayerRotation = Quaternion.Euler(Vector3.up * Mathf.DeltaAngle(0f, CurrentYaw));
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void UpdateFaceAndUpDirections()
    {
        if (CurrentGrid.IsPositionOutsideGrid(CurrentPosition))
        {
            CurrentGrid = Universe.GridManager.GetClosestGrid(RelativeBody.Name, RelativeBody.CurrentPosition, CurrentPosition);
            CurrentUpDirection = Vector3.Lerp(CurrentUpDirection, RelativeBody.CurrentPosition.GetDirectionTo(CurrentPosition), Time.deltaTime * 10f);
        }
        else
        {
            CurrentUpDirection = Vector3.Lerp(CurrentUpDirection, CurrentGrid.Up, Time.deltaTime * 10f);
        }
    }

    void UpdatePitchAndYaw(Vector3 rotation)
    {
        TargetYaw += rotation.x * RotationSpeed;
        TargetPitch -= rotation.y * RotationSpeed;
        TargetPitch = Mathf.Clamp(TargetPitch, MinPitch, MaxPitch);

        float fPreviousYaw = CurrentYaw;

        CurrentYaw = Mathf.SmoothDampAngle(CurrentYaw, TargetYaw, ref SmoothYawOverTime, RotationSmoothTime);
        CurrentPitch = Mathf.SmoothDampAngle(CurrentPitch, TargetPitch, ref SmoothPitchOverTime, RotationSmoothTime);

        CurrentCameraRotation = Quaternion.Euler(CurrentPitch * Vector3.right);
        DeltaPlayerRotation = Quaternion.Euler(Vector3.up * Mathf.DeltaAngle(fPreviousYaw, CurrentYaw));
    }

    void UpdatePlayerVelocityAndPosition(float fXVelocity, float fYVelocity, float fZVelocity, bool bIsRunning)
    {
        Vector3 moveDirection = TransformFunc(new(fXVelocity, fYVelocity, fZVelocity)).normalized;

        float fCurrentSpeed = bIsRunning ? RunSpeed : WalkSpeed;

        TargetVelocity = fCurrentSpeed * Time.deltaTime * moveDirection;
        CurrentVelocity = Vector3.SmoothDamp(CurrentVelocity, TargetVelocity, ref SmoothMovementOverTime, MovementSmoothTime);

        if (Universe.Raycaster.Raycast(CurrentPosition, -CurrentUpDirection, 1.1f, new(), out Vector3 _))
        {
            RelativePosition += fCurrentSpeed * Time.deltaTime * CurrentUpDirection;
        }

        RelativePosition += CurrentVelocity;
    }

    public void ToggleMovement(bool bAllowMovement)
    {
        AllowMovement = bAllowMovement;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    UniverseControls Controls => Universe.Controls;
    UniverseCallbacks Callbacks => Universe.Callbacks;

    public Vector3 CurrentPosition => RelativeBody.CurrentPosition + RelativePosition;
}
