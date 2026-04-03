using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public SolarSystemController SolarSystemController;

    [Header("Components")]
    public Camera Camera;
    public GameObject PlayerObj;

    void OnEnable()
    {
        Universe.Callbacks.OnPlayerUpdated += UpdatePlayer;
        PlayerManager.TransformFunc = PlayerObj.transform.TransformDirection;
    }

    void Start()
    {
        if (SolarSystemController.Worlds.TryGetValue(PlayerManager.RelativeBody, out WorldController worldController))
        {
            PlayerObj.transform.SetParent(worldController.transform, true);
            PlayerObj.transform.position = PlayerManager.CurrentPosition;
        }
    }

    void UpdatePlayer()
    {
        Camera.transform.localRotation = PlayerManager.CurrentCameraRotation;
        PlayerObj.transform.Rotate(PlayerManager.DeltaPlayerRotation.eulerAngles, Space.Self);
        
        Quaternion rotation = Quaternion.FromToRotation(PlayerObj.transform.up, PlayerManager.CurrentUpDirection) * PlayerObj.transform.rotation;
        PlayerObj.transform.SetPositionAndRotation(PlayerManager.CurrentPosition, rotation);
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    PlayerManager PlayerManager => Universe.PlayerManager;
}
