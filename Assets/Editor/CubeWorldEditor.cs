using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CubeWorld))]
public class CubeWorldEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        CubeWorld world = (CubeWorld)target;
        if (GUILayout.Button("Generate"))
        {
            world.Generate();
        }
    }
}
