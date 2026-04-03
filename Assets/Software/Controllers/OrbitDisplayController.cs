using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OrbitDisplayController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public SolarSystemController SolarSystemController;

    [Header("Components")]
    public Camera Camera;
    public Slider TimeStepsSlider;
    public Toggle IsOrbitRelativeToSelectionToggle;

    [Header("Settings")]
    public float CameraDistance = 10000f;
    public float CameraZoomSpeed = 30000f;

    [Header("Aim/Lock Settings")]
    public int NumberOfSteps = 1000;
    public float TimeStep = 0.1f;
    public float OrbitLineWidth = 100;
    public bool IsOrbitRelativeToSelectedBody;
    public List<Color> OrbitColors = new() {
        Color.red,
        Color.green,
        Color.yellow,
        Color.cyan,
        Color.magenta,
        Color.blue
    };

    bool HasUpdated;

    void Start()
    {
        Camera.transform.position = Vector3.back * CameraDistance;

        Universe.Callbacks.OnSelectedWorldUpdated += (_) => {
            RefreshOrbitSimulation();
            UpdateCameraRotation();
        };
    }

    void Update()
    {
        UpdateCameraZoom();

        if (!HasUpdated)
        {
            RefreshOrbitSimulation();
            HasUpdated = true;
        }
    }

    void UpdateCameraZoom()
    {
        if (EventSystem.current.IsPointerOverGameObject()) { return; }

        if (Input.GetAxis("Mouse ScrollWheel") > 0f)
        {
            CameraDistance -= CameraZoomSpeed * Time.deltaTime;
            Camera.transform.position += CameraZoomSpeed * Time.deltaTime * Vector3.forward;
        }
        else if (Input.GetAxis("Mouse ScrollWheel") < 0f)
        {
            CameraDistance += CameraZoomSpeed * Time.deltaTime;
            Camera.transform.position += CameraZoomSpeed * Time.deltaTime * Vector3.back;
        }
    }

    void UpdateCameraRotation()
    {
        if (SelectionManager.SelectedBody != null)
        {
            Camera.transform.position = SelectionManager.SelectedBody.CurrentPosition + CameraDistance * Vector3.back;
        }
        else if (Universe.GetSun(out World sun))
        {
            Camera.transform.position = sun.CurrentPosition + CameraDistance * Vector3.back;
        }
        else
        {
            Camera.transform.position = Vector3.back * CameraDistance;
        }
    }

    public void RefreshOrbitSimulation()
    {
        Universe.ResetSimulation();

        Dictionary<World, List<Vector3>> aWorldPoints = new();

        foreach (World world in Universe.Worlds.Values)
        {
            aWorldPoints.Add(world, new());
        }

        for (int i = 0; i < NumberOfSteps; i++)
        {
            Universe.UpdateOrbitSimulation( TimeStep, SelectionManager.SelectedBody, IsOrbitRelativeToSelectedBody);

            foreach (World world in Universe.Worlds.Values)
            {
                aWorldPoints[world].Add(world.SimulatedPositionRelativeToBody);
            }
        }

        int nIndex = 0;
        foreach (WorldController worldController in SolarSystemController.Worlds.Values)
        {
            List<Vector3> aPoints = aWorldPoints[worldController.World];

            Color color = OrbitColors[nIndex % OrbitColors.Count];

            worldController.LineRenderer.enabled = true;
            worldController.LineRenderer.positionCount = aPoints.Count;
            worldController.LineRenderer.SetPositions(aPoints.ToArray());
            worldController.LineRenderer.startColor = color;
            worldController.LineRenderer.endColor = color;
            worldController.LineRenderer.widthMultiplier = OrbitLineWidth;

            nIndex++;
        }
    }

    public void UpdateNumberOfTimeSteps()
    {
        if (TimeStepsSlider != null)
        {
            NumberOfSteps = Mathf.FloorToInt(TimeStepsSlider.value);

            RefreshOrbitSimulation();
        }
    }

    public void ToggleIsOrbitRelativeToSelectedBody()
    {
        if (IsOrbitRelativeToSelectionToggle != null)
        {
            IsOrbitRelativeToSelectedBody = IsOrbitRelativeToSelectionToggle.isOn;

            RefreshOrbitSimulation();
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    SelectionManager SelectionManager => Universe.SelectionManager;
}