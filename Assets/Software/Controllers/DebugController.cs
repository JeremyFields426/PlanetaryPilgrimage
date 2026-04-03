using System.Collections.Generic;
using UnityEngine;

public class DebugController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;

    void Update()
    {
        foreach (GridFace grid in Universe.GridManager.Grids)
        {
            Vector3 position = grid.RelativeGridStart + grid.Up * 0.5f + grid.Right * 0.5f + grid.Forward * 0.5f;
            Debug.DrawLine(position, position + grid.Forward * 5f, Color.blue);
            Debug.DrawLine(position, position + grid.Right * 5f, Color.red);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
}