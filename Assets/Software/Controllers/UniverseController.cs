using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public abstract class IHaveUniverse : MonoBehaviour
{
    public Universe Universe { get; protected set; }
    public UnityEntityRaycaster Raycaster { get; protected set; }

    public static string SaveFileToLoad = "";

    public void UpdateControls()
    {
        if (Universe.Controls.MousePositionFunc == null || Universe.Controls.MouseDirectionFunc == null)
        {
            Universe.Controls.MousePositionFunc = () => Cursor.visible ? 
                Camera.main.ScreenToWorldPoint(new(Input.mousePosition.x, Input.mousePosition.y, Camera.main.nearClipPlane)) : 
                Camera.main.transform.position;
            Universe.Controls.MouseDirectionFunc = () => Cursor.visible ? 
                Camera.main.transform.position.GetDirectionTo(Universe.Controls.MousePosition) : 
                Camera.main.transform.forward;
        }

        Universe.Controls.LeftClick = Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject();
        Universe.Controls.RightClick = Input.GetMouseButtonDown(1) && !EventSystem.current.IsPointerOverGameObject();
        Universe.Controls.LeftShift = Input.GetKey(KeyCode.LeftShift);

        float fXVelocity = Input.GetAxisRaw("Horizontal");
        float fYVelocity = Convert.ToInt32(Input.GetKey(KeyCode.Space)) - Convert.ToInt32(Input.GetKey(KeyCode.LeftControl));
        float fZVelocity = Input.GetAxisRaw("Vertical");

        Universe.Controls.MoveInput = new(fXVelocity, fYVelocity, fZVelocity);
        Universe.Controls.RotationInput = new(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"), 0f);
    }
}

public class UniverseController : IHaveUniverse
{
    void Awake()
    {
        if (FindObjectOfType<AssetController>() == null)
        {
            SceneManager.LoadScene("GameLoadingScreen");
        }

        Raycaster = new();
        Universe = new(Raycaster);
    }

    void Start()
    {
        System.Diagnostics.Stopwatch watch = new();
        watch.Start();

        if (SaveFileToLoad != "")
        {
            Universe.LoadUniverse(SaveFileToLoad);
            SaveFileToLoad = "";
        }
        else
        {
            Universe.CreateUniverse();
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        Time.timeScale = 1f;

        watch.Stop();
        Debug.Log("The universe was created in " + watch.ElapsedMilliseconds + "ms.");
    }

    void Update()
    {
        UpdateControls();

        // if (!Universe.IsPaused && Input.GetMouseButtonDown(1))
        // {
        //     if (Cursor.visible)
        //     {
        //         Cursor.visible = false;
        //         Cursor.lockState = CursorLockMode.Locked;
        //     }
        //     else
        //     {
        //         Cursor.visible = true;
        //         Cursor.lockState = CursorLockMode.None;
        //     }
        // }

        if (!Universe.IsPaused)
        {
            Universe.Update();
        }
        else
        {
            Universe.PausedUpdate();
        }
    }
}
